using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;

namespace PayrollMS.Controllers;

public class PayrollController : Controller
{
    private readonly ApplicationDbContext _context;

    public PayrollController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string status)
    {
        var payrollRuns = _context.PayrollRuns.AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            payrollRuns = payrollRuns.Where(p => p.Status == status);
        }

        return View(await payrollRuns.OrderByDescending(p => p.PayDate).ToListAsync());
    }

    public IActionResult Create()
    {
        var now = DateTime.Now;
        ViewBag.PayPeriodStart = new DateTime(now.Year, now.Month, 1);
        ViewBag.PayPeriodEnd = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));
        ViewBag.PayDate = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));
        
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PayPeriodStart,PayPeriodEnd,PayDate,Notes")] PayrollRun payrollRun)
    {
        // Set RunNo before validation since it's required
        var runCount = await _context.PayrollRuns.CountAsync() + 1;
        payrollRun.RunNo = "PR" + DateTime.UtcNow.Year + runCount.ToString("D4");
        
        if (!ModelState.IsValid)
        {
            var errors = string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = "Validation failed: " + errors;
            return View(payrollRun);
        }
        
        try
        {
            payrollRun.PayPeriodStart = DateTime.SpecifyKind(payrollRun.PayPeriodStart, DateTimeKind.Utc);
            payrollRun.PayPeriodEnd = DateTime.SpecifyKind(payrollRun.PayPeriodEnd, DateTimeKind.Utc);
            payrollRun.PayDate = DateTime.SpecifyKind(payrollRun.PayDate, DateTimeKind.Utc);
            
            payrollRun.Status = "Draft";
            payrollRun.TotalEmployees = 0;
            payrollRun.TotalGrossPay = 0;
            payrollRun.TotalDeductions = 0;
            payrollRun.TotalNetPay = 0;
            payrollRun.CreatedAt = DateTime.UtcNow;

            _context.Add(payrollRun);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Payroll run created successfully!";
            return RedirectToAction(nameof(Process), new { id = payrollRun.Id });
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Error: " + ex.Message;
            return View(payrollRun);
        }
    }

    public async Task<IActionResult> Process(int? id)
    {
        if (id == null) return NotFound();

        var payrollRun = await _context.PayrollRuns.FindAsync(id);
        if (payrollRun == null) return NotFound();

        var employees = await _context.Employees
            .Where(e => e.Status == "Active")
            .Include(e => e.EmployeePayrollItems)
            .ThenInclude(epi => epi.PayrollItem)
            .ToListAsync();

        if (employees.Count == 0)
        {
            TempData["Error"] = "No active employees found. Please create employees first.";
            return RedirectToAction(nameof(Index));
        }

        var company = await _context.Companies.FirstOrDefaultAsync();

        int processedCount = 0;
        foreach (var employee in employees)
        {
            var existingDetail = await _context.PayrollRunDetails
                .FirstOrDefaultAsync(d => d.PayrollRunId == id && d.EmployeeId == employee.Id);

            if (existingDetail == null)
            {
                var detail = CalculatePayroll(employee, company, payrollRun.PayPeriodStart, payrollRun.PayPeriodEnd);
                detail.PayrollRunId = payrollRun.Id;
                detail.EmployeeId = employee.Id;
                detail.BasicSalary = employee.BasicSalary;
                detail.CreatedAt = DateTime.UtcNow;
                _context.Add(detail);
                processedCount++;
            }
        }

        await _context.SaveChangesAsync();
        
        if (processedCount > 0)
        {
            TempData["Success"] = $"Payroll processed for {processedCount} employees!";
        }
        else
        {
            TempData["Info"] = "Payroll already exists for these employees in this period.";
        }
        
        return RedirectToAction(nameof(Details), new { id = id });
    }

    private PayrollRunDetail CalculatePayroll(Employee employee, Company? company, DateTime periodStart, DateTime periodEnd)
    {
        var detail = new PayrollRunDetail();

        decimal totalAllowances = 0;
        decimal totalDeductions = 0;
        decimal taxableIncome = employee.BasicSalary;

        foreach (var epi in employee.EmployeePayrollItems.Where(e => e.IsActive))
        {
            if (epi.PayrollItem?.Type == "Allowance")
            {
                totalAllowances += epi.Amount;
                if (epi.PayrollItem.IsTaxable)
                {
                    taxableIncome += epi.Amount;
                }
            }
            else if (epi.PayrollItem?.Type == "Deduction")
            {
                totalDeductions += epi.Amount;
            }
        }

        var salaryAdvanceDeduction = GetSalaryAdvanceDeduction(employee.Id);
        if (salaryAdvanceDeduction > 0)
        {
            totalDeductions += salaryAdvanceDeduction;
        }

        decimal epfEmployee = 0;
        decimal epfEmployer = 0;
        decimal socsoEmployee = 0;
        decimal socsoEmployer = 0;

        if (company != null)
        {
            epfEmployee = Math.Round(employee.BasicSalary * (company.EpfEmployeeRate / 100), 2);
            epfEmployer = Math.Round(employee.BasicSalary * (company.EpfEmployerRate / 100), 2);
            socsoEmployee = Math.Round(employee.BasicSalary * (company.SocsoEmployeeRate / 100), 2);
            socsoEmployer = Math.Round(employee.BasicSalary * (company.SocsoEmployerRate / 100), 2);
        }

        decimal taxDeduction = CalculateTax(taxableIncome);

        detail.TotalAllowances = totalAllowances;
        detail.OvertimeAmount = 0;
        detail.BonusAmount = 0;
        detail.GrossPay = employee.BasicSalary + totalAllowances;
        detail.TaxDeduction = taxDeduction;
        detail.EpfDeduction = epfEmployee;
        detail.SocsoDeduction = socsoEmployee;
        detail.OtherDeductions = totalDeductions;
        detail.TotalDeductions = taxDeduction + epfEmployee + socsoEmployee + totalDeductions;
        detail.NetPay = detail.GrossPay - detail.TotalDeductions;
        detail.Status = "Pending";

        return detail;
    }

    private decimal GetSalaryAdvanceDeduction(int employeeId)
    {
        var activeAdvance = _context.SalaryAdvances
            .FirstOrDefault(s => s.EmployeeId == employeeId && s.Status == "Approved" && s.TotalDeducted < s.Amount);

        if (activeAdvance != null)
        {
            var deduction = activeAdvance.MonthlyDeduction;
            activeAdvance.TotalDeducted += deduction;
            
            if (activeAdvance.TotalDeducted >= activeAdvance.Amount)
            {
                activeAdvance.Status = "Repaid";
            }
            
            return deduction;
        }
        
        return 0;
    }

    private decimal CalculateTax(decimal taxableIncome)
    {
        decimal annualTaxable = taxableIncome * 12;
        decimal annualTax = 0;

        if (annualTaxable <= 5000) annualTax = 0;
        else if (annualTaxable <= 20000) annualTax = (annualTaxable - 5000) * 0.01m;
        else if (annualTaxable <= 35000) annualTax = 150 + (annualTaxable - 20000) * 0.03m;
        else if (annualTaxable <= 50000) annualTax = 150 + 450 + (annualTaxable - 35000) * 0.08m;
        else if (annualTaxable <= 70000) annualTax = 150 + 450 + 1200 + (annualTaxable - 50000) * 0.12m;
        else if (annualTaxable <= 100000) annualTax = 150 + 450 + 1200 + 2400 + (annualTaxable - 70000) * 0.17m;
        else if (annualTaxable <= 400000) annualTax = 150 + 450 + 1200 + 2400 + 5100 + (annualTaxable - 100000) * 0.21m;
        else annualTax = 150 + 450 + 1200 + 2400 + 5100 + 63000 + (annualTaxable - 400000) * 0.24m;

        return Math.Round(annualTax / 12, 2);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var payrollRun = await _context.PayrollRuns
            .Include(p => p.PayrollRunDetails)
            .ThenInclude(d => d.Employee)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (payrollRun == null) return NotFound();

        return View(payrollRun);
    }

    public async Task<IActionResult> Approve(int? id)
    {
        if (id == null) return NotFound();

        var payrollRun = await _context.PayrollRuns
            .Include(p => p.PayrollRunDetails)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (payrollRun == null) return NotFound();

        payrollRun.Status = "Approved";
        payrollRun.TotalEmployees = payrollRun.PayrollRunDetails.Count;
        payrollRun.TotalGrossPay = payrollRun.PayrollRunDetails.Sum(d => d.GrossPay);
        payrollRun.TotalDeductions = payrollRun.PayrollRunDetails.Sum(d => d.TotalDeductions);
        payrollRun.TotalNetPay = payrollRun.PayrollRunDetails.Sum(d => d.NetPay);
        payrollRun.UpdatedAt = DateTime.UtcNow;

        foreach (var detail in payrollRun.PayrollRunDetails)
        {
            detail.Status = "Approved";
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Payroll approved successfully!";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Payslip(int? id)
    {
        if (id == null) return NotFound();

        var detail = await _context.PayrollRunDetails
            .Include(d => d.Employee)
            .Include(d => d.PayrollRun)
            .Include(d => d.PayrollItemDetails)
            .ThenInclude(pid => pid.PayrollItem)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (detail == null) return NotFound();

        var company = await _context.Companies.FirstOrDefaultAsync();
        ViewBag.Company = company;

        return View(detail);
    }

    public async Task<IActionResult> DownloadPayslip(int? id)
    {
        if (id == null) return NotFound();

        var detail = await _context.PayrollRunDetails
            .Include(d => d.Employee)
            .Include(d => d.PayrollRun)
            .Include(d => d.PayrollItemDetails)
            .ThenInclude(pid => pid.PayrollItem)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (detail == null) return NotFound();

        var company = await _context.Companies.FirstOrDefaultAsync() ?? new Company { Name = "Company" };

        var html = $@"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>Payslip - {detail.Employee?.EmployeeNo}</title>
    <style>
        body {{ font-family: Arial, sans-serif; padding: 20px; }}
        .header {{ text-align: center; margin-bottom: 20px; border-bottom: 2px solid #333; padding-bottom: 10px; }}
        .company-name {{ font-size: 24px; font-weight: bold; }}
        .payslip-title {{ font-size: 18px; color: #666; }}
        .section {{ margin: 15px 0; }}
        .section-title {{ font-weight: bold; border-bottom: 1px solid #ddd; padding-bottom: 5px; margin-bottom: 10px; }}
        table {{ width: 100%; border-collapse: collapse; margin: 10px 0; }}
        th, td {{ padding: 8px; text-align: left; border-bottom: 1px solid #ddd; }}
        th {{ background-color: #f5f5f5; }}
        .amount {{ text-align: right; }}
        .total-row {{ font-weight: bold; background-color: #f9f9f9; }}
        .net-pay {{ font-size: 18px; font-weight: bold; color: green; }}
        .footer {{ margin-top: 30px; text-align: center; font-size: 12px; color: #666; }}
    </style>
</head>
<body>
    <div class='header'>
        <div class='company-name'>{company.Name}</div>
        <div class='payslip-title'>PAYSLIP</div>
    </div>
    
    <div class='section'>
        <div class='section-title'>Employee Details</div>
        <table>
            <tr>
                <td><strong>Employee No:</strong> {detail.Employee?.EmployeeNo}</td>
                <td><strong>Name:</strong> {detail.Employee?.FirstName} {detail.Employee?.LastName}</td>
            </tr>
            <tr>
                <td><strong>Department:</strong> {detail.Employee?.Department ?? "-"}</td>
                <td><strong>Position:</strong> {detail.Employee?.Position ?? "-"}</td>
            </tr>
        </table>
    </div>
    
    <div class='section'>
        <div class='section-title'>Pay Period</div>
        <table>
            <tr>
                <td><strong>Period:</strong> {detail.PayrollRun?.PayPeriodStart:dd MMM yyyy} - {detail.PayrollRun?.PayPeriodEnd:dd MMM yyyy}</td>
                <td><strong>Pay Date:</strong> {detail.PayrollRun?.PayDate:dd MMM yyyy}</td>
            </tr>
        </table>
    </div>
    
    <div class='section'>
        <div class='section-title'>Earnings</div>
        <table>
            <tr>
                <td>Basic Salary</td>
                <td class='amount'>{detail.BasicSalary:N2}</td>
            </tr>
            <tr>
                <td>Housing Allowance</td>
                <td class='amount'>0.00</td>
            </tr>
            <tr>
                <td>Transport Allowance</td>
                <td class='amount'>0.00</td>
            </tr>
            <tr>
                <td>Total Allowances</td>
                <td class='amount'>{detail.TotalAllowances:N2}</td>
            </tr>
            <tr class='total-row'>
                <td><strong>Gross Pay</strong></td>
                <td class='amount'><strong>{detail.GrossPay:N2}</strong></td>
            </tr>
        </table>
    </div>
    
    <div class='section'>
        <div class='section-title'>Deductions</div>
        <table>
            <tr>
                <td>Tax Deduction</td>
                <td class='amount'>({detail.TaxDeduction:N2})</td>
            </tr>
            <tr>
                <td>EPF Deduction</td>
                <td class='amount'>({detail.EpfDeduction:N2})</td>
            </tr>
            <tr>
                <td>SOCSO Deduction</td>
                <td class='amount'>({detail.SocsoDeduction:N2})</td>
            </tr>
            <tr>
                <td>Other Deductions</td>
                <td class='amount'>({detail.OtherDeductions:N2})</td>
            </tr>
            <tr class='total-row'>
                <td><strong>Total Deductions</strong></td>
                <td class='amount'><strong>({detail.TotalDeductions:N2})</strong></td>
            </tr>
        </table>
    </div>
    
    <div class='section'>
        <table>
            <tr class='total-row'>
                <td><strong>NET PAY</strong></td>
                <td class='amount net-pay'>{detail.NetPay:N2}</td>
            </tr>
        </table>
    </div>
    
    <div class='footer'>
        <p>This is a computer-generated payslip. No signature required.</p>
        <p>Generated on {DateTime.Now:dd MMM yyyy HH:mm}</p>
    </div>
</body>
</html>";

        var bytes = System.Text.Encoding.UTF8.GetBytes(html);
        return File(bytes, "text/html", $"Payslip_{detail.Employee?.EmployeeNo}_{detail.PayrollRun?.PayPeriodStart:yyyyMMdd}.html");
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var payrollRun = await _context.PayrollRuns.FindAsync(id);
        if (payrollRun == null) return NotFound();

        return View(payrollRun);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var payrollRun = await _context.PayrollRuns
            .Include(p => p.PayrollRunDetails)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (payrollRun != null)
        {
            _context.PayrollRunDetails.RemoveRange(payrollRun.PayrollRunDetails);
            _context.PayrollRuns.Remove(payrollRun);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Payroll run deleted successfully!";
        }
        return RedirectToAction(nameof(Index));
    }
}

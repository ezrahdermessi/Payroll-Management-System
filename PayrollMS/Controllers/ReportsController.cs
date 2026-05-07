using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;

namespace PayrollMS.Controllers;

public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        return View();
    }

    public async Task<IActionResult> PayrollSummary(DateTime? startDate, DateTime? endDate)
    {
        var query = _context.PayrollRuns
            .Include(p => p.PayrollRunDetails)
            .ThenInclude(d => d.Employee)
            .AsQueryable();

        if (startDate.HasValue)
        {
            query = query.Where(p => p.PayDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(p => p.PayDate <= endDate.Value);
        }

        var payrollRuns = await query
            .Where(p => p.Status == "Approved")
            .OrderByDescending(p => p.PayDate)
            .ToListAsync();

        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

        return View(payrollRuns);
    }

    public async Task<IActionResult> EmployeeSummary()
    {
        var employees = await _context.Employees
            .Include(e => e.PayrollRunDetails)
            .Where(e => e.Status == "Active")
            .OrderBy(e => e.FirstName)
            .ToListAsync();

        return View(employees);
    }

    public async Task<IActionResult> LeaveReport(DateTime? startDate, DateTime? endDate)
    {
        var query = _context.LeaveRequests
            .Include(l => l.Employee)
            .Include(l => l.LeaveType)
            .AsQueryable();

        if (startDate.HasValue)
        {
            query = query.Where(l => l.StartDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(l => l.EndDate <= endDate.Value);
        }

        var leaveRequests = await query
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();

        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

        var summary = leaveRequests
            .Where(l => l.Status == "Approved")
            .GroupBy(l => l.LeaveType.Name)
            .Select(g => new { LeaveType = g.Key, TotalDays = g.Sum(l => l.TotalDays), Count = g.Count() })
            .ToList();

        ViewBag.Summary = summary;

        return View(leaveRequests);
    }

    public async Task<IActionResult> TaxReport(int? year)
    {
        year ??= DateTime.UtcNow.Year;

        var startDate = new DateTime(year.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var endDate = new DateTime(year.Value, 12, 31, 23, 59, 59, DateTimeKind.Utc);

        var payrollDetails = await _context.PayrollRunDetails
            .Include(d => d.Employee)
            .Include(d => d.PayrollRun)
            .Where(d => d.PayrollRun != null && d.PayrollRun.PayDate >= startDate && d.PayrollRun.PayDate <= endDate && d.PayrollRun.Status == "Approved")
            .ToListAsync();

        var taxSummary = payrollDetails
            .Where(d => d.Employee != null)
            .GroupBy(d => d.Employee)
            .Select(g => new
            {
                Employee = g.Key,
                TotalGrossPay = g.Sum(d => d.GrossPay),
                TotalTax = g.Sum(d => d.TaxDeduction),
                TotalEPF = g.Sum(d => d.EpfDeduction),
                TotalSOCSO = g.Sum(d => d.SocsoDeduction),
                MonthsWorked = g.Count()
            })
            .OrderBy(x => x.Employee?.FirstName)
            .ToList();

        ViewBag.Year = year;
        return View(taxSummary);
    }

    public async Task<IActionResult> ExportPayroll(int id)
    {
        var payrollRun = await _context.PayrollRuns
            .Include(p => p.PayrollRunDetails)
            .ThenInclude(d => d.Employee)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (payrollRun == null) return NotFound();

        var csv = "Employee No,Name,Basic Salary,Allowances,Gross Pay,Tax,EPF,SOCSO,Other Deductions,Net Pay,Status\n";

        foreach (var detail in payrollRun.PayrollRunDetails)
        {
            var name = $"{detail.Employee?.FirstName} {detail.Employee?.LastName}";
            csv += $"{detail.Employee?.EmployeeNo},{name},{detail.BasicSalary},{detail.TotalAllowances},{detail.GrossPay},{detail.TaxDeduction},{detail.EpfDeduction},{detail.SocsoDeduction},{detail.OtherDeductions},{detail.NetPay},{detail.Status}\n";
        }

        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", $"Payroll_{payrollRun.RunNo}.csv");
    }
}

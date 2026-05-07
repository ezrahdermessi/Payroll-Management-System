using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;

namespace PayrollMS.Controllers;

public class EmployeeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public EmployeeController(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    private int GetEmployeeId()
    {
        return HttpContext.Session.GetInt32("EmployeeId") ?? 0;
    }

    private void SetProfileImage()
    {
        var employeeId = HttpContext.Session.GetInt32("EmployeeId");
        if (employeeId.HasValue && employeeId.Value > 0)
        {
            var employee = _context.Employees.Find(employeeId.Value);
            ViewBag.ProfileImage = employee?.ProfileImage;
        }
    }

    public async Task<IActionResult> MyPayslips()
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");

        SetProfileImage();
        
        var employee = await _context.Employees.FindAsync(employeeId);
        if (employee == null) return RedirectToAction("Login", "Account");

        var payslips = await _context.PayrollRunDetails
            .Include(p => p.PayrollRun)
            .Where(p => p.EmployeeId == employeeId && p.PayrollRun != null && p.PayrollRun.Status == "Approved")
            .OrderByDescending(p => p.PayrollRun!.PayDate)
            .ToListAsync();

        ViewBag.Employee = employee;
        return View(payslips);
    }

    public async Task<IActionResult> ViewPayslip(int id)
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");

        SetProfileImage();
        
        var detail = await _context.PayrollRunDetails
            .Include(d => d.Employee)
            .Include(d => d.PayrollRun)
            .Include(d => d.PayrollItemDetails)
            .ThenInclude(pid => pid.PayrollItem)
            .FirstOrDefaultAsync(d => d.Id == id && d.EmployeeId == employeeId);

        if (detail == null) return NotFound();

        var company = await _context.Companies.FirstOrDefaultAsync();
        ViewBag.Company = company;

        return View(detail);
    }

    public async Task<IActionResult> MyLeave()
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");

        var employee = await _context.Employees.FindAsync(employeeId);
        if (employee == null) return RedirectToAction("Login", "Account");

        var leaveRequests = await _context.LeaveRequests
            .Include(l => l.LeaveType)
            .Where(l => l.EmployeeId == employeeId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();

        var leaveTypes = await _context.LeaveTypes.Where(l => l.IsActive).ToListAsync();

        var usedLeaves = leaveRequests
            .Where(l => l.Status == "Approved")
            .GroupBy(l => l.LeaveTypeId)
            .Select(g => new { LeaveTypeId = g.Key, DaysUsed = g.Sum(l => l.TotalDays) })
            .ToList();

        ViewBag.Employee = employee;
        ViewBag.LeaveTypes = leaveTypes;
        ViewBag.UsedLeaves = usedLeaves;

        return View(leaveRequests);
    }

    public IActionResult CreateLeave()
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");

        ViewBag.LeaveTypes = _context.LeaveTypes.Where(l => l.IsActive).ToList();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLeave([Bind("LeaveTypeId,StartDate,EndDate,Reason")] LeaveRequest leaveRequest)
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");

        leaveRequest.EmployeeId = employeeId;
        leaveRequest.StartDate = DateTime.SpecifyKind(leaveRequest.StartDate, DateTimeKind.Utc);
        leaveRequest.EndDate = DateTime.SpecifyKind(leaveRequest.EndDate, DateTimeKind.Utc);
        leaveRequest.TotalDays = (int)(leaveRequest.EndDate - leaveRequest.StartDate).TotalDays + 1;
        leaveRequest.Status = "Pending";
        leaveRequest.CreatedAt = DateTime.UtcNow;

        _context.Add(leaveRequest);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Leave request submitted successfully!";
        return RedirectToAction(nameof(MyLeave));
    }

    public async Task<IActionResult> Profile()
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");

        var employee = await _context.Employees
            .Include(e => e.EmployeePayrollItems)
            .ThenInclude(epi => epi.PayrollItem)
            .FirstOrDefaultAsync(e => e.Id == employeeId);

        if (employee == null) return RedirectToAction("Login", "Account");

        return View(employee);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile([Bind("Id,EmployeeNo,FirstName,LastName,OtherNames,Email,Phone,ICNo,PassportNo,DateOfBirth,Gender,Address,City,State,ZipCode,Nationality,BankName,BankAccountNo,BankAccountName,JoinDate,Department,Position,EmploymentType,BasicSalary,HourlyRate,TaxFileNo,EpfNo,SocsoNo,Status")] Employee employee)
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");
        
        if (employeeId != employee.Id) return Forbid();

        if (ModelState.IsValid)
        {
            employee.DateOfBirth = DateTime.SpecifyKind(employee.DateOfBirth, DateTimeKind.Utc);
            employee.JoinDate = DateTime.SpecifyKind(employee.JoinDate, DateTimeKind.Utc);
            employee.UpdatedAt = DateTime.UtcNow;
            _context.Update(employee);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Profile updated successfully!";
            return RedirectToAction(nameof(Profile));
        }
        return View(employee);
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;

namespace PayrollMS.Controllers;

public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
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

    public async Task<IActionResult> Index()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        SetProfileImage();

        ViewBag.TotalEmployees = await _context.Employees.CountAsync(e => e.Status == "Active");
        ViewBag.TotalPayrollRuns = await _context.PayrollRuns.CountAsync();
        ViewBag.PendingLeaveRequests = await _context.LeaveRequests.CountAsync(l => l.Status == "Pending");
        
        var lastPayroll = await _context.PayrollRuns
            .OrderByDescending(p => p.PayDate)
            .FirstOrDefaultAsync();
        
        if (lastPayroll != null)
        {
            ViewBag.LastPayrollGross = lastPayroll.TotalGrossPay;
            ViewBag.LastPayrollNet = lastPayroll.TotalNetPay;
            ViewBag.LastPayrollDate = lastPayroll.PayDate.ToString("MMM yyyy");
        }
        else
        {
            ViewBag.LastPayrollGross = 0;
            ViewBag.LastPayrollNet = 0;
            ViewBag.LastPayrollDate = "N/A";
        }

        var recentEmployees = await _context.Employees
            .OrderByDescending(e => e.CreatedAt)
            .Take(5)
            .ToListAsync();

        var recentLeaveRequests = await _context.LeaveRequests
            .Include(l => l.Employee)
            .Include(l => l.LeaveType)
            .OrderByDescending(l => l.CreatedAt)
            .Take(5)
            .ToListAsync();

        ViewBag.RecentEmployees = recentEmployees;
        ViewBag.RecentLeaveRequests = recentLeaveRequests;

        return View();
    }

    public async Task<IActionResult> EmployeeDashboard()
    {
        var employeeId = HttpContext.Session.GetInt32("EmployeeId");
        if (!employeeId.HasValue || employeeId.Value == 0)
        {
            return RedirectToAction("Login", "Account");
        }

        var employee = await _context.Employees.FindAsync(employeeId.Value);
        if (employee == null) return RedirectToAction("Login", "Account");

        ViewBag.ProfileImage = employee.ProfileImage;
        ViewBag.Employee = employee;

        var myPayrolls = await _context.PayrollRunDetails
            .Include(p => p.PayrollRun)
            .Where(p => p.EmployeeId == employeeId && p.PayrollRun != null && p.PayrollRun.Status == "Approved")
            .OrderByDescending(p => p.PayrollRun!.PayDate)
            .Take(6)
            .ToListAsync();

        var myLeaveRequests = await _context.LeaveRequests
            .Include(l => l.LeaveType)
            .Where(l => l.EmployeeId == employeeId)
            .OrderByDescending(l => l.CreatedAt)
            .Take(5)
            .ToListAsync();

        var pendingLeave = myLeaveRequests.Count(l => l.Status == "Pending");
        var approvedLeave = myLeaveRequests.Where(l => l.Status == "Approved").Sum(l => l.TotalDays);

        ViewBag.MyPayrolls = myPayrolls;
        ViewBag.MyLeaveRequests = myLeaveRequests;
        ViewBag.PendingLeave = pendingLeave;
        ViewBag.ApprovedLeaveDays = approvedLeave;

        return View("EmployeeDashboard");
    }

    private bool IsAdmin()
    {
        var role = HttpContext.Session.GetString("Role");
        return role == "Admin";
    }
}

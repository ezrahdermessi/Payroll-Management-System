using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;

namespace PayrollMS.Controllers;

public class SalaryAdvanceController : Controller
{
    private readonly ApplicationDbContext _context;

    public SalaryAdvanceController(ApplicationDbContext context)
    {
        _context = context;
    }

    private int GetEmployeeId()
    {
        return HttpContext.Session.GetInt32("EmployeeId") ?? 0;
    }

    private int GetUserId()
    {
        return HttpContext.Session.GetInt32("UserId") ?? 0;
    }

    private bool IsAdmin()
    {
        var role = HttpContext.Session.GetString("Role");
        return role == "Admin";
    }

    public async Task<IActionResult> MyRequests()
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");

        var advances = await _context.SalaryAdvances
            .Where(s => s.EmployeeId == employeeId)
            .OrderByDescending(s => s.RequestDate)
            .ToListAsync();

        var employee = await _context.Employees.FindAsync(employeeId);
        ViewBag.Employee = employee;
        
        return View(advances);
    }

    public IActionResult Apply()
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");
        
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply([Bind("Amount,Reason,InstallmentMonths")] SalaryAdvance advance)
    {
        var employeeId = GetEmployeeId();
        if (employeeId == 0) return RedirectToAction("Login", "Account");

        var employee = await _context.Employees.FindAsync(employeeId);
        if (employee == null) return RedirectToAction("Login", "Account");

        if (advance.Amount <= 0)
        {
            ModelState.AddModelError("", "Amount must be greater than zero.");
            return View(advance);
        }

        if (advance.Amount > employee.BasicSalary * 3)
        {
            ModelState.AddModelError("", "Advance amount cannot exceed 3 times your basic salary.");
            return View(advance);
        }

        var pendingAdvance = await _context.SalaryAdvances
            .AnyAsync(s => s.EmployeeId == employeeId && s.Status == "Pending");
        
        if (pendingAdvance)
        {
            ModelState.AddModelError("", "You already have a pending advance request.");
            return View(advance);
        }

        var activeAdvance = await _context.SalaryAdvances
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.Status == "Approved" && s.TotalDeducted < s.Amount);
        
        if (activeAdvance != null)
        {
            ModelState.AddModelError("", "You still have an active advance being deducted from your salary.");
            return View(advance);
        }

        advance.EmployeeId = employeeId;
        advance.RequestDate = DateTime.UtcNow;
        advance.Status = "Pending";
        
        if (advance.InstallmentMonths < 1) advance.InstallmentMonths = 1;
        if (advance.InstallmentMonths > 6) advance.InstallmentMonths = 6;
        
        advance.MonthlyDeduction = Math.Round(advance.Amount / advance.InstallmentMonths, 2);
        advance.TotalDeducted = 0;

        _context.Add(advance);
        await _context.SaveChangesAsync();
        
        TempData["Success"] = "Salary advance request submitted successfully!";
        return RedirectToAction(nameof(MyRequests));
    }

    public async Task<IActionResult> Index(string status)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var advances = _context.SalaryAdvances
            .Include(s => s.Employee)
            .Include(s => s.Approver)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            advances = advances.Where(s => s.Status == status);
        }

        return View(await advances.OrderByDescending(s => s.RequestDate).ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id == null) return NotFound();

        var advance = await _context.SalaryAdvances
            .Include(s => s.Employee)
            .Include(s => s.Approver)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (advance == null) return NotFound();

        return View(advance);
    }

    [HttpPost]
    public async Task<IActionResult> Approve(int id, string? remarks)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var advance = await _context.SalaryAdvances.FindAsync(id);
        if (advance == null)
        {
            TempData["Error"] = "Salary advance not found!";
            return RedirectToAction(nameof(Index));
        }

        if (advance.Status != "Pending")
        {
            TempData["Error"] = "This advance request has already been processed!";
            return RedirectToAction(nameof(Index));
        }

        advance.Status = "Approved";
        advance.ApprovedBy = GetUserId();
        advance.ApprovedDate = DateTime.UtcNow;
        advance.Remarks = remarks;

        await _context.SaveChangesAsync();
        
        TempData["Success"] = "Salary advance approved successfully!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int id, string? remarks)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var advance = await _context.SalaryAdvances.FindAsync(id);
        if (advance == null)
        {
            TempData["Error"] = "Salary advance not found!";
            return RedirectToAction(nameof(Index));
        }

        if (advance.Status != "Pending")
        {
            TempData["Error"] = "This advance request has already been processed!";
            return RedirectToAction(nameof(Index));
        }

        advance.Status = "Rejected";
        advance.ApprovedBy = GetUserId();
        advance.ApprovedDate = DateTime.UtcNow;
        advance.Remarks = remarks;

        await _context.SaveChangesAsync();
        
        TempData["Success"] = "Salary advance rejected!";
        return RedirectToAction(nameof(Index));
    }
}

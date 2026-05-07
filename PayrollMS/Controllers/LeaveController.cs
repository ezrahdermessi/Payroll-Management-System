using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;

namespace PayrollMS.Controllers;

public class LeaveController : Controller
{
    private readonly ApplicationDbContext _context;

    public LeaveController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string status, int? employeeId)
    {
        var leaveRequests = _context.LeaveRequests
            .Include(l => l.Employee)
            .Include(l => l.LeaveType)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            leaveRequests = leaveRequests.Where(l => l.Status == status);
        }

        if (employeeId.HasValue)
        {
            leaveRequests = leaveRequests.Where(l => l.EmployeeId == employeeId.Value);
        }

        ViewBag.Employees = await _context.Employees.Where(e => e.Status == "Active").ToListAsync();
        
        return View(await leaveRequests.OrderByDescending(l => l.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> MyLeave()
    {
        var employeeId = HttpContext.Session.GetInt32("EmployeeId") ?? 0;
        if (employeeId == 0) return RedirectToAction("Login", "Account");
        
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

        ViewBag.LeaveTypes = leaveTypes;
        ViewBag.UsedLeaves = usedLeaves;

        return View(leaveRequests);
    }

    public IActionResult Create()
    {
        ViewBag.Employees = _context.Employees.Where(e => e.Status == "Active").ToList();
        ViewBag.LeaveTypes = _context.LeaveTypes.Where(l => l.IsActive).ToList();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EmployeeId,LeaveTypeId,StartDate,EndDate,Reason")] LeaveRequest leaveRequest)
    {
        if (ModelState.IsValid)
        {
            leaveRequest.StartDate = DateTime.SpecifyKind(leaveRequest.StartDate, DateTimeKind.Utc);
            leaveRequest.EndDate = DateTime.SpecifyKind(leaveRequest.EndDate, DateTimeKind.Utc);
            leaveRequest.TotalDays = (int)(leaveRequest.EndDate - leaveRequest.StartDate).TotalDays + 1;
            leaveRequest.Status = "Pending";
            leaveRequest.CreatedAt = DateTime.UtcNow;

            _context.Add(leaveRequest);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Leave request submitted successfully!";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Employees = await _context.Employees.Where(e => e.Status == "Active").ToListAsync();
        ViewBag.LeaveTypes = await _context.LeaveTypes.Where(l => l.IsActive).ToListAsync();
        return View(leaveRequest);
    }

    public async Task<IActionResult> Approve(int? id)
    {
        if (id == null) return NotFound();

        var leaveRequest = await _context.LeaveRequests.FindAsync(id);
        if (leaveRequest == null) return NotFound();

        leaveRequest.Status = "Approved";
        leaveRequest.ApprovedAt = DateTime.UtcNow;
        leaveRequest.Remarks = "Approved";

        await _context.SaveChangesAsync();
        TempData["Success"] = "Leave request approved!";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Reject(int? id)
    {
        if (id == null) return NotFound();

        var leaveRequest = await _context.LeaveRequests.FindAsync(id);
        if (leaveRequest == null) return NotFound();

        leaveRequest.Status = "Rejected";
        leaveRequest.ApprovedAt = DateTime.UtcNow;
        leaveRequest.Remarks = "Rejected";

        await _context.SaveChangesAsync();
        TempData["Success"] = "Leave request rejected!";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var leaveRequest = await _context.LeaveRequests
            .Include(l => l.Employee)
            .Include(l => l.LeaveType)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (leaveRequest == null) return NotFound();

        return View(leaveRequest);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var leaveRequest = await _context.LeaveRequests.FindAsync(id);
        if (leaveRequest != null)
        {
            _context.LeaveRequests.Remove(leaveRequest);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Leave request deleted!";
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> LeaveTypes()
    {
        return View(await _context.LeaveTypes.ToListAsync());
    }

    public IActionResult CreateLeaveType()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLeaveType([Bind("Name,Code,Description,MaxDaysPerYear,IsPaid")] LeaveType leaveType)
    {
        if (ModelState.IsValid)
        {
            leaveType.IsActive = true;
            _context.Add(leaveType);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Leave type created successfully!";
            return RedirectToAction(nameof(LeaveTypes));
        }
        return View(leaveType);
    }

    public async Task<IActionResult> EditLeaveType(int? id)
    {
        if (id == null) return NotFound();

        var leaveType = await _context.LeaveTypes.FindAsync(id);
        if (leaveType == null) return NotFound();

        return View(leaveType);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditLeaveType(int id, [Bind("Id,Name,Code,Description,MaxDaysPerYear,IsPaid,IsActive")] LeaveType leaveType)
    {
        if (id != leaveType.Id) return NotFound();

        if (ModelState.IsValid)
        {
            _context.Update(leaveType);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Leave type updated successfully!";
            return RedirectToAction(nameof(LeaveTypes));
        }
        return View(leaveType);
    }
}

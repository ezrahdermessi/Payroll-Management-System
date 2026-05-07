using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;

namespace PayrollMS.Controllers;

public class SettingsController : Controller
{
    private readonly ApplicationDbContext _context;

    public SettingsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var company = await _context.Companies.FirstOrDefaultAsync();
        return View(company);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind("Id,Name,RegistrationNo,Address,City,State,ZipCode,Country,Phone,Email,Website,TaxFileNo,EpfNo,SocsoNo,EpfEmployeeRate,EpfEmployerRate,SocsoEmployeeRate,SocsoEmployerRate")] Company company)
    {
        if (ModelState.IsValid)
        {
            company.UpdatedAt = DateTime.UtcNow;
            _context.Update(company);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Company settings updated successfully!";
            return RedirectToAction(nameof(Index));
        }
        return View(company);
    }

    public async Task<IActionResult> Departments()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        return View(await _context.Departments.OrderBy(d => d.Name).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> CreateDepartment(string name, string code)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        
        if (!string.IsNullOrEmpty(name))
        {
            var dept = new Department { Name = name, Code = code, IsActive = true };
            _context.Add(dept);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Department created!";
        }
        return RedirectToAction(nameof(Departments));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteDepartment(int id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        
        var dept = await _context.Departments.FindAsync(id);
        if (dept != null)
        {
            dept.IsActive = false;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Department deleted!";
        }
        return RedirectToAction(nameof(Departments));
    }

    public async Task<IActionResult> Positions()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        
        var positions = await _context.Positions
            .Include(p => p.Department)
            .OrderBy(p => p.Name)
            .ToListAsync();
        ViewBag.Departments = await _context.Departments.Where(d => d.IsActive).ToListAsync();
        return View(positions);
    }

    [HttpPost]
    public async Task<IActionResult> CreatePosition(string name, string code, int? departmentId)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        
        if (!string.IsNullOrEmpty(name))
        {
            var pos = new Position { Name = name, Code = code, DepartmentId = departmentId, IsActive = true };
            _context.Add(pos);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Position created!";
        }
        return RedirectToAction(nameof(Positions));
    }

    [HttpPost]
    public async Task<IActionResult> DeletePosition(int id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        
        var pos = await _context.Positions.FindAsync(id);
        if (pos != null)
        {
            pos.IsActive = false;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Position deleted!";
        }
        return RedirectToAction(nameof(Positions));
    }

    public async Task<IActionResult> PayrollItems()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        return View(await _context.PayrollItems.OrderBy(p => p.Type).ThenBy(p => p.Name).ToListAsync());
    }

    public IActionResult CreatePayrollItem()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePayrollItem([Bind("Name,Code,Type,IsTaxable,IsFixed")] PayrollItem payrollItem)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (ModelState.IsValid)
        {
            payrollItem.IsActive = true;
            _context.Add(payrollItem);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Payroll item created successfully!";
            return RedirectToAction(nameof(PayrollItems));
        }
        return View(payrollItem);
    }

    public async Task<IActionResult> EditPayrollItem(int? id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id == null) return NotFound();

        var payrollItem = await _context.PayrollItems.FindAsync(id);
        if (payrollItem == null) return NotFound();

        return View(payrollItem);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPayrollItem(int id, [Bind("Id,Name,Code,Type,IsTaxable,IsFixed,IsActive")] PayrollItem payrollItem)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id != payrollItem.Id) return NotFound();

        if (ModelState.IsValid)
        {
            _context.Update(payrollItem);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Payroll item updated successfully!";
            return RedirectToAction(nameof(PayrollItems));
        }
        return View(payrollItem);
    }

    public async Task<IActionResult> DeletePayrollItem(int? id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id == null) return NotFound();

        var payrollItem = await _context.PayrollItems.FindAsync(id);
        if (payrollItem == null) return NotFound();

        payrollItem.IsActive = false;
        await _context.SaveChangesAsync();
        TempData["Success"] = "Payroll item deactivated successfully!";
        return RedirectToAction(nameof(PayrollItems));
    }

    private bool IsAdmin()
    {
        var role = HttpContext.Session.GetString("Role");
        return role == "Admin";
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;
using PayrollMS.Repositories;

namespace PayrollMS.Controllers;

public class EmployeesController : Controller
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IRepository<PayrollItem> _payrollItemRepository;
    private readonly IRepository<EmployeePayrollItem> _employeePayrollItemRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IWebHostEnvironment _environment;

    public EmployeesController(
        IEmployeeRepository employeeRepository,
        IRepository<PayrollItem> payrollItemRepository,
        IRepository<EmployeePayrollItem> employeePayrollItemRepository,
        IRepository<User> userRepository,
        IWebHostEnvironment environment)
    {
        _employeeRepository = employeeRepository;
        _payrollItemRepository = payrollItemRepository;
        _employeePayrollItemRepository = employeePayrollItemRepository;
        _userRepository = userRepository;
        _environment = environment;
    }

    public async Task<IActionResult> Index(string searchString, string department, string status)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        IEnumerable<Employee> employees;

        if (!string.IsNullOrEmpty(searchString) || !string.IsNullOrEmpty(department) || !string.IsNullOrEmpty(status))
        {
            employees = await _employeeRepository.SearchAsync(searchString, department, status);
        }
        else
        {
            employees = await _employeeRepository.GetAllAsync();
        }

        employees = employees.OrderBy(e => e.FirstName).ToList();

        ViewBag.Departments = employees
            .Select(e => e.Department)
            .Where(d => !string.IsNullOrEmpty(d))
            .Distinct()
            .ToList();

        return View(employees);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id == null) return NotFound();

        var employee = await _employeeRepository.GetByIdAsync(id.Value);
        if (employee == null) return NotFound();

        var hasUserAccount = await _userRepository.GetAllAsync();
        ViewBag.HasUserAccount = hasUserAccount.Any(u => u.EmployeeId == id);

        return View(employee);
    }

    public IActionResult Create()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EmployeeNo,FirstName,LastName,OtherNames,Email,Phone,ICNo,PassportNo,DateOfBirth,Gender,Address,City,State,ZipCode,Nationality,BankName,BankAccountNo,BankAccountName,JoinDate,Department,Position,EmploymentType,BasicSalary,HourlyRate,TaxFileNo,EpfNo,SocsoNo,Status")] Employee employee, bool createLogin = false, string? password = null)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (ModelState.IsValid)
        {
            var existingEmployee = await _employeeRepository.GetByEmployeeNoAsync(employee.EmployeeNo);
            if (existingEmployee != null)
            {
                ModelState.AddModelError("", "Employee number already exists.");
                return View(employee);
            }

            employee.DateOfBirth = DateTime.SpecifyKind(employee.DateOfBirth, DateTimeKind.Utc);
            employee.JoinDate = DateTime.SpecifyKind(employee.JoinDate, DateTimeKind.Utc);
            employee.CreatedAt = DateTime.UtcNow;

            await _employeeRepository.AddAsync(employee);
            await _employeeRepository.SaveChangesAsync();

            await AssignDefaultPayrollItems(employee.Id, employee.BasicSalary);

            if (createLogin && !string.IsNullOrEmpty(password))
            {
                var user = new User
                {
                    Username = employee.EmployeeNo,
                    Password = password,
                    FullName = $"{employee.FirstName} {employee.LastName}",
                    Email = employee.Email,
                    Role = "Employee",
                    EmployeeId = employee.Id,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                await _userRepository.AddAsync(user);
                await _userRepository.SaveChangesAsync();
            }

            TempData["Success"] = "Employee created successfully!";
            return RedirectToAction(nameof(Index));
        }
        return View(employee);
    }

    private async Task AssignDefaultPayrollItems(int employeeId, decimal basicSalary)
    {
        var payrollItems = await _payrollItemRepository.GetAllAsync();
        
        var housingAllowance = payrollItems.FirstOrDefault(p => p.Code == "HA" && p.IsActive);
        var transportAllowance = payrollItems.FirstOrDefault(p => p.Code == "TA" && p.IsActive);
        var mealAllowance = payrollItems.FirstOrDefault(p => p.Code == "MA" && p.IsActive);

        if (housingAllowance != null)
        {
            var housingAmount = basicSalary * 0.10m;
            await _employeePayrollItemRepository.AddAsync(new EmployeePayrollItem
            {
                EmployeeId = employeeId,
                PayrollItemId = housingAllowance.Id,
                Amount = Math.Round(housingAmount, 2),
                EffectiveDate = DateTime.UtcNow,
                IsActive = true
            });
        }

        if (transportAllowance != null)
        {
            decimal transportAmount;
            if (basicSalary >= 5000) transportAmount = 400;
            else if (basicSalary >= 3000) transportAmount = 250;
            else if (basicSalary >= 2000) transportAmount = 150;
            else transportAmount = 100;

            await _employeePayrollItemRepository.AddAsync(new EmployeePayrollItem
            {
                EmployeeId = employeeId,
                PayrollItemId = transportAllowance.Id,
                Amount = transportAmount,
                EffectiveDate = DateTime.UtcNow,
                IsActive = true
            });
        }

        if (mealAllowance != null)
        {
            decimal mealAmount;
            if (basicSalary >= 5000) mealAmount = 250;
            else if (basicSalary >= 3000) mealAmount = 200;
            else if (basicSalary >= 2000) mealAmount = 150;
            else mealAmount = 100;

            await _employeePayrollItemRepository.AddAsync(new EmployeePayrollItem
            {
                EmployeeId = employeeId,
                PayrollItemId = mealAllowance.Id,
                Amount = mealAmount,
                EffectiveDate = DateTime.UtcNow,
                IsActive = true
            });
        }

        await _employeePayrollItemRepository.SaveChangesAsync();
    }

    public async Task<IActionResult> CreateUserAccount(int id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var employee = await _employeeRepository.GetByIdAsync(id);
        if (employee == null) return NotFound();

        var users = await _userRepository.GetAllAsync();
        var existingUser = users.FirstOrDefault(u => u.EmployeeId == id);
        
        if (existingUser != null)
        {
            TempData["Error"] = "Employee already has a user account";
            return RedirectToAction(nameof(Details), new { id });
        }

        var defaultPassword = employee.EmployeeNo + "@123";
        
        var user = new User
        {
            Username = employee.EmployeeNo,
            Password = defaultPassword,
            FullName = $"{employee.FirstName} {employee.LastName}",
            Email = employee.Email,
            Role = "Employee",
            EmployeeId = employee.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        
        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();
        
        TempData["Success"] = $"User account created! Default password: {defaultPassword}";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id == null) return NotFound();

        var employee = await _employeeRepository.GetByIdAsync(id.Value);
        if (employee == null) return NotFound();

        return View(employee);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,EmployeeNo,FirstName,LastName,OtherNames,Email,Phone,ICNo,PassportNo,DateOfBirth,Gender,Address,City,State,ZipCode,Nationality,BankName,BankAccountNo,BankAccountName,JoinDate,Department,Position,EmploymentType,BasicSalary,HourlyRate,TaxFileNo,EpfNo,SocsoNo,Status")] Employee employee)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id != employee.Id) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                employee.DateOfBirth = DateTime.SpecifyKind(employee.DateOfBirth, DateTimeKind.Utc);
                employee.JoinDate = DateTime.SpecifyKind(employee.JoinDate, DateTimeKind.Utc);
                employee.UpdatedAt = DateTime.UtcNow;
                await _employeeRepository.UpdateAsync(employee);
                await _employeeRepository.SaveChangesAsync();
                TempData["Success"] = "Employee updated successfully!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await EmployeeExists(employee.Id)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Index));
        }
        return View(employee);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        if (id == null) return NotFound();

        var employee = await _employeeRepository.GetByIdAsync(id.Value);
        if (employee == null) return NotFound();

        return View(employee);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var employee = await _employeeRepository.GetByIdAsync(id);
        if (employee != null)
        {
            employee.Status = "Terminated";
            employee.UpdatedAt = DateTime.UtcNow;
            await _employeeRepository.UpdateAsync(employee);
            await _employeeRepository.SaveChangesAsync();
            TempData["Success"] = "Employee terminated successfully!";
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> PayrollItems(int id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var employee = await _employeeRepository.GetByIdAsync(id);
        if (employee == null) return NotFound();

        ViewBag.Employee = employee;
        
        var payrollItems = await _payrollItemRepository.GetAllAsync();
        ViewBag.PayrollItems = payrollItems.Where(p => p.IsActive).ToList();

        return View(employee.EmployeePayrollItems.Where(epi => epi.IsActive).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> AddPayrollItem(int employeeId, int payrollItemId, decimal amount)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var employeePayrollItems = await _employeePayrollItemRepository.GetAllAsync();
        var existingItem = employeePayrollItems
            .FirstOrDefault(epi => epi.EmployeeId == employeeId && epi.PayrollItemId == payrollItemId && epi.IsActive);

        if (existingItem != null)
        {
            existingItem.Amount = amount;
            existingItem.EffectiveDate = DateTime.UtcNow;
            await _employeePayrollItemRepository.UpdateAsync(existingItem);
        }
        else
        {
            await _employeePayrollItemRepository.AddAsync(new EmployeePayrollItem
            {
                EmployeeId = employeeId,
                PayrollItemId = payrollItemId,
                Amount = amount,
                EffectiveDate = DateTime.UtcNow,
                IsActive = true
            });
        }

        await _employeePayrollItemRepository.SaveChangesAsync();
        TempData["Success"] = "Payroll item updated successfully!";
        return RedirectToAction(nameof(PayrollItems), new { id = employeeId });
    }

    [HttpPost]
    public async Task<IActionResult> RemovePayrollItem(int id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var item = await _employeePayrollItemRepository.GetByIdAsync(id);
        if (item != null)
        {
            var employeeId = item.EmployeeId;
            item.IsActive = false;
            await _employeePayrollItemRepository.UpdateAsync(item);
            await _employeePayrollItemRepository.SaveChangesAsync();
            TempData["Success"] = "Payroll item removed successfully!";
            return RedirectToAction(nameof(PayrollItems), new { id = employeeId });
        }
        TempData["Error"] = "Payroll item not found!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UploadEmployeeProfilePicture(int employeeId, IFormFile profileImage)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");

        var employee = await _employeeRepository.GetByIdAsync(employeeId);
        if (employee == null) return NotFound();

        if (profileImage != null && profileImage.Length > 0)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var extension = Path.GetExtension(profileImage.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
            {
                TempData["Error"] = "Invalid file type.";
                return RedirectToAction(nameof(Details), new { id = employeeId });
            }

            if (profileImage.Length > 2 * 1024 * 1024)
            {
                TempData["Error"] = "File size must be less than 2MB.";
                return RedirectToAction(nameof(Details), new { id = employeeId });
            }

            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            if (!string.IsNullOrEmpty(employee.ProfileImage))
            {
                var oldImagePath = Path.Combine(_environment.WebRootPath, employee.ProfileImage.TrimStart('/'));
                if (System.IO.File.Exists(oldImagePath))
                {
                    System.IO.File.Delete(oldImagePath);
                }
            }

            var fileName = $"employee_{employeeId}_{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await profileImage.CopyToAsync(stream);
            }

            employee.ProfileImage = $"/uploads/profiles/{fileName}";
            employee.UpdatedAt = DateTime.UtcNow;
            await _employeeRepository.UpdateAsync(employee);
            await _employeeRepository.SaveChangesAsync();

            TempData["Success"] = "Profile picture updated successfully!";
        }

        return RedirectToAction(nameof(Details), new { id = employeeId });
    }

    private async Task<bool> EmployeeExists(int id)
    {
        var employee = await _employeeRepository.GetByIdAsync(id);
        return employee != null;
    }

    private bool IsAdmin()
    {
        var role = HttpContext.Session.GetString("Role");
        return role == "Admin";
    }
}

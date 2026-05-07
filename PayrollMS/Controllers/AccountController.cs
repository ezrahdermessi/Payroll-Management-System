using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;

namespace PayrollMS.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;

    public AccountController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Login(string? returnUrl = null)
    {
        if (HttpContext.Session.GetInt32("UserId") != null)
        {
            return RedirectToAction("Index", "Dashboard");
        }
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => (u.Username == username || u.Email == username) && u.Password == password && u.IsActive);

        if (user == null)
        {
            // Check if user exists but wrong password
            var userExists = await _context.Users.FirstOrDefaultAsync(u => u.Username == username || u.Email == username);
            if (userExists != null)
            {
                if (!userExists.IsActive)
                {
                    ModelState.AddModelError("", "Your account has been deactivated. Please contact admin.");
                }
                else
                {
                    ModelState.AddModelError("", "Invalid password.");
                }
            }
            else
            {
                ModelState.AddModelError("", "User not found. Please check your username.");
            }
            return View();
        }

        HttpContext.Session.SetInt32("UserId", user.Id);
        HttpContext.Session.SetString("Username", user.Username);
        HttpContext.Session.SetString("FullName", user.FullName);
        HttpContext.Session.SetString("Role", user.Role);
        HttpContext.Session.SetInt32("EmployeeId", user.EmployeeId ?? 0);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        if (user.Role == "Admin")
        {
            return RedirectToAction("Index", "Dashboard");
        }
        else
        {
            return RedirectToAction("EmployeeDashboard", "Dashboard");
        }
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login", "Account");
    }
}

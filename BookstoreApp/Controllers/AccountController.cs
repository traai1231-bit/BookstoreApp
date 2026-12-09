using System.Security.Claims;
using BookstoreApp.Data;
using BookstoreApp.Helpers;
using BookstoreApp.Models;
using BookstoreApp.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookstoreApp.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    public AccountController(AppDbContext db) => _db = db;

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Books");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var username = vm.Username.Trim();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
        if (user == null || !user.IsActive || !PasswordService.Verify(vm.Password, user.PasswordHash))
        {
            ModelState.AddModelError("", "Wrong username or password, or the account is disabled.");
            return View(vm);
        }

        // Save the LOGIN TIME
        var log = new LoginLog { UserId = user.Id, Username = user.Username, LoginAt = DateTime.Now, IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() };
        _db.LoginLogs.Add(log);
        await _db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role),
            new("LogId", log.Id.ToString())          // remembered so Logout can save the LOGOUT TIME
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)) return Redirect(vm.ReturnUrl);
        return RedirectToAction("Index", "Books");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        // Save the LOGOUT TIME
        if (int.TryParse(User.FindFirstValue("LogId"), out var logId))
        {
            var log = await _db.LoginLogs.FindAsync(logId);
            if (log != null && log.LogoutAt == null)
            {
                log.LogoutAt = DateTime.Now;
                await _db.SaveChangesAsync();
            }
        }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Store");
    }

    public IActionResult AccessDenied() => View();
}
using System.Security.Claims;
using BookstoreApp.Data;
using BookstoreApp.Helpers;
using BookstoreApp.Models;
using BookstoreApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookstoreApp.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly AppDbContext _db;
    public UsersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.Users.Include(u => u.LoginLogs).OrderBy(u => u.Username).ToListAsync());

    public IActionResult Create() => View(new UserCreateViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateViewModel vm)
    {
        if (vm.Role != "Admin" && vm.Role != "Staff") ModelState.AddModelError(nameof(vm.Role), "Choose Admin or Staff.");
        var username = vm.Username?.Trim() ?? "";
        if (username.Length > 0 && await _db.Users.AnyAsync(u => u.Username == username))
            ModelState.AddModelError(nameof(vm.Username), "This username is already taken.");
        if (!ModelState.IsValid) return View(vm);

        _db.Users.Add(new AppUser { Username = username, FullName = vm.FullName.Trim(), Role = vm.Role, PasswordHash = PasswordService.Hash(vm.Password) });
        await _db.SaveChangesAsync();
        TempData["Success"] = $"User \"{username}\" created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        if (user.IsActive)
        {
            if (user.Id.ToString() == User.FindFirstValue(ClaimTypes.NameIdentifier))
            { TempData["Error"] = "You can't disable your own account."; return RedirectToAction(nameof(Index)); }
            if (user.Role == "Admin" && await _db.Users.CountAsync(u => u.Role == "Admin" && u.IsActive) <= 1)
            { TempData["Error"] = "At least one active administrator is required."; return RedirectToAction(nameof(Index)); }
        }
        user.IsActive = !user.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = user.IsActive ? $"{user.Username} is enabled." : $"{user.Username} is disabled.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> ResetPassword(int id)
    {
        var user = await _db.Users.FindAsync(id);
        return user == null ? NotFound() : View(new ResetPasswordViewModel { Id = user.Id, Username = user.Username });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel vm)
    {
        var user = await _db.Users.FindAsync(vm.Id);
        if (user == null) return NotFound();
        vm.Username = user.Username;
        if (!ModelState.IsValid) return View(vm);
        user.PasswordHash = PasswordService.Hash(vm.NewPassword);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Password for {user.Username} was changed.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Log(string? username, DateTime? from, DateTime? to)
    {
        var query = _db.LoginLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(username)) query = query.Where(l => l.Username.Contains(username));
        if (from.HasValue) { var s = from.Value.Date; query = query.Where(l => l.LoginAt >= s); }
        if (to.HasValue) { var e = to.Value.Date.AddDays(1); query = query.Where(l => l.LoginAt < e); }
        ViewBag.Username = username; ViewBag.From = from?.ToString("yyyy-MM-dd"); ViewBag.To = to?.ToString("yyyy-MM-dd");
        return View(await query.OrderByDescending(l => l.LoginAt).Take(500).ToListAsync());
    }
}
using BookstoreApp.Data;
using BookstoreApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace BookstoreApp.Controllers;

[Authorize]
public class CustomersController : Controller
{
    private readonly AppDbContext _db;
    public CustomersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search)
    {
        var query = _db.Customers.Include(c => c.Orders).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || c.Email.Contains(search) || (c.Phone != null && c.Phone.Contains(search)));
        ViewBag.Search = search;
        return View(await query.OrderBy(c => c.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var customer = await _db.Customers.Include(c => c.Orders.OrderByDescending(o => o.OrderDate)).FirstOrDefaultAsync(c => c.Id == id);
        return customer == null ? NotFound() : View(customer);
    }

    public IActionResult Create() => View(new Customer());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,Phone")] Customer customer)
    {
        await CheckEmail(customer);
        if (!ModelState.IsValid) return View(customer);
        customer.Name = customer.Name.Trim();
        customer.Email = customer.Email.Trim();
        customer.Phone = string.IsNullOrWhiteSpace(customer.Phone) ? null : customer.Phone.Trim();
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Customer added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        return customer == null ? NotFound() : View(customer);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Email,Phone")] Customer customer)
    {
        if (id != customer.Id) return NotFound();
        await CheckEmail(customer);
        if (!ModelState.IsValid) return View(customer);
        var existing = await _db.Customers.FindAsync(id);
        if (existing == null) return NotFound();
        existing.Name = customer.Name.Trim();
        existing.Email = customer.Email.Trim();
        existing.Phone = string.IsNullOrWhiteSpace(customer.Phone) ? null : customer.Phone.Trim();
        await _db.SaveChangesAsync();
        TempData["Success"] = "Customer saved.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _db.Customers.Include(c => c.Orders).FirstOrDefaultAsync(c => c.Id == id);
        return customer == null ? NotFound() : View(customer);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var customer = await _db.Customers.Include(c => c.Orders).FirstOrDefaultAsync(c => c.Id == id);
        if (customer == null) return RedirectToAction(nameof(Index));
        if (customer.Orders.Any())
        {
            TempData["Error"] = "This customer has orders and can't be deleted.";
            return RedirectToAction(nameof(Index));
        }
        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Customer deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task CheckEmail(Customer c)
    {
        var email = (c.Email ?? "").Trim().ToLower();
        if (email.Length > 0 && await _db.Customers.AnyAsync(x => x.Id != c.Id && x.Email.ToLower() == email))
            ModelState.AddModelError(nameof(Customer.Email), "A customer with this email already exists.");
    }
}
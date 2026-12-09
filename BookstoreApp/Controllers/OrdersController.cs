using BookstoreApp.Data;
using BookstoreApp.Services;
using BookstoreApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using BookstoreApp.Models;
using Microsoft.AspNetCore.Authorization;



namespace BookstoreApp.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly AppDbContext _db;
    private readonly OrderService _orders;   // injected business-rule service

    public OrdersController(AppDbContext db, OrderService orders) { _db = db; _orders = orders; }

    // Order history with search (order no / customer / book), customer filter and date range
    public async Task<IActionResult> Index(string? search, int? customerId, DateTime? from, DateTime? to)
    {
        var query = _db.Orders.Include(o => o.Customer).Include(o => o.Details).ThenInclude(d => d.Book).AsQueryable();

        if (customerId.HasValue) query = query.Where(o => o.CustomerId == customerId);
        if (from.HasValue) { var start = from.Value.Date; query = query.Where(o => o.OrderDate >= start); }
        if (to.HasValue) { var end = to.Value.Date.AddDays(1); query = query.Where(o => o.OrderDate < end); }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().TrimStart('#');
            query = int.TryParse(s, out var no)
                ? query.Where(o => o.Id == no)
                : query.Where(o => o.Customer!.Name.Contains(s) || o.Details.Any(d => d.Book!.Title.Contains(s)));
        }

        ViewBag.Customers = new SelectList(await _db.Customers.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", customerId);
        ViewBag.Search = search; ViewBag.From = from?.ToString("yyyy-MM-dd"); ViewBag.To = to?.ToString("yyyy-MM-dd");
        return View(await query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders.Include(o => o.Customer)
            .Include(o => o.Details).ThenInclude(d => d.Book)
            .FirstOrDefaultAsync(o => o.Id == id);
        return order == null ? NotFound() : View(order);
    }

    public async Task<IActionResult> Create(int? customerId) =>
        View(await BuildForm(null, customerId ?? 0, DateTime.Today, null));

    public async Task<IActionResult> Edit(int id)
    {
        var order = await _db.Orders.Include(o => o.Details).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();
        var lines = order.Details.Select(d => new OrderLine { BookId = d.BookId, Quantity = d.Quantity }).ToList();
        return View(await BuildForm(id, order.CustomerId, order.OrderDate, lines));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, int customerId, DateTime orderDate, List<OrderLine> lines)
    {
        var error = await _orders.UpdateAsync(id, customerId, orderDate, lines);
        if (error != null)
        {
            ModelState.AddModelError("", error);
            return View(await BuildForm(id, customerId, orderDate, lines));
        }
        TempData["Success"] = $"Order #{id} saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var order = await _db.Orders.Include(o => o.Customer).Include(o => o.Details).ThenInclude(d => d.Book).FirstOrDefaultAsync(o => o.Id == id);
        return order == null ? NotFound() : View(order);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _orders.DeleteAsync(id);
        TempData["Success"] = $"Order #{id} deleted and its books returned to stock.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int customerId, DateTime orderDate, List<OrderLine> lines, string? newCustomerName, string? newCustomerEmail)
    {
        // Staff can type a brand-new customer right on this page.
        var name = (newCustomerName ?? "").Trim();
        var email = (newCustomerEmail ?? "").Trim();
        if (name.Length > 0 || email.Length > 0)
        {
            string? problem = null;
            if (name.Length == 0) problem = "Enter the new customer's name.";
            else if (name.Length > 80) problem = "The customer's name must be 80 characters or fewer.";
            else if (email.Length > 120 || !new EmailAddressAttribute().IsValid(email)) problem = "Enter a valid email address for the new customer.";

            if (problem != null)
            {
                ModelState.AddModelError("", problem);
                var vm = await BuildForm(null, 0, orderDate, lines);
                vm.NewCustomerName = newCustomerName; vm.NewCustomerEmail = newCustomerEmail; vm.ShowNewCustomer = true;
                return View(vm);
            }

            var existing = await _db.Customers.FirstOrDefaultAsync(c => c.Email.ToLower() == email.ToLower());
            if (existing == null)
            {
                existing = new Customer { Name = name, Email = email };
                _db.Customers.Add(existing);
                await _db.SaveChangesAsync();
            }
            customerId = existing.Id;
        }

        var (order, error) = await _orders.PlaceAsync(customerId, orderDate, lines, "Staff");
        if (error != null)
        {
            ModelState.AddModelError("", error);
            return View(await BuildForm(null, customerId, orderDate, lines));
        }
        TempData["Success"] = $"Order #{order!.Id} placed.";
        return RedirectToAction(nameof(Details), new { id = order.Id });
    }
    private async Task<OrderFormViewModel> BuildForm(int? id, int customerId, DateTime date, List<OrderLine>? lines) => new()
    {
        Id = id,
        CustomerId = customerId,
        OrderDate = date,
        Lines = lines is { Count: > 0 } ? lines : new List<OrderLine> { new() { Quantity = 1 } },
        Customers = new SelectList(await _db.Customers.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", customerId),
        Books = await _db.Books.OrderBy(b => b.Title).ToListAsync()
    };
}

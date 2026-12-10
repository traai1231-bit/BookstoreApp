using BookstoreApp.Data;
using BookstoreApp.Models;
using BookstoreApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BookstoreApp.Services;

/// <summary>
/// Business rules for orders (stock checks, price snapshot, total).
/// Injected into controllers by Dependency Injection (see Program.cs).
/// </summary>
public class OrderService
{
    private readonly AppDbContext _db;
    public OrderService(AppDbContext db) => _db = db;

    private static Dictionary<int, int> Merge(IEnumerable<OrderLine>? lines) =>
        (lines ?? Enumerable.Empty<OrderLine>())
            .Where(l => l.BookId > 0 && l.Quantity > 0)
            .GroupBy(l => l.BookId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

    private static string? CheckStock(Dictionary<int, int> wanted, Dictionary<int, Book> books, Dictionary<int, int> held)
    {
        foreach (var (id, qty) in wanted)
        {
            if (!books.TryGetValue(id, out var book)) return "One of the selected books no longer exists.";
            var available = book.Stock + (held.TryGetValue(id, out var h) ? h : 0);
            if (qty > available) return $"Only {available} copies of \"{book.Title}\" are available.";
        }
        return null;
    }

    private static void Apply(Order order, Dictionary<int, int> wanted, Dictionary<int, Book> books)
    {
        foreach (var (id, qty) in wanted)
        {
            var book = books[id];
            book.Stock -= qty;
            order.Details.Add(new OrderDetail { BookId = id, Quantity = qty, UnitPrice = book.Price });
        }
        order.TotalAmount = order.Details.Sum(d => d.UnitPrice * d.Quantity);
    }

    public async Task<(Order? Order, string? Error)> PlaceAsync(int customerId, DateTime date, IEnumerable<OrderLine>? lines, string channel)
    {
        if (!await _db.Customers.AnyAsync(c => c.Id == customerId)) return (null, "Select a customer.");
        var wanted = Merge(lines);
        if (wanted.Count == 0) return (null, "Add at least one book with a quantity of 1 or more.");

        var ids = wanted.Keys.ToList();
        var books = await _db.Books.Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id);
        var error = CheckStock(wanted, books, new Dictionary<int, int>());
        if (error != null) return (null, error);

        var order = new Order { CustomerId = customerId, OrderDate = date, Channel = channel };
        Apply(order, wanted, books);
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        return (order, null);
    }

    public async Task<string?> UpdateAsync(int id, int customerId, DateTime date, IEnumerable<OrderLine>? lines)
    {

        var order = await _db.Orders.Include(o => o.Details).FirstOrDefaultAsync(o => o.Id == id);
        if (order.Status != "Pending") return "Only pending orders can be edited.";
        if (order == null) return "Order not found.";
        if (!await _db.Customers.AnyAsync(c => c.Id == customerId)) return "Select a customer.";
        var wanted = Merge(lines);
        if (wanted.Count == 0) return "Add at least one book with a quantity of 1 or more.";

        var held = order.Details.GroupBy(d => d.BookId).ToDictionary(g => g.Key, g => g.Sum(d => d.Quantity));
        var ids = wanted.Keys.Union(held.Keys).ToList();
        var books = await _db.Books.Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id);
        var error = CheckStock(wanted, books, held);
        if (error != null) return error;

        foreach (var (bookId, qty) in held) if (books.TryGetValue(bookId, out var b)) b.Stock += qty;   // give old copies back
        var old = order.Details.ToList();
        _db.OrderDetails.RemoveRange(old);
        foreach (var d in old) order.Details.Remove(d);

        order.CustomerId = customerId;
        order.OrderDate = date;
        Apply(order, wanted, books);
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var order = await _db.Orders.Include(o => o.Details).Include(o => o.Payments).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return false;
        var ids = order.Details.Select(d => d.BookId).Distinct().ToList();
        var books = await _db.Books.Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id);
        if (order.Status != "Cancelled")   // a cancelled order already returned its stock
            foreach (var d in order.Details) if (books.TryGetValue(d.BookId, out var b)) b.Stock += d.Quantity;
        _db.Orders.Remove(order);
        await _db.SaveChangesAsync();
        return true;
    }
    /// <summary>Cancels a pending order and puts its books back into stock.</summary>
    public async Task<string?> CancelAsync(int orderId)
    {
        var order = await _db.Orders.Include(o => o.Details).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return "Order not found.";
        if (order.Status == "Cancelled") return "This order is already cancelled.";
        if (order.Status == "Paid") return "A paid order can't be cancelled online. Please contact the shop.";

        var ids = order.Details.Select(d => d.BookId).Distinct().ToList();
        var books = await _db.Books.Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id);
        foreach (var d in order.Details) if (books.TryGetValue(d.BookId, out var b)) b.Stock += d.Quantity;
        order.Status = "Cancelled";
        await _db.SaveChangesAsync();
        return null;
    }

    /// <summary>Records a payment for a pending order and marks it Paid. (Test mode: there is no real payment gateway.)</summary>
    public async Task<string?> PayAsync(int orderId, string? method, string? cardLast4 = null)
    {
        var allowed = new[] { "Card", "Bank transfer", "Mobile wallet" };
        if (method == null || !allowed.Contains(method)) return "Choose a payment method.";
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return "Order not found.";
        if (order.Status == "Cancelled") return "A cancelled order can't be paid.";
        if (order.Status == "Paid") return "This order is already paid.";

        var paidOn = DateTime.Now;
        _db.Payments.Add(new Payment
        {
            OrderId = orderId,
            Amount = order.TotalAmount,
            Method = method,
            PaidOn = paidOn,
            CardLast4 = cardLast4,
            Reference = $"PT-{paidOn:yyMMdd}-{orderId:D5}-{Random.Shared.Next(1000, 9999)}"
        });
        order.Status = "Paid";
        await _db.SaveChangesAsync();
        return null;
    }
}

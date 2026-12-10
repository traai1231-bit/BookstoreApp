using BookstoreApp.Data;
using BookstoreApp.Helpers;
using BookstoreApp.Models;
using BookstoreApp.Services;
using BookstoreApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookstoreApp.Controllers;

/// <summary>Public buyer pages: browse, cart, checkout and "my orders". No login needed.</summary>
public class StoreController : Controller
{
    private const string CartKey = "cart";
    private readonly AppDbContext _db;
    private readonly OrderService _orders;

    public StoreController(AppDbContext db, OrderService orders) { _db = db; _orders = orders; }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        ViewBag.CartCount = GetCart().Values.Sum();
        base.OnActionExecuting(context);
    }

    public async Task<IActionResult> Index(string? search, int? categoryId, string layout = "table")
    {
        var query = _db.Books.Include(b => b.Category).Where(b => !b.IsHidden);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(b => b.Title.Contains(search) || b.Author.Contains(search));
        if (categoryId.HasValue) query = query.Where(b => b.CategoryId == categoryId);

        return View(new StoreIndexViewModel
        {
            Books = await query.OrderBy(b => b.Title).ToListAsync(),
            Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", categoryId),
            Search = search,
            CategoryId = categoryId,
            Layout = layout == "cards" ? "cards" : "table"
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var book = await _db.Books.Include(b => b.Category).FirstOrDefaultAsync(b => b.Id == id && !b.IsHidden);
        return book == null ? NotFound() : View(book);
    }

    // ---------- Cart (kept in Session) ----------
    public async Task<IActionResult> Cart() => View(await BuildLines(GetCart()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int bookId, int quantity = 1, string? returnUrl = null)
    {
        var book = await _db.Books.FindAsync(bookId);
        if (book == null || book.IsHidden) return NotFound();
        if (quantity < 1) quantity = 1;
        var cart = GetCart();
        cart.TryGetValue(bookId, out var have);
        if (have + quantity > book.Stock)
            TempData["Error"] = $"Only {book.Stock} copies of \"{book.Title}\" are in stock.";
        else
        {
            cart[bookId] = have + quantity;
            SaveCart(cart);
            TempData["Success"] = $"\"{book.Title}\" was added to your cart.";
        }
        return Redirect(returnUrl != null && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index))!);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Change(int bookId, int delta)
    {
        var cart = GetCart();
        if (cart.TryGetValue(bookId, out var qty))
        {
            var book = await _db.Books.FindAsync(bookId);
            var next = qty + delta;
            if (book != null && next > book.Stock) TempData["Error"] = $"Only {book.Stock} copies are in stock.";
            else if (next < 1) cart.Remove(bookId);
            else cart[bookId] = next;
            SaveCart(cart);
        }
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Remove(int bookId)
    {
        var cart = GetCart();
        cart.Remove(bookId);
        SaveCart(cart);
        return RedirectToAction(nameof(Cart));
    }

    // ---------- Checkout ----------
    public async Task<IActionResult> Checkout()
    {
        var cart = GetCart();
        if (cart.Count == 0) return RedirectToAction(nameof(Index));
        return View(new CheckoutViewModel { Lines = await BuildLines(cart) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel vm)
    {
        var cart = GetCart();
        if (cart.Count == 0) return RedirectToAction(nameof(Index));
        vm.Lines = await BuildLines(cart);
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim();
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Email.ToLower() == email.ToLower());
        if (customer == null)
        {
            customer = new Customer { Name = vm.Name.Trim(), Email = email };
            _db.Customers.Add(customer);
            await _db.SaveChangesAsync();
        }

        var lines = cart.Select(kv => new OrderLine { BookId = kv.Key, Quantity = kv.Value });
        var (order, error) = await _orders.PlaceAsync(customer.Id, DateTime.Now, lines, "Online");
        if (error != null) { ModelState.AddModelError("", error); return View(vm); }

        SaveCart(new Dictionary<int, int>());
        return RedirectToAction(nameof(Done), new { id = order!.Id });
    }

    public async Task<IActionResult> Done(int id)
    {
        var order = await _db.Orders.Include(o => o.Customer).Include(o => o.Details).ThenInclude(d => d.Book).FirstOrDefaultAsync(o => o.Id == id);
        return order == null ? NotFound() : View(order);
    }

    // ---------- My orders (email or order number + optional date range) ----------
    public async Task<IActionResult> MyOrders(string? q, DateTime? from, DateTime? to)
    {
        var vm = new MyOrdersViewModel { Query = q, From = from, To = to };
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().TrimStart('#');
            Customer? customer = null;
            if (int.TryParse(term, out var no))
            {
                var order = await _db.Orders.Include(o => o.Customer).FirstOrDefaultAsync(o => o.Id == no);
                customer = order?.Customer;
                vm.OpenOrderId = order?.Id;
            }
            else if (term.Contains('@'))
            {
                customer = await _db.Customers.FirstOrDefaultAsync(c => c.Email.ToLower() == term.ToLower());
            }

            if (customer == null) vm.Message = "We couldn't find orders for that email or order number.";
            else
            {
                var query = _db.Orders.Include(o => o.Payments).Include(o => o.Details).ThenInclude(d => d.Book).Where(o => o.CustomerId == customer.Id);
                if (from.HasValue) { var s = from.Value.Date; query = query.Where(o => o.OrderDate >= s); }
                if (to.HasValue) { var e = to.Value.Date.AddDays(1); query = query.Where(o => o.OrderDate < e); }
                vm.CustomerName = customer.Name;
                vm.CustomerEmail = customer.Email;
                vm.Orders = await query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id).ToListAsync();
            }
        }
        return View(vm);
    }

    public IActionResult Error() => View();

    // ---------- Cancel (buyer) ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int orderId, string? email)
    {
        if (!await OwnsOrder(orderId, email))
        {
            TempData["Error"] = "We couldn't match that order to your email.";
            return RedirectToAction(nameof(MyOrders));
        }
        var error = await _orders.CancelAsync(orderId);
        if (error != null) TempData["Error"] = error; else TempData["Success"] = $"Order #{orderId} was cancelled.";
        return RedirectToAction(nameof(MyOrders), new { q = email });
    }

    // ---------- Payment page, processing and receipt ----------
    [HttpGet]
    public async Task<IActionResult> Payment(int orderId, string? email)
    {
        var order = await LoadOwnedOrder(orderId, email);
        if (order == null) { TempData["Error"] = "We couldn't match that order to your email."; return RedirectToAction(nameof(MyOrders)); }
        if (order.Status != "Pending")
        {
            TempData["Error"] = order.Status == "Paid" ? "This order is already paid." : "A cancelled order can't be paid.";
            return RedirectToAction(nameof(MyOrders), new { q = email });
        }
        return View(new PaymentViewModel { OrderId = orderId, Email = email!.Trim(), Order = order, CardName = order.Customer?.Name });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Payment(PaymentViewModel vm)
    {
        var order = await LoadOwnedOrder(vm.OrderId, vm.Email);
        if (order == null) { TempData["Error"] = "We couldn't match that order to your email."; return RedirectToAction(nameof(MyOrders)); }
        vm.Order = order;

        string? last4 = null;
        if (vm.Method == "Card")
        {
            var number = new string((vm.CardNumber ?? "").Where(char.IsDigit).ToArray());
            if (string.IsNullOrWhiteSpace(vm.CardName)) ModelState.AddModelError(nameof(vm.CardName), "Enter the name on the card.");
            if (number.Length < 13 || number.Length > 19 || !PassesLuhn(number)) ModelState.AddModelError(nameof(vm.CardNumber), "Enter a valid card number.");

            var m = System.Text.RegularExpressions.Regex.Match(vm.Expiry ?? "", @"^(0[1-9]|1[0-2])\s*/\s*(\d{2})$");
            if (!m.Success) ModelState.AddModelError(nameof(vm.Expiry), "Enter the expiry date as MM/YY.");
            else if (new DateTime(2000 + int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value), 1).AddMonths(1) <= DateTime.Now)
                ModelState.AddModelError(nameof(vm.Expiry), "This card has expired.");

            var cvv = vm.Cvv ?? "";
            if (cvv.Length is < 3 or > 4 || !cvv.All(char.IsDigit)) ModelState.AddModelError(nameof(vm.Cvv), "Enter the 3 or 4 digit security code.");

            if (number.Length >= 4) last4 = number[^4..];   // only the last 4 digits are kept; number and CVV are never stored
        }
        else if (vm.Method == "Mobile wallet")
        {
            var phone = new string((vm.WalletPhone ?? "").Where(char.IsDigit).ToArray());
            if (phone.Length < 8 || phone.Length > 12) ModelState.AddModelError(nameof(vm.WalletPhone), "Enter the phone number of your wallet account.");
        }
        else if (vm.Method == "Bank transfer")
        {
            if (!vm.TransferDone) ModelState.AddModelError(nameof(vm.TransferDone), "Tick the box after you have sent the transfer.");
        }
        else ModelState.AddModelError(nameof(vm.Method), "Choose a payment method.");

        if (!ModelState.IsValid) return View(vm);

        var error = await _orders.PayAsync(vm.OrderId, vm.Method, vm.Method == "Card" ? last4 : null);
        if (error != null) { ModelState.AddModelError("", error); return View(vm); }
        return RedirectToAction(nameof(Receipt), new { orderId = vm.OrderId, email = vm.Email });
    }

    public async Task<IActionResult> Receipt(int orderId, string? email)
    {
        var order = await LoadOwnedOrder(orderId, email);
        if (order == null || !order.Payments.Any())
        {
            TempData["Error"] = "We couldn't find a receipt for that order.";
            return RedirectToAction(nameof(MyOrders), new { q = email });
        }
        ViewBag.Email = email;
        return View(order);
    }

    private async Task<Order?> LoadOwnedOrder(int orderId, string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var e = email.Trim().ToLower();
        return await _db.Orders.Include(o => o.Customer).Include(o => o.Payments)
            .Include(o => o.Details).ThenInclude(d => d.Book)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.Customer!.Email.ToLower() == e);
    }

    private static bool PassesLuhn(string digits)
    {
        int sum = 0; bool alt = false;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int d = digits[i] - '0';
            if (alt) { d *= 2; if (d > 9) d -= 9; }
            sum += d; alt = !alt;
        }
        return sum % 10 == 0;
    }

    private async Task<bool> OwnsOrder(int orderId, string? email) =>
        !string.IsNullOrWhiteSpace(email) &&
        await _db.Orders.AnyAsync(o => o.Id == orderId && o.Customer!.Email.ToLower() == email.Trim().ToLower());

    // ---------- helpers ----------
    private Dictionary<int, int> GetCart() => HttpContext.Session.GetObject<Dictionary<int, int>>(CartKey) ?? new();
    private void SaveCart(Dictionary<int, int> cart) => HttpContext.Session.SetObject(CartKey, cart);

    private async Task<List<CartLine>> BuildLines(Dictionary<int, int> cart)
    {
        var ids = cart.Keys.ToList();
        var books = await _db.Books.Where(b => ids.Contains(b.Id)).ToListAsync();
        return books.Select(b => new CartLine { Book = b, Quantity = cart[b.Id] }).OrderBy(l => l.Book.Title).ToList();
    }
}
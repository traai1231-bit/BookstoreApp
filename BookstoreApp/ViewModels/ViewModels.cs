using System.ComponentModel.DataAnnotations;
using BookstoreApp.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BookstoreApp.ViewModels;

public class OrderLine { public int BookId { get; set; } public int Quantity { get; set; } }

public record OrderLineRow(int Index, OrderLine Line, List<Book> Books);

public class OrderFormViewModel
{
    public int? Id { get; set; }
    public int CustomerId { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.Today;
    public List<OrderLine> Lines { get; set; } = new();
    public SelectList Customers { get; set; } = default!;
    public List<Book> Books { get; set; } = new();
    public string? NewCustomerName { get; set; }
    public string? NewCustomerEmail { get; set; }
    public bool ShowNewCustomer { get; set; }
}

public class CartLine
{
    public Book Book { get; set; } = default!;
    public int Quantity { get; set; }
    public decimal Subtotal => Book.Price * Quantity;
}

public class StoreIndexViewModel
{
    public List<Book> Books { get; set; } = new();
    public SelectList Categories { get; set; } = default!;
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string Layout { get; set; } = "table";
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Enter your name.")]
    [StringLength(80)]
    [Display(Name = "Full name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    public List<CartLine> Lines { get; set; } = new();
    public decimal Total => Lines.Sum(l => l.Subtotal);
}

public class MyOrdersViewModel
{
    public string? Query { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerEmail { get; set; }
    public int? OpenOrderId { get; set; }
    public string? Message { get; set; }
    public List<Order> Orders { get; set; } = new();
}

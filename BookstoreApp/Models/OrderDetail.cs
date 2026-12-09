using System.ComponentModel.DataAnnotations;
namespace BookstoreApp.Models;

public class OrderDetail
{
    [Key]
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int BookId { get; set; }
    public Book? Book { get; set; }

    [Range(1, 1000, ErrorMessage = "Quantity must be between 1 and 1000.")]
    public int Quantity { get; set; }

    /// <summary>Price of the book at the time of the order.</summary>
    [DataType(DataType.Currency)]
    public decimal UnitPrice { get; set; }

    public decimal Subtotal => UnitPrice * Quantity;
}

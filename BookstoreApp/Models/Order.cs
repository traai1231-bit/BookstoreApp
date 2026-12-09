using System.ComponentModel.DataAnnotations;
namespace BookstoreApp.Models;

public class Order
{
    [Key]
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Order date")]
    public DateTime OrderDate { get; set; } = DateTime.Now;

    [DataType(DataType.Currency)]
    public decimal TotalAmount { get; set; }

    /// <summary>"Staff" (created in the admin pages) or "Online" (created in the buyer store).</summary>
    [StringLength(20)]
    public string Channel { get; set; } = "Staff";
    /// <summary>Pending, Paid or Cancelled.</summary>
    [StringLength(20)]
    public string Status { get; set; } = "Pending";

    public List<Payment> Payments { get; set; } = new();

    // One Order has many OrderDetails (1—N)
    public List<OrderDetail> Details { get; set; } = new();
}

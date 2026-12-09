using System.ComponentModel.DataAnnotations;
namespace BookstoreApp.Models;

public class Payment
{
    [Key]
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    [DataType(DataType.Currency)]
    public decimal Amount { get; set; }

    public DateTime PaidOn { get; set; } = DateTime.Now;

    [Required, StringLength(30)]
    public string Method { get; set; } = string.Empty;   // Card, Bank transfer, Mobile wallet
}
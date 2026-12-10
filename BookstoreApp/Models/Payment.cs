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

    /// <summary>Receipt / transaction number, e.g. PT-261210-01010-4821.</summary>
    [StringLength(30)]
    public string? Reference { get; set; }

    /// <summary>Only the last 4 digits of a card are kept. The full number and the CVV are never stored.</summary>
    [StringLength(4)]
    public string? CardLast4 { get; set; }
}
using System.ComponentModel.DataAnnotations;
namespace BookstoreApp.Models;

public class Customer
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the customer's name.")]
    [StringLength(80, ErrorMessage = "Use 80 characters or fewer.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [StringLength(20)]
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    public string? Phone { get; set; }

    // One Customer has many Orders (1—N)
    public List<Order> Orders { get; set; } = new();
}

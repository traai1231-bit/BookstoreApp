using System.ComponentModel.DataAnnotations;
namespace BookstoreApp.Models;

public class Book
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(100, ErrorMessage = "Use 100 characters or fewer.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the author's name.")]
    [StringLength(80, ErrorMessage = "Use 80 characters or fewer.")]
    public string Author { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Enter a price between $0.01 and $1,000.")]
    [DataType(DataType.Currency)]
    public decimal Price { get; set; }

    [Range(0, 100000, ErrorMessage = "Stock must be 0 or more.")]
    public int Stock { get; set; }

    // Foreign key to Category
    [Display(Name = "Category")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a category.")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [StringLength(200)]
    public string? ImagePath { get; set; }

    [Display(Name = "Hidden from store")]
    public bool IsHidden { get; set; }

    // One Book appears in many OrderDetails (1—N)
    public List<OrderDetail> OrderDetails { get; set; } = new();
}

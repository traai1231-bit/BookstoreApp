using System.ComponentModel.DataAnnotations;
namespace BookstoreApp.Models;

public class Category
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a category name.")]
    [StringLength(50, ErrorMessage = "Use 50 characters or fewer.")]
    public string Name { get; set; } = string.Empty;

    // One Category has many Books (1—N)
    public List<Book> Books { get; set; } = new();
}

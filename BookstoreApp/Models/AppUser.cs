using System.ComponentModel.DataAnnotations;
namespace BookstoreApp.Models;

public class AppUser
{
    [Key] public int Id { get; set; }
    [Required, StringLength(50)] public string Username { get; set; } = string.Empty;
    [Required, StringLength(80)][Display(Name = "Full name")] public string FullName { get; set; } = string.Empty;
    [Required, StringLength(200)] public string PasswordHash { get; set; } = string.Empty;
    [Required, StringLength(20)] public string Role { get; set; } = "Staff";   // Admin or Staff
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<LoginLog> LoginLogs { get; set; } = new();
}

public class LoginLog
{
    [Key] public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    [StringLength(50)] public string Username { get; set; } = string.Empty;
    public DateTime LoginAt { get; set; } = DateTime.Now;
    public DateTime? LogoutAt { get; set; }
    [StringLength(45)] public string? IpAddress { get; set; }
}
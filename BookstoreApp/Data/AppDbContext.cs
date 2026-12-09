using BookstoreApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BookstoreApp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<LoginLog> LoginLogs => Set<LoginLog>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);
        mb.Entity<AppUser>().HasIndex(u => u.Username).IsUnique();
        mb.Entity<LoginLog>().HasOne(l => l.User).WithMany(u => u.LoginLogs).HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Order>().ToTable(t => t.HasTrigger("trg_Orders_Log"));
        mb.Entity<Book>().Property(b => b.Price).HasPrecision(18, 2);
        mb.Entity<Order>().Property(o => o.TotalAmount).HasPrecision(18, 2);
        mb.Entity<OrderDetail>().Property(d => d.UnitPrice).HasPrecision(18, 2);
        mb.Entity<OrderDetail>().Ignore(d => d.Subtotal);
        mb.Entity<Customer>().HasIndex(c => c.Email).IsUnique();
        mb.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        mb.Entity<Payment>().Property(p => p.Amount).HasPrecision(18, 2);
        mb.Entity<Payment>().HasOne(p => p.Order).WithMany(o => o.Payments).HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);
        // Category 1—N Book (cannot delete a category that still has books)
        mb.Entity<Book>().HasOne(b => b.Category).WithMany(c => c.Books)
            .HasForeignKey(b => b.CategoryId).OnDelete(DeleteBehavior.Restrict);

        // Customer 1—N Order (cannot delete a customer who has orders)
        mb.Entity<Order>().HasOne(o => o.Customer).WithMany(c => c.Orders)
            .HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);

        // Order 1—N OrderDetail (deleting an order deletes its lines)
        mb.Entity<OrderDetail>().HasOne(d => d.Order).WithMany(o => o.Details)
            .HasForeignKey(d => d.OrderId).OnDelete(DeleteBehavior.Cascade);

        // Book 1—N OrderDetail (cannot delete a book that was ordered)
        mb.Entity<OrderDetail>().HasOne(d => d.Book).WithMany(b => b.OrderDetails)
            .HasForeignKey(d => d.BookId).OnDelete(DeleteBehavior.Restrict);

        // ----- Seed data -----
        mb.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Fiction" },
            new Category { Id = 2, Name = "Technology" },
            new Category { Id = 3, Name = "History" },
            new Category { Id = 4, Name = "Children" });

        mb.Entity<Book>().HasData(
            new Book { Id = 1, Title = "The Quiet Orchard", Author = "Sokha Lim", CategoryId = 1, Price = 12.50m, Stock = 24 },
            new Book { Id = 2, Title = "ASP.NET Core in Practice", Author = "Dara Chan", CategoryId = 2, Price = 39.00m, Stock = 3 },
            new Book { Id = 3, Title = "Angkor: A Short History", Author = "Maly Prak", CategoryId = 3, Price = 18.00m, Stock = 15 },
            new Book { Id = 4, Title = "Little Naga's Night", Author = "Vanna Heng", CategoryId = 4, Price = 8.00m, Stock = 40 },
            new Book { Id = 5, Title = "Entity Framework Core Basics", Author = "Rith Sao", CategoryId = 2, Price = 34.50m, Stock = 9 },
            new Book { Id = 6, Title = "River Letters", Author = "Sokha Lim", CategoryId = 1, Price = 14.00m, Stock = 2 });

        mb.Entity<Customer>().HasData(
            new Customer { Id = 1, Name = "Sreyneang Kem", Email = "sreyneang@mail.com" },
            new Customer { Id = 2, Name = "Bopha Ouk", Email = "bopha@mail.com" },
            new Customer { Id = 3, Name = "Visal Meas", Email = "visal@mail.com" });

        mb.Entity<Order>().HasData(
            new Order { Id = 1001, CustomerId = 1, OrderDate = new DateTime(2026, 11, 28), TotalAmount = 43.00m, Channel = "Staff" },
            new Order { Id = 1002, CustomerId = 2, OrderDate = new DateTime(2026, 12, 1), TotalAmount = 34.50m, Channel = "Online" });

        mb.Entity<OrderDetail>().HasData(
            new OrderDetail { Id = 1, OrderId = 1001, BookId = 1, Quantity = 2, UnitPrice = 12.50m },
            new OrderDetail { Id = 2, OrderId = 1001, BookId = 3, Quantity = 1, UnitPrice = 18.00m },
            new OrderDetail { Id = 3, OrderId = 1002, BookId = 5, Quantity = 1, UnitPrice = 34.50m });
    }
}

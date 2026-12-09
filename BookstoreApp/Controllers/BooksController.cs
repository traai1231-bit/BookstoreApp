using BookstoreApp.Data;
using BookstoreApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace BookstoreApp.Controllers;

[Authorize]
public class BooksController : Controller
{
    private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".webp" };
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    // Dependency Injection: the DbContext arrives through the constructor.
    public BooksController(AppDbContext db, IWebHostEnvironment env) { _db = db; _env = env; }

    // GET /Books?search=..&categoryId=..&showHidden=true   (LINQ search/filter + Include)
    public async Task<IActionResult> Index(string? search, int? categoryId, bool showHidden = false)
    {
        var query = _db.Books.Include(b => b.Category).AsQueryable();
        if (!showHidden) query = query.Where(b => !b.IsHidden);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(b => b.Title.Contains(search) || b.Author.Contains(search));
        if (categoryId.HasValue) query = query.Where(b => b.CategoryId == categoryId);

        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", categoryId);
        ViewBag.Search = search;
        ViewBag.ShowHidden = showHidden;
        return View(await query.OrderBy(b => b.Title).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var book = await _db.Books.Include(b => b.Category).FirstOrDefaultAsync(b => b.Id == id);
        return book == null ? NotFound() : View(book);
    }

    public async Task<IActionResult> Create()
    {
        await LoadCategories();
        return View(new Book { CategoryId = 0 });
    }

    // POST: Model Binding fills Book from the form; [Bind] limits which fields can be posted (over-posting protection).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Author,Price,Stock,CategoryId,IsHidden")] Book book, IFormFile? image)
    {
        ValidateImage(image);
        if (!ModelState.IsValid) { await LoadCategories(book.CategoryId); return View(book); }   // Server-side validation
        if (image != null) book.ImagePath = await SaveImage(image);
        _db.Books.Add(book);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Book added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null) return NotFound();
        await LoadCategories(book.CategoryId);
        return View(book);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Author,Price,Stock,CategoryId,IsHidden")] Book book, IFormFile? image, bool removeImage)
    {
        if (id != book.Id) return NotFound();
        var existing = await _db.Books.FindAsync(id);
        if (existing == null) return NotFound();

        ValidateImage(image);
        if (!ModelState.IsValid)
        {
            book.ImagePath = existing.ImagePath;
            await LoadCategories(book.CategoryId);
            return View(book);
        }

        existing.Title = book.Title;
        existing.Author = book.Author;
        existing.Price = book.Price;
        existing.Stock = book.Stock;
        existing.CategoryId = book.CategoryId;
        existing.IsHidden = book.IsHidden;
        if (removeImage || image != null) { DeleteImage(existing.ImagePath); existing.ImagePath = null; }
        if (image != null) existing.ImagePath = await SaveImage(image);

        await _db.SaveChangesAsync();
        TempData["Success"] = "Book saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleHide(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null) return NotFound();
        book.IsHidden = !book.IsHidden;
        await _db.SaveChangesAsync();
        TempData["Success"] = book.IsHidden ? "Book hidden from the store." : "Book is visible in the store again.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.Include(b => b.Category).FirstOrDefaultAsync(b => b.Id == id);
        return book == null ? NotFound() : View(book);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null) return RedirectToAction(nameof(Index));
        if (await _db.OrderDetails.AnyAsync(d => d.BookId == id))
        {
            TempData["Error"] = "This book is part of existing orders, so it can't be deleted. Hide it instead.";
            return RedirectToAction(nameof(Index));
        }
        DeleteImage(book.ImagePath);
        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Book deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCategories(int? selected = null) =>
        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", selected);

    private void ValidateImage(IFormFile? file)
    {
        if (file == null || file.Length == 0) return;
        if (!AllowedExt.Contains(Path.GetExtension(file.FileName).ToLowerInvariant()))
            ModelState.AddModelError("image", "Choose a JPG, PNG or WebP image.");
        else if (file.Length > 2 * 1024 * 1024)
            ModelState.AddModelError("image", "Choose an image under 2 MB.");
    }

    private async Task<string> SaveImage(IFormFile file)
    {
        var dir = Path.Combine(_env.WebRootPath, "images", "books");
        Directory.CreateDirectory(dir);
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var stream = System.IO.File.Create(Path.Combine(dir, name));
        await file.CopyToAsync(stream);
        return "/images/books/" + name;
    }

    private void DeleteImage(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        var full = Path.Combine(_env.WebRootPath, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
    }
}

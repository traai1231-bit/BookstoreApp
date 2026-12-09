using BookstoreApp.Data;
using BookstoreApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace BookstoreApp.Controllers;

[Authorize]
public class CategoriesController : Controller
{
    private readonly AppDbContext _db;
    public CategoriesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.Categories.Include(c => c.Books).OrderBy(c => c.Name).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var category = await _db.Categories.Include(c => c.Books).FirstOrDefaultAsync(c => c.Id == id);
        return category == null ? NotFound() : View(category);
    }

    public IActionResult Create() => View(new Category());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Category category)
    {
        await CheckDuplicate(category);
        if (!ModelState.IsValid) return View(category);
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Category category)
    {
        if (id != category.Id) return NotFound();
        await CheckDuplicate(category);
        if (!ModelState.IsValid) return View(category);
        var existing = await _db.Categories.FindAsync(id);
        if (existing == null) return NotFound();
        existing.Name = category.Name.Trim();
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category saved.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.Include(c => c.Books).FirstOrDefaultAsync(c => c.Id == id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _db.Categories.Include(c => c.Books).FirstOrDefaultAsync(c => c.Id == id);
        if (category == null) return RedirectToAction(nameof(Index));
        if (category.Books.Any())
        {
            TempData["Error"] = $"This category still has {category.Books.Count} book(s). Move or delete them first.";
            return RedirectToAction(nameof(Index));
        }
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task CheckDuplicate(Category c)
    {
        var name = (c.Name ?? "").Trim();
        if (name.Length > 0 && await _db.Categories.AnyAsync(x => x.Id != c.Id && x.Name == name))
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");
    }
}

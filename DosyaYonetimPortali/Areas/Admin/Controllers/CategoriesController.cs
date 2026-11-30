using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Areas.Admin.Controllers;

/// <summary>Dosya kategorileri: listeleme, ekleme, düzenleme ve (AJAX ile) silme.</summary>
public class CategoriesController : AdminControllerBase
{
    private readonly IUnitOfWork _uow;
    private readonly IActivityLogger _logger;

    public CategoriesController(IUnitOfWork uow, IActivityLogger logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _uow.Categories.Query()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                CreatedAt = c.CreatedAt,
                FileCount = c.Files.Count()
            })
            .ToListAsync();

        return View(items);
    }

    // ---------------- Ekle ----------------

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        var name = (model.Name ?? string.Empty).Trim();

        if (ModelState.IsValid && await _uow.Categories.AnyAsync(c => c.Name == name))
            ModelState.AddModelError(nameof(model.Name), "Bu adla bir kategori zaten var.");

        if (!ModelState.IsValid)
            return View(model);

        var category = new FileCategory { Name = name, Description = CleanDescription(model.Description) };

        await _uow.Categories.AddAsync(category);
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.CategoryCreated, nameof(FileCategory), category.Id, category.Name);

        TempData["Success"] = $"“{category.Name}” kategorisi eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Düzenle ----------------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _uow.Categories.GetByIdAsync(id);
        if (category is null)
            return NotFound();

        return View(new CategoryFormViewModel { Id = category.Id, Name = category.Name, Description = category.Description });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        var category = await _uow.Categories.GetByIdAsync(id);
        if (category is null)
            return NotFound();

        var name = (model.Name ?? string.Empty).Trim();

        if (ModelState.IsValid && await _uow.Categories.AnyAsync(c => c.Name == name && c.Id != id))
            ModelState.AddModelError(nameof(model.Name), "Bu adla başka bir kategori var.");

        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View(model);
        }

        category.Name = name;
        category.Description = CleanDescription(model.Description);

        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.CategoryUpdated, nameof(FileCategory), category.Id, category.Name);

        TempData["Success"] = $"“{category.Name}” kategorisi güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Sil (AJAX, JSON döner) ----------------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _uow.Categories.GetByIdAsync(id);
        if (category is null)
            return NotFound(new { success = false, message = "Kategori bulunamadı." });

        // Çöp kutusundaki dosyalar da dahil: bağlı dosya varsa kategori silinemez
        var inUse = await _uow.Files.Query().IgnoreQueryFilters().AnyAsync(f => f.CategoryId == id);
        if (inUse)
        {
            return BadRequest(new
            {
                success = false,
                message = "Bu kategoriye bağlı dosyalar var. Önce dosyaların kategorisini değiştirin (Dosyalar > Ayrıntı) veya dosyaları kalıcı olarak silin."
            });
        }

        var name = category.Name;
        _uow.Categories.Remove(category);
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.CategoryDeleted, nameof(FileCategory), id, name);

        return Json(new { success = true, message = $"“{name}” kategorisi silindi." });
    }

    private static string? CleanDescription(string? description)
        => string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}

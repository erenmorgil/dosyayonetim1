using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Areas.Admin.Controllers;

/// <summary>Tüm kullanıcıların dosyalarını görüntüleme, indirme, çöp kutusuna taşıma, geri yükleme ve kalıcı silme.</summary>
public class FilesController : AdminControllerBase
{
    private const int PageSize = 15;

    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _storage;
    private readonly IActivityLogger _logger;

    public FilesController(IUnitOfWork uow, IFileStorageService storage, IActivityLogger logger)
    {
        _uow = uow;
        _storage = storage;
        _logger = logger;
    }

    // ---------------- Liste ----------------

    public async Task<IActionResult> Index(string? q, int? categoryId, string? status, int page = 1)
    {
        var trash = status == "trash";
        var term = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

        // IgnoreQueryFilters: çöp kutusundaki dosyaları da görebilmek için soft delete filtresi kaldırılır
        var query = _uow.Files.Query().IgnoreQueryFilters().AsNoTracking()
            .Where(f => f.IsDeleted == trash);

        if (term is not null)
            query = query.Where(f => f.OriginalName.Contains(term) || f.Owner.FullName.Contains(term) || (f.Owner.Email != null && f.Owner.Email.Contains(term)));

        if (categoryId is not null)
            query = query.Where(f => f.CategoryId == categoryId);

        var result = await PagedResult<AdminFileListItemViewModel>.CreateAsync(
            query.OrderByDescending(f => f.CreatedAt).Select(f => new AdminFileListItemViewModel
            {
                Id = f.Id,
                Name = f.OriginalName,
                ContentType = f.ContentType,
                SizeBytes = f.SizeBytes,
                OwnerName = f.Owner.FullName,
                CategoryName = f.Category != null ? f.Category.Name : null,
                CreatedAt = f.CreatedAt,
                DeletedAt = f.DeletedAt,
                DownloadCount = f.DownloadCount,
                IsDeleted = f.IsDeleted
            }),
            page, PageSize);

        return View(new AdminFileListViewModel
        {
            Result = result,
            Query = term,
            CategoryId = categoryId,
            Status = status,
            Categories = await CategoryOptionsAsync(categoryId)
        });
    }

    // ---------------- Ayrıntı ----------------

    public async Task<IActionResult> Details(int id)
    {
        var model = await _uow.Files.Query().IgnoreQueryFilters().AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new AdminFileDetailsViewModel
            {
                Id = f.Id,
                Name = f.OriginalName,
                StoredName = f.StoredName,
                ContentType = f.ContentType,
                SizeBytes = f.SizeBytes,
                Description = f.Description,
                OwnerName = f.Owner.FullName,
                OwnerEmail = f.Owner.Email ?? string.Empty,
                CategoryId = f.CategoryId,
                CategoryName = f.Category != null ? f.Category.Name : null,
                FolderName = f.Folder != null ? f.Folder.Name : null,
                CreatedAt = f.CreatedAt,
                DownloadCount = f.DownloadCount,
                IsDeleted = f.IsDeleted,
                DeletedAt = f.DeletedAt
            })
            .FirstOrDefaultAsync();

        if (model is null)
            return NotFound();

        model.Shares = await _uow.Permissions.Query().IgnoreQueryFilters().AsNoTracking()
            .Where(p => p.StoredFileId == id)
            .OrderBy(p => p.SharedWithUser.FullName)
            .Select(p => new ShareItemViewModel
            {
                Id = p.Id,
                UserName = p.SharedWithUser.FullName,
                Email = p.SharedWithUser.Email ?? string.Empty,
                AccessLevel = p.AccessLevel,
                ExpiresAt = p.ExpiresAt,
                SharedAt = p.CreatedAt
            })
            .ToListAsync();

        model.Categories = await CategoryOptionsAsync(model.CategoryId);
        return View(model);
    }

    // ---------------- İndirme ----------------

    public async Task<IActionResult> Download(int id)
    {
        var file = await _uow.Files.Query().IgnoreQueryFilters().FirstOrDefaultAsync(f => f.Id == id);
        if (file is null)
            return NotFound();

        var stream = _storage.OpenRead(file.StoredName);
        if (stream is null)
        {
            TempData["Error"] = "Dosya sunucuda bulunamadı.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await _logger.LogAsync(ActivityActions.FileDownloaded, nameof(StoredFile), file.Id, $"{file.OriginalName} (yönetici)");
        return File(stream, file.ContentType, file.OriginalName);
    }

    // ---------------- Çöp kutusu işlemleri ----------------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var file = await _uow.Files.Query().IgnoreQueryFilters().FirstOrDefaultAsync(f => f.Id == id);
        if (file is null)
            return NotFound();

        if (!file.IsDeleted)
        {
            file.IsDeleted = true;
            file.DeletedAt = DateTime.UtcNow;
            await _uow.SaveChangesAsync();
            await _logger.LogAsync(ActivityActions.FileDeleted, nameof(StoredFile), file.Id, $"{file.OriginalName} (yönetici)");
        }

        TempData["Success"] = $"“{file.OriginalName}” çöp kutusuna taşındı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id)
    {
        var file = await _uow.Files.Query().IgnoreQueryFilters().FirstOrDefaultAsync(f => f.Id == id);
        if (file is null)
            return NotFound();

        // Klasörü silinmişse dosya sahibinin ana dizinine döner
        if (file.FolderId is int fid && !await _uow.Folders.AnyAsync(f => f.Id == fid))
            file.FolderId = null;

        file.IsDeleted = false;
        file.DeletedAt = null;
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FileRestored, nameof(StoredFile), file.Id, $"{file.OriginalName} (yönetici)");

        TempData["Success"] = $"“{file.OriginalName}” geri yüklendi.";
        return RedirectToAction(nameof(Index), new { status = "trash" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePermanent(int id)
    {
        var file = await _uow.Files.Query().IgnoreQueryFilters().FirstOrDefaultAsync(f => f.Id == id);
        if (file is null)
            return NotFound();

        // Güvenlik: yalnızca çöp kutusundaki dosya kalıcı olarak silinebilir
        if (!file.IsDeleted)
        {
            TempData["Error"] = "Kalıcı silmek için önce dosyayı çöp kutusuna taşıyın.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var storedName = file.StoredName;
        var originalName = file.OriginalName;

        _uow.Files.Remove(file);
        await _uow.SaveChangesAsync();
        _storage.Delete(storedName);
        await _logger.LogAsync(ActivityActions.FilePurged, nameof(StoredFile), null, $"{originalName} (yönetici)");

        TempData["Success"] = $"“{originalName}” kalıcı olarak silindi.";
        return RedirectToAction(nameof(Index), new { status = "trash" });
    }

    // ---------------- Kategori değiştirme ----------------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeCategory(int id, int? categoryId)
    {
        var file = await _uow.Files.Query().IgnoreQueryFilters().FirstOrDefaultAsync(f => f.Id == id);
        if (file is null)
            return NotFound();

        if (categoryId is int cid && !await _uow.Categories.AnyAsync(c => c.Id == cid))
            categoryId = null;

        file.CategoryId = categoryId;
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FileUpdated, nameof(StoredFile), file.Id, $"{file.OriginalName} kategorisi değiştirildi (yönetici)");

        TempData["Success"] = "Kategori güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- Yardımcı ----------------

    private async Task<List<SelectListItem>> CategoryOptionsAsync(int? selectedId)
    {
        var categories = await _uow.Categories.GetAllAsync();

        return categories
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name, Selected = c.Id == selectedId })
            .ToList();
    }
}

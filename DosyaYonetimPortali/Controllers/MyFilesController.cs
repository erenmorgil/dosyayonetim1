using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Controllers;

/// <summary>
/// Üyenin kendi dosya ve klasörleri: listeleme, yükleme, indirme, düzenleme, silme (çöp kutusu) ve paylaşma.
/// Her işlemde dosyanın/klasörün giriş yapan kullanıcıya ait olduğu (veya paylaşıldığı) kontrol edilir.
/// </summary>
[Authorize]
public class MyFilesController : Controller
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _storage;
    private readonly IFileAccessService _access;
    private readonly IActivityLogger _logger;

    public MyFilesController(IUnitOfWork uow, IFileStorageService storage, IFileAccessService access, IActivityLogger logger)
    {
        _uow = uow;
        _storage = storage;
        _access = access;
        _logger = logger;
    }

    private int CurrentUserId => User.GetUserId() ?? 0;

    // ======================= Listeleme =======================

    public async Task<IActionResult> Index(int? folderId, string? q)
    {
        var userId = CurrentUserId;
        var search = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

        Folder? current = null;
        if (folderId is int fid)
        {
            current = await _uow.Folders.FirstOrDefaultAsync(f => f.Id == fid && f.OwnerId == userId);
            if (current is null)
                return NotFound();
        }

        var foldersQuery = _uow.Folders.Query().AsNoTracking().Where(f => f.OwnerId == userId);
        var filesQuery = _uow.Files.Query().AsNoTracking().Where(f => f.OwnerId == userId);

        if (search is not null)
        {
            // Arama tüm klasörlerde yapılır
            foldersQuery = foldersQuery.Where(f => f.Name.Contains(search));
            filesQuery = filesQuery.Where(f => f.OriginalName.Contains(search));
        }
        else
        {
            foldersQuery = foldersQuery.Where(f => f.ParentFolderId == folderId);
            filesQuery = filesQuery.Where(f => f.FolderId == folderId);
        }

        var folders = await foldersQuery
            .OrderBy(f => f.Name)
            .Select(f => new FolderItemViewModel
            {
                Id = f.Id,
                Name = f.Name,
                FileCount = f.Files.Count(),
                SubFolderCount = f.SubFolders.Count()
            })
            .ToListAsync();

        var files = await filesQuery
            .OrderBy(f => f.OriginalName)
            .Select(f => new FileItemViewModel
            {
                Id = f.Id,
                Name = f.OriginalName,
                ContentType = f.ContentType,
                SizeBytes = f.SizeBytes,
                CategoryId = f.CategoryId,
                CategoryName = f.Category != null ? f.Category.Name : null,
                Description = f.Description,
                CreatedAt = f.CreatedAt,
                ShareCount = f.Permissions.Count()
            })
            .ToListAsync();

        // Konum çubuğu (Dosyalarım / Proje / 2026 ...)
        var breadcrumb = new List<BreadcrumbItem>();
        if (search is null)
        {
            var cursor = current;
            for (var depth = 0; cursor is not null && depth < 50; depth++)
            {
                breadcrumb.Insert(0, new BreadcrumbItem { Id = cursor.Id, Name = cursor.Name });
                cursor = cursor.ParentFolderId is int parentId
                    ? await _uow.Folders.GetByIdAsync(parentId)
                    : null;
            }
        }

        var user = await _uow.Users.GetByIdAsync(userId);

        var model = new MyFilesViewModel
        {
            CurrentFolderId = current?.Id,
            CurrentFolderName = current?.Name,
            Search = search,
            Breadcrumb = breadcrumb,
            Folders = folders,
            Files = files,
            Categories = await GetCategoryOptionsAsync(),
            UsedBytes = await _uow.Files.GetUsedBytesAsync(userId),
            QuotaBytes = user?.StorageQuotaBytes ?? 0,
            MaxFileSizeBytes = _storage.MaxFileSizeBytes
        };

        return View(model);
    }

    // ======================= Yükleme =======================

    // Birden çok dosya aynı anda yüklenebilir; toplam istek boyutu için üst sınır yükseltildi.
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(105_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 105_000_000)]
    public async Task<IActionResult> Upload(List<IFormFile> files, int? folderId, int? categoryId)
    {
        var userId = CurrentUserId;

        if (files is null || files.Count == 0)
        {
            TempData["Error"] = "Yüklemek için en az bir dosya seçin.";
            return RedirectToAction(nameof(Index), new { folderId });
        }

        if (folderId is int fid && !await _uow.Folders.AnyAsync(f => f.Id == fid && f.OwnerId == userId))
            return NotFound();

        var user = await _uow.Users.GetByIdAsync(userId);
        if (user is null)
            return Forbid();

        var categories = await _uow.Categories.GetAllAsync();
        if (categoryId is int cid && categories.All(c => c.Id != cid))
            categoryId = null;

        var used = await _uow.Files.GetUsedBytesAsync(userId);
        var savedNames = new List<string>();
        var uploaded = new List<StoredFile>();
        var problems = new List<string>();

        try
        {
            foreach (var file in files)
            {
                // Tarayıcının gönderdiği yol bilgisi atılır, yalnızca dosya adı kalır
                var displayName = Path.GetFileName(file.FileName);
                if (string.IsNullOrWhiteSpace(displayName)) displayName = "adsiz-dosya";
                if (displayName.Length > 255) displayName = displayName[..255];

                if (file.Length == 0) { problems.Add($"{displayName}: dosya boş."); continue; }
                if (file.Length > _storage.MaxFileSizeBytes) { problems.Add($"{displayName}: dosya başına {FileSizeHelper.ToReadable(_storage.MaxFileSizeBytes)} sınırı aşıldı."); continue; }
                if (_storage.IsBlockedExtension(displayName)) { problems.Add($"{displayName}: bu dosya türüne izin verilmiyor."); continue; }
                if (used + file.Length > user.StorageQuotaBytes) { problems.Add($"{displayName}: depolama kotanız yetersiz."); continue; }

                var contentType = _storage.GetContentType(displayName);

                // Kategori seçilmediyse dosya türüne göre otomatik belirlenir
                var guessedName = GuessCategoryName(contentType);
                var assignedCategoryId = categoryId ?? categories.FirstOrDefault(c => c.Name == guessedName)?.Id;

                var storedName = await _storage.SaveAsync(file);
                savedNames.Add(storedName);

                uploaded.Add(new StoredFile
                {
                    OriginalName = displayName,
                    StoredName = storedName,
                    ContentType = contentType,
                    SizeBytes = file.Length,
                    OwnerId = userId,
                    FolderId = folderId,
                    CategoryId = assignedCategoryId
                });

                used += file.Length;
            }

            foreach (var entity in uploaded)
                await _uow.Files.AddAsync(entity);

            await _uow.SaveChangesAsync();
        }
        catch
        {
            // Veritabanına yazılamadıysa diskte yetim dosya kalmasın
            foreach (var name in savedNames)
                _storage.Delete(name);

            throw;
        }

        foreach (var entity in uploaded)
            await _logger.LogAsync(ActivityActions.FileUploaded, nameof(StoredFile), entity.Id, entity.OriginalName);

        if (uploaded.Count > 0)
            TempData["Success"] = $"{uploaded.Count} dosya yüklendi.";

        if (problems.Count > 0)
            TempData["Error"] = string.Join(" ", problems);

        return RedirectToAction(nameof(Index), new { folderId });
    }

    // ======================= Klasör işlemleri =======================

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFolder(string? name, int? folderId)
    {
        var userId = CurrentUserId;
        name = name?.Trim();

        if (!IsValidFolderName(name))
        {
            TempData["Error"] = "Klasör adı 1 ile 150 karakter arasında olmalı ve / veya \\ içermemelidir.";
            return RedirectToAction(nameof(Index), new { folderId });
        }

        if (folderId is int fid && !await _uow.Folders.AnyAsync(f => f.Id == fid && f.OwnerId == userId))
            return NotFound();

        if (await _uow.Folders.AnyAsync(f => f.OwnerId == userId && f.ParentFolderId == folderId && f.Name == name))
        {
            TempData["Error"] = "Bu klasörde aynı adlı bir klasör zaten var.";
            return RedirectToAction(nameof(Index), new { folderId });
        }

        var folder = new Folder { Name = name!, OwnerId = userId, ParentFolderId = folderId };
        await _uow.Folders.AddAsync(folder);
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FolderCreated, nameof(Folder), folder.Id, folder.Name);

        TempData["Success"] = $"“{folder.Name}” klasörü oluşturuldu.";
        return RedirectToAction(nameof(Index), new { folderId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RenameFolder(int id, string? name, int? folderId)
    {
        var userId = CurrentUserId;
        var folder = await _uow.Folders.FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == userId);
        if (folder is null)
            return NotFound();

        name = name?.Trim();
        if (!IsValidFolderName(name))
        {
            TempData["Error"] = "Klasör adı 1 ile 150 karakter arasında olmalı ve / veya \\ içermemelidir.";
            return RedirectToAction(nameof(Index), new { folderId });
        }

        var parentId = folder.ParentFolderId;
        if (await _uow.Folders.AnyAsync(f => f.OwnerId == userId && f.ParentFolderId == parentId && f.Id != id && f.Name == name))
        {
            TempData["Error"] = "Bu klasörde aynı adlı bir klasör zaten var.";
            return RedirectToAction(nameof(Index), new { folderId });
        }

        folder.Name = name!;
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FolderRenamed, nameof(Folder), folder.Id, folder.Name);

        TempData["Success"] = "Klasör yeniden adlandırıldı.";
        return RedirectToAction(nameof(Index), new { folderId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFolder(int id, int? folderId)
    {
        var userId = CurrentUserId;
        var folder = await _uow.Folders.FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == userId);
        if (folder is null)
            return NotFound();

        // Silinmiş (çöp kutusundaki) kayıtlar global filtre nedeniyle sayılmaz.
        var hasContent = await _uow.Files.AnyAsync(f => f.FolderId == id)
                         || await _uow.Folders.AnyAsync(f => f.ParentFolderId == id);

        if (hasContent)
        {
            TempData["Error"] = "Klasör boş değil. Önce içindeki dosya ve klasörleri silin.";
            return RedirectToAction(nameof(Index), new { folderId });
        }

        folder.IsDeleted = true;
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FolderDeleted, nameof(Folder), folder.Id, folder.Name);

        TempData["Success"] = $"“{folder.Name}” klasörü silindi.";
        return RedirectToAction(nameof(Index), new { folderId });
    }

    // ======================= Dosya işlemleri =======================

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditFile(int id, string? name, int? categoryId, string? description, int? folderId)
    {
        var userId = CurrentUserId;
        var file = await _uow.Files.FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == userId);
        if (file is null)
            return NotFound();

        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 255 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            TempData["Error"] = "Geçerli bir dosya adı girin (en fazla 255 karakter; \\ / : * ? \" < > | içermemeli).";
            return RedirectToAction(nameof(Index), new { folderId });
        }

        if (_storage.IsBlockedExtension(name))
        {
            TempData["Error"] = "Bu dosya uzantısına izin verilmiyor.";
            return RedirectToAction(nameof(Index), new { folderId });
        }

        if (categoryId is int cid && !await _uow.Categories.AnyAsync(c => c.Id == cid))
            categoryId = null;

        var note = description?.Trim();
        if (note is { Length: > 500 })
            note = note[..500];

        file.OriginalName = name;
        file.ContentType = _storage.GetContentType(name);
        file.CategoryId = categoryId;
        file.Description = string.IsNullOrEmpty(note) ? null : note;

        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FileUpdated, nameof(StoredFile), file.Id, file.OriginalName);

        TempData["Success"] = "Dosya bilgileri güncellendi.";
        return RedirectToAction(nameof(Index), new { folderId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFile(int id, int? folderId)
    {
        var userId = CurrentUserId;
        var file = await _uow.Files.FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == userId);
        if (file is null)
            return NotFound();

        // Soft delete: kayıt silinmez, çöp kutusuna taşınır
        file.IsDeleted = true;
        file.DeletedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FileDeleted, nameof(StoredFile), file.Id, file.OriginalName);

        TempData["Success"] = $"“{file.OriginalName}” çöp kutusuna taşındı.";
        return RedirectToAction(nameof(Index), new { folderId });
    }

    // Sahibi veya "indirme" izni olan üye indirebilir.
    public async Task<IActionResult> Download(int id)
    {
        var file = await _uow.Files.GetByIdAsync(id);
        if (file is null)
            return NotFound();

        if (!await _access.CanAccessAsync(file, CurrentUserId, AccessLevel.Download))
            return Forbid();

        var stream = _storage.OpenRead(file.StoredName);
        if (stream is null)
        {
            TempData["Error"] = "Dosya sunucuda bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        file.DownloadCount++;
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FileDownloaded, nameof(StoredFile), file.Id, file.OriginalName);

        return File(stream, file.ContentType, file.OriginalName);
    }

    // Tarayıcıda gösterme (resim, PDF, düz metin). Sahibi veya en az "görüntüleme" izni olan üye açabilir.
    public async Task<IActionResult> Preview(int id)
    {
        var file = await _uow.Files.GetByIdAsync(id);
        if (file is null)
            return NotFound();

        if (!await _access.CanAccessAsync(file, CurrentUserId, AccessLevel.View))
            return Forbid();

        if (!FileIconHelper.IsPreviewable(file.ContentType))
        {
            TempData["Error"] = "Bu dosya türü tarayıcıda önizlenemez; indirebilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        var stream = _storage.OpenRead(file.StoredName);
        if (stream is null)
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(stream, file.ContentType);   // dosya adı verilmediği için indirmez, tarayıcıda açar
    }

    // ======================= Çöp kutusu =======================

    public async Task<IActionResult> Trash()
    {
        var userId = CurrentUserId;

        var items = await _uow.Files.Query().IgnoreQueryFilters().AsNoTracking()
            .Where(f => f.OwnerId == userId && f.IsDeleted)
            .OrderByDescending(f => f.DeletedAt)
            .Select(f => new TrashItemViewModel
            {
                Id = f.Id,
                Name = f.OriginalName,
                ContentType = f.ContentType,
                SizeBytes = f.SizeBytes,
                DeletedAt = f.DeletedAt
            })
            .ToListAsync();

        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id)
    {
        var userId = CurrentUserId;
        var file = await _uow.Files.Query().IgnoreQueryFilters()
            .FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == userId && f.IsDeleted);
        if (file is null)
            return NotFound();

        // Klasörü sonradan silinmişse dosya ana dizine geri döner
        if (file.FolderId is int fid && !await _uow.Folders.AnyAsync(f => f.Id == fid))
            file.FolderId = null;

        file.IsDeleted = false;
        file.DeletedAt = null;
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FileRestored, nameof(StoredFile), file.Id, file.OriginalName);

        TempData["Success"] = $"“{file.OriginalName}” geri yüklendi.";
        return RedirectToAction(nameof(Trash));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePermanent(int id)
    {
        var userId = CurrentUserId;
        var file = await _uow.Files.Query().IgnoreQueryFilters()
            .FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == userId && f.IsDeleted);
        if (file is null)
            return NotFound();

        var storedName = file.StoredName;
        var originalName = file.OriginalName;

        _uow.Files.Remove(file);                 // paylaşım kayıtları veritabanında cascade ile silinir
        await _uow.SaveChangesAsync();
        _storage.Delete(storedName);             // diskteki dosya da silinir
        await _logger.LogAsync(ActivityActions.FilePurged, nameof(StoredFile), null, originalName);

        TempData["Success"] = $"“{originalName}” kalıcı olarak silindi.";
        return RedirectToAction(nameof(Trash));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EmptyTrash()
    {
        var userId = CurrentUserId;
        var trashed = await _uow.Files.Query().IgnoreQueryFilters()
            .Where(f => f.OwnerId == userId && f.IsDeleted)
            .ToListAsync();

        if (trashed.Count == 0)
        {
            TempData["Error"] = "Çöp kutusu zaten boş.";
            return RedirectToAction(nameof(Trash));
        }

        var storedNames = trashed.Select(t => t.StoredName).ToList();
        foreach (var item in trashed)
            _uow.Files.Remove(item);

        await _uow.SaveChangesAsync();

        foreach (var name in storedNames)
            _storage.Delete(name);

        await _logger.LogAsync(ActivityActions.FilePurged, nameof(StoredFile), null, $"{storedNames.Count} dosya kalıcı olarak silindi");

        TempData["Success"] = $"Çöp kutusu boşaltıldı ({storedNames.Count} dosya).";
        return RedirectToAction(nameof(Trash));
    }

    // ======================= Paylaşım =======================

    [HttpGet]
    public async Task<IActionResult> Share(int id)
    {
        var model = await BuildShareModelAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Share(int id, ShareViewModel input)
    {
        var userId = CurrentUserId;
        var file = await _uow.Files.FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == userId);
        if (file is null)
            return NotFound();

        AppUser? target = null;

        if (!Enum.IsDefined(input.AccessLevel))
            ModelState.AddModelError(nameof(input.AccessLevel), "Geçersiz yetki seçimi.");

        if (ModelState.IsValid)
        {
            target = await _uow.Users.GetByEmailAsync(input.Email.Trim().ToLowerInvariant());

            if (target is null || !target.IsActive)
                ModelState.AddModelError(nameof(input.Email), "Bu e-posta adresiyle kayıtlı aktif bir üye bulunamadı.");
            else if (target.Id == userId)
                ModelState.AddModelError(nameof(input.Email), "Dosyayı kendinizle paylaşamazsınız.");
        }

        DateTime? expiresAt = null;
        if (input.ExpiresOn is DateTime day)
        {
            if (day.Date < DateTime.Today)
                ModelState.AddModelError(nameof(input.ExpiresOn), "Bitiş tarihi geçmişte olamaz.");
            else
                expiresAt = DateTime.SpecifyKind(day.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();   // seçilen günün sonu
        }

        if (!ModelState.IsValid || target is null)
        {
            var model = await BuildShareModelAsync(id);
            if (model is null)
                return NotFound();

            model.Email = input.Email;
            model.AccessLevel = input.AccessLevel;
            model.ExpiresOn = input.ExpiresOn;
            return View(model);
        }

        // Aynı kişiyle zaten paylaşılmışsa yetki ve süre güncellenir
        var existing = await _uow.Permissions.FirstOrDefaultAsync(p => p.StoredFileId == id && p.SharedWithUserId == target.Id);
        if (existing is null)
        {
            await _uow.Permissions.AddAsync(new FilePermission
            {
                StoredFileId = id,
                SharedWithUserId = target.Id,
                AccessLevel = input.AccessLevel,
                ExpiresAt = expiresAt
            });
        }
        else
        {
            existing.AccessLevel = input.AccessLevel;
            existing.ExpiresAt = expiresAt;
        }

        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FileShared, nameof(StoredFile), id, $"{file.OriginalName} dosyası {target.Email} ile paylaşıldı");

        TempData["Success"] = $"Dosya {target.FullName} ile paylaşıldı.";
        return RedirectToAction(nameof(Share), new { id });
    }

    // AJAX ile çağrılır (JSON döner)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveShare(int id)
    {
        var userId = CurrentUserId;

        var permission = await _uow.Permissions.Query()
            .Include(p => p.StoredFile)
            .Include(p => p.SharedWithUser)
            .FirstOrDefaultAsync(p => p.Id == id && p.StoredFile.OwnerId == userId);

        if (permission is null)
            return NotFound(new { success = false, message = "Paylaşım bulunamadı." });

        var detail = $"{permission.StoredFile.OriginalName} dosyasının {permission.SharedWithUser.Email} ile paylaşımı kaldırıldı";
        var fileId = permission.StoredFileId;

        _uow.Permissions.Remove(permission);
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.FileUnshared, nameof(StoredFile), fileId, detail);

        return Json(new { success = true, message = "Paylaşım kaldırıldı." });
    }

    // ======================= Yardımcılar =======================

    private async Task<ShareViewModel?> BuildShareModelAsync(int fileId)
    {
        var userId = CurrentUserId;

        var file = await _uow.Files.FirstOrDefaultAsync(f => f.Id == fileId && f.OwnerId == userId);
        if (file is null)
            return null;

        var shares = await _uow.Permissions.Query().AsNoTracking()
            .Where(p => p.StoredFileId == fileId)
            .OrderBy(p => p.SharedWithUser.FullName)
            .Select(p => new ShareItemViewModel
            {
                Id = p.Id,
                UserName = p.SharedWithUser.FullName,
                Email = p.SharedWithUser.Email,
                AccessLevel = p.AccessLevel,
                ExpiresAt = p.ExpiresAt,
                SharedAt = p.CreatedAt
            })
            .ToListAsync();

        return new ShareViewModel
        {
            FileId = file.Id,
            FileName = file.OriginalName,
            ContentType = file.ContentType,
            SizeBytes = file.SizeBytes,
            Shares = shares
        };
    }

    private async Task<List<SelectListItem>> GetCategoryOptionsAsync()
    {
        var categories = await _uow.Categories.Query().AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name })
            .ToListAsync();

        return categories
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToList();
    }

    private static bool IsValidFolderName(string? name)
        => !string.IsNullOrEmpty(name) && name.Length <= 150 && name.IndexOfAny(new[] { '/', '\\' }) < 0;

    /// <summary>Kategori seçilmediğinde dosya türüne göre varsayılan kategori adı.</summary>
    private static string GuessCategoryName(string contentType)
    {
        var type = contentType.ToLowerInvariant();

        if (type.StartsWith("image/", StringComparison.Ordinal)) return "Görseller";
        if (type.StartsWith("video/", StringComparison.Ordinal)) return "Videolar";
        if (type.StartsWith("audio/", StringComparison.Ordinal)) return "Ses kayıtları";

        if (type.Contains("zip") || type.Contains("rar") || type.Contains("compressed") || type.Contains("7z"))
            return "Arşivler";

        if (type == "application/pdf" || type.StartsWith("text/", StringComparison.Ordinal)
            || type.Contains("wordprocessingml") || type.Contains("spreadsheetml") || type.Contains("presentationml")
            || type == "application/msword" || type == "application/vnd.ms-excel" || type == "application/vnd.ms-powerpoint")
            return "Belgeler";

        return "Diğer";
    }
}

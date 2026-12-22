using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Controllers;

public class HomeController : Controller
{
    private readonly IUnitOfWork _uow;

    public HomeController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true || User.GetUserId() is not int userId)
            return View(model: null);

        var user = await _uow.Users.GetByIdAsync(userId);
        if (user is null)
            return View(model: null);

        var now = DateTime.UtcNow;

        var recentFiles = await _uow.Files.Query().AsNoTracking()
            .Where(f => f.OwnerId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .Take(6)
            .Select(f => new FileItemViewModel
            {
                Id = f.Id,
                Name = f.OriginalName,
                ContentType = f.ContentType,
                SizeBytes = f.SizeBytes,
                FolderId = f.FolderId,
                CategoryId = f.CategoryId,
                CategoryName = f.Category != null ? f.Category.Name : null,
                Description = f.Description,
                CreatedAt = f.CreatedAt,
                ShareCount = f.Permissions.Count(),
                DownloadCount = f.DownloadCount
            })
            .ToListAsync();

        var recentActivities = await _uow.Logs.Query().AsNoTracking()
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.CreatedAt)
            .Take(6)
            .Select(l => new ActivityLogItemViewModel
            {
                CreatedAt = l.CreatedAt,
                UserName = user.FullName,
                Action = l.Action,
                Details = l.Details
            })
            .ToListAsync();

        var categoryStats = await _uow.Files.Query().AsNoTracking()
            .Where(f => f.OwnerId == userId)
            .GroupBy(f => f.Category != null ? f.Category.Name : "Kategorisiz")
            .Select(g => new CategoryStatViewModel
            {
                Name = g.Key,
                FileCount = g.Count(),
                Bytes = g.Sum(f => f.SizeBytes)
            })
            .OrderByDescending(x => x.Bytes)
            .ToListAsync();

        var maxBytes = categoryStats.Count == 0 ? 0 : categoryStats.Max(x => x.Bytes);
        foreach (var item in categoryStats)
            item.Percent = maxBytes == 0 ? 0 : (int)(item.Bytes * 100 / maxBytes);

        var model = new UserHomeDashboardViewModel
        {
            FullName = user.FullName,
            TotalFiles = await _uow.Files.CountAsync(f => f.OwnerId == userId),
            TotalFolders = await _uow.Folders.CountAsync(f => f.OwnerId == userId),
            TrashCount = await _uow.Files.Query().IgnoreQueryFilters().CountAsync(f => f.OwnerId == userId && f.IsDeleted),
            SharedWithMeCount = await _uow.Permissions.CountAsync(p => p.SharedWithUserId == userId && (p.ExpiresAt == null || p.ExpiresAt > now)),
            SharedByMeCount = await _uow.Permissions.CountAsync(p => p.StoredFile.OwnerId == userId),
            UsedBytes = await _uow.Files.GetUsedBytesAsync(userId),
            QuotaBytes = user.StorageQuotaBytes,
            RecentFiles = recentFiles,
            RecentActivities = recentActivities,
            CategoryStats = categoryStats
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();

    // 404, 403 vb. durum kodları için (Program.cs > UseStatusCodePagesWithReExecute)
    public IActionResult HttpStatus(int code = 500)
    {
        ViewData["Code"] = code;
        return View();
    }
}

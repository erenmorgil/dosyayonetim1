using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Areas.Admin.Controllers;

public class DashboardController : AdminControllerBase
{
    private readonly IUnitOfWork _uow;

    public DashboardController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        var model = await BuildStatsAsync();

        model.RecentActivities = await _uow.Logs.Query()
            .AsNoTracking()
            .OrderByDescending(l => l.CreatedAt)
            .Take(8)
            .Select(l => new ActivityLogItemViewModel
            {
                CreatedAt = l.CreatedAt,
                UserName = l.User != null ? l.User.FullName : "Sistem",
                Action = l.Action,
                Details = l.Details
            })
            .ToListAsync();

        model.CategoryStats = await BuildCategoryStatsAsync();

        return View(model);
    }

    /// <summary>AJAX ile çağrılır: sayfa yenilenmeden kartlardaki sayıları günceller (JSON döner).</summary>
    [HttpGet]
    public async Task<IActionResult> Stats()
    {
        var stats = await BuildStatsAsync();

        return Json(new
        {
            totalUsers = stats.TotalUsers,
            activeUsers = stats.ActiveUsers,
            totalFiles = stats.TotalFiles,
            totalCategories = stats.TotalCategories,
            totalSize = FileSizeHelper.ToReadable(stats.TotalSizeBytes),
            todayUploads = stats.TodayUploads,
            refreshedAt = DateTime.Now.ToString("HH:mm:ss")
        });
    }

    private async Task<DashboardViewModel> BuildStatsAsync()
    {
        var today = DateTime.UtcNow.Date;

        return new DashboardViewModel
        {
            TotalUsers = await _uow.Users.CountAsync(),
            ActiveUsers = await _uow.Users.CountAsync(u => u.IsActive),
            TotalFiles = await _uow.Files.CountAsync(),
            TotalSizeBytes = await _uow.Files.GetTotalSizeAsync(),
            TotalCategories = await _uow.Categories.CountAsync(),
            TodayUploads = await _uow.Files.CountAsync(f => f.CreatedAt >= today)
        };
    }

    private async Task<List<CategoryStatViewModel>> BuildCategoryStatsAsync()
    {
        var stats = await _uow.Categories.Query()
            .AsNoTracking()
            .Select(c => new CategoryStatViewModel
            {
                Name = c.Name,
                FileCount = c.Files.Count(),
                Bytes = c.Files.Sum(f => (long?)f.SizeBytes) ?? 0
            })
            .ToListAsync();

        // Kategorisi olmayan dosyalar
        var uncategorizedCount = await _uow.Files.CountAsync(f => f.CategoryId == null);
        if (uncategorizedCount > 0)
        {
            var uncategorizedBytes = await _uow.Files.Query()
                .Where(f => f.CategoryId == null)
                .SumAsync(f => (long?)f.SizeBytes) ?? 0;

            stats.Add(new CategoryStatViewModel { Name = "Kategorisiz", FileCount = uncategorizedCount, Bytes = uncategorizedBytes });
        }

        stats = stats.OrderByDescending(x => x.Bytes).ToList();

        // Çubuk genişliği en büyük kategoriye göre hesaplanır
        var max = stats.Count == 0 ? 0 : stats.Max(x => x.Bytes);
        foreach (var item in stats)
            item.Percent = max == 0 ? 0 : (int)(item.Bytes * 100 / max);

        return stats;
    }
}

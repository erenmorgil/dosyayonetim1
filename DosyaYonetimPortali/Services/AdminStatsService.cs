using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Services;

public class DashboardLivePayload
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int TotalFiles { get; set; }
    public int TotalCategories { get; set; }
    public int TotalRoles { get; set; }
    public long TotalSizeBytes { get; set; }
    public string TotalSize { get; set; } = "0 B";
    public int TodayUploads { get; set; }
    public string RefreshedAt { get; set; } = string.Empty;
    public List<CategoryStatViewModel> CategoryStats { get; set; } = new();
}

/// <summary>Yönetici paneli istatistiklerini hem MVC controller hem SignalR Hub için tek noktadan üretir.</summary>
public interface IAdminStatsService
{
    Task<DashboardLivePayload> BuildLivePayloadAsync();
}

public class AdminStatsService : IAdminStatsService
{
    private readonly AppDbContext _db;
    private readonly IUnitOfWork _uow;

    public AdminStatsService(AppDbContext db, IUnitOfWork uow)
    {
        _db = db;
        _uow = uow;
    }

    public async Task<DashboardLivePayload> BuildLivePayloadAsync()
    {
        var today = DateTime.UtcNow.Date;
        var totalSizeBytes = await _uow.Files.GetTotalSizeAsync();

        var stats = await _uow.Categories.Query()
            .AsNoTracking()
            .Select(c => new CategoryStatViewModel
            {
                Name = c.Name,
                FileCount = c.Files.Count(),
                Bytes = c.Files.Sum(f => (long?)f.SizeBytes) ?? 0
            })
            .ToListAsync();

        var uncategorizedCount = await _uow.Files.CountAsync(f => f.CategoryId == null);
        if (uncategorizedCount > 0)
        {
            var uncategorizedBytes = await _uow.Files.Query()
                .Where(f => f.CategoryId == null)
                .SumAsync(f => (long?)f.SizeBytes) ?? 0;

            stats.Add(new CategoryStatViewModel
            {
                Name = "Kategorisiz",
                FileCount = uncategorizedCount,
                Bytes = uncategorizedBytes
            });
        }

        stats = stats.OrderByDescending(x => x.Bytes).ToList();
        var max = stats.Count == 0 ? 0 : stats.Max(x => x.Bytes);
        foreach (var item in stats)
            item.Percent = max == 0 ? 0 : (int)(item.Bytes * 100 / max);

        return new DashboardLivePayload
        {
            TotalUsers = await _uow.Users.CountAsync(),
            ActiveUsers = await _uow.Users.CountAsync(u => u.IsActive),
            TotalFiles = await _uow.Files.CountAsync(),
            TotalCategories = await _uow.Categories.CountAsync(),
            TotalRoles = await _db.Roles.CountAsync(),
            TotalSizeBytes = totalSizeBytes,
            TotalSize = FileSizeHelper.ToReadable(totalSizeBytes),
            TodayUploads = await _uow.Files.CountAsync(f => f.CreatedAt >= today),
            RefreshedAt = DateTime.Now.ToString("HH:mm:ss"),
            CategoryStats = stats
        };
    }
}

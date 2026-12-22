using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Areas.Admin.Controllers;

public class DashboardController : AdminControllerBase
{
    private readonly IUnitOfWork _uow;
    private readonly IAdminStatsService _statsService;
    private readonly IOnlineAdminTracker _onlineTracker;

    public DashboardController(
        IUnitOfWork uow,
        IAdminStatsService statsService,
        IOnlineAdminTracker onlineTracker)
    {
        _uow = uow;
        _statsService = statsService;
        _onlineTracker = onlineTracker;
    }

    public async Task<IActionResult> Index()
    {
        var live = await _statsService.BuildLivePayloadAsync();

        var model = new DashboardViewModel
        {
            TotalUsers = live.TotalUsers,
            ActiveUsers = live.ActiveUsers,
            TotalFiles = live.TotalFiles,
            TotalSizeBytes = live.TotalSizeBytes,
            TotalCategories = live.TotalCategories,
            TotalRoles = live.TotalRoles,
            TodayUploads = live.TodayUploads,
            OnlineAdminsCount = Math.Max(1, _onlineTracker.GetOnlineCount()),
            CategoryStats = live.CategoryStats,
            RecentActivities = await _uow.Logs.Query()
                .AsNoTracking()
                .OrderByDescending(l => l.CreatedAt)
                .Take(10)
                .Select(l => new ActivityLogItemViewModel
                {
                    CreatedAt = l.CreatedAt,
                    UserName = l.User != null ? l.User.FullName : "Sistem",
                    Action = l.Action,
                    Details = l.Details
                })
                .ToListAsync()
        };

        return View(model);
    }

    /// <summary>Yedek JSON uç noktası (SignalR bağlantısı kopsa bile manuel yenileme çalışır).</summary>
    [HttpGet]
    public async Task<IActionResult> Stats()
    {
        var live = await _statsService.BuildLivePayloadAsync();
        return Json(live);
    }
}

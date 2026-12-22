using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace DosyaYonetimPortali.Services;

public class LiveActivityPayload
{
    public string CreatedAtShort { get; set; } = string.Empty;
    public string CreatedAtFull { get; set; } = string.Empty;
    public string UserName { get; set; } = "Sistem";
    public string Action { get; set; } = string.Empty;
    public string ActionText { get; set; } = string.Empty;
    public string ActionCss { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
}

/// <summary>Uygulama genelindeki olayları bağlı yönetici panellerine SignalR ile anlık yayınlar.</summary>
public interface IAdminRealtimeNotifier
{
    Task BroadcastActivityAsync(LiveActivityPayload activity);
}

public class AdminRealtimeNotifier : IAdminRealtimeNotifier
{
    private readonly IHubContext<AdminHub> _hubContext;
    private readonly IAdminStatsService _statsService;
    private readonly IOnlineAdminTracker _onlineTracker;
    private readonly ILogger<AdminRealtimeNotifier> _logger;

    public AdminRealtimeNotifier(
        IHubContext<AdminHub> hubContext,
        IAdminStatsService statsService,
        IOnlineAdminTracker onlineTracker,
        ILogger<AdminRealtimeNotifier> logger)
    {
        _hubContext = hubContext;
        _statsService = statsService;
        _onlineTracker = onlineTracker;
        _logger = logger;
    }

    public async Task BroadcastActivityAsync(LiveActivityPayload activity)
    {
        // Bağlı yönetici yoksa gereksiz sorgu çalıştırma
        if (_onlineTracker.GetOnlineCount() == 0)
            return;

        try
        {
            var group = _hubContext.Clients.Group(AdminHub.AdminsGroup);
            await group.SendAsync("ReceiveActivity", activity);

            var stats = await _statsService.BuildLivePayloadAsync();
            await group.SendAsync("ReceiveStats", stats);

            // Önemli olaylarda yönetici ekranında canlı bildirim balonu göster
            if (IsNotifiableAction(activity.Action))
            {
                var summary = string.IsNullOrWhiteSpace(activity.Details)
                    ? $"{activity.UserName}: {activity.ActionText}"
                    : $"{activity.UserName} — {activity.ActionText}: {activity.Details}";

                await group.SendAsync("ReceiveNotification", new
                {
                    title = activity.ActionText,
                    message = summary,
                    level = activity.ActionCss == "chip-warn" ? "warning" : "info",
                    time = activity.CreatedAtShort
                });
            }
        }
        catch (Exception ex)
        {
            // Canlı bildirim hatası asıl iş akışını bozmamalı
            _logger.LogWarning(ex, "SignalR yönetici bildirimi gönderilemedi.");
        }
    }

    private static bool IsNotifiableAction(string action) => action is
        ActivityActions.Register or
        ActivityActions.FileUploaded or
        ActivityActions.FileDeleted or
        ActivityActions.FilePurged or
        ActivityActions.FileShared or
        ActivityActions.UserCreated or
        ActivityActions.UserDeactivated or
        ActivityActions.RoleCreated or
        ActivityActions.RoleDeleted or
        ActivityActions.UserRolesUpdated;
}

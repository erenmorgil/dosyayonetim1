using System.Security.Claims;
using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DosyaYonetimPortali.Hubs;

/// <summary>
/// Yönetim paneli canlı iletişim merkezi (SignalR Hub).
/// Yalnızca Admin rolüne sahip oturumlar bağlanabilir.
/// Anlık istatistik güncellemesi, canlı etkinlik akışı, çevrimiçi yönetici takibi
/// ve yöneticiler arası canlı bildirim gönderimi sağlar.
/// </summary>
[Authorize(Roles = RoleNames.Admin)]
public class AdminHub : Hub
{
    public const string AdminsGroup = "Admins";

    private readonly IOnlineAdminTracker _tracker;
    private readonly IAdminStatsService _statsService;

    public AdminHub(IOnlineAdminTracker tracker, IAdminStatsService statsService)
    {
        _tracker = tracker;
        _statsService = statsService;
    }

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup);

        var userId = Context.User?.GetUserId() ?? 0;
        var fullName = Context.User?.GetFullName() ?? "Yönetici";
        var email = Context.User?.FindFirstValue(ClaimTypes.Email) ?? Context.User?.Identity?.Name ?? string.Empty;

        _tracker.AddConnection(Context.ConnectionId, userId, fullName, email);

        await BroadcastOnlineAdminsAsync();

        // Yeni bağlanan yöneticiye güncel istatistikleri hemen ilet
        var payload = await _statsService.BuildLivePayloadAsync();
        await Clients.Caller.SendAsync("ReceiveStats", payload);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _tracker.RemoveConnection(Context.ConnectionId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, AdminsGroup);
        await BroadcastOnlineAdminsAsync();

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>Yönetici "Yenile" düğmesine bastığında güncel istatistikleri SignalR üzerinden döndürür.</summary>
    public async Task RequestStats()
    {
        var payload = await _statsService.BuildLivePayloadAsync();
        await Clients.Caller.SendAsync("ReceiveStats", payload);
    }

    /// <summary>Bağlı tüm yöneticilere anlık duyuru / canlı bildirim gönderir.</summary>
    public async Task SendAnnouncement(string message)
    {
        var text = (message ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(text))
            return;

        if (text.Length > 240)
            text = text[..240];

        var sender = Context.User?.GetFullName() ?? "Yönetici";

        await Clients.Group(AdminsGroup).SendAsync("ReceiveAnnouncement", new
        {
            sender,
            message = text,
            sentAt = DateTime.Now.ToString("HH:mm:ss")
        });
    }

    private Task BroadcastOnlineAdminsAsync()
    {
        var admins = _tracker.GetOnlineAdmins();
        return Clients.Group(AdminsGroup).SendAsync("ReceiveOnlineAdmins", new
        {
            count = admins.Count,
            admins = admins.Select(a => new
            {
                a.UserId,
                a.FullName,
                a.Email,
                a.ConnectionCount
            })
        });
    }
}

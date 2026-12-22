using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;

namespace DosyaYonetimPortali.Services;

public interface IActivityLogger
{
    /// <param name="userId">Giriş anında çerez henüz yok; bu yüzden kullanıcı Id'si açıkça verilebilir.</param>
    Task LogAsync(string action, string? entityName = null, int? entityId = null, string? details = null, int? userId = null);
}

/// <summary>
/// Etkinlik günlüğüne kayıt ekler ve bağlı yönetici panellerine SignalR üzerinden canlı yayınlar.
/// Not: LogAsync kendi SaveChanges'ını çağırır; bu yüzden asıl işlemin kaydından SONRA çağrılmalıdır.
/// </summary>
public class ActivityLogger : IActivityLogger
{
    private readonly IUnitOfWork _uow;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAdminRealtimeNotifier _realtimeNotifier;

    public ActivityLogger(
        IUnitOfWork uow,
        IHttpContextAccessor httpContextAccessor,
        IAdminRealtimeNotifier realtimeNotifier)
    {
        _uow = uow;
        _httpContextAccessor = httpContextAccessor;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task LogAsync(string action, string? entityName = null, int? entityId = null, string? details = null, int? userId = null)
    {
        var http = _httpContextAccessor.HttpContext;
        var resolvedUserId = userId ?? http?.User.GetUserId();
        var ipAddress = http?.Connection.RemoteIpAddress?.ToString();

        var entry = new ActivityLog
        {
            UserId = resolvedUserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Details = details,
            IpAddress = ipAddress
        };

        await _uow.Logs.AddAsync(entry);
        await _uow.SaveChangesAsync();

        // Canlı etkinlik akışı için kullanıcı adını belirle
        var userName = "Sistem";
        if (http?.User.Identity?.IsAuthenticated == true && http.User.GetUserId() == resolvedUserId)
        {
            userName = http.User.GetFullName();
        }
        else if (resolvedUserId is int uid)
        {
            var user = await _uow.Users.GetByIdAsync(uid);
            if (user is not null)
                userName = user.FullName;
        }

        var localTime = entry.CreatedAt.ToLocalTime();

        await _realtimeNotifier.BroadcastActivityAsync(new LiveActivityPayload
        {
            CreatedAtShort = localTime.ToString("dd.MM.yyyy HH:mm"),
            CreatedAtFull = localTime.ToString("dd.MM.yyyy HH:mm:ss"),
            UserName = userName,
            Action = entry.Action,
            ActionText = ActivityActions.Label(entry.Action),
            ActionCss = ActivityActions.Css(entry.Action),
            Details = entry.Details,
            IpAddress = entry.IpAddress
        });
    }
}

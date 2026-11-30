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
/// Etkinlik günlüğüne kayıt ekler. Not: LogAsync kendi SaveChanges'ını çağırır;
/// bu yüzden asıl işlemin kaydından SONRA çağrılmalıdır.
/// </summary>
public class ActivityLogger : IActivityLogger
{
    private readonly IUnitOfWork _uow;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ActivityLogger(IUnitOfWork uow, IHttpContextAccessor httpContextAccessor)
    {
        _uow = uow;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(string action, string? entityName = null, int? entityId = null, string? details = null, int? userId = null)
    {
        var http = _httpContextAccessor.HttpContext;

        await _uow.Logs.AddAsync(new ActivityLog
        {
            UserId = userId ?? http?.User.GetUserId(),
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Details = details,
            IpAddress = http?.Connection.RemoteIpAddress?.ToString()
        });

        await _uow.SaveChangesAsync();
    }
}

using System.Collections.Concurrent;

namespace DosyaYonetimPortali.Services;

public record OnlineAdminDto(int UserId, string FullName, string Email, int ConnectionCount, DateTime ConnectedAt);

/// <summary>SignalR üzerinden yönetim paneline bağlı çevrimiçi yöneticileri takip eder.</summary>
public interface IOnlineAdminTracker
{
    void AddConnection(string connectionId, int userId, string fullName, string email);
    void RemoveConnection(string connectionId);
    IReadOnlyList<OnlineAdminDto> GetOnlineAdmins();
    int GetOnlineCount();
}

public class OnlineAdminTracker : IOnlineAdminTracker
{
    private sealed record ConnectionEntry(int UserId, string FullName, string Email, DateTime ConnectedAt);

    private readonly ConcurrentDictionary<string, ConnectionEntry> _connections = new();

    public void AddConnection(string connectionId, int userId, string fullName, string email)
    {
        _connections[connectionId] = new ConnectionEntry(userId, fullName, email, DateTime.UtcNow);
    }

    public void RemoveConnection(string connectionId)
    {
        _connections.TryRemove(connectionId, out _);
    }

    public IReadOnlyList<OnlineAdminDto> GetOnlineAdmins()
    {
        return _connections.Values
            .GroupBy(c => c.UserId)
            .Select(g =>
            {
                var first = g.OrderBy(x => x.ConnectedAt).First();
                return new OnlineAdminDto(first.UserId, first.FullName, first.Email, g.Count(), first.ConnectedAt);
            })
            .OrderBy(x => x.FullName)
            .ToList();
    }

    public int GetOnlineCount()
        => _connections.Values.Select(c => c.UserId).Distinct().Count();
}

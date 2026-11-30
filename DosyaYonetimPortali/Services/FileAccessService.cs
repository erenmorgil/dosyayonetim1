using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;

namespace DosyaYonetimPortali.Services;

public interface IFileAccessService
{
    /// <summary>
    /// Kullanıcı dosyanın sahibi mi, ya da en az <paramref name="level"/> düzeyinde,
    /// süresi dolmamış bir paylaşım izni var mı?
    /// </summary>
    Task<bool> CanAccessAsync(StoredFile file, int userId, AccessLevel level);
}

public class FileAccessService : IFileAccessService
{
    private readonly IUnitOfWork _uow;

    public FileAccessService(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> CanAccessAsync(StoredFile file, int userId, AccessLevel level)
    {
        if (file.OwnerId == userId)
            return true;

        var now = DateTime.UtcNow;

        return await _uow.Permissions.AnyAsync(p =>
            p.StoredFileId == file.Id &&
            p.SharedWithUserId == userId &&
            p.AccessLevel >= level &&
            (p.ExpiresAt == null || p.ExpiresAt > now));
    }
}

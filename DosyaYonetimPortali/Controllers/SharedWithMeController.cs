using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Controllers;

/// <summary>
/// Paylaşım merkezi: başkalarının benimle paylaştığı dosyalar ve benim paylaştığım dosyalar.
/// </summary>
[Authorize]
public class SharedWithMeController : Controller
{
    private readonly IUnitOfWork _uow;

    public SharedWithMeController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index(string? tab = null)
    {
        var userId = User.GetUserId() ?? 0;
        var now = DateTime.UtcNow;

        // Silinmiş dosyaların izinleri global filtre sayesinde otomatik elenir.
        var received = await _uow.Permissions.Query().AsNoTracking()
            .Where(p => p.SharedWithUserId == userId && (p.ExpiresAt == null || p.ExpiresAt > now))
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new SharedWithMeItemViewModel
            {
                FileId = p.StoredFileId,
                FileName = p.StoredFile.OriginalName,
                ContentType = p.StoredFile.ContentType,
                SizeBytes = p.StoredFile.SizeBytes,
                OwnerName = p.StoredFile.Owner.FullName,
                AccessLevel = p.AccessLevel,
                ExpiresAt = p.ExpiresAt,
                SharedAt = p.CreatedAt
            })
            .ToListAsync();

        var sent = await _uow.Permissions.Query().AsNoTracking()
            .Where(p => p.StoredFile.OwnerId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new SharedByMeItemViewModel
            {
                PermissionId = p.Id,
                FileId = p.StoredFileId,
                FileName = p.StoredFile.OriginalName,
                ContentType = p.StoredFile.ContentType,
                SizeBytes = p.StoredFile.SizeBytes,
                SharedWithName = p.SharedWithUser.FullName,
                SharedWithEmail = p.SharedWithUser.Email ?? string.Empty,
                AccessLevel = p.AccessLevel,
                ExpiresAt = p.ExpiresAt,
                SharedAt = p.CreatedAt
            })
            .ToListAsync();

        var model = new SharedPortalViewModel
        {
            ActiveTab = string.Equals(tab, "sent", StringComparison.OrdinalIgnoreCase) ? "sent" : "received",
            SharedWithMe = received,
            SharedByMe = sent
        };

        return View(model);
    }
}

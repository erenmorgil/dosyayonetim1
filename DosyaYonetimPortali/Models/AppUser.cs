using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DosyaYonetimPortali.Models;

/// <summary>
/// Portal üyesi (ASP.NET Core Identity). Kimlik, e-posta, şifre özeti, kilitleme ve
/// güvenlik damgası (SecurityStamp) alanları IdentityUser&lt;int&gt; sınıfından gelir.
/// </summary>
public class AppUser : IdentityUser<int>
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Pasif hesap giriş yapamaz. Kullanıcılar silinmez, pasife alınır (kayıtların bütünlüğü için).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Kullanıcıya ayrılan depolama kotası (bayt). Varsayılan 1 GB.</summary>
    public long StorageQuotaBytes { get; set; } = 1L * 1024 * 1024 * 1024;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; set; }

    public ICollection<Folder> Folders { get; set; } = new List<Folder>();
    public ICollection<StoredFile> Files { get; set; } = new List<StoredFile>();
    public ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();
}

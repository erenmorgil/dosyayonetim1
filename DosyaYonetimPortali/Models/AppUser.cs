using System.ComponentModel.DataAnnotations;

namespace DosyaYonetimPortali.Models;

/// <summary>Portal üyesi (üyelik sistemi). Şifre yalnızca özet (hash) olarak saklanır.</summary>
public class AppUser : BaseEntity
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string PasswordHash { get; set; } = string.Empty;

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    /// <summary>Pasif hesap giriş yapamaz. Kullanıcılar silinmez, pasife alınır (kayıtların bütünlüğü için).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Kullanıcıya ayrılan depolama kotası (bayt). Varsayılan 1 GB.</summary>
    public long StorageQuotaBytes { get; set; } = 1L * 1024 * 1024 * 1024;

    public DateTime? LastLoginAt { get; set; }

    public ICollection<Folder> Folders { get; set; } = new List<Folder>();
    public ICollection<StoredFile> Files { get; set; } = new List<StoredFile>();
    public ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();
}

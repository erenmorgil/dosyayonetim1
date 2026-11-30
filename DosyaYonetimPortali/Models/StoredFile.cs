using System.ComponentModel.DataAnnotations;

namespace DosyaYonetimPortali.Models;

/// <summary>
/// Yüklenen dosyanın veritabanındaki kaydı. Dosyanın kendisi diskte durur;
/// burada yalnızca bilgileri (ad, boyut, sahip, klasör...) tutulur.
/// </summary>
public class StoredFile : BaseEntity
{
    /// <summary>Kullanıcının gördüğü ad (örn. "Rapor.pdf").</summary>
    [Required, StringLength(255)]
    public string OriginalName { get; set; } = string.Empty;

    /// <summary>Diskteki benzersiz ad (Guid tabanlı). Aynı adlı dosyalar çakışmasın, ad tahmin edilemesin diye.</summary>
    [Required, StringLength(100)]
    public string StoredName { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string ContentType { get; set; } = "application/octet-stream";

    public long SizeBytes { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public int OwnerId { get; set; }
    public AppUser Owner { get; set; } = null!;

    public int? FolderId { get; set; }
    public Folder? Folder { get; set; }

    public int? CategoryId { get; set; }
    public FileCategory? Category { get; set; }

    public int DownloadCount { get; set; }

    /// <summary>Çöp kutusu (soft delete).</summary>
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<FilePermission> Permissions { get; set; } = new List<FilePermission>();
}

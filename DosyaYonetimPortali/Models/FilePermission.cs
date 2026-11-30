using System.ComponentModel.DataAnnotations;

namespace DosyaYonetimPortali.Models;

public enum AccessLevel
{
    [Display(Name = "Yalnızca görüntüleme")] View = 1,
    [Display(Name = "Görüntüleme ve indirme")] Download = 2
}

/// <summary>Bir dosyanın başka bir üyeyle paylaşılması (kim, hangi dosyaya, hangi yetkiyle).</summary>
public class FilePermission : BaseEntity
{
    public int StoredFileId { get; set; }
    public StoredFile StoredFile { get; set; } = null!;

    public int SharedWithUserId { get; set; }
    public AppUser SharedWithUser { get; set; } = null!;

    public AccessLevel AccessLevel { get; set; } = AccessLevel.View;

    /// <summary>Boşsa paylaşım süresizdir.</summary>
    public DateTime? ExpiresAt { get; set; }
}

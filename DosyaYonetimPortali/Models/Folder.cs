using System.ComponentModel.DataAnnotations;

namespace DosyaYonetimPortali.Models;

/// <summary>Kullanıcının klasörü. ParentFolderId ile iç içe klasör yapısı kurulur.</summary>
public class Folder : BaseEntity
{
    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    public int? ParentFolderId { get; set; }
    public Folder? ParentFolder { get; set; }
    public ICollection<Folder> SubFolders { get; set; } = new List<Folder>();

    public int OwnerId { get; set; }
    public AppUser Owner { get; set; } = null!;

    /// <summary>Çöp kutusu (soft delete): kayıt silinmez, işaretlenir.</summary>
    public bool IsDeleted { get; set; }

    public ICollection<StoredFile> Files { get; set; } = new List<StoredFile>();
}

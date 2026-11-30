using System.ComponentModel.DataAnnotations;

namespace DosyaYonetimPortali.Models;

/// <summary>Dosya kategorisi (Belgeler, Görseller...). Yönetici panelinden yönetilir.</summary>
public class FileCategory : BaseEntity
{
    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    public ICollection<StoredFile> Files { get; set; } = new List<StoredFile>();
}

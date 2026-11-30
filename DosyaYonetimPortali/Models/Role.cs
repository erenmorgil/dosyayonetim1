using System.ComponentModel.DataAnnotations;

namespace DosyaYonetimPortali.Models;

/// <summary>Yetkilendirme rolü: Admin, User.</summary>
public class Role : BaseEntity
{
    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
}

using System.ComponentModel.DataAnnotations;

namespace DosyaYonetimPortali.Models;

/// <summary>Etkinlik günlüğü: kim, ne zaman, hangi işlemi yaptı.</summary>
public class ActivityLog : BaseEntity
{
    public int? UserId { get; set; }
    public AppUser? User { get; set; }

    /// <summary>İşlem kodu: Login, Logout, Register, Upload, Download, Delete ...</summary>
    [Required, StringLength(50)]
    public string Action { get; set; } = string.Empty;

    [StringLength(50)]
    public string? EntityName { get; set; }
    public int? EntityId { get; set; }

    [StringLength(500)]
    public string? Details { get; set; }

    [StringLength(45)]
    public string? IpAddress { get; set; }
}

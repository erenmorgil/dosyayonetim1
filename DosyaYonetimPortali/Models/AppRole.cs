using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DosyaYonetimPortali.Models;

/// <summary>ASP.NET Core Identity yetki rolü (Admin, User ve yöneticinin eklediği özel roller).</summary>
public class AppRole : IdentityRole<int>
{
    public AppRole() { }

    public AppRole(string roleName, string? description = null) : base(roleName)
    {
        Description = description;
    }

    [StringLength(200)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

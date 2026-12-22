using System.ComponentModel.DataAnnotations;
using DosyaYonetimPortali.Helpers;

namespace DosyaYonetimPortali.ViewModels;

public class RoleListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public int UserCount { get; set; }

    public string DisplayName => RoleNames.Display(Name);
    public bool IsSystemRole => RoleNames.IsSystemRole(Name);
}

public class RoleFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Rol adı")]
    [Required(ErrorMessage = "Rol adı zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Rol adı 2 ile 50 karakter arasında olmalıdır.")]
    [RegularExpression(@"^[A-Za-zÇĞİÖŞÜçğıöşü0-9_-]+$", ErrorMessage = "Rol adı yalnızca harf, rakam, tire (-) ve alt çizgi (_) içerebilir.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Açıklama")]
    [StringLength(200, ErrorMessage = "Açıklama en fazla 200 karakter olabilir.")]
    public string? Description { get; set; }

    public bool IsSystemRole { get; set; }
}

public class RoleUserAssignmentItem
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsAssigned { get; set; }
}

public class RoleUsersViewModel
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? RoleDescription { get; set; }
    public bool IsSystemRole => RoleNames.IsSystemRole(RoleName);
    public string RoleDisplayName => RoleNames.Display(RoleName);

    public List<RoleUserAssignmentItem> Users { get; set; } = new();
}

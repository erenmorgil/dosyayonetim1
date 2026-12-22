using System.ComponentModel.DataAnnotations;
using DosyaYonetimPortali.Helpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DosyaYonetimPortali.ViewModels;

public class RoleOptionViewModel
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName => RoleNames.Display(Name);
    public string? Description { get; set; }
}

public class UserListItemViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public int FileCount { get; set; }
    public long UsedBytes { get; set; }
    public long QuotaBytes { get; set; }

    public int UsagePercent => QuotaBytes <= 0 ? 0 : (int)Math.Min(100, UsedBytes * 100 / QuotaBytes);
}

public class UserListViewModel
{
    public PagedResult<UserListItemViewModel> Result { get; set; } = new();
    public string? Query { get; set; }
    public int? RoleId { get; set; }
    public string? Status { get; set; }
    public List<SelectListItem> Roles { get; set; } = new();
}

/// <summary>Yönetici panelinde kullanıcı ekleme ve düzenleme formu (çoklu Identity rol seçimi destekler).</summary>
public class UserFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Ad soyad")]
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3 ile 100 karakter arasında olmalıdır.")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(150, ErrorMessage = "E-posta en fazla 150 karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    // Ekleme sırasında zorunluluğu controller kontrol eder; düzenlemede boş bırakılırsa şifre değişmez.
    [Display(Name = "Şifre")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Şifre en az bir harf ve bir rakam içermelidir.")]
    public string? Password { get; set; }

    [Display(Name = "Roller")]
    public List<string> SelectedRoles { get; set; } = new();

    [Display(Name = "Hesap aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Depolama kotası (MB)")]
    [Range(1, 1048576, ErrorMessage = "Kota 1 ile 1.048.576 MB arasında olmalıdır.")]
    public int QuotaMb { get; set; } = 1024;

    public List<RoleOptionViewModel> AvailableRoles { get; set; } = new();
}

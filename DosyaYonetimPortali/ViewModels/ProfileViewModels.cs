using System.ComponentModel.DataAnnotations;
using DosyaYonetimPortali.Helpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DosyaYonetimPortali.ViewModels;

public class ProfileViewModel
{
    [Display(Name = "Ad soyad")]
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3 ile 100 karakter arasında olmalıdır.")]
    public string FullName { get; set; } = string.Empty;

    // Aşağıdakiler yalnızca gösterim içindir (formdan gelmez).
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public long UsedBytes { get; set; }
    public long QuotaBytes { get; set; }
    public int FileCount { get; set; }
    public int FolderCount { get; set; }
    public int SharedByMeCount { get; set; }
    public int SharedWithMeCount { get; set; }
    public List<CategoryStatViewModel> CategoryStats { get; set; } = new();

    public int UsagePercent => QuotaBytes <= 0 ? 0 : (int)Math.Min(100, UsedBytes * 100 / QuotaBytes);
}

public class ChangePasswordViewModel
{
    [Display(Name = "Mevcut şifre")]
    [Required(ErrorMessage = "Mevcut şifrenizi girin.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Display(Name = "Yeni şifre")]
    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Şifre en az bir harf ve bir rakam içermelidir.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Display(Name = "Yeni şifre (tekrar)")]
    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class UserActivityViewModel
{
    public PagedResult<ActivityLogItemViewModel> Result { get; set; } = new();
    public string? Query { get; set; }
    public string? ActionType { get; set; }
    public List<SelectListItem> ActionTypes { get; set; } = new();
}

using System.ComponentModel.DataAnnotations;
using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DosyaYonetimPortali.ViewModels;

// =============== Üye tarafı: Ana Sayfa Özeti ===============

public class UserHomeDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public int TotalFiles { get; set; }
    public int TotalFolders { get; set; }
    public int TrashCount { get; set; }
    public int SharedWithMeCount { get; set; }
    public int SharedByMeCount { get; set; }
    public long UsedBytes { get; set; }
    public long QuotaBytes { get; set; }

    public int UsagePercent => QuotaBytes <= 0 ? 0 : (int)Math.Min(100, UsedBytes * 100 / QuotaBytes);

    public List<FileItemViewModel> RecentFiles { get; set; } = new();
    public List<ActivityLogItemViewModel> RecentActivities { get; set; } = new();
    public List<CategoryStatViewModel> CategoryStats { get; set; } = new();
}

// =============== Üye tarafı: Dosyalarım ===============

public class BreadcrumbItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class FolderItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int FileCount { get; set; }
    public int SubFolderCount { get; set; }
}

public class FileItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public int? FolderId { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ShareCount { get; set; }
    public int DownloadCount { get; set; }

    public bool CanPreview => FileIconHelper.IsPreviewable(ContentType);
}

public class MyFilesViewModel
{
    public int? CurrentFolderId { get; set; }
    public string? CurrentFolderName { get; set; }
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? Sort { get; set; }

    public List<BreadcrumbItem> Breadcrumb { get; set; } = new();
    public List<FolderItemViewModel> Folders { get; set; } = new();
    public List<FileItemViewModel> Files { get; set; } = new();
    public List<SelectListItem> Categories { get; set; } = new();
    public List<SelectListItem> AllFolders { get; set; } = new();

    public long UsedBytes { get; set; }
    public long QuotaBytes { get; set; }
    public long MaxFileSizeBytes { get; set; }

    public int UsagePercent => QuotaBytes <= 0 ? 0 : (int)Math.Min(100, UsedBytes * 100 / QuotaBytes);
}

public class UserFileDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string? Description { get; set; }
    public int? FolderId { get; set; }
    public string FolderPath { get; set; } = "Ana dizin";
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public DateTime CreatedAt { get; set; }
    public int DownloadCount { get; set; }

    public bool CanPreview => FileIconHelper.IsPreviewable(ContentType);

    public List<ShareItemViewModel> Shares { get; set; } = new();
    public List<SelectListItem> Categories { get; set; } = new();
    public List<SelectListItem> AllFolders { get; set; } = new();
}

public class TrashItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime? DeletedAt { get; set; }
}

// =============== Paylaşım ===============

public class ShareItemViewModel
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public AccessLevel AccessLevel { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime SharedAt { get; set; }
}

public class ShareViewModel
{
    public int FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    [Display(Name = "Paylaşılacak üyenin e-postası")]
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Yetki")]
    public AccessLevel AccessLevel { get; set; } = AccessLevel.View;

    [Display(Name = "Bitiş tarihi (isteğe bağlı)")]
    [DataType(DataType.Date)]
    public DateTime? ExpiresOn { get; set; }

    public List<ShareItemViewModel> Shares { get; set; } = new();
}

public class SharedWithMeItemViewModel
{
    public int FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public AccessLevel AccessLevel { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime SharedAt { get; set; }

    public bool CanPreview => FileIconHelper.IsPreviewable(ContentType);
}

public class SharedByMeItemViewModel
{
    public int PermissionId { get; set; }
    public int FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string SharedWithName { get; set; } = string.Empty;
    public string SharedWithEmail { get; set; } = string.Empty;
    public AccessLevel AccessLevel { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime SharedAt { get; set; }
    public bool IsExpired => ExpiresAt.HasValue && ExpiresAt.Value <= DateTime.UtcNow;
}

public class SharedPortalViewModel
{
    public string ActiveTab { get; set; } = "received";
    public List<SharedWithMeItemViewModel> SharedWithMe { get; set; } = new();
    public List<SharedByMeItemViewModel> SharedByMe { get; set; } = new();
}

// =============== Yönetici tarafı: Dosyalar ===============

public class AdminFileListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string? CategoryName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public int DownloadCount { get; set; }
    public bool IsDeleted { get; set; }
}

public class AdminFileListViewModel
{
    public PagedResult<AdminFileListItemViewModel> Result { get; set; } = new();
    public string? Query { get; set; }
    public int? CategoryId { get; set; }
    public string? Status { get; set; }
    public List<SelectListItem> Categories { get; set; } = new();
}

public class AdminFileDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StoredName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string? Description { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? FolderName { get; set; }
    public DateTime CreatedAt { get; set; }
    public int DownloadCount { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public List<ShareItemViewModel> Shares { get; set; } = new();
    public List<SelectListItem> Categories { get; set; } = new();
}

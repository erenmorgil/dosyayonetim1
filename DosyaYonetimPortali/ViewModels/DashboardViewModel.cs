namespace DosyaYonetimPortali.ViewModels;

/// <summary>Yönetim paneli ana sayfasındaki özet bilgiler.</summary>
public class DashboardViewModel
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int TotalFiles { get; set; }
    public long TotalSizeBytes { get; set; }
    public int TotalCategories { get; set; }
    public int TotalRoles { get; set; }
    public int TodayUploads { get; set; }
    public int OnlineAdminsCount { get; set; }

    public List<ActivityLogItemViewModel> RecentActivities { get; set; } = new();
    public List<CategoryStatViewModel> CategoryStats { get; set; } = new();
}

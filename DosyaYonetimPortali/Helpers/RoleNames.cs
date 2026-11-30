namespace DosyaYonetimPortali.Helpers;

/// <summary>
/// Rol adları tek yerde tutulur; [Authorize(Roles = ...)] ve seed verisi aynı sabitleri kullanır.
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string User = "User";

    /// <summary>Ekranda gösterilecek Türkçe ad.</summary>
    public static string Display(string roleName) => roleName switch
    {
        Admin => "Yönetici",
        User => "Üye",
        _ => roleName
    };
}

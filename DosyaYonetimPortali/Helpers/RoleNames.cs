namespace DosyaYonetimPortali.Helpers;

/// <summary>
/// Sistem rol adları tek yerde tutulur; [Authorize(Roles = ...)] ve başlangıç verisi aynı sabitleri kullanır.
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string User = "User";

    /// <summary>Silinemeyen ve adı değiştirilemeyen yerleşik sistem rolleri.</summary>
    public static bool IsSystemRole(string? roleName)
        => string.Equals(roleName, Admin, StringComparison.OrdinalIgnoreCase)
           || string.Equals(roleName, User, StringComparison.OrdinalIgnoreCase);

    /// <summary>Ekranda gösterilecek Türkçe ad.</summary>
    public static string Display(string? roleName) => roleName switch
    {
        Admin => "Yönetici",
        User => "Üye",
        null or "" => "-",
        _ => roleName
    };
}

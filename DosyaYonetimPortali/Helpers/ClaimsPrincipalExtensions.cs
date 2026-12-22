using System.Security.Claims;

namespace DosyaYonetimPortali.Helpers;

public static class AppClaimTypes
{
    public const string FullName = "FullName";
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>Oturum çerezindeki NameIdentifier talebinden kullanıcı Id'sini okur.</summary>
    public static int? GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) ? id : null;
    }

    /// <summary>Kullanıcının tam adını döner; yoksa Identity kullanıcı adına (e-posta) düşer.</summary>
    public static string GetFullName(this ClaimsPrincipal principal)
    {
        var fullName = principal.FindFirst(AppClaimTypes.FullName)?.Value;
        if (!string.IsNullOrWhiteSpace(fullName))
            return fullName;

        return principal.Identity?.Name ?? "Kullanıcı";
    }

    /// <summary>Profil simgesi (avatar) için ad soyadın baş harflerini üretir (örn. "SY").</summary>
    public static string GetInitials(this ClaimsPrincipal principal)
    {
        var name = principal.GetFullName().Trim();
        if (string.IsNullOrEmpty(name))
            return "?";

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
            return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();

        return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
    }
}

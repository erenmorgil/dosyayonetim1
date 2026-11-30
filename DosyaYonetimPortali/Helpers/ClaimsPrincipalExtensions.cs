using System.Security.Claims;

namespace DosyaYonetimPortali.Helpers;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Oturum çerezindeki NameIdentifier talebinden kullanıcı Id'sini okur.</summary>
    public static int? GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) ? id : null;
    }
}

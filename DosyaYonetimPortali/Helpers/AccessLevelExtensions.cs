using DosyaYonetimPortali.Models;

namespace DosyaYonetimPortali.Helpers;

public static class AccessLevelExtensions
{
    public static string ToText(this AccessLevel level) => level switch
    {
        AccessLevel.Download => "Görüntüleme ve indirme",
        _ => "Yalnızca görüntüleme"
    };
}

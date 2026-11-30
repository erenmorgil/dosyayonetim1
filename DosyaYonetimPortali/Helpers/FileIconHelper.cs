namespace DosyaYonetimPortali.Helpers;

public static class FileIconHelper
{
    /// <summary>Dosya türüne uygun Bootstrap Icons sınıfı.</summary>
    public static string GetIcon(string? contentType)
    {
        var type = (contentType ?? string.Empty).ToLowerInvariant();

        if (type.StartsWith("image/", StringComparison.Ordinal)) return "bi-file-earmark-image";
        if (type.StartsWith("video/", StringComparison.Ordinal)) return "bi-file-earmark-play";
        if (type.StartsWith("audio/", StringComparison.Ordinal)) return "bi-file-earmark-music";
        if (type == "application/pdf") return "bi-file-earmark-pdf";
        if (type.Contains("wordprocessingml") || type == "application/msword") return "bi-file-earmark-word";
        if (type.Contains("spreadsheetml") || type == "application/vnd.ms-excel") return "bi-file-earmark-excel";
        if (type.Contains("presentationml") || type == "application/vnd.ms-powerpoint") return "bi-file-earmark-slides";
        if (type.Contains("zip") || type.Contains("rar") || type.Contains("compressed") || type.Contains("7z")) return "bi-file-earmark-zip";
        if (type.StartsWith("text/", StringComparison.Ordinal)) return "bi-file-earmark-text";

        return "bi-file-earmark";
    }

    /// <summary>
    /// Tarayıcıda güvenle gösterilebilen türler. SVG ve HTML betik çalıştırabildiği için
    /// (aynı siteden sunulduğunda XSS riski) önizleme dışında bırakılır.
    /// </summary>
    public static bool IsPreviewable(string? contentType)
    {
        var type = (contentType ?? string.Empty).ToLowerInvariant();

        if (type == "image/svg+xml") return false;

        return type.StartsWith("image/", StringComparison.Ordinal)
               || type == "application/pdf"
               || type == "text/plain";
    }
}

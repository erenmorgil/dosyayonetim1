namespace DosyaYonetimPortali.Helpers;

public static class FileSizeHelper
{
    private static readonly string[] Units = { "B", "KB", "MB", "GB", "TB" };

    /// <summary>1536 → "1,5 KB" (Türkçe kültürde ondalık ayracı virgüldür).</summary>
    public static string ToReadable(long bytes)
    {
        double size = bytes;
        var unit = 0;

        while (size >= 1024 && unit < Units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return unit == 0 ? $"{bytes} B" : $"{size:0.#} {Units[unit]}";
    }
}

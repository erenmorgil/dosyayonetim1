using Microsoft.AspNetCore.StaticFiles;

namespace DosyaYonetimPortali.Services;

/// <summary>Dosyaların diskte saklanması. Veritabanında yalnızca dosya bilgisi tutulur.</summary>
public interface IFileStorageService
{
    long MaxFileSizeBytes { get; }
    bool IsBlockedExtension(string fileName);
    string GetContentType(string fileName);

    /// <summary>Dosyayı diske yazar ve diskteki benzersiz adı döndürür.</summary>
    Task<string> SaveAsync(IFormFile file);

    FileStream? OpenRead(string storedName);
    void Delete(string storedName);
}

public class FileStorageService : IFileStorageService
{
    // Çalıştırılabilir dosya ve betik türleri yüklenemez.
    private static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".dll", ".bat", ".cmd", ".com", ".msi", ".scr", ".ps1", ".vbs"
    };

    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    private readonly string _root;

    public FileStorageService(IConfiguration config, IWebHostEnvironment env)
    {
        var configured = config["FileStorage:RootPath"];
        if (string.IsNullOrWhiteSpace(configured))
            configured = "UploadedFiles";

        // wwwroot'un DIŞINDA tutulur: dosyalara yalnızca yetki kontrolü yapan controller üzerinden erişilir.
        _root = Path.IsPathRooted(configured) ? configured : Path.Combine(env.ContentRootPath, configured);
        Directory.CreateDirectory(_root);

        var limitMb = long.TryParse(config["FileStorage:MaxFileSizeMB"], out var mb) && mb > 0 ? mb : 25;
        MaxFileSizeBytes = limitMb * 1024 * 1024;
    }

    public long MaxFileSizeBytes { get; }

    public bool IsBlockedExtension(string fileName)
        => BlockedExtensions.Contains(Path.GetExtension(fileName.TrimEnd(' ', '.')));

    /// <summary>İçerik türü istemciye güvenilmeden, dosya uzantısından belirlenir.</summary>
    public string GetContentType(string fileName)
        => ContentTypes.TryGetContentType(fileName, out var contentType) ? contentType : "application/octet-stream";

    public async Task<string> SaveAsync(IFormFile file)
    {
        // Diskteki ad kullanıcıdan gelmez: Guid + temizlenmiş uzantı (yol ve ":" gibi karakterlerle oynama engellenir).
        var storedName = Guid.NewGuid().ToString("N") + SafeExtension(file.FileName);
        var fullPath = Path.Combine(_root, storedName);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await file.CopyToAsync(stream);

        return storedName;
    }

    public FileStream? OpenRead(string storedName)
    {
        var fullPath = Path.Combine(_root, Path.GetFileName(storedName));

        return File.Exists(fullPath)
            ? new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
    }

    public void Delete(string storedName)
    {
        var fullPath = Path.Combine(_root, Path.GetFileName(storedName));

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    private static string SafeExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName);

        if (string.IsNullOrEmpty(extension) || extension.Length > 11)
            return string.Empty;

        return extension.Skip(1).All(char.IsAsciiLetterOrDigit) ? extension.ToLowerInvariant() : string.Empty;
    }
}

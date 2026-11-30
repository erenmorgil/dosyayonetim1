using System.Security.Cryptography;

namespace DosyaYonetimPortali.Helpers;

/// <summary>
/// Şifreleri PBKDF2 (SHA-256) ile özetler. Veritabanında düz metin şifre ASLA saklanmaz.
/// Saklanan biçim: iterasyon.tuz.özet (Base64).
/// </summary>
public static class PasswordHelper
{
    private const int SaltSize = 16;       // 128 bit rastgele tuz
    private const int KeySize = 32;        // 256 bit özet
    private const int Iterations = 120_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public static bool Verify(string password, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
            return false;

        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var expected = Convert.FromBase64String(parts[2]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

            // Sabit zamanlı karşılaştırma (zamanlama saldırılarına karşı)
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

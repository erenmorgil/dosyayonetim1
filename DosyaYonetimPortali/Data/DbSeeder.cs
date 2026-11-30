using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;

namespace DosyaYonetimPortali.Data;

/// <summary>İlk çalıştırmada gerekli başlangıç verisini ekler (roller, yönetici hesabı, kategoriler).</summary>
public static class DbSeeder
{
    public static void Seed(AppDbContext db, IConfiguration config, bool seedDemoData)
    {
        // 1) Roller
        if (!db.Roles.Any())
        {
            db.Roles.AddRange(
                new Role { Name = RoleNames.Admin, Description = "Sistemin tamamını yönetir." },
                new Role { Name = RoleNames.User, Description = "Standart üye." });
            db.SaveChanges();
        }

        // 2) İlk yönetici hesabı (e-posta ve şifre appsettings.json > Seed bölümünden okunur)
        var adminEmail = (config["Seed:AdminEmail"] ?? "admin@portal.local").Trim().ToLowerInvariant();

        if (!db.Users.Any(u => u.Email == adminEmail))
        {
            var adminRole = db.Roles.First(r => r.Name == RoleNames.Admin);

            db.Users.Add(new AppUser
            {
                FullName = "Sistem Yöneticisi",
                Email = adminEmail,
                PasswordHash = PasswordHelper.Hash(config["Seed:AdminPassword"] ?? "Admin123!"),
                RoleId = adminRole.Id,
                StorageQuotaBytes = 10L * 1024 * 1024 * 1024
            });
            db.SaveChanges();
        }

        // 3) Varsayılan dosya kategorileri
        if (!db.Categories.Any())
        {
            db.Categories.AddRange(
                new FileCategory { Name = "Belgeler", Description = "PDF, Word ve metin dosyaları" },
                new FileCategory { Name = "Görseller", Description = "Fotoğraf ve çizimler" },
                new FileCategory { Name = "Videolar", Description = "Video kayıtları" },
                new FileCategory { Name = "Ses kayıtları", Description = "Müzik ve ses dosyaları" },
                new FileCategory { Name = "Arşivler", Description = "ZIP, RAR ve benzeri sıkıştırılmış dosyalar" },
                new FileCategory { Name = "Diğer", Description = "Başka bir kategoriye girmeyen dosyalar" });
            db.SaveChanges();
        }

        // 4) Yalnızca geliştirme ortamında: paylaşımı denemek için örnek üye
        if (seedDemoData && !db.Users.Any(u => u.Email == "demo@portal.local"))
        {
            var userRole = db.Roles.First(r => r.Name == RoleNames.User);

            db.Users.Add(new AppUser
            {
                FullName = "Demo Kullanıcı",
                Email = "demo@portal.local",
                PasswordHash = PasswordHelper.Hash("Demo1234!"),
                RoleId = userRole.Id
            });
            db.SaveChanges();
        }
    }
}

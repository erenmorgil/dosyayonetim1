using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using Microsoft.AspNetCore.Identity;

namespace DosyaYonetimPortali.Data;

/// <summary>
/// İlk çalıştırmada ASP.NET Core Identity rollerini, başlangıç yönetici hesabını ve
/// varsayılan dosya kategorilerini oluşturur.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, bool seedDemoData)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<AppRole>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();

        // 1) Yerleşik sistem rolleri
        await EnsureRoleAsync(roleManager, RoleNames.Admin, "Sistemin tamamını, kullanıcıları ve yetkileri yönetir.");
        await EnsureRoleAsync(roleManager, RoleNames.User, "Dosya yükleme, klasörleme ve paylaşım yapabilen standart üye.");

        // 2) İlk yönetici hesabı (e-posta ve şifre appsettings.json > Seed bölümünden okunur)
        var adminEmail = (config["Seed:AdminEmail"] ?? "admin@portal.local").Trim().ToLowerInvariant();
        var adminPassword = config["Seed:AdminPassword"] ?? "Admin123!";

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new AppUser
            {
                FullName = "Sistem Yöneticisi",
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                IsActive = true,
                StorageQuotaBytes = 10L * 1024 * 1024 * 1024
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException("Başlangıç yönetici hesabı oluşturulamadı: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(admin, RoleNames.Admin))
            await userManager.AddToRoleAsync(admin, RoleNames.Admin);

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
            await db.SaveChangesAsync();
        }

        // 4) Yalnızca geliştirme ortamında: paylaşımı denemek için örnek üye
        if (seedDemoData)
        {
            const string demoEmail = "demo@portal.local";
            var demo = await userManager.FindByEmailAsync(demoEmail);
            if (demo is null)
            {
                demo = new AppUser
                {
                    FullName = "Demo Kullanıcı",
                    UserName = demoEmail,
                    Email = demoEmail,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(demo, "Demo1234!");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(demo, RoleNames.User);
            }
        }
    }

    private static async Task EnsureRoleAsync(RoleManager<AppRole> roleManager, string name, string description)
    {
        if (!await roleManager.RoleExistsAsync(name))
        {
            var result = await roleManager.CreateAsync(new AppRole(name, description));
            if (!result.Succeeded)
                throw new InvalidOperationException($"'{name}' rolü oluşturulamadı: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}

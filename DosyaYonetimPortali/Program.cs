using System.Globalization;
using System.Security.Claims;
using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Mapping;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Servisler ----------

// MVC. Zorunlu alanları [Required] ile kendimiz belirtiyoruz (varsayılan İngilizce hata mesajları çıkmasın).
builder.Services.AddControllersWithViews(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

// SQL Server + Entity Framework Core (Code-First). Bağlantı dizesi appsettings.json içindedir.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repository + Unit of Work: controller'lar yalnızca IUnitOfWork'e bağımlıdır.
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// AutoMapper: Model → ViewModel kopyalama kuralları Mapping/MappingProfile.cs içindedir.
builder.Services.AddAutoMapper(typeof(MappingProfile));

// Uygulama servisleri
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IActivityLogger, ActivityLogger>();       // etkinlik günlüğü
builder.Services.AddScoped<IFileAccessService, FileAccessService>(); // dosya erişim yetkisi (sahip / paylaşım)
builder.Services.AddSingleton<IFileStorageService, FileStorageService>(); // dosyaların diske yazılması

// Cookie tabanlı kimlik doğrulama
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "DosyaPortali.Auth";
        options.Cookie.HttpOnly = true;                       // JavaScript çereze erişemez
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Account/Login";                 // giriş yapmamış kullanıcı buraya yönlenir
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";   // rolü uymayan kullanıcı buraya yönlenir
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // Her istekte çerezdeki bilgi veritabanıyla karşılaştırılır:
        // hesap pasife alınmışsa ya da rolü değişmişse oturum kapanır ve kullanıcı yeniden giriş yapar.
        options.Events.OnValidatePrincipal = async context =>
        {
            var valid = false;

            if (context.Principal?.GetUserId() is int userId)
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

                var roleName = await db.Users.AsNoTracking()
                    .Where(u => u.Id == userId && u.IsActive)
                    .Select(u => u.Role.Name)
                    .FirstOrDefaultAsync();

                valid = roleName is not null && roleName == context.Principal.FindFirst(ClaimTypes.Role)?.Value;
            }

            if (!valid)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Geliştirmede eşlemesi unutulmuş bir alan varsa uygulama açılırken hata verir
if (app.Environment.IsDevelopment())
    app.Services.GetRequiredService<AutoMapper.IMapper>().ConfigurationProvider.AssertConfigurationIsValid();

// ---------- Veritabanı: bekleyen migration'ları uygula + başlangıç verisini ekle ----------
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();
        DbSeeder.Seed(db, app.Configuration, app.Environment.IsDevelopment());
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Veritabanı hazırlanamadı. 'Add-Migration InitialCreate' ve 'Update-Database' komutlarını çalıştırdınız mı?");
    }
}

// ---------- HTTP işlem hattı (sıra önemlidir) ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404 gibi gövdesiz durum kodlarında özel sayfa göster (orijinal durum kodu korunur)
app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

// Tarih ve sayı biçimleri Türkçe (1,5 MB / 28.11.2026)
var trTR = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trTR),
    SupportedCultures = new List<CultureInfo> { trTR },
    SupportedUICultures = new List<CultureInfo> { trTR }
});

app.UseRouting();
app.UseAuthentication();   // "Kimsin?"  (çerezi okur)
app.UseAuthorization();    // "Bu sayfaya girebilir misin?"  (rol kontrolü)

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

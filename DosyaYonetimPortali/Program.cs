using System.Globalization;
using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Hubs;
using DosyaYonetimPortali.Identity;
using DosyaYonetimPortali.Mapping;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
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

// ASP.NET Core Identity (Üyelik, Şifre Politikası, Kilitleme, Rol Yönetimi)
builder.Services
    .AddIdentity<AppUser, AppRole>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);

        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>()
    .AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>();

// Güvenlik damgası (rol veya durum değiştiğinde oturumun yenilenmesi / sonlandırılması)
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromSeconds(15);
});

// Identity oturum çerezi ayarları
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "DosyaPortali.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;

    // Standart SecurityStamp denetimine ek olarak hesabın aktifliğini (IsActive) doğrular:
    // pasife alınan kullanıcı bir sonraki istekte otomatik olarak oturumdan çıkarılır.
    var originalValidate = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async context =>
    {
        if (originalValidate is not null)
            await originalValidate(context);

        if (context.Principal is null)
            return;

        var userId = context.Principal.GetUserId();
        if (userId is int id)
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var isActive = await db.Users.AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => u.IsActive)
                .FirstOrDefaultAsync();

            if (!isActive)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            }
        }
    };
});

builder.Services.AddAuthorization();

// SignalR (Yönetici paneli gerçek zamanlı bildirim ve canlı istatistikler)
builder.Services.AddSignalR();

// Repository + Unit of Work
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// AutoMapper: Model → ViewModel eşleme kuralları Mapping/MappingProfile.cs içindedir.
builder.Services.AddAutoMapper(typeof(MappingProfile));

// Uygulama ve SignalR servisleri
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IOnlineAdminTracker, OnlineAdminTracker>();
builder.Services.AddScoped<IAdminStatsService, AdminStatsService>();
builder.Services.AddScoped<IAdminRealtimeNotifier, AdminRealtimeNotifier>();
builder.Services.AddScoped<IActivityLogger, ActivityLogger>();
builder.Services.AddScoped<IFileAccessService, FileAccessService>();
builder.Services.AddSingleton<IFileStorageService, FileStorageService>();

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
        await db.Database.MigrateAsync();
        await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration, app.Environment.IsDevelopment());
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Veritabanı hazırlanamadı. 'Update-Database' komutunu çalıştırdınız mı?");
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
app.UseAuthentication();   // "Kimsin?" (ASP.NET Core Identity çerezini okur)
app.UseAuthorization();    // "Bu sayfaya girebilir misin?" (rol kontrolü)

app.MapHub<AdminHub>("/hubs/admin");

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program { }

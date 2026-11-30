using System.Security.Claims;
using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DosyaYonetimPortali.Controllers;

/// <summary>Üyelik: kayıt, giriş, çıkış, profil ve şifre değiştirme. Oturum cookie ile tutulur.</summary>
public class AccountController : Controller
{
    private readonly IUnitOfWork _uow;
    private readonly IActivityLogger _activityLogger;

    public AccountController(IUnitOfWork uow, IActivityLogger activityLogger)
    {
        _uow = uow;
        _activityLogger = activityLogger;
    }

    // ---------------- Giriş ----------------

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // E-postalar küçük harfle saklanır. ToLowerInvariant: Türkçe kültürde "I" harfi "ı"ya dönmesin.
        var email = model.Email.Trim().ToLowerInvariant();
        var user = await _uow.Users.GetByEmailAsync(email);

        // Hangisinin yanlış olduğunu belli etmeyen tek mesaj (hesap keşfini zorlaştırır)
        if (user is null || !PasswordHelper.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız pasif durumda. Yöneticiyle iletişime geçin.");
            return View(model);
        }

        await SignInUserAsync(user, model.RememberMe);

        user.LastLoginAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
        await _activityLogger.LogAsync(ActivityActions.Login, nameof(AppUser), user.Id, "Oturum açıldı", user.Id);

        // Yalnızca site içi adreslere yönlendir (open redirect saldırısına karşı)
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        if (user.Role.Name == RoleNames.Admin)
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

        return RedirectToAction("Index", "MyFiles");
    }

    // ---------------- Kayıt ----------------

    [HttpGet, AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();

        if (await _uow.Users.EmailExistsAsync(email))
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle zaten bir hesap var.");
            return View(model);
        }

        var userRole = await _uow.Roles.FirstOrDefaultAsync(r => r.Name == RoleNames.User);
        if (userRole is null)
        {
            ModelState.AddModelError(string.Empty, "Sistem rolleri bulunamadı. Yöneticiyle iletişime geçin.");
            return View(model);
        }

        // Herkes "User" rolüyle başlar. Yönetici rolü yalnızca admin panelinden verilebilir.
        var user = new AppUser
        {
            FullName = model.FullName.Trim(),
            Email = email,
            PasswordHash = PasswordHelper.Hash(model.Password),
            RoleId = userRole.Id
        };

        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();
        await _activityLogger.LogAsync(ActivityActions.Register, nameof(AppUser), user.Id, "Yeni üyelik oluşturuldu", user.Id);

        TempData["Success"] = "Üyeliğiniz oluşturuldu. Şimdi giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Login));
    }

    // ---------------- Çıkış ----------------

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _activityLogger.LogAsync(ActivityActions.Logout, nameof(AppUser), User.GetUserId(), "Oturum kapatıldı");
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    // ---------------- Profil ----------------

    [Authorize, HttpGet]
    public async Task<IActionResult> Profile()
    {
        var model = await BuildProfileAsync();
        if (model is null)
            return NotFound();

        return View(model);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel input)
    {
        var user = await _uow.Users.GetByIdWithRoleAsync(User.GetUserId() ?? 0);
        if (user is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            // Formdan gelmeyen (salt okunur) alanları yeniden doldur
            var invalidModel = await BuildProfileAsync(input.FullName);
            return View(invalidModel);
        }

        user.FullName = input.FullName.Trim();
        await _uow.SaveChangesAsync();
        await _activityLogger.LogAsync(ActivityActions.ProfileUpdated, nameof(AppUser), user.Id, "Profil güncellendi");

        // Çerezdeki ad (claim) eski kalmasın diye oturum bilgisi yenilenir
        var current = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await SignInUserAsync(user, current.Properties?.IsPersistent ?? false);

        TempData["Success"] = "Profiliniz güncellendi.";
        return RedirectToAction(nameof(Profile));
    }

    // ---------------- Şifre değiştirme ----------------

    [Authorize, HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _uow.Users.GetByIdAsync(User.GetUserId() ?? 0);
        if (user is null)
            return NotFound();

        if (!PasswordHelper.Verify(model.CurrentPassword, user.PasswordHash))
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Mevcut şifreniz hatalı.");
            return View(model);
        }

        user.PasswordHash = PasswordHelper.Hash(model.NewPassword);
        await _uow.SaveChangesAsync();
        await _activityLogger.LogAsync(ActivityActions.PasswordChanged, nameof(AppUser), user.Id, "Şifre değiştirildi");

        TempData["Success"] = "Şifreniz değiştirildi.";
        return RedirectToAction(nameof(Profile));
    }

    // ---------------- Yardımcılar ----------------

    private async Task<ProfileViewModel?> BuildProfileAsync(string? fullName = null)
    {
        var userId = User.GetUserId() ?? 0;
        var user = await _uow.Users.GetByIdWithRoleAsync(userId);
        if (user is null)
            return null;

        return new ProfileViewModel
        {
            FullName = fullName ?? user.FullName,
            Email = user.Email,
            RoleName = user.Role.Name,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            UsedBytes = await _uow.Files.GetUsedBytesAsync(userId),
            QuotaBytes = user.StorageQuotaBytes
        };
    }

    /// <summary>Kullanıcı bilgilerini "claim" olarak şifreli oturum çerezine yazar.</summary>
    private async Task SignInUserAsync(AppUser user, bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.Name)     // [Authorize(Roles = "Admin")] bu claim'e bakar
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = rememberMe,   // "Beni hatırla" işaretliyse tarayıcı kapansa da çerez kalır
                ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : null
            });
    }
}

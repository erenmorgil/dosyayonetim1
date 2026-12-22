using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Controllers;

/// <summary>
/// ASP.NET Core Identity tabanlı üyelik işlemleri: kayıt, giriş, çıkış,
/// profil yönetimi, şifre değiştirme ve kişisel etkinlik geçmişi.
/// </summary>
public class AccountController : Controller
{
    private const int ActivityPageSize = 15;

    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IUnitOfWork _uow;
    private readonly IActivityLogger _activityLogger;

    public AccountController(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        IUnitOfWork uow,
        IActivityLogger activityLogger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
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

        var email = model.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız pasif durumda. Yöneticiyle iletişime geçin.");
            return View(model);
        }

        // Identity PasswordSignInAsync: şifre doğrulama + kilitleme (lockout) + şifreli cookie oluşturma
        var signInResult = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            isPersistent: model.RememberMe,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yaptınız. Hesabınız 5 dakika boyunca kilitlendi.");
            return View(model);
        }

        if (!signInResult.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
        await _activityLogger.LogAsync(ActivityActions.Login, nameof(AppUser), user.Id, "Oturum açıldı", user.Id);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        if (await _userManager.IsInRoleAsync(user, RoleNames.Admin))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

        return RedirectToAction("Index", "MyFiles");
    }

    // ---------------- Kayıt ----------------

    [HttpGet, AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new RegisterViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle zaten bir hesap var.");
            return View(model);
        }

        // Herkes "User" rolüyle başlar. Yönetici veya özel roller yalnızca yönetim panelinden verilebilir.
        var user = new AppUser
        {
            FullName = model.FullName.Trim(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, RoleNames.User);
        await _activityLogger.LogAsync(ActivityActions.Register, nameof(AppUser), user.Id, $"{user.FullName} ({user.Email}) kayıt oldu", user.Id);

        TempData["Success"] = "Üyeliğiniz oluşturuldu. Şimdi giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Login));
    }

    // ---------------- Çıkış ----------------

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _activityLogger.LogAsync(ActivityActions.Logout, nameof(AppUser), User.GetUserId(), "Oturum kapatıldı");
        await _signInManager.SignOutAsync();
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
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildProfileAsync(input.FullName);
            return View(invalidModel);
        }

        user.FullName = input.FullName.Trim();
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            var invalidModel = await BuildProfileAsync(input.FullName);
            return View(invalidModel);
        }

        // Çerezdeki FullName talebi güncellensin diye oturum yenilenir
        await _signInManager.RefreshSignInAsync(user);
        await _activityLogger.LogAsync(ActivityActions.ProfileUpdated, nameof(AppUser), user.Id, "Profil güncellendi");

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

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return NotFound();

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                if (error.Code == nameof(IdentityErrorDescriber.PasswordMismatch))
                    ModelState.AddModelError(nameof(model.CurrentPassword), error.Description);
                else
                    ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        await _activityLogger.LogAsync(ActivityActions.PasswordChanged, nameof(AppUser), user.Id, "Şifre değiştirildi");

        TempData["Success"] = "Şifreniz değiştirildi.";
        return RedirectToAction(nameof(Profile));
    }

    // ---------------- Kişisel Etkinlik Geçmişi ----------------

    [Authorize, HttpGet]
    public async Task<IActionResult> Activity(string? q, string? actionType, int page = 1)
    {
        var userId = User.GetUserId() ?? 0;
        var term = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

        var query = _uow.Logs.Query().AsNoTracking()
            .Where(l => l.UserId == userId);

        if (term is not null)
            query = query.Where(l => l.Details != null && l.Details.Contains(term));

        if (!string.IsNullOrEmpty(actionType))
            query = query.Where(l => l.Action == actionType);

        var result = await PagedResult<ActivityLogItemViewModel>.CreateAsync(
            query.OrderByDescending(l => l.CreatedAt).Select(l => new ActivityLogItemViewModel
            {
                CreatedAt = l.CreatedAt,
                UserName = l.User != null ? l.User.FullName : "Siz",
                Action = l.Action,
                EntityName = l.EntityName,
                Details = l.Details,
                IpAddress = l.IpAddress
            }),
            page, ActivityPageSize);

        var actionTypes = ActivityActions.Labels
            .OrderBy(kv => kv.Value)
            .Select(kv => new SelectListItem { Value = kv.Key, Text = kv.Value, Selected = kv.Key == actionType })
            .ToList();

        return View(new UserActivityViewModel
        {
            Result = result,
            Query = term,
            ActionType = actionType,
            ActionTypes = actionTypes
        });
    }

    // ---------------- Yardımcılar ----------------

    private async Task<ProfileViewModel?> BuildProfileAsync(string? fullName = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return null;

        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var now = DateTime.UtcNow;

        var categoryStats = await _uow.Files.Query().AsNoTracking()
            .Where(f => f.OwnerId == user.Id)
            .GroupBy(f => f.Category != null ? f.Category.Name : "Kategorisiz")
            .Select(g => new CategoryStatViewModel
            {
                Name = g.Key,
                FileCount = g.Count(),
                Bytes = g.Sum(f => f.SizeBytes)
            })
            .OrderByDescending(x => x.Bytes)
            .ToListAsync();

        var maxBytes = categoryStats.Count == 0 ? 0 : categoryStats.Max(x => x.Bytes);
        foreach (var item in categoryStats)
            item.Percent = maxBytes == 0 ? 0 : (int)(item.Bytes * 100 / maxBytes);

        return new ProfileViewModel
        {
            FullName = fullName ?? user.FullName,
            Email = user.Email ?? string.Empty,
            Roles = roles,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            UsedBytes = await _uow.Files.GetUsedBytesAsync(user.Id),
            QuotaBytes = user.StorageQuotaBytes,
            FileCount = await _uow.Files.CountAsync(f => f.OwnerId == user.Id),
            FolderCount = await _uow.Folders.CountAsync(f => f.OwnerId == user.Id),
            SharedByMeCount = await _uow.Permissions.CountAsync(p => p.StoredFile.OwnerId == user.Id),
            SharedWithMeCount = await _uow.Permissions.CountAsync(p => p.SharedWithUserId == user.Id && (p.ExpiresAt == null || p.ExpiresAt > now)),
            CategoryStats = categoryStats
        };
    }
}

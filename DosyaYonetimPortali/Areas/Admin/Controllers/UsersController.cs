using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Areas.Admin.Controllers;

/// <summary>Kullanıcı yönetimi. Kullanıcılar silinmez, pasife alınır (etkinlik kayıtlarının bütünlüğü için).</summary>
public class UsersController : AdminControllerBase
{
    private const int PageSize = 10;

    private readonly IUnitOfWork _uow;
    private readonly IActivityLogger _logger;

    public UsersController(IUnitOfWork uow, IActivityLogger logger)
    {
        _uow = uow;
        _logger = logger;
    }

    // ---------------- Liste (arama + filtre + sayfalama) ----------------

    public async Task<IActionResult> Index(string? q, int? roleId, string? status, int page = 1)
    {
        var term = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var query = _uow.Users.Query().AsNoTracking();

        if (term is not null)
            query = query.Where(u => u.FullName.Contains(term) || u.Email.Contains(term));

        if (roleId is not null)
            query = query.Where(u => u.RoleId == roleId);

        if (status == "active")
            query = query.Where(u => u.IsActive);
        else if (status == "passive")
            query = query.Where(u => !u.IsActive);

        var result = await PagedResult<UserListItemViewModel>.CreateAsync(
            query.OrderBy(u => u.FullName).Select(u => new UserListItemViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                RoleName = u.Role.Name,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt,
                FileCount = u.Files.Count(),
                QuotaBytes = u.StorageQuotaBytes
            }),
            page, PageSize);

        // Kullanılan alan (çöp kutusu dahil) sayfadaki tüm kullanıcılar için tek sorguda alınır
        var usage = await _uow.Files.GetUsedBytesByOwnerAsync(result.Items.Select(i => i.Id).ToList());
        foreach (var item in result.Items)
            item.UsedBytes = usage.TryGetValue(item.Id, out var bytes) ? bytes : 0;

        return View(new UserListViewModel
        {
            Result = result,
            Query = term,
            RoleId = roleId,
            Status = status,
            Roles = await RoleOptionsAsync(roleId)
        });
    }

    // ---------------- Ekle ----------------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var userRole = await _uow.Roles.FirstOrDefaultAsync(r => r.Name == RoleNames.User);

        var model = new UserFormViewModel { RoleId = userRole?.Id ?? 0 };
        model.Roles = await RoleOptionsAsync(model.RoleId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Şifre zorunludur.");

        var email = (model.Email ?? string.Empty).Trim().ToLowerInvariant();

        if (ModelState.IsValid && await _uow.Users.EmailExistsAsync(email))
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle zaten bir hesap var.");

        if (!await _uow.Roles.AnyAsync(r => r.Id == model.RoleId))
            ModelState.AddModelError(nameof(model.RoleId), "Geçersiz rol.");

        if (!ModelState.IsValid)
        {
            model.Roles = await RoleOptionsAsync(model.RoleId);
            return View(model);
        }

        var user = new AppUser
        {
            FullName = model.FullName.Trim(),
            Email = email,
            PasswordHash = PasswordHelper.Hash(model.Password!),
            RoleId = model.RoleId,
            IsActive = model.IsActive,
            StorageQuotaBytes = model.QuotaMb * 1024L * 1024L
        };

        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.UserCreated, nameof(AppUser), user.Id, user.Email);

        TempData["Success"] = $"{user.FullName} kullanıcısı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Düzenle ----------------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _uow.Users.GetByIdAsync(id);
        if (user is null)
            return NotFound();

        return View(new UserFormViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            RoleId = user.RoleId,
            IsActive = user.IsActive,
            QuotaMb = (int)Math.Clamp(user.StorageQuotaBytes / (1024L * 1024L), 1, 1048576),
            Roles = await RoleOptionsAsync(user.RoleId)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model)
    {
        var user = await _uow.Users.GetByIdWithRoleAsync(id);
        if (user is null)
            return NotFound();

        var email = (model.Email ?? string.Empty).Trim().ToLowerInvariant();

        if (await _uow.Users.AnyAsync(u => u.Email == email && u.Id != id))
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");

        var newRole = await _uow.Roles.GetByIdAsync(model.RoleId);
        if (newRole is null)
            ModelState.AddModelError(nameof(model.RoleId), "Geçersiz rol.");

        // Sistem yöneticisiz kalmasın: aktif bir yöneticinin rolü alınamaz / hesabı pasife çekilemez
        var losesAdminPower = user.Role.Name == RoleNames.Admin && user.IsActive
                              && (newRole?.Name != RoleNames.Admin || !model.IsActive);

        if (losesAdminPower)
        {
            if (user.Id == User.GetUserId())
                ModelState.AddModelError(string.Empty, "Kendi yönetici yetkinizi kaldıramaz veya hesabınızı pasife alamazsınız.");
            else if (await ActiveAdminCountAsync() <= 1)
                ModelState.AddModelError(string.Empty, "Sistemde en az bir aktif yönetici kalmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.Roles = await RoleOptionsAsync(model.RoleId);
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.Email = email;
        user.RoleId = newRole!.Id;
        user.IsActive = model.IsActive;
        user.StorageQuotaBytes = model.QuotaMb * 1024L * 1024L;

        // Şifre alanı boş bırakılırsa mevcut şifre korunur
        if (!string.IsNullOrWhiteSpace(model.Password))
            user.PasswordHash = PasswordHelper.Hash(model.Password);

        await _uow.SaveChangesAsync();
        await _logger.LogAsync(ActivityActions.UserUpdated, nameof(AppUser), user.Id, user.Email);

        TempData["Success"] = $"{user.FullName} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Aktif / pasif (AJAX, JSON döner) ----------------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var user = await _uow.Users.GetByIdWithRoleAsync(id);
        if (user is null)
            return NotFound(new { success = false, message = "Kullanıcı bulunamadı." });

        if (user.Id == User.GetUserId())
            return BadRequest(new { success = false, message = "Kendi hesabınızı pasife alamazsınız." });

        if (user.IsActive && user.Role.Name == RoleNames.Admin && await ActiveAdminCountAsync() <= 1)
            return BadRequest(new { success = false, message = "Sistemde en az bir aktif yönetici kalmalıdır." });

        user.IsActive = !user.IsActive;
        await _uow.SaveChangesAsync();
        await _logger.LogAsync(
            user.IsActive ? ActivityActions.UserActivated : ActivityActions.UserDeactivated,
            nameof(AppUser), user.Id, user.Email);

        return Json(new
        {
            success = true,
            isActive = user.IsActive,
            message = user.IsActive
                ? $"{user.FullName} aktifleştirildi."
                : $"{user.FullName} pasife alındı. Açık oturumu bir sonraki istekte kapanır."
        });
    }

    // ---------------- Yardımcılar ----------------

    private Task<int> ActiveAdminCountAsync()
        => _uow.Users.CountAsync(u => u.IsActive && u.Role.Name == RoleNames.Admin);

    private async Task<List<SelectListItem>> RoleOptionsAsync(int? selectedId)
    {
        var roles = await _uow.Roles.GetAllAsync();

        return roles
            .OrderBy(r => r.Name)
            .Select(r => new SelectListItem
            {
                Value = r.Id.ToString(),
                Text = RoleNames.Display(r.Name),
                Selected = r.Id == selectedId
            })
            .ToList();
    }
}

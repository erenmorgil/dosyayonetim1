using AutoMapper;
using AutoMapper.QueryableExtensions;
using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.Services;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Areas.Admin.Controllers;

/// <summary>
/// ASP.NET Core Identity tabanlı kullanıcı yönetimi.
/// Kullanıcılar silinmez, pasife alınır (etkinlik kayıtlarının bütünlüğü için).
/// </summary>
public class UsersController : AdminControllerBase
{
    private const int PageSize = 10;

    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<AppRole> _roleManager;
    private readonly AppDbContext _db;
    private readonly IUnitOfWork _uow;
    private readonly IActivityLogger _logger;
    private readonly IMapper _mapper;

    public UsersController(
        UserManager<AppUser> userManager,
        RoleManager<AppRole> roleManager,
        AppDbContext db,
        IUnitOfWork uow,
        IActivityLogger logger,
        IMapper mapper)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _db = db;
        _uow = uow;
        _logger = logger;
        _mapper = mapper;
    }

    // ---------------- Liste (arama + rol filtresi + durum filtresi + sayfalama) ----------------

    public async Task<IActionResult> Index(string? q, int? roleId, string? status, int page = 1)
    {
        var term = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var query = _userManager.Users.AsNoTracking();

        if (term is not null)
            query = query.Where(u => u.FullName.Contains(term) || (u.Email != null && u.Email.Contains(term)));

        if (roleId is int rid)
            query = query.Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == rid));

        if (status == "active")
            query = query.Where(u => u.IsActive);
        else if (status == "passive")
            query = query.Where(u => !u.IsActive);

        var result = await PagedResult<UserListItemViewModel>.CreateAsync(
            query.OrderBy(u => u.FullName).ProjectTo<UserListItemViewModel>(_mapper.ConfigurationProvider),
            page, PageSize);

        var userIds = result.Items.Select(i => i.Id).ToList();

        // Kullanılan alan (çöp kutusu dahil) sayfadaki tüm kullanıcılar için tek sorguda alınır
        var usage = await _uow.Files.GetUsedBytesByOwnerAsync(userIds);

        // Kullanıcıların Identity rolleri tek sorguda alınır
        var userRoles = await (
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where userIds.Contains(ur.UserId)
            select new { ur.UserId, RoleName = r.Name ?? string.Empty }
        ).ToListAsync();

        var rolesByUser = userRoles
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.RoleName).OrderBy(n => n).ToList());

        foreach (var item in result.Items)
        {
            item.UsedBytes = usage.TryGetValue(item.Id, out var bytes) ? bytes : 0;
            item.Roles = rolesByUser.TryGetValue(item.Id, out var roles) ? roles : new List<string>();
        }

        return View(new UserListViewModel
        {
            Result = result,
            Query = term,
            RoleId = roleId,
            Status = status,
            Roles = await RoleFilterOptionsAsync(roleId)
        });
    }

    // ---------------- Ekle ----------------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new UserFormViewModel
        {
            SelectedRoles = new List<string> { RoleNames.User },
            AvailableRoles = await AvailableRoleOptionsAsync()
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Şifre zorunludur.");

        var email = (model.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (ModelState.IsValid && await _userManager.FindByEmailAsync(email) is not null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle zaten bir hesap var.");

        var allRoleNames = await _roleManager.Roles.AsNoTracking()
            .Select(r => r.Name!)
            .ToListAsync();
        var validRoles = (model.SelectedRoles ?? new List<string>())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(r => allRoleNames.Contains(r, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (validRoles.Count == 0)
            ModelState.AddModelError(nameof(model.SelectedRoles), "En az bir rol seçmelisiniz.");

        if (!ModelState.IsValid)
        {
            model.AvailableRoles = await AvailableRoleOptionsAsync();
            return View(model);
        }

        var user = new AppUser
        {
            FullName = model.FullName.Trim(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            IsActive = model.IsActive,
            StorageQuotaBytes = model.QuotaMb * 1024L * 1024L
        };

        var createResult = await _userManager.CreateAsync(user, model.Password!);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            model.AvailableRoles = await AvailableRoleOptionsAsync();
            return View(model);
        }

        await _userManager.AddToRolesAsync(user, validRoles);
        await _logger.LogAsync(ActivityActions.UserCreated, nameof(AppUser), user.Id, $"{user.Email} ({string.Join(", ", validRoles)})");

        TempData["Success"] = $"{user.FullName} kullanıcısı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Düzenle ----------------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound();

        var model = _mapper.Map<UserFormViewModel>(user);
        model.SelectedRoles = (await _userManager.GetRolesAsync(user)).ToList();
        model.AvailableRoles = await AvailableRoleOptionsAsync();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound();

        var email = (model.Email ?? string.Empty).Trim().ToLowerInvariant();
        var duplicate = await _userManager.FindByEmailAsync(email);
        if (duplicate is not null && duplicate.Id != user.Id)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");

        var allRoleNames = await _roleManager.Roles.AsNoTracking()
            .Select(r => r.Name!)
            .ToListAsync();
        var validRoles = (model.SelectedRoles ?? new List<string>())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(r => allRoleNames.Contains(r, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (validRoles.Count == 0)
            ModelState.AddModelError(nameof(model.SelectedRoles), "En az bir rol seçmelisiniz.");

        var currentRoles = (await _userManager.GetRolesAsync(user)).ToList();
        var wasAdmin = currentRoles.Contains(RoleNames.Admin, StringComparer.OrdinalIgnoreCase);
        var willBeAdmin = validRoles.Contains(RoleNames.Admin, StringComparer.OrdinalIgnoreCase);

        // Sistem yöneticisiz kalmasın: aktif bir yöneticinin rolü alınamaz / hesabı pasife çekilemez
        var losesAdminPower = wasAdmin && user.IsActive && (!willBeAdmin || !model.IsActive);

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
            model.AvailableRoles = await AvailableRoleOptionsAsync();
            return View(model);
        }

        var statusOrRoleChanged = user.IsActive != model.IsActive
            || !currentRoles.OrderBy(r => r).SequenceEqual(validRoles.OrderBy(r => r), StringComparer.OrdinalIgnoreCase);

        user.FullName = model.FullName.Trim();
        user.Email = email;
        user.UserName = email;
        user.IsActive = model.IsActive;
        user.StorageQuotaBytes = model.QuotaMb * 1024L * 1024L;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            foreach (var error in updateResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            model.Id = id;
            model.AvailableRoles = await AvailableRoleOptionsAsync();
            return View(model);
        }

        // Rolleri eşitle
        var toAdd = validRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToList();
        var toRemove = currentRoles.Except(validRoles, StringComparer.OrdinalIgnoreCase).ToList();

        if (toAdd.Count > 0)
            await _userManager.AddToRolesAsync(user, toAdd);
        if (toRemove.Count > 0)
            await _userManager.RemoveFromRolesAsync(user, toRemove);

        // Şifre alanı boş bırakılırsa mevcut şifre korunur
        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var pwdResult = await _userManager.ResetPasswordAsync(user, token, model.Password);
            if (!pwdResult.Succeeded)
            {
                foreach (var error in pwdResult.Errors)
                    ModelState.AddModelError(nameof(model.Password), error.Description);
                model.Id = id;
                model.AvailableRoles = await AvailableRoleOptionsAsync();
                return View(model);
            }
        }

        if (statusOrRoleChanged)
            await _userManager.UpdateSecurityStampAsync(user);

        await _logger.LogAsync(ActivityActions.UserUpdated, nameof(AppUser), user.Id, $"{user.Email} ({string.Join(", ", validRoles)})");

        TempData["Success"] = $"{user.FullName} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Aktif / pasif (AJAX, JSON döner) ----------------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return NotFound(new { success = false, message = "Kullanıcı bulunamadı." });

        if (user.Id == User.GetUserId())
            return BadRequest(new { success = false, message = "Kendi hesabınızı pasife alamazsınız." });

        var isAdmin = await _userManager.IsInRoleAsync(user, RoleNames.Admin);
        if (user.IsActive && isAdmin && await ActiveAdminCountAsync() <= 1)
            return BadRequest(new { success = false, message = "Sistemde en az bir aktif yönetici kalmalıdır." });

        user.IsActive = !user.IsActive;
        await _userManager.UpdateAsync(user);
        await _userManager.UpdateSecurityStampAsync(user);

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

    private async Task<int> ActiveAdminCountAsync()
    {
        var adminRoleId = await _roleManager.Roles
            .Where(r => r.Name == RoleNames.Admin)
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        if (adminRoleId == 0)
            return 0;

        return await _db.Users
            .CountAsync(u => u.IsActive && _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == adminRoleId));
    }

    private async Task<List<SelectListItem>> RoleFilterOptionsAsync(int? selectedId)
    {
        var roles = await _roleManager.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync();

        return roles
            .Select(r => new SelectListItem
            {
                Value = r.Id.ToString(),
                Text = RoleNames.Display(r.Name),
                Selected = r.Id == selectedId
            })
            .ToList();
    }

    private async Task<List<RoleOptionViewModel>> AvailableRoleOptionsAsync()
    {
        var roles = await _roleManager.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync();

        return roles
            .Select(r => new RoleOptionViewModel
            {
                Name = r.Name ?? string.Empty,
                Description = r.Description
            })
            .ToList();
    }
}

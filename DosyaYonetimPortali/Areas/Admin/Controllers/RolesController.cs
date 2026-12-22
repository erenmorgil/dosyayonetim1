using AutoMapper;
using DosyaYonetimPortali.Data;
using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Models;
using DosyaYonetimPortali.Services;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Areas.Admin.Controllers;

/// <summary>
/// ASP.NET Core Identity rol (yetki) yönetimi: listeleme, ekleme, düzenleme,
/// silme (AJAX) ve rol üyelerini toplu olarak atama / kaldırma.
/// </summary>
public class RolesController : AdminControllerBase
{
    private readonly RoleManager<AppRole> _roleManager;
    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IActivityLogger _logger;
    private readonly IMapper _mapper;

    public RolesController(
        RoleManager<AppRole> roleManager,
        UserManager<AppUser> userManager,
        AppDbContext db,
        IActivityLogger logger,
        IMapper mapper)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _db = db;
        _logger = logger;
        _mapper = mapper;
    }

    // ---------------- Liste ----------------

    public async Task<IActionResult> Index()
    {
        var roles = await _roleManager.Roles
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .ToListAsync();

        var counts = await _db.UserRoles
            .GroupBy(ur => ur.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count);

        var items = _mapper.Map<List<RoleListItemViewModel>>(roles);
        foreach (var item in items)
            item.UserCount = counts.TryGetValue(item.Id, out var c) ? c : 0;

        return View(items);
    }

    // ---------------- Ekle ----------------

    [HttpGet]
    public IActionResult Create() => View(new RoleFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleFormViewModel model)
    {
        var name = (model.Name ?? string.Empty).Trim();

        if (ModelState.IsValid && await _roleManager.RoleExistsAsync(name))
            ModelState.AddModelError(nameof(model.Name), "Bu adla bir rol zaten var.");

        if (!ModelState.IsValid)
            return View(model);

        var role = new AppRole(name, CleanDescription(model.Description));
        var result = await _roleManager.CreateAsync(role);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _logger.LogAsync(ActivityActions.RoleCreated, nameof(AppRole), role.Id, role.Name);
        TempData["Success"] = $"“{role.Name}” rolü oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Düzenle ----------------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return NotFound();

        return View(_mapper.Map<RoleFormViewModel>(role));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RoleFormViewModel model)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return NotFound();

        var isSystem = RoleNames.IsSystemRole(role.Name);
        var name = isSystem ? role.Name! : (model.Name ?? string.Empty).Trim();

        if (isSystem)
        {
            // Yerleşik sistem rollerinin adı değiştirilemez; yalnızca açıklaması güncellenir.
            ModelState.Remove(nameof(model.Name));
            model.Name = role.Name ?? string.Empty;
            model.IsSystemRole = true;
        }
        else if (ModelState.IsValid)
        {
            var existing = await _roleManager.FindByNameAsync(name);
            if (existing is not null && existing.Id != role.Id)
                ModelState.AddModelError(nameof(model.Name), "Bu adla başka bir rol zaten var.");
        }

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.IsSystemRole = isSystem;
            return View(model);
        }

        role.Name = name;
        role.Description = CleanDescription(model.Description);

        var result = await _roleManager.UpdateAsync(role);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            model.Id = id;
            model.IsSystemRole = isSystem;
            return View(model);
        }

        await _logger.LogAsync(ActivityActions.RoleUpdated, nameof(AppRole), role.Id, role.Name);
        TempData["Success"] = $"“{RoleNames.Display(role.Name)}” rolü güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Sil (AJAX, JSON döner) ----------------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return NotFound(new { success = false, message = "Rol bulunamadı." });

        if (RoleNames.IsSystemRole(role.Name))
            return BadRequest(new { success = false, message = "Yerleşik sistem rolleri (Yönetici / Üye) silinemez." });

        var hasUsers = await _db.UserRoles.AnyAsync(ur => ur.RoleId == role.Id);
        if (hasUsers)
            return BadRequest(new { success = false, message = "Bu role atanmış kullanıcılar var. Önce “Üyeler” ekranından kullanıcıları bu rolden çıkarın." });

        var roleName = role.Name ?? string.Empty;
        var result = await _roleManager.DeleteAsync(role);
        if (!result.Succeeded)
            return BadRequest(new { success = false, message = string.Join(" ", result.Errors.Select(e => e.Description)) });

        await _logger.LogAsync(ActivityActions.RoleDeleted, nameof(AppRole), id, roleName);
        return Json(new { success = true, message = $"“{roleName}” rolü silindi." });
    }

    // ---------------- Rol Üyeleri / Yetki Atama ----------------

    [HttpGet]
    public async Task<IActionResult> ManageUsers(int id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return NotFound();

        return View(await BuildRoleUsersModelAsync(role));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ManageUsers(int id, List<int>? selectedUserIds)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return NotFound();

        var selected = new HashSet<int>(selectedUserIds ?? new List<int>());
        var roleName = role.Name!;
        var isAdminRole = string.Equals(roleName, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);
        var currentUserId = User.GetUserId();

        var allUsers = await _userManager.Users.OrderBy(u => u.FullName).ToListAsync();
        var assignedIds = (await _db.UserRoles
            .Where(ur => ur.RoleId == role.Id)
            .Select(ur => ur.UserId)
            .ToListAsync()).ToHashSet();

        if (isAdminRole)
        {
            if (currentUserId is int myId && assignedIds.Contains(myId) && !selected.Contains(myId))
            {
                ModelState.AddModelError(string.Empty, "Kendi yönetici yetkinizi bu ekrandan kaldıramazsınız.");
                return View(await BuildRoleUsersModelAsync(role, selected));
            }

            var remainingActiveAdmins = allUsers.Count(u => u.IsActive && selected.Contains(u.Id));
            if (remainingActiveAdmins < 1)
            {
                ModelState.AddModelError(string.Empty, "Sistemde en az bir aktif yönetici kalmalıdır.");
                return View(await BuildRoleUsersModelAsync(role, selected));
            }
        }

        var added = 0;
        var removed = 0;

        foreach (var user in allUsers)
        {
            var wasInRole = assignedIds.Contains(user.Id);
            var shouldBeInRole = selected.Contains(user.Id);

            if (!wasInRole && shouldBeInRole)
            {
                var r = await _userManager.AddToRoleAsync(user, roleName);
                if (r.Succeeded)
                {
                    await _userManager.UpdateSecurityStampAsync(user);
                    added++;
                }
            }
            else if (wasInRole && !shouldBeInRole)
            {
                var r = await _userManager.RemoveFromRoleAsync(user, roleName);
                if (r.Succeeded)
                {
                    await _userManager.UpdateSecurityStampAsync(user);
                    removed++;
                }
            }
        }

        if (added > 0 || removed > 0)
        {
            await _logger.LogAsync(
                ActivityActions.UserRolesUpdated,
                nameof(AppRole),
                role.Id,
                $"{RoleNames.Display(roleName)} rolü güncellendi (+{added} / -{removed})");

            TempData["Success"] = $"“{RoleNames.Display(roleName)}” rolü güncellendi ({added} eklendi, {removed} çıkarıldı).";
        }
        else
        {
            TempData["Success"] = "Herhangi bir değişiklik yapılmadı.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<RoleUsersViewModel> BuildRoleUsersModelAsync(AppRole role, HashSet<int>? overrideSelection = null)
    {
        var assignedIds = overrideSelection ?? (await _db.UserRoles
            .Where(ur => ur.RoleId == role.Id)
            .Select(ur => ur.UserId)
            .ToListAsync()).ToHashSet();

        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .Select(u => new RoleUserAssignmentItem
            {
                UserId = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                IsActive = u.IsActive,
                IsAssigned = assignedIds.Contains(u.Id)
            })
            .ToListAsync();

        return new RoleUsersViewModel
        {
            RoleId = role.Id,
            RoleName = role.Name ?? string.Empty,
            RoleDescription = role.Description,
            Users = users
        };
    }

    private static string? CleanDescription(string? description)
        => string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}

using DosyaYonetimPortali.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DosyaYonetimPortali.Areas.Admin.Controllers;

/// <summary>
/// Yönetim panelindeki TÜM controller'ların atası. Alan (Area) ve yetki kuralı burada bir kez tanımlanır:
/// bu sınıftan türeyen hiçbir sayfa, Admin rolü olmayan biri tarafından açılamaz.
/// </summary>
[Area("Admin")]
[Authorize(Roles = RoleNames.Admin)]
public abstract class AdminControllerBase : Controller
{
}

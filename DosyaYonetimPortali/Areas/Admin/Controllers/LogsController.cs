using DosyaYonetimPortali.Helpers;
using DosyaYonetimPortali.Repositories;
using DosyaYonetimPortali.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DosyaYonetimPortali.Areas.Admin.Controllers;

/// <summary>Etkinlik günlüğü: kim, ne zaman, hangi işlemi yaptı.</summary>
public class LogsController : AdminControllerBase
{
    private const int PageSize = 20;

    private readonly IUnitOfWork _uow;

    public LogsController(IUnitOfWork uow) => _uow = uow;

    // Not: parametre adı "action" olamaz, MVC bunu rota değeriyle (action=Index) karıştırır.
    public async Task<IActionResult> Index(string? q, string? actionType, int page = 1)
    {
        var term = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var query = _uow.Logs.Query().AsNoTracking();

        if (term is not null)
        {
            query = query.Where(l =>
                (l.User != null && (l.User.FullName.Contains(term) || (l.User.Email != null && l.User.Email.Contains(term))))
                || (l.Details != null && l.Details.Contains(term)));
        }

        if (!string.IsNullOrEmpty(actionType))
            query = query.Where(l => l.Action == actionType);

        var result = await PagedResult<ActivityLogItemViewModel>.CreateAsync(
            query.OrderByDescending(l => l.CreatedAt).Select(l => new ActivityLogItemViewModel
            {
                CreatedAt = l.CreatedAt,
                UserName = l.User != null ? l.User.FullName : "Sistem",
                Action = l.Action,
                EntityName = l.EntityName,
                Details = l.Details,
                IpAddress = l.IpAddress
            }),
            page, PageSize);

        var actionTypes = ActivityActions.Labels
            .OrderBy(kv => kv.Value)
            .Select(kv => new SelectListItem { Value = kv.Key, Text = kv.Value, Selected = kv.Key == actionType })
            .ToList();

        return View(new LogListViewModel
        {
            Result = result,
            Query = term,
            ActionType = actionType,
            ActionTypes = actionTypes
        });
    }
}

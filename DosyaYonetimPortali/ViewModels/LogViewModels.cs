using DosyaYonetimPortali.Helpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DosyaYonetimPortali.ViewModels;

public class ActivityLogItemViewModel
{
    public DateTime CreatedAt { get; set; }
    public string UserName { get; set; } = "Sistem";
    public string Action { get; set; } = string.Empty;
    public string? EntityName { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }

    // Veritabanında işlem kodu saklanır ("FileUploaded"); ekranda Türkçe karşılığı gösterilir.
    public string ActionText => ActivityActions.Label(Action);
    public string ActionCss => ActivityActions.Css(Action);
}

public class LogListViewModel
{
    public PagedResult<ActivityLogItemViewModel> Result { get; set; } = new();
    public string? Query { get; set; }
    public string? ActionType { get; set; }
    public List<SelectListItem> ActionTypes { get; set; } = new();
}

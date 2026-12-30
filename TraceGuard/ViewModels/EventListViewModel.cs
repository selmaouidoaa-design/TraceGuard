using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TraceGuard.ViewModels;

public class EventListItem
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? SourceIp { get; set; }
    public string? UserName { get; set; }
    public string Message { get; set; } = string.Empty;
    public string SourceName { get; set; } = string.Empty;
}

public class EventListViewModel
{
    public EventFilter Filter { get; set; } = new();
    public List<EventListItem> Items { get; set; } = new();
    public List<SelectListItem> Sources { get; set; } = new();
    public List<SelectListItem> EventTypes { get; set; } = new();

    public int Page { get; set; } = 1;
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    // Paramètres d'URL d'une page donnée : les filtres sont conservés quand on change de page
    public Dictionary<string, string> RouteData(int page)
    {
        var data = new Dictionary<string, string> { ["page"] = page.ToString() };

        if (Filter.From.HasValue)
            data["From"] = Filter.From.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (Filter.To.HasValue)
            data["To"] = Filter.To.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (Filter.SourceId.HasValue)
            data["SourceId"] = Filter.SourceId.Value.ToString();
        if (!string.IsNullOrWhiteSpace(Filter.EventType))
            data["EventType"] = Filter.EventType;
        if (!string.IsNullOrWhiteSpace(Filter.SourceIp))
            data["SourceIp"] = Filter.SourceIp;
        if (!string.IsNullOrWhiteSpace(Filter.UserName))
            data["UserName"] = Filter.UserName;

        return data;
    }
}
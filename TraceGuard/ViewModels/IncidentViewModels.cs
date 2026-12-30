using TraceGuard.Models;

namespace TraceGuard.ViewModels;

public class IncidentListItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public Severity Severity { get; set; }
    public IncidentStatus Status { get; set; }
    public string? AssignedToName { get; set; }
    public int AlertCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class IncidentListViewModel
{
    public List<IncidentListItem> Items { get; set; } = new();
    public IncidentStatus? StatusFilter { get; set; }
}

public class UserOption
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

public class IncidentAlertItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public Severity Severity { get; set; }
    public int RiskScore { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class IncidentDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Severity Severity { get; set; }
    public IncidentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? AssignedToId { get; set; }
    public string? AssignedToName { get; set; }

    public List<IncidentAlertItem> Alerts { get; set; } = new();
    public List<EventListItem> AlertEvents { get; set; } = new();
    public List<EventListItem> DirectEvents { get; set; } = new();
    public List<IncidentAlertItem> AvailableAlerts { get; set; } = new();
    public List<UserOption> Users { get; set; } = new();
}

public static class IncidentStatusBadge
{
    public static string Label(IncidentStatus status) => status switch
    {
        IncidentStatus.Open => "Ouvert",
        IncidentStatus.InProgress => "En cours",
        IncidentStatus.Resolved => "Résolu",
        _ => status.ToString()
    };

    public static string CssClass(IncidentStatus status) => status switch
    {
        IncidentStatus.Open => "bg-danger",
        IncidentStatus.InProgress => "bg-primary",
        IncidentStatus.Resolved => "bg-success",
        _ => "bg-secondary"
    };
}
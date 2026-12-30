using TraceGuard.Models;

namespace TraceGuard.ViewModels;

public class AlertListItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public Severity Severity { get; set; }
    public int RiskScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public int EventCount { get; set; }
    public int? IncidentId { get; set; }
}

public class AlertDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Severity Severity { get; set; }
    public int RiskScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public int? IncidentId { get; set; }
    public List<EventListItem> Events { get; set; } = new();
}
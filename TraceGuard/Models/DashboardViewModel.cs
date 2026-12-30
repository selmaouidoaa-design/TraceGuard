namespace TraceGuard.ViewModels;

public record ChartPoint(string Label, int Value);

public class DashboardViewModel
{
    public int TotalEvents { get; set; }
    public int TotalAlerts { get; set; }
    public int OpenIncidents { get; set; }
    public int FreeAlerts { get; set; }

    public List<ChartPoint> AlertsBySeverity { get; set; } = new();
    public List<ChartPoint> EventsPerDay { get; set; } = new();
    public List<ChartPoint> IncidentsByStatus { get; set; } = new();
    public List<ChartPoint> TopFailedIps { get; set; } = new();
}
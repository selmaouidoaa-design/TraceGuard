namespace TraceGuard.Models;

public class IncidentEvent
{
    public int IncidentId { get; set; }
    public Incident Incident { get; set; } = null!;

    public int SecurityEventId { get; set; }
    public SecurityEvent SecurityEvent { get; set; } = null!;
}
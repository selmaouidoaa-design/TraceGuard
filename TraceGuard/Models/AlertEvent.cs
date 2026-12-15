namespace TraceGuard.Models;

public class AlertEvent
{
    public int AlertId { get; set; }
    public Alert Alert { get; set; } = null!;

    public int SecurityEventId { get; set; }
    public SecurityEvent SecurityEvent { get; set; } = null!;
}
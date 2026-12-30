namespace TraceGuard.ViewModels;

public class EventFilter
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int? SourceId { get; set; }
    public string? EventType { get; set; }
    public string? SourceIp { get; set; }
    public string? UserName { get; set; }
}
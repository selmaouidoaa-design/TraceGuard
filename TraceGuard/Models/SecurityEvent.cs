using System.ComponentModel.DataAnnotations;

namespace TraceGuard.Models;

public class SecurityEvent
{
    public int Id { get; set; }

    public DateTime Timestamp { get; set; }

    [Required, MaxLength(100)]
    public string EventType { get; set; } = string.Empty;

    [MaxLength(45)]
    public string? SourceIp { get; set; }

    [MaxLength(100)]
    public string? UserName { get; set; }

    [MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    public string? RawData { get; set; }

    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;

    // Relation A : un événement provient d'une seule source (obligatoire)
    public int LogSourceId { get; set; }
    public LogSource LogSource { get; set; } = null!;

    // Relations C et E (N-N via tables d'association)
    public ICollection<AlertEvent> AlertEvents { get; set; } = new List<AlertEvent>();
    public ICollection<IncidentEvent> IncidentEvents { get; set; } = new List<IncidentEvent>();
}
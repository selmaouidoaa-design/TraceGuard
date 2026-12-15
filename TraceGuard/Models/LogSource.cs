using System.ComponentModel.DataAnnotations;

namespace TraceGuard.Models;

public class LogSource
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Relation A : une source fournit plusieurs événements
    public ICollection<SecurityEvent> SecurityEvents { get; set; } = new List<SecurityEvent>();
}
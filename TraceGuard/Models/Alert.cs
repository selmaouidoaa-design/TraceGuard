using System.ComponentModel.DataAnnotations;

namespace TraceGuard.Models;

public class Alert
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public Severity Severity { get; set; }

    [Range(0, 100)]
    public int RiskScore { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Relation B : déclenchée par une seule règle (obligatoire)
    public int DetectionRuleId { get; set; }
    public DetectionRule DetectionRule { get; set; } = null!;

    // Relation D : zéro ou un incident -> FK NULLABLE, sans contrainte UNIQUE
    public int? IncidentId { get; set; }
    public Incident? Incident { get; set; }

    // Relation C : une alerte regroupe plusieurs événements
    public ICollection<AlertEvent> AlertEvents { get; set; } = new List<AlertEvent>();
}
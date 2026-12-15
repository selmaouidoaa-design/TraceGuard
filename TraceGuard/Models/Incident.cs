using System.ComponentModel.DataAnnotations;

namespace TraceGuard.Models;

public class Incident
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    public IncidentStatus Status { get; set; } = IncidentStatus.Open;

    public Severity Severity { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Relation F : zéro ou un analyste assigné (le type est string car IdentityUser.Id est un string)
    public string? AssignedToId { get; set; }
    public ApplicationUser? AssignedTo { get; set; }

    // Relation D : un incident regroupe plusieurs alertes
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();

    // Relation E : événements associés directement par l'analyste
    public ICollection<IncidentEvent> IncidentEvents { get; set; } = new List<IncidentEvent>();
}
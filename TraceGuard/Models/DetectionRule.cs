using System.ComponentModel.DataAnnotations;

namespace TraceGuard.Models;

public class DetectionRule
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public Severity Severity { get; set; }

    public DetectionRuleType RuleType { get; set; }

    public bool IsEnabled { get; set; } = true;

    // Paramètres des règles (ex. : 5 échecs en 10 minutes)
    public int? ThresholdCount { get; set; }
    public int? TimeWindowMinutes { get; set; }

    // Relation B : une règle déclenche plusieurs alertes
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();
}
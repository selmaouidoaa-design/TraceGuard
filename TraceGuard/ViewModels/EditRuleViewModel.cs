using System.ComponentModel.DataAnnotations;
using TraceGuard.Models;

namespace TraceGuard.ViewModels;

public class EditRuleViewModel
{
    public int Id { get; set; }

    // Affiché seulement, jamais modifiable
    public string RuleTypeLabel { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [MaxLength(100)]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Display(Name = "Gravité des alertes")]
    public Severity Severity { get; set; }

    [Display(Name = "Règle activée")]
    public bool IsEnabled { get; set; }

    [Required(ErrorMessage = "Le seuil est obligatoire.")]
    [Range(1, 1000, ErrorMessage = "Le seuil doit être compris entre 1 et 1000.")]
    [Display(Name = "Seuil (nombre d'échecs)")]
    public int? ThresholdCount { get; set; }

    [Required(ErrorMessage = "La fenêtre de temps est obligatoire.")]
    [Range(1, 1440, ErrorMessage = "La fenêtre doit être comprise entre 1 et 1440 minutes.")]
    [Display(Name = "Fenêtre de temps (minutes)")]
    public int? TimeWindowMinutes { get; set; }
}
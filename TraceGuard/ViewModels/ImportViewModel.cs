using System.ComponentModel.DataAnnotations;
using TraceGuard.Services;

namespace TraceGuard.ViewModels;

public class ImportViewModel
{
    [Required(ErrorMessage = "Le nom de la source est obligatoire.")]
    [MaxLength(100)]
    [Display(Name = "Nom de la source (ex. serveur-auth)")]
    public string SourceName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choisissez un fichier.")]
    [Display(Name = "Fichier de logs (.json ou .csv)")]
    public IFormFile? File { get; set; }

    public ImportResult? Result { get; set; }
}
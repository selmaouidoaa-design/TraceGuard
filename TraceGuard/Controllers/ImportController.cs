using Microsoft.AspNetCore.Mvc;
using TraceGuard.Services;
using TraceGuard.ViewModels;

namespace TraceGuard.Controllers;

public class ImportController : Controller
{
    private const long MaxFileSize = 5_000_000;   // 5 Mo
    private static readonly string[] AllowedExtensions = { ".json", ".csv" };

    private readonly LogImportService _importService;

    public ImportController(LogImportService importService)
    {
        _importService = importService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(new ImportViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> Index(ImportViewModel model)
    {
        var extension = string.Empty;

        if (model.File is not null)
        {
            extension = Path.GetExtension(model.File.FileName).ToLowerInvariant();

            if (model.File.Length == 0)
                ModelState.AddModelError(nameof(model.File), "Le fichier est vide.");
            else if (model.File.Length > MaxFileSize)
                ModelState.AddModelError(nameof(model.File), "Le fichier dépasse 5 Mo.");
            else if (!AllowedExtensions.Contains(extension))
                ModelState.AddModelError(nameof(model.File), "Format non pris en charge : utilisez .json ou .csv.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await using var stream = model.File!.OpenReadStream();
        model.Result = await _importService.ImportAsync(stream, extension, model.SourceName.Trim());

        return View(model);
    }
}
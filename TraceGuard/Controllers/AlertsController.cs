using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Data;
using TraceGuard.Services;
using TraceGuard.ViewModels;

namespace TraceGuard.Controllers;

public class AlertsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly DetectionService _detection;

    public AlertsController(ApplicationDbContext db, DetectionService detection)
    {
        _db = db;
        _detection = detection;
    }

    // GET /Alerts : les 200 alertes les plus récentes
    public async Task<IActionResult> Index()
    {
        var alerts = await _db.Alerts.AsNoTracking()
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Take(200)
            .Select(a => new AlertListItem
            {
                Id = a.Id,
                Title = a.Title,
                Severity = a.Severity,
                RiskScore = a.RiskScore,
                CreatedAt = a.CreatedAt,
                RuleName = a.DetectionRule.Name,
                EventCount = a.AlertEvents.Count(),
                IncidentId = a.IncidentId
            })
            .ToListAsync();

        return View(alerts);
    }

    // POST /Alerts/Run : lance l'analyse
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Run()
    {
        var result = await _detection.RunAsync();

        TempData["Success"] = result.RulesRun == 0
            ? "Aucune règle activée : rien à analyser. Activez une règle dans la page Règles."
            : $"Analyse terminée : {result.RulesRun} règle(s) exécutée(s), " +
              $"{result.EventsAnalyzed} échec(s) de connexion examiné(s), " +
              $"{result.AlertsCreated} nouvelle(s) alerte(s).";

        return RedirectToAction(nameof(Index));
    }

    // GET /Alerts/Details/3
    public async Task<IActionResult> Details(int id)
    {
        var alert = await _db.Alerts.AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AlertDetailsViewModel
            {
                Id = a.Id,
                Title = a.Title,
                Description = a.Description,
                Severity = a.Severity,
                RiskScore = a.RiskScore,
                CreatedAt = a.CreatedAt,
                RuleName = a.DetectionRule.Name,
                IncidentId = a.IncidentId,
                Events = a.AlertEvents
                    .OrderBy(ae => ae.SecurityEvent.Timestamp)
                    .Select(ae => new EventListItem
                    {
                        Id = ae.SecurityEvent.Id,
                        Timestamp = ae.SecurityEvent.Timestamp,
                        EventType = ae.SecurityEvent.EventType,
                        SourceIp = ae.SecurityEvent.SourceIp,
                        UserName = ae.SecurityEvent.UserName,
                        Message = ae.SecurityEvent.Message,
                        SourceName = ae.SecurityEvent.LogSource.Name
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (alert is null)
        {
            return NotFound();
        }

        return View(alert);
    }
}
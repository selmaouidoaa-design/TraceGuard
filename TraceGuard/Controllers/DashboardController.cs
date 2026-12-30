using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Data;
using TraceGuard.Models;
using TraceGuard.ViewModels;

namespace TraceGuard.Controllers;

public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;

    public DashboardController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Dashboard
    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel
        {
            TotalEvents = await _db.SecurityEvents.CountAsync(),
            TotalAlerts = await _db.Alerts.CountAsync(),
            OpenIncidents = await _db.Incidents.CountAsync(i => i.Status != IncidentStatus.Resolved),
            FreeAlerts = await _db.Alerts.CountAsync(a => a.IncidentId == null)
        };

        // Alertes par gravité (toutes les gravités, même à 0, dans l'ordre Low -> Critical)
        var bySeverity = await _db.Alerts
            .GroupBy(a => a.Severity)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        foreach (var s in Enum.GetValues<Severity>())
        {
            vm.AlertsBySeverity.Add(new ChartPoint(s.ToString(), bySeverity.FirstOrDefault(x => x.Key == s)?.Count ?? 0));
        }

        // Événements par jour : les 14 derniers jours qui ont des événements
        var perDay = await _db.SecurityEvents
            .GroupBy(e => e.Timestamp.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Day)
            .Take(14)
            .ToListAsync();

        perDay.Reverse();
        vm.EventsPerDay = perDay
            .Select(x => new ChartPoint(x.Day.ToString("yyyy-MM-dd"), x.Count))
            .ToList();

        // Incidents par statut
        var byStatus = await _db.Incidents
            .GroupBy(i => i.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        foreach (var s in Enum.GetValues<IncidentStatus>())
        {
            vm.IncidentsByStatus.Add(new ChartPoint(IncidentStatusBadge.Label(s), byStatus.FirstOrDefault(x => x.Key == s)?.Count ?? 0));
        }

        // Top 5 des adresses IP avec le plus d'échecs de connexion
        var topIps = await _db.SecurityEvents
            .Where(e => e.EventType == "LoginFailed" && e.SourceIp != null)
            .GroupBy(e => e.SourceIp)
            .Select(g => new { Ip = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync();

        vm.TopFailedIps = topIps.Select(x => new ChartPoint(x.Ip ?? "?", x.Count)).ToList();

        return View(vm);
    }
}
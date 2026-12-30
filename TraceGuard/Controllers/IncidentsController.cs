using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Data;
using TraceGuard.Models;
using TraceGuard.ViewModels;

namespace TraceGuard.Controllers;

public class IncidentsController : Controller
{
    private readonly ApplicationDbContext _db;

    public IncidentsController(ApplicationDbContext db)
    {
        _db = db;
    }

    // Même projection que dans AlertsController, pour afficher un événement
    private static readonly Expression<Func<SecurityEvent, EventListItem>> ToEventItem = e => new EventListItem
    {
        Id = e.Id,
        Timestamp = e.Timestamp,
        EventType = e.EventType,
        SourceIp = e.SourceIp,
        UserName = e.UserName,
        Message = e.Message,
        SourceName = e.LogSource.Name
    };

    private IActionResult ToDetails(int id) => RedirectToAction(nameof(Details), new { id });

    // GET /Incidents?status=Open
    public async Task<IActionResult> Index(IncidentStatus? status)
    {
        IQueryable<Incident> query = _db.Incidents.AsNoTracking();
        if (status.HasValue)
        {
            query = query.Where(i => i.Status == status.Value);
        }

        var items = await query
            .OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id)
            .Take(200)
            .Select(i => new IncidentListItem
            {
                Id = i.Id,
                Title = i.Title,
                Severity = i.Severity,
                Status = i.Status,
                AssignedToName = i.AssignedTo == null ? null : (i.AssignedTo.FullName ?? i.AssignedTo.Email),
                AlertCount = i.Alerts.Count(),
                CreatedAt = i.CreatedAt
            })
            .ToListAsync();

        return View(new IncidentListViewModel { Items = items, StatusFilter = status });
    }

    // GET /Incidents/Details/1
    public async Task<IActionResult> Details(int id)
    {
        var vm = await _db.Incidents.AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => new IncidentDetailsViewModel
            {
                Id = i.Id,
                Title = i.Title,
                Description = i.Description,
                Severity = i.Severity,
                Status = i.Status,
                CreatedAt = i.CreatedAt,
                UpdatedAt = i.UpdatedAt,
                AssignedToId = i.AssignedToId,
                AssignedToName = i.AssignedTo == null ? null : (i.AssignedTo.FullName ?? i.AssignedTo.Email)
            })
            .FirstOrDefaultAsync();

        if (vm is null)
        {
            return NotFound();
        }

        vm.Alerts = await _db.Alerts.AsNoTracking()
            .Where(a => a.IncidentId == id)
            .OrderByDescending(a => a.RiskScore).ThenBy(a => a.Id)
            .Select(a => new IncidentAlertItem
            {
                Id = a.Id,
                Title = a.Title,
                Severity = a.Severity,
                RiskScore = a.RiskScore,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        // Relation C : événements des alertes de cet incident (sous-requête IN, pas de doublons)
        var viaAlertIds = _db.AlertEvents
            .Where(ae => ae.Alert.IncidentId == id)
            .Select(ae => ae.SecurityEventId);

        vm.AlertEvents = await _db.SecurityEvents.AsNoTracking()
            .Where(e => viaAlertIds.Contains(e.Id))
            .OrderBy(e => e.Timestamp)
            .Select(ToEventItem)
            .ToListAsync();

        // Relation E : événements ajoutés directement par l'analyste
        var directIds = _db.IncidentEvents
            .Where(ie => ie.IncidentId == id)
            .Select(ie => ie.SecurityEventId);

        vm.DirectEvents = await _db.SecurityEvents.AsNoTracking()
            .Where(e => directIds.Contains(e.Id))
            .OrderBy(e => e.Timestamp)
            .Select(ToEventItem)
            .ToListAsync();

        // Alertes pas encore rattachées à un incident
        vm.AvailableAlerts = await _db.Alerts.AsNoTracking()
            .Where(a => a.IncidentId == null)
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Take(50)
            .Select(a => new IncidentAlertItem
            {
                Id = a.Id,
                Title = a.Title,
                Severity = a.Severity,
                RiskScore = a.RiskScore,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        // Relation F : liste des utilisateurs assignables
        vm.Users = await _db.Users.AsNoTracking()
            .OrderBy(u => u.Email)
            .Select(u => new UserOption { Id = u.Id, Label = u.FullName ?? u.Email ?? u.UserName ?? u.Id })
            .ToListAsync();

        return View(vm);
    }

    // POST /Incidents/CreateFromAlert : crée un incident à partir d'une alerte
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFromAlert(int alertId)
    {
        var alert = await _db.Alerts.FirstOrDefaultAsync(a => a.Id == alertId);
        if (alert is null)
        {
            return NotFound();
        }

        if (alert.IncidentId.HasValue)
        {
            TempData["Error"] = "Cette alerte appartient déjà à un incident.";
            return ToDetails(alert.IncidentId.Value);
        }

        var incident = new Incident
        {
            Title = alert.Title,
            Description = alert.Description,
            Severity = alert.Severity,
            Status = IncidentStatus.Open,
            CreatedAt = DateTime.UtcNow
        };
        incident.Alerts.Add(alert);

        _db.Incidents.Add(incident);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Incident #{incident.Id} créé à partir de l'alerte #{alert.Id}.";
        return ToDetails(incident.Id);
    }

    // POST /Incidents/AttachAlert
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AttachAlert(int incidentId, int alertId)
    {
        var incident = await _db.Incidents.FirstOrDefaultAsync(i => i.Id == incidentId);
        if (incident is null)
        {
            return NotFound();
        }

        var alert = await _db.Alerts.FirstOrDefaultAsync(a => a.Id == alertId);
        if (alert is null)
        {
            TempData["Error"] = "Alerte introuvable.";
            return ToDetails(incidentId);
        }

        if (alert.IncidentId.HasValue)
        {
            TempData["Error"] = "Cette alerte appartient déjà à un incident.";
            return ToDetails(incidentId);
        }

        alert.IncidentId = incident.Id;
        incident.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Alerte #{alert.Id} ajoutée à l'incident.";
        return ToDetails(incidentId);
    }

    // POST /Incidents/DetachAlert
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DetachAlert(int incidentId, int alertId)
    {
        var alert = await _db.Alerts.FirstOrDefaultAsync(a => a.Id == alertId && a.IncidentId == incidentId);
        if (alert is null)
        {
            TempData["Error"] = "Alerte introuvable dans cet incident.";
            return ToDetails(incidentId);
        }

        alert.IncidentId = null;

        var incident = await _db.Incidents.FirstOrDefaultAsync(i => i.Id == incidentId);
        if (incident is not null)
        {
            incident.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        TempData["Success"] = $"Alerte #{alertId} retirée de l'incident.";
        return ToDetails(incidentId);
    }

    // POST /Incidents/AddEvent : relation E
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddEvent(int incidentId, int eventId)
    {
        var incident = await _db.Incidents.FirstOrDefaultAsync(i => i.Id == incidentId);
        if (incident is null)
        {
            return NotFound();
        }

        if (!await _db.SecurityEvents.AnyAsync(e => e.Id == eventId))
        {
            TempData["Error"] = $"Aucun événement n'a l'identifiant {eventId}.";
            return ToDetails(incidentId);
        }

        if (await _db.IncidentEvents.AnyAsync(ie => ie.IncidentId == incidentId && ie.SecurityEventId == eventId))
        {
            TempData["Error"] = $"L'événement {eventId} est déjà associé à cet incident.";
            return ToDetails(incidentId);
        }

        _db.IncidentEvents.Add(new IncidentEvent { IncidentId = incidentId, SecurityEventId = eventId });
        incident.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Événement {eventId} ajouté à l'incident.";
        return ToDetails(incidentId);
    }

    // POST /Incidents/RemoveEvent
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveEvent(int incidentId, int eventId)
    {
        var link = await _db.IncidentEvents
            .FirstOrDefaultAsync(ie => ie.IncidentId == incidentId && ie.SecurityEventId == eventId);

        if (link is not null)
        {
            _db.IncidentEvents.Remove(link);

            var incident = await _db.Incidents.FirstOrDefaultAsync(i => i.Id == incidentId);
            if (incident is not null)
            {
                incident.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Événement {eventId} retiré de l'incident.";
        }

        return ToDetails(incidentId);
    }

    // POST /Incidents/Assign : relation F (valeur vide = personne)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int incidentId, string? assignedToId)
    {
        var incident = await _db.Incidents.FirstOrDefaultAsync(i => i.Id == incidentId);
        if (incident is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(assignedToId))
        {
            incident.AssignedToId = null;
        }
        else
        {
            if (!await _db.Users.AnyAsync(u => u.Id == assignedToId))
            {
                TempData["Error"] = "Utilisateur introuvable.";
                return ToDetails(incidentId);
            }

            incident.AssignedToId = assignedToId;
        }

        incident.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Affectation mise à jour.";
        return ToDetails(incidentId);
    }

    // POST /Incidents/ChangeStatus
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int incidentId, IncidentStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            TempData["Error"] = "Statut invalide.";
            return ToDetails(incidentId);
        }

        var incident = await _db.Incidents.FirstOrDefaultAsync(i => i.Id == incidentId);
        if (incident is null)
        {
            return NotFound();
        }

        incident.Status = status;
        incident.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Statut changé : {IncidentStatusBadge.Label(status)}.";
        return ToDetails(incidentId);
    }
}
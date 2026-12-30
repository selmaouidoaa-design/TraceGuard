using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Data;
using TraceGuard.ViewModels;

namespace TraceGuard.Controllers;

public class EventsController : Controller
{
    private const int PageSize = 20;
    private readonly ApplicationDbContext _db;

    public EventsController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Events?From=...&SourceId=...&page=2
    public async Task<IActionResult> Index(EventFilter filter, int page = 1)
    {
        // 1. On construit la requête : rien n'est encore envoyé à SQL Server
        var query = _db.SecurityEvents.AsNoTracking();

        if (filter.From.HasValue)
        {
            var from = filter.From.Value.Date;
            query = query.Where(e => e.Timestamp >= from);
        }
        if (filter.To.HasValue)
        {
            var toExclusive = filter.To.Value.Date.AddDays(1);   // "Au 20/12" inclut toute la journée du 20
            query = query.Where(e => e.Timestamp < toExclusive);
        }
        if (filter.SourceId.HasValue)
        {
            var sourceId = filter.SourceId.Value;
            query = query.Where(e => e.LogSourceId == sourceId);
        }
        if (!string.IsNullOrWhiteSpace(filter.EventType))
        {
            var eventType = filter.EventType.Trim();
            query = query.Where(e => e.EventType == eventType);
        }
        if (!string.IsNullOrWhiteSpace(filter.SourceIp))
        {
            var ip = filter.SourceIp.Trim();
            query = query.Where(e => e.SourceIp != null && e.SourceIp.StartsWith(ip));
        }
        if (!string.IsNullOrWhiteSpace(filter.UserName))
        {
            var user = filter.UserName.Trim();
            query = query.Where(e => e.UserName != null && e.UserName.Contains(user));
        }

        // 2. Premier envoi à SQL Server : combien de résultats au total ?
        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);   // une page hors limites est ramenée dans les limites

        // 3. Second envoi : seulement les 20 lignes de la page, les plus récentes d'abord
        var items = await query
            .OrderByDescending(e => e.Timestamp)
            .ThenByDescending(e => e.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(e => new EventListItem
            {
                Id = e.Id,
                Timestamp = e.Timestamp,
                EventType = e.EventType,
                SourceIp = e.SourceIp,
                UserName = e.UserName,
                Message = e.Message,
                SourceName = e.LogSource.Name
            })
            .ToListAsync();

        // 4. Les listes déroulantes des filtres
        var sources = await _db.LogSources.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        var eventTypes = await _db.SecurityEvents.AsNoTracking()
            .Select(e => e.EventType).Distinct().OrderBy(t => t).ToListAsync();

        var model = new EventListViewModel
        {
            Filter = filter,
            Items = items,
            Page = page,
            PageSize = PageSize,
            TotalCount = totalCount,
            Sources = sources
                .Select(s => new SelectListItem(s.Name, s.Id.ToString(), filter.SourceId == s.Id))
                .ToList(),
            EventTypes = eventTypes
                .Select(t => new SelectListItem(t, t, filter.EventType == t))
                .ToList()
        };

        return View(model);
    }

    // GET /Events/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var securityEvent = await _db.SecurityEvents.AsNoTracking()
            .Include(e => e.LogSource)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (securityEvent is null)
        {
            return NotFound();
        }

        return View(securityEvent);
    }
}
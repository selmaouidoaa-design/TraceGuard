using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Data;
using TraceGuard.Models;

namespace TraceGuard.Controllers;

public class MyIncidentsController : Controller
{
    private readonly ApplicationDbContext _db;

    public MyIncidentsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var items = await _db.Incidents
            .AsNoTracking()
            .Where(i => i.AssignedToId == userId && i.Status != IncidentStatus.Resolved)
            .OrderByDescending(i => i.Id)
            .Select(i => new MyIncidentItem(i.Id, i.Status.ToString(), i.Alerts.Count))
            .ToListAsync();

        return View(items);
    }
}

public record MyIncidentItem(int Id, string Status, int AlertCount);
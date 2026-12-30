using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Data;
using TraceGuard.Models;
using TraceGuard.ViewModels;

namespace TraceGuard.Controllers;

public class RulesController : Controller
{
    private readonly ApplicationDbContext _db;

    public RulesController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Rules : consultation (Administrateur et Analyste)
    public async Task<IActionResult> Index()
    {
        var rules = await _db.DetectionRules.AsNoTracking().OrderBy(r => r.Name).ToListAsync();
        return View(rules);
    }

    // GET /Rules/Edit/1 : réservé à l'Administrateur
    [HttpGet]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Edit(int id)
    {
        var rule = await _db.DetectionRules.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (rule is null)
        {
            return NotFound();
        }

        return View(new EditRuleViewModel
        {
            Id = rule.Id,
            RuleTypeLabel = rule.RuleType.ToString(),
            Name = rule.Name,
            Description = rule.Description,
            Severity = rule.Severity,
            IsEnabled = rule.IsEnabled,
            ThresholdCount = rule.ThresholdCount,
            TimeWindowMinutes = rule.TimeWindowMinutes
        });
    }

    // POST /Rules/Edit/1
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Edit(int id, EditRuleViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        // Entité suivie par EF Core (pas de AsNoTracking) : SaveChanges enregistre nos modifications
        var rule = await _db.DetectionRules.FindAsync(id);
        if (rule is null)
        {
            return NotFound();
        }

        model.RuleTypeLabel = rule.RuleType.ToString();   // non envoyé par le formulaire : on le recharge

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        rule.Name = model.Name.Trim();
        rule.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        rule.Severity = model.Severity;
        rule.IsEnabled = model.IsEnabled;
        rule.ThresholdCount = model.ThresholdCount;
        rule.TimeWindowMinutes = model.TimeWindowMinutes;

        await _db.SaveChangesAsync();

        TempData["Success"] = $"Règle « {rule.Name} » enregistrée.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Rules/Toggle/1 : active ou désactive
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Toggle(int id)
    {
        var rule = await _db.DetectionRules.FindAsync(id);
        if (rule is null)
        {
            return NotFound();
        }

        rule.IsEnabled = !rule.IsEnabled;
        await _db.SaveChangesAsync();

        TempData["Success"] = rule.IsEnabled
            ? $"Règle « {rule.Name} » activée."
            : $"Règle « {rule.Name} » désactivée.";
        return RedirectToAction(nameof(Index));
    }
}
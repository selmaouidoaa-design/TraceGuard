using Microsoft.EntityFrameworkCore;
using TraceGuard.Data;
using TraceGuard.Models;

namespace TraceGuard.Services;

public class DetectionRunResult
{
    public int RulesRun { get; set; }
    public int EventsAnalyzed { get; set; }
    public int AlertsCreated { get; set; }
}

public class DetectionService
{
    // Convention : les journaux d'authentification utilisent ce type d'événement
    private const string LoginFailedType = "LoginFailed";

    private readonly ApplicationDbContext _db;

    public DetectionService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DetectionRunResult> RunAsync()
    {
        var result = new DetectionRunResult();

        // Seules les règles activées s'exécutent
        var rules = await _db.DetectionRules.Where(r => r.IsEnabled).ToListAsync();
        var newAlerts = new List<Alert>();

        foreach (var rule in rules)
        {
            switch (rule.RuleType)
            {
                case DetectionRuleType.BruteForce:
                    newAlerts.AddRange(await DetectBruteForceAsync(rule, result));
                    break;
            }
            result.RulesRun++;
        }

        // Un seul SaveChanges : toutes les alertes et tous leurs liens, ou rien
        if (newAlerts.Count > 0)
        {
            _db.Alerts.AddRange(newAlerts);
            await _db.SaveChangesAsync();
        }

        result.AlertsCreated = newAlerts.Count;
        return result;
    }

    private async Task<List<Alert>> DetectBruteForceAsync(DetectionRule rule, DetectionRunResult result)
    {
        var alerts = new List<Alert>();

        // Règle mal paramétrée : on ne fait rien
        var threshold = rule.ThresholdCount ?? 0;
        var windowMinutes = rule.TimeWindowMinutes ?? 0;
        if (threshold <= 0 || windowMinutes <= 0)
        {
            return alerts;
        }

        var window = TimeSpan.FromMinutes(windowMinutes);
        var ruleId = rule.Id;

        // Échecs de connexion pas encore couverts par une alerte de CETTE règle
        var failures = await _db.SecurityEvents.AsNoTracking()
            .Where(e => e.EventType == LoginFailedType
                        && e.SourceIp != null
                        && !e.AlertEvents.Any(ae => ae.Alert.DetectionRuleId == ruleId))
            .OrderBy(e => e.SourceIp).ThenBy(e => e.Timestamp)
            .Select(e => new { e.Id, e.Timestamp, e.UserName, e.SourceIp })
            .ToListAsync();

        result.EventsAnalyzed += failures.Count;

        foreach (var group in failures.GroupBy(f => f.SourceIp))
        {
            var attempts = group
                .Select(f => new FailedLogin(f.Id, f.Timestamp, f.UserName))
                .ToList();   // déjà triés par date

            foreach (var burst in BruteForceAnalyzer.FindBursts(attempts, threshold, window))
            {
                alerts.Add(BuildAlert(rule, group.Key, burst, threshold));
            }
        }

        return alerts;
    }

    private static Alert BuildAlert(DetectionRule rule, string? ip, List<FailedLogin> burst, int threshold)
    {
        var score = BruteForceAnalyzer.ComputeScore(rule.Severity, burst.Count, threshold);

        var users = burst
            .Select(b => b.UserName)
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Distinct()
            .ToList();
        var usersText = users.Count == 0
            ? "non précisés"
            : string.Join(", ", users.Take(5)) + (users.Count > 5 ? ", ..." : "");

        var first = burst[0].Timestamp;
        var last = burst[^1].Timestamp;
        var description =
            $"{burst.Count} échecs de connexion depuis {ip} entre {first:yyyy-MM-dd HH:mm:ss} " +
            $"et {last:yyyy-MM-dd HH:mm:ss} UTC. Comptes visés ({users.Count}) : {usersText}.";

        var alert = new Alert
        {
            Title = $"Force brute depuis {ip}",
            Description = description.Length <= 1000 ? description : description[..1000],
            Severity = BruteForceAnalyzer.SeverityFromScore(score),
            RiskScore = score,
            CreatedAt = DateTime.UtcNow,
            DetectionRule = rule                       // relation B
        };

        foreach (var attempt in burst)                 // relation C
        {
            alert.AlertEvents.Add(new AlertEvent { SecurityEventId = attempt.EventId });
        }

        return alert;
    }
}
using TraceGuard.Models;

namespace TraceGuard.Services;

// Un échec de connexion, réduit à ce dont l'analyse a besoin
public record FailedLogin(int EventId, DateTime Timestamp, string? UserName);

public static class BruteForceAnalyzer
{
    // events : les échecs d'UNE seule adresse IP, triés par date croissante.
    // Renvoie les salves : des séries d'au moins 'threshold' échecs dans 'window'.
    public static List<List<FailedLogin>> FindBursts(
        IReadOnlyList<FailedLogin> events, int threshold, TimeSpan window)
    {
        var bursts = new List<List<FailedLogin>>();
        var start = 0;

        while (start < events.Count)
        {
            // 1. Combien d'échecs tiennent dans la fenêtre qui commence à 'start' ?
            var end = start;
            while (end + 1 < events.Count
                   && events[end + 1].Timestamp - events[start].Timestamp <= window)
            {
                end++;
            }

            if (end - start + 1 >= threshold)
            {
                // 2. Seuil atteint : on prolonge tant que les échecs continuent
                while (end + 1 < events.Count
                       && events[end + 1].Timestamp - events[end].Timestamp <= window)
                {
                    end++;
                }

                bursts.Add(events.Skip(start).Take(end - start + 1).ToList());
                start = end + 1;   // on repart après la salve
            }
            else
            {
                start++;           // pas assez d'échecs : on décale d'un événement
            }
        }

        return bursts;
    }

    public static int ComputeScore(Severity ruleSeverity, int eventCount, int threshold)
    {
        var baseScore = ruleSeverity switch
        {
            Severity.Critical => 80,
            Severity.High => 60,
            Severity.Medium => 40,
            _ => 20
        };

        var volumeBonus = Math.Clamp((eventCount - threshold) * 2, 0, 20);
        return Math.Min(100, baseScore + volumeBonus);
    }

    public static Severity SeverityFromScore(int score) => score switch
    {
        >= 80 => Severity.Critical,
        >= 60 => Severity.High,
        >= 40 => Severity.Medium,
        _ => Severity.Low
    };
}
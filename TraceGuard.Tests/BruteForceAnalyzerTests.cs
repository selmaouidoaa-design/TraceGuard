using TraceGuard.Models;
using TraceGuard.Services;
using Xunit;

namespace TraceGuard.Tests;

public class BruteForceAnalyzerTests
{
    private static readonly DateTime T0 = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    // Crée des échecs de connexion aux décalages donnés (en secondes), identifiants 1, 2, 3...
    private static List<FailedLogin> Logins(params int[] offsetsInSeconds) =>
        offsetsInSeconds
            .Select((s, i) => new FailedLogin(i + 1, T0.AddSeconds(s), "user" + i))
            .ToList();

    // count décalages espacés de stepSeconds, à partir de startSeconds
    private static int[] Steps(int count, int stepSeconds, int startSeconds = 0) =>
        Enumerable.Range(0, count).Select(i => startSeconds + i * stepSeconds).ToArray();

    // ---------- FindBursts ----------

    [Fact]
    public void FindBursts_NoEvents_ReturnsNoBurst()
    {
        var result = BruteForceAnalyzer.FindBursts(Logins(), 5, Window);

        Assert.Empty(result);
    }

    [Fact]
    public void FindBursts_BelowThreshold_ReturnsNoBurst()
    {
        // 4 échecs en 3 minutes, seuil 5
        var result = BruteForceAnalyzer.FindBursts(Logins(Steps(4, 60)), 5, Window);

        Assert.Empty(result);
    }

    [Fact]
    public void FindBursts_AtThreshold_ReturnsOneBurst()
    {
        // 5 échecs espacés d'une minute, seuil 5, fenêtre 10 minutes
        var result = BruteForceAnalyzer.FindBursts(Logins(Steps(5, 60)), 5, Window);

        Assert.Single(result);
        Assert.Equal(5, result[0].Count);
    }

    [Fact]
    public void FindBursts_SpreadOut_ReturnsNoBurst()
    {
        // 6 échecs espacés de 30 minutes : jamais 5 dans la même fenêtre (cas de 192.0.2.99)
        var result = BruteForceAnalyzer.FindBursts(Logins(Steps(6, 1800)), 5, Window);

        Assert.Empty(result);
    }

    [Fact]
    public void FindBursts_ExactlyOnWindowBoundary_IsIncluded()
    {
        // Le 5e échec arrive pile 10 minutes (600 s) après le 1er : la fenêtre est inclusive
        var result = BruteForceAnalyzer.FindBursts(Logins(0, 150, 300, 450, 600), 5, Window);

        Assert.Single(result);
    }

    [Fact]
    public void FindBursts_OneSecondOverWindow_IsNotABurst()
    {
        // Le 5e échec arrive 601 s après le 1er : seulement 4 dans toute fenêtre de 10 minutes
        var result = BruteForceAnalyzer.FindBursts(Logins(0, 150, 300, 450, 601), 5, Window);

        Assert.Empty(result);
    }

    [Fact]
    public void FindBursts_ContinuousAttack_IsOneLongBurst()
    {
        // 12 échecs, un toutes les 2 minutes (22 minutes au total) : une seule salve de 12
        var result = BruteForceAnalyzer.FindBursts(Logins(Steps(12, 120)), 5, Window);

        Assert.Single(result);
        Assert.Equal(12, result[0].Count);
    }

    [Fact]
    public void FindBursts_TwoAttacksTwoHoursApart_ReturnsTwoBursts()
    {
        var offsets = Steps(5, 60).Concat(Steps(5, 60, 7200)).ToArray();

        var result = BruteForceAnalyzer.FindBursts(Logins(offsets), 5, Window);

        Assert.Equal(2, result.Count);
        Assert.Equal(5, result[0].Count);
        Assert.Equal(5, result[1].Count);
    }

    [Fact]
    public void FindBursts_KeepsTheEventIdsOfTheBurst()
    {
        var result = BruteForceAnalyzer.FindBursts(Logins(Steps(5, 60)), 5, Window);

        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, result[0].Select(e => e.EventId).ToArray());
    }

    // ---------- ComputeScore ----------

    [Theory]
    [InlineData(Severity.Low, 20)]
    [InlineData(Severity.Medium, 40)]
    [InlineData(Severity.High, 60)]
    [InlineData(Severity.Critical, 80)]
    public void ComputeScore_AtThreshold_IsTheBaseScoreOfTheSeverity(Severity severity, int expected)
    {
        Assert.Equal(expected, BruteForceAnalyzer.ComputeScore(severity, 5, 5));
    }

    [Fact]
    public void ComputeScore_SevenFailuresWithThresholdFive_Is64()
    {
        // Le cas réel de l'alerte 192.0.2.10 : 60 + (7 - 5) * 2
        Assert.Equal(64, BruteForceAnalyzer.ComputeScore(Severity.High, 7, 5));
    }

    [Fact]
    public void ComputeScore_VolumeBonusIsCappedAt20()
    {
        Assert.Equal(80, BruteForceAnalyzer.ComputeScore(Severity.High, 100, 5));
    }

    [Fact]
    public void ComputeScore_NeverExceeds100()
    {
        Assert.Equal(100, BruteForceAnalyzer.ComputeScore(Severity.Critical, 100, 5));
    }

    [Fact]
    public void ComputeScore_BelowThreshold_HasNoNegativeBonus()
    {
        Assert.Equal(40, BruteForceAnalyzer.ComputeScore(Severity.Medium, 3, 5));
    }

    // ---------- SeverityFromScore ----------

    [Theory]
    [InlineData(0, Severity.Low)]
    [InlineData(39, Severity.Low)]
    [InlineData(40, Severity.Medium)]
    [InlineData(59, Severity.Medium)]
    [InlineData(60, Severity.High)]
    [InlineData(79, Severity.High)]
    [InlineData(80, Severity.Critical)]
    [InlineData(100, Severity.Critical)]
    public void SeverityFromScore_UsesTheDocumentedThresholds(int score, Severity expected)
    {
        Assert.Equal(expected, BruteForceAnalyzer.SeverityFromScore(score));
    }
}
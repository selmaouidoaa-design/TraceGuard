using TraceGuard.Models;

namespace TraceGuard.ViewModels;

public static class SeverityBadge
{
    public static string CssClass(Severity severity) => severity switch
    {
        Severity.Critical => "bg-danger",
        Severity.High => "bg-warning text-dark",
        Severity.Medium => "bg-info text-dark",
        _ => "bg-secondary"
    };
}
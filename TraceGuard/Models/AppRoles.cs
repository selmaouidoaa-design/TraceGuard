namespace TraceGuard.Models;

public static class AppRoles
{
    public const string Administrator = "Administrateur";
    public const string Analyst = "Analyste";

    public static readonly string[] All = { Administrator, Analyst };
}
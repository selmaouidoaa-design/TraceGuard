using Microsoft.AspNetCore.Identity;

namespace TraceGuard.Models;

public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }

    // Relation F : un utilisateur peut être affecté à plusieurs incidents
    public ICollection<Incident> AssignedIncidents { get; set; } = new List<Incident>();
}
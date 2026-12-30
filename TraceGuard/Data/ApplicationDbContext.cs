using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Models;

namespace TraceGuard.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<LogSource> LogSources => Set<LogSource>();
    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();
    public DbSet<DetectionRule> DetectionRules => Set<DetectionRule>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<AlertEvent> AlertEvents => Set<AlertEvent>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentEvent> IncidentEvents => Set<IncidentEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // OBLIGATOIRE : configure les tables Identity

        // Relation A : LogSource 1 --- N SecurityEvent
        builder.Entity<SecurityEvent>()
            .HasOne(e => e.LogSource)
            .WithMany(s => s.SecurityEvents)
            .HasForeignKey(e => e.LogSourceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SecurityEvent>()
            .HasIndex(e => e.Timestamp);

        // Relation B : DetectionRule 1 --- N Alert
        builder.Entity<Alert>()
            .HasOne(a => a.DetectionRule)
            .WithMany(r => r.Alerts)
            .HasForeignKey(a => a.DetectionRuleId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relation D : Incident 1 --- N Alert (IncidentId nullable, SANS index unique)
        builder.Entity<Alert>()
            .HasOne(a => a.Incident)
            .WithMany(i => i.Alerts)
            .HasForeignKey(a => a.IncidentId)
            .OnDelete(DeleteBehavior.SetNull);

        // Relation C : Alert N --- N SecurityEvent (clé primaire composite)
        builder.Entity<AlertEvent>()
            .HasKey(ae => new { ae.AlertId, ae.SecurityEventId });

        builder.Entity<AlertEvent>()
            .HasOne(ae => ae.Alert)
            .WithMany(a => a.AlertEvents)
            .HasForeignKey(ae => ae.AlertId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AlertEvent>()
            .HasOne(ae => ae.SecurityEvent)
            .WithMany(e => e.AlertEvents)
            .HasForeignKey(ae => ae.SecurityEventId)
            .OnDelete(DeleteBehavior.Cascade);

        // Relation E : Incident N --- N SecurityEvent (clé primaire composite)
        builder.Entity<IncidentEvent>()
            .HasKey(ie => new { ie.IncidentId, ie.SecurityEventId });

        builder.Entity<IncidentEvent>()
            .HasOne(ie => ie.Incident)
            .WithMany(i => i.IncidentEvents)
            .HasForeignKey(ie => ie.IncidentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<IncidentEvent>()
            .HasOne(ie => ie.SecurityEvent)
            .WithMany(e => e.IncidentEvents)
            .HasForeignKey(ie => ie.SecurityEventId)
            .OnDelete(DeleteBehavior.Cascade);

        // Relation F : ApplicationUser 0..1 --- N Incident
        builder.Entity<Incident>()
            .HasOne(i => i.AssignedTo)
            .WithMany(u => u.AssignedIncidents)
            .HasForeignKey(i => i.AssignedToId)
            .OnDelete(DeleteBehavior.SetNull);

        // Les énumérations sont stockées en texte lisible ("High") plutôt qu'en nombre
        builder.Entity<DetectionRule>().Property(r => r.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Entity<DetectionRule>().Property(r => r.RuleType).HasConversion<string>().HasMaxLength(30);
        builder.Entity<Alert>().Property(a => a.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Entity<Incident>().Property(i => i.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Entity<Incident>().Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
    }
}
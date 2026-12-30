using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Models;

namespace TraceGuard.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<ApplicationDbContext>();

        // 1. Créer les rôles s'ils n'existent pas
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Créer la règle de détection par défaut si aucune règle n'existe
        if (!await db.DetectionRules.AnyAsync())
        {
            db.DetectionRules.Add(new DetectionRule
            {
                Name = "Force brute sur la connexion",
                Description = "Plusieurs échecs de connexion depuis une même adresse IP dans un court intervalle.",
                RuleType = DetectionRuleType.BruteForce,
                Severity = Severity.High,
                IsEnabled = true,
                ThresholdCount = 5,
                TimeWindowMinutes = 10
            });
            await db.SaveChangesAsync();
        }

        // 3. Créer le premier administrateur (identifiants lus dans les User Secrets)
        var email = config["SeedAdmin:Email"];
        var password = config["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return; // pas de configuration : on ne crée pas d'admin
        }

        if (await userManager.FindByEmailAsync(email) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Administrateur",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException("Création de l'administrateur impossible : " + errors);
            }

            await userManager.AddToRoleAsync(admin, AppRoles.Administrator);
        }
    }
}
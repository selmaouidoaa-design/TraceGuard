using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Models;
using TraceGuard.ViewModels;

namespace TraceGuard.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    // GET /Users : liste des comptes
    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users.OrderBy(u => u.Email).ToListAsync();

        var list = new List<UserListItemViewModel>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            list.Add(new UserListItemViewModel
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                Role = string.Join(", ", roles)
            });
        }

        return View(list);
    }

    // GET /Users/Create : affiche le formulaire
    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateUserViewModel { Role = AppRoles.Analyst });
    }

    // POST /Users/Create : crée le compte
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        // Le rôle reçu doit faire partie de la liste officielle
        if (!AppRoles.All.Contains(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Rôle invalide.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
        {
            // Pas de compte sans rôle : on annule la création
            await _userManager.DeleteAsync(user);
            ModelState.AddModelError(string.Empty, "Le rôle n'a pas pu être attribué. Le compte n'a pas été créé.");
            return View(model);
        }

        TempData["Success"] = $"Compte {model.Email} créé avec le rôle {model.Role}.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Users/Delete : supprime un compte
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        // Un administrateur ne peut pas supprimer son propre compte
        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "Vous ne pouvez pas supprimer votre propre compte.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userManager.DeleteAsync(user);
        if (result.Succeeded)
        {
            TempData["Success"] = $"Compte {user.Email} supprimé.";
        }
        else
        {
            TempData["Error"] = "La suppression a échoué.";
        }

        return RedirectToAction(nameof(Index));
    }
}
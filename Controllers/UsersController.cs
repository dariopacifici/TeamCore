using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize(Roles = "Admin,Director,Treasurer")]
public class UsersController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IAuditService _audit;

    public UsersController(TeamCoreDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<IActionResult> Index(string? search, UserRole? roleFilter)
    {
        var query = _db.Users
            .Include(u => u.Athletes)
            .Include(u => u.CoachedTeams)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u => u.FirstName.ToLower().Contains(term) ||
                                     u.LastName.ToLower().Contains(term) ||
                                     u.Email.ToLower().Contains(term));
        }

        if (roleFilter.HasValue)
        {
            query = query.Where(u => u.Role == roleFilter.Value);
        }

        var users = await query.OrderByDescending(u => u.CreatedAt).ToListAsync();
        ViewBag.Search = search;
        ViewBag.RoleFilter = roleFilter;

        return View(users);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRole(int userId, UserRole newRole)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null)
        {
            TempData["ErrorMessage"] = "Utente non trovato.";
            return RedirectToAction(nameof(Index));
        }

        var oldRole = user.Role;
        user.Role = newRole;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            action: "UPDATE_USER_ROLE",
            entity: "User",
            entityId: user.Id.ToString(),
            details: $"Ruolo aggiornato da {oldRole} a {newRole} per {user.FullName} ({user.Email})"
        );

        TempData["SuccessMessage"] = $"Ruolo di {user.FullName} aggiornato con successo a {newRole}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int userId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null)
        {
            TempData["ErrorMessage"] = "Utente non trovato.";
            return RedirectToAction(nameof(Index));
        }

        user.Active = !user.Active;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            action: user.Active ? "ACTIVATE_USER" : "DEACTIVATE_USER",
            entity: "User",
            entityId: user.Id.ToString(),
            details: $"Stato utente {user.FullName} impostato su {(user.Active ? "Attivo" : "Disattivato")}"
        );

        TempData["SuccessMessage"] = $"Utente {user.FullName} {(user.Active ? "attivato" : "disattivato")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int userId, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            TempData["ErrorMessage"] = "La password deve contenere almeno 6 caratteri.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _db.Users.FindAsync(userId);
        if (user == null)
        {
            TempData["ErrorMessage"] = "Utente non trovato.";
            return RedirectToAction(nameof(Index));
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            action: "RESET_PASSWORD",
            entity: "User",
            entityId: user.Id.ToString(),
            details: $"Password reimpostata dall'amministratore per {user.FullName} ({user.Email})"
        );

        TempData["SuccessMessage"] = $"Password reimpostata con successo per {user.FullName}.";
        return RedirectToAction(nameof(Index));
    }
}


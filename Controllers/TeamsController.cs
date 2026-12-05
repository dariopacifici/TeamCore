using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize]
public class TeamsController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IAuditService _audit;

    public TeamsController(TeamCoreDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<IActionResult> Index(int? id)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Member";
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var teams = await _db.Teams
            .Include(t => t.Section)
            .Include(t => t.Season)
            .Include(t => t.Coach)
            .Include(t => t.Enrollments)
            .Where(t => t.Season.Active)
            .OrderBy(t => t.Name)
            .ToListAsync();

        ViewBag.Teams = teams;
        ViewBag.Coaches = await _db.Users.Where(u => u.Role == UserRole.Coach || u.Role == UserRole.Director).OrderBy(u => u.LastName).ToListAsync();

        var selectedTeamId = id ?? teams.FirstOrDefault()?.Id;
        Team? selectedTeam = null;

        if (selectedTeamId.HasValue)
        {
            selectedTeam = await _db.Teams
                .Include(t => t.Section)
                .Include(t => t.Season)
                .Include(t => t.Coach)
                .Include(t => t.Enrollments.Where(e => e.Status != EnrollmentStatus.Withdrawn))
                    .ThenInclude(e => e.Athlete)
                        .ThenInclude(a => a.Account)
                .Include(t => t.Enrollments)
                    .ThenInclude(e => e.Charges)
                .FirstOrDefaultAsync(t => t.Id == selectedTeamId.Value);
        }

        return View(selectedTeam);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string category, int? coachId, decimal annualFeeEuros, int installments)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Nome squadra obbligatorio.";
            return RedirectToAction(nameof(Index));
        }

        var activeSeason = await _db.Seasons.FirstOrDefaultAsync(s => s.Active) ?? await _db.Seasons.FirstOrDefaultAsync();
        var volleySection = await _db.Sections.FirstOrDefaultAsync() ?? new Section { Name = "Pallavolo" };

        var team = new Team
        {
            Name = name.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "Campionato Federale" : category.Trim(),
            CoachId = coachId,
            SectionId = volleySection.Id,
            SeasonId = activeSeason?.Id ?? 1,
            AnnualFeeCents = (int)Math.Round(annualFeeEuros * 100),
            Installments = Math.Max(1, installments)
        };

        _db.Teams.Add(team);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("CREATE_TEAM", "Team", team.Id.ToString(), $"Creata nuova squadra: {team.Name} (Quota € {annualFeeEuros:F2})");

        TempData["SuccessMessage"] = $"Squadra '{team.Name}' creata con successo.";
        return RedirectToAction(nameof(Index), new { id = team.Id });
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string name, string category, int? coachId, decimal annualFeeEuros, int installments)
    {
        var team = await _db.Teams.FindAsync(id);
        if (team == null)
        {
            TempData["ErrorMessage"] = "Squadra non trovata.";
            return RedirectToAction(nameof(Index));
        }

        team.Name = name.Trim();
        team.Category = string.IsNullOrWhiteSpace(category) ? "Campionato Federale" : category.Trim();
        team.CoachId = coachId;
        team.AnnualFeeCents = (int)Math.Round(annualFeeEuros * 100);
        team.Installments = Math.Max(1, installments);

        await _db.SaveChangesAsync();

        await _audit.LogAsync("EDIT_TEAM", "Team", team.Id.ToString(), $"Modificati parametri squadra: {team.Name}");

        TempData["SuccessMessage"] = $"Dati della squadra '{team.Name}' aggiornati con successo.";
        return RedirectToAction(nameof(Index), new { id = team.Id });
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var team = await _db.Teams.Include(t => t.Enrollments).FirstOrDefaultAsync(t => t.Id == id);
        if (team == null)
        {
            TempData["ErrorMessage"] = "Squadra non trovata.";
            return RedirectToAction(nameof(Index));
        }

        if (team.Enrollments.Any(e => e.Status != EnrollmentStatus.Withdrawn))
        {
            TempData["ErrorMessage"] = "Impossibile eliminare una squadra con atleti tesserati attivi. Riassegna o revoca prima i tesseramenti.";
            return RedirectToAction(nameof(Index), new { id = team.Id });
        }

        var teamName = team.Name;
        _db.Teams.Remove(team);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("DELETE_TEAM", "Team", id.ToString(), $"Eliminata squadra: {teamName}");

        TempData["SuccessMessage"] = $"Squadra '{teamName}' eliminata.";
        return RedirectToAction(nameof(Index));
    }
}

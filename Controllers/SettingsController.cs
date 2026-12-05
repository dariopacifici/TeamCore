using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize(Roles = "Admin,Director,Treasurer")]
public class SettingsController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IAuditService _audit;

    public SettingsController(TeamCoreDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<IActionResult> Index()
    {
        var club = await _db.Clubs.FirstOrDefaultAsync() ?? new Club();
        var venues = await _db.Venues.Include(v => v.Events).ToListAsync();
        var seasons = await _db.Seasons.OrderByDescending(s => s.StartDate).ToListAsync();
        var sections = await _db.Sections.ToListAsync();

        ViewBag.Venues = venues;
        ViewBag.Seasons = seasons;
        ViewBag.Sections = sections;

        return View(club);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateClub(Club model)
    {
        var club = await _db.Clubs.FirstOrDefaultAsync();
        if (club == null)
        {
            club = new Club();
            _db.Clubs.Add(club);
        }

        club.Name = model.Name;
        club.Address = model.Address;
        club.City = model.City;
        club.Email = model.Email;
        club.Phone = model.Phone;
        club.Website = model.Website;
        club.VatNumber = model.VatNumber;
        club.Iban = model.Iban;
        club.SiblingDiscountPct = model.SiblingDiscountPct;
        club.DefaultInstallments = model.DefaultInstallments;
        club.ReminderDaysBefore = model.ReminderDaysBefore;
        club.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            action: "UPDATE_CLUB_SETTINGS",
            entity: "Club",
            entityId: club.Id.ToString(),
            details: $"Aggiornate impostazioni societarie TC (IBAN: {club.Iban}, Sconto Fratelli: {club.SiblingDiscountPct}%)"
        );

        TempData["SuccessMessage"] = "Parametri societari salvati con successo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVenue(string name, string address, string? notes)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(address))
        {
            TempData["ErrorMessage"] = "Nome e indirizzo dell'impianto sono obbligatori.";
            return RedirectToAction(nameof(Index));
        }

        var venue = new Venue
        {
            Name = name.Trim(),
            Address = address.Trim(),
            Notes = notes?.Trim()
        };

        _db.Venues.Add(venue);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("CREATE_VENUE", "Venue", venue.Id.ToString(), $"Aggiunto impianto sportivo: {venue.Name}");

        TempData["SuccessMessage"] = $"Impianto sportivo '{venue.Name}' aggiunto con successo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateVenue(int id, string name, string address, string? notes)
    {
        var venue = await _db.Venues.FindAsync(id);
        if (venue == null)
        {
            TempData["ErrorMessage"] = "Impianto sportivo non trovato.";
            return RedirectToAction(nameof(Index));
        }

        venue.Name = name.Trim();
        venue.Address = address.Trim();
        venue.Notes = notes?.Trim();

        await _db.SaveChangesAsync();

        await _audit.LogAsync("UPDATE_VENUE", "Venue", venue.Id.ToString(), $"Modificato impianto sportivo: {venue.Name}");

        TempData["SuccessMessage"] = $"Impianto '{venue.Name}' aggiornato con successo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVenue(int id, string confirmVenueName)
    {
        var venue = await _db.Venues.Include(v => v.Events).FirstOrDefaultAsync(v => v.Id == id);
        if (venue == null)
        {
            TempData["ErrorMessage"] = "Impianto sportivo non trovato.";
            return RedirectToAction(nameof(Index));
        }

        // DOPPIA CONFERMA: verifica corrispondenza nome impianto
        if (string.IsNullOrWhiteSpace(confirmVenueName) || !string.Equals(confirmVenueName.Trim(), venue.Name.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = $"Cancellazione annullata: per la doppia conferma è necessario digitare esattamente il nome dell'impianto ('{venue.Name}').";
            return RedirectToAction(nameof(Index));
        }

        var venueName = venue.Name;

        // Disaccoppia gli eventi per non perdere il calendario gare
        foreach (var ev in venue.Events)
        {
            ev.VenueId = null;
        }

        _db.Venues.Remove(venue);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("DELETE_VENUE", "Venue", id.ToString(), $"Eliminato definitivamente impianto sportivo: {venueName}");

        TempData["SuccessMessage"] = $"L'impianto sportivo '{venueName}' è stato eliminato con successo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSeason(string name, DateTime startDate, DateTime endDate, bool active)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Nome stagione obbligatorio.";
            return RedirectToAction(nameof(Index));
        }

        if (active)
        {
            var otherSeasons = await _db.Seasons.ToListAsync();
            foreach (var s in otherSeasons) s.Active = false;
        }

        var season = new Season
        {
            Name = name.Trim(),
            StartDate = startDate,
            EndDate = endDate,
            Active = active
        };

        _db.Seasons.Add(season);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("CREATE_SEASON", "Season", season.Id.ToString(), $"Creata stagione sportiva {season.Name}");

        TempData["SuccessMessage"] = $"Stagione sportiva '{season.Name}' creata con successo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSeason(int id)
    {
        var season = await _db.Seasons.Include(s => s.Teams).FirstOrDefaultAsync(s => s.Id == id);
        if (season == null)
        {
            TempData["ErrorMessage"] = "Stagione non trovata.";
            return RedirectToAction(nameof(Index));
        }

        if (season.Active)
        {
            TempData["ErrorMessage"] = "Non è possibile eliminare la stagione sportiva attualmente attiva.";
            return RedirectToAction(nameof(Index));
        }

        if (season.Teams.Any())
        {
            TempData["ErrorMessage"] = "Non è possibile eliminare una stagione con squadre collegate. Sposta prima le squadre o archiviala.";
            return RedirectToAction(nameof(Index));
        }

        _db.Seasons.Remove(season);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("DELETE_SEASON", "Season", id.ToString(), $"Eliminata stagione: {season.Name}");

        TempData["SuccessMessage"] = $"Stagione '{season.Name}' rimossa.";
        return RedirectToAction(nameof(Index));
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize]
public class CalendarController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IAuditService _audit;

    public CalendarController(TeamCoreDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<IActionResult> Index(EventType? type, int? teamId, int? venueId)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Member";
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var query = _db.Events
            .Include(e => e.Team).ThenInclude(t => t!.Section)
            .Include(e => e.Venue)
            .Include(e => e.Attendances).ThenInclude(a => a.Athlete)
            .AsQueryable();

        if (type.HasValue) query = query.Where(e => e.Type == type.Value);
        if (teamId.HasValue) query = query.Where(e => e.TeamId == teamId.Value);
        if (venueId.HasValue) query = query.Where(e => e.VenueId == venueId.Value);

        ViewBag.Venues = await _db.Venues.OrderBy(v => v.Name).ToListAsync();
        ViewBag.Teams = await _db.Teams.Where(t => t.Season.Active).OrderBy(t => t.Name).ToListAsync();
        ViewBag.Enrollments = await _db.Enrollments.Include(e => e.Athlete).Where(e => e.Status != EnrollmentStatus.Withdrawn).ToListAsync();
        ViewBag.SelectedType = type;
        ViewBag.SelectedTeamId = teamId;
        ViewBag.SelectedVenueId = venueId;

        // Se Genitore, prendi gli ID dei propri atleti per l'RSVP diretto
        if (role == "Member")
        {
            var myAthletes = await _db.Athletes.Where(a => a.AccountId == userId).ToListAsync();
            ViewBag.MyAthleteIds = myAthletes.Select(a => a.Id).ToList();
        }

        var events = await query.OrderBy(e => e.StartAt).ToListAsync();
        return View(events);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director,Coach")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEvent(string title, EventType type, int? teamId, int? venueId, DateTime startAt, DateTime? endAt, string? opponent, string? homeAway, string? notes)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            TempData["ErrorMessage"] = "Titolo evento obbligatorio.";
            return RedirectToAction(nameof(Index));
        }

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var ev = new Event
        {
            Title = title.Trim(),
            Type = type,
            TeamId = teamId,
            VenueId = venueId,
            StartAt = startAt,
            EndAt = endAt,
            Opponent = opponent?.Trim(),
            HomeAway = homeAway ?? "Casa",
            Notes = notes?.Trim(),
            CreatedById = userId
        };

        _db.Events.Add(ev);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("CREATE_EVENT", "Event", ev.Id.ToString(), $"Creato evento: {ev.Title} ({ev.Type})");

        TempData["SuccessMessage"] = $"Evento '{ev.Title}' programmato con successo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director,Coach")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditEvent(int id, string title, EventType type, int? teamId, int? venueId, DateTime startAt, DateTime? endAt, string? opponent, string? homeAway, string? notes)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev == null)
        {
            TempData["ErrorMessage"] = "Evento non trovato.";
            return RedirectToAction(nameof(Index));
        }

        ev.Title = title.Trim();
        ev.Type = type;
        ev.TeamId = teamId;
        ev.VenueId = venueId;
        ev.StartAt = startAt;
        ev.EndAt = endAt;
        ev.Opponent = opponent?.Trim();
        ev.HomeAway = homeAway ?? "Casa";
        ev.Notes = notes?.Trim();

        await _db.SaveChangesAsync();

        await _audit.LogAsync("EDIT_EVENT", "Event", ev.Id.ToString(), $"Modificato evento: {ev.Title}");

        TempData["SuccessMessage"] = $"Evento '{ev.Title}' aggiornato.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director,Coach")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        var ev = await _db.Events.Include(e => e.Attendances).FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null)
        {
            TempData["ErrorMessage"] = "Evento non trovato.";
            return RedirectToAction(nameof(Index));
        }

        var title = ev.Title;
        _db.Attendances.RemoveRange(ev.Attendances);
        _db.Events.Remove(ev);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("DELETE_EVENT", "Event", id.ToString(), $"Eliminato evento calendario: {title}");

        TempData["SuccessMessage"] = $"Evento '{title}' eliminato dal calendario.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director,Coach")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendConvocations(int eventId, List<int> selectedAthleteIds)
    {
        var ev = await _db.Events.Include(e => e.Team).FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null) return NotFound();

        ev.ConvocationsSent = true;

        foreach (var aid in selectedAthleteIds)
        {
            var att = await _db.Attendances.FirstOrDefaultAsync(a => a.EventId == eventId && a.AthleteId == aid);
            if (att == null)
            {
                att = new Attendance
                {
                    EventId = eventId,
                    AthleteId = aid,
                    Convoked = true,
                    Rsvp = RsvpStatus.Pending
                };
                _db.Attendances.Add(att);
            }
            else
            {
                att.Convoked = true;
            }

            var athlete = await _db.Athletes.FindAsync(aid);
            if (athlete != null)
            {
                _db.Notifications.Add(new Notification
                {
                    UserId = athlete.AccountId,
                    Title = $"Convocazione: {ev.Title}",
                    Body = $"{athlete.FullName} è stato convocato per {ev.StartAt:dd/MM/yyyy HH:mm} presso {ev.Venue?.Name ?? "Impianto sociale"}.",
                    Link = "/Calendar"
                });
            }
        }
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Convocazioni inviate con successo a {selectedAthleteIds.Count} atleti!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rsvp(int eventId, int athleteId, RsvpStatus rsvp)
    {
        var att = await _db.Attendances.FirstOrDefaultAsync(a => a.EventId == eventId && a.AthleteId == athleteId);
        if (att == null)
        {
            att = new Attendance
            {
                EventId = eventId,
                AthleteId = athleteId,
                Convoked = true,
                Rsvp = rsvp,
                RespondedAt = DateTime.UtcNow
            };
            _db.Attendances.Add(att);
        }
        else
        {
            att.Rsvp = rsvp;
            att.RespondedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = rsvp == RsvpStatus.Confirmed ? "Presenza confermata!" : "Assenza comunicata.";
        return RedirectToAction(nameof(Index));
    }
}

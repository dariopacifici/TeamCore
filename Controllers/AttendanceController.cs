using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;

namespace TeamCore.Controllers;

[Authorize(Roles = "Admin,Director,Coach")]
public class AttendanceController : Controller
{
    private readonly TeamCoreDbContext _db;

    public AttendanceController(TeamCoreDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int? eventId)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Coach";
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var trainingsQuery = _db.Events
            .Include(e => e.Team)
            .Where(e => e.Type == EventType.Training);

        if (role == "Coach")
        {
            trainingsQuery = trainingsQuery.Where(e => e.Team!.CoachId == userId);
        }

        var trainings = await trainingsQuery.OrderByDescending(e => e.StartAt).Take(20).ToListAsync();
        ViewBag.Trainings = trainings;

        var selectedId = eventId ?? trainings.FirstOrDefault()?.Id;
        Event? selectedEvent = null;

        if (selectedId.HasValue)
        {
            selectedEvent = await _db.Events
                .Include(e => e.Team)
                .Include(e => e.Attendances).ThenInclude(a => a.Athlete)
                .FirstOrDefaultAsync(e => e.Id == selectedId.Value);

            if (selectedEvent != null && selectedEvent.TeamId.HasValue)
            {
                // Carica roster completo
                ViewBag.Roster = await _db.Enrollments
                    .Include(e => e.Athlete).ThenInclude(a => a.Account)
                    .Where(e => e.TeamId == selectedEvent.TeamId.Value && e.Status != EnrollmentStatus.Withdrawn)
                    .OrderBy(e => e.Athlete.LastName)
                    .Select(e => e.Athlete)
                    .ToListAsync();
            }
        }

        return View(selectedEvent);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int eventId, List<int> presentAthleteIds)
    {
        var ev = await _db.Events.Include(e => e.Team).FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null || !ev.TeamId.HasValue) return NotFound();

        var roster = await _db.Enrollments
            .Where(e => e.TeamId == ev.TeamId.Value && e.Status != EnrollmentStatus.Withdrawn)
            .Select(e => e.AthleteId)
            .ToListAsync();

        var existing = await _db.Attendances.Where(a => a.EventId == eventId).ToListAsync();

        foreach (var athleteId in roster)
        {
            var att = existing.FirstOrDefault(a => a.AthleteId == athleteId);
            var isPresent = presentAthleteIds.Contains(athleteId);

            if (att == null)
            {
                _db.Attendances.Add(new Attendance
                {
                    EventId = eventId,
                    AthleteId = athleteId,
                    Present = isPresent
                });
            }
            else
            {
                att.Present = isPresent;
            }
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Registro presenze salvato con successo!";
        return RedirectToAction(nameof(Index), new { eventId });
    }
}


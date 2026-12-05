using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IFinanceService _finance;

    public DashboardController(TeamCoreDbContext db, IFinanceService finance)
    {
        _db = db;
        _finance = finance;
    }

    public async Task<IActionResult> Index()
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Member";
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        ViewBag.Role = role;
        ViewBag.UserId = userId;

        // Prossimi eventi e ultime notizie per tutti
        ViewBag.UpcomingEvents = await _db.Events
            .Include(e => e.Team)
            .Include(e => e.Venue)
            .Where(e => e.StartAt >= DateTime.Today)
            .OrderBy(e => e.StartAt)
            .Take(5)
            .ToListAsync();

        ViewBag.LatestPosts = await _db.Posts
            .Include(p => p.Author)
            .Include(p => p.Team)
            .OrderByDescending(p => p.Pinned)
            .ThenByDescending(p => p.CreatedAt)
            .Take(4)
            .ToListAsync();

        // Specifiche per ruolo
        if (role == "Admin" || role == "Director")
        {
            ViewBag.ActiveAthletesCount = await _db.Athletes.CountAsync(a => a.Enrollments.Any(e => e.Status == EnrollmentStatus.Active));
            ViewBag.TeamsCount = await _db.Teams.CountAsync(t => t.Season.Active);
            ViewBag.PendingEnrollmentsCount = await _db.Enrollments.CountAsync(e => e.Status == EnrollmentStatus.Pending);
            ViewBag.ExpiringCerts = await _db.Athletes
                .Where(a => a.MedicalCertExpiry != null && a.MedicalCertExpiry <= DateTime.Today.AddDays(30))
                .OrderBy(a => a.MedicalCertExpiry)
                .Take(10)
                .ToListAsync();
        }

        if (role == "Admin" || role == "Treasurer")
        {
            var paidCharges = await _db.Charges.Where(c => c.Status == ChargeStatus.Paid).ToListAsync();
            var pendingCharges = await _db.Charges.Where(c => c.Status == ChargeStatus.Pending).ToListAsync();
            var overdueCharges = pendingCharges.Where(c => c.DueDate < DateTime.Today).ToList();

            ViewBag.TotalCollected = paidCharges.Sum(c => c.AmountCents);
            ViewBag.TotalPending = pendingCharges.Sum(c => c.AmountCents);
            ViewBag.TotalOverdue = overdueCharges.Sum(c => c.AmountCents);
            ViewBag.OverdueCount = overdueCharges.Count;
            ViewBag.AwaitingValidationCount = await _db.Charges.CountAsync(c => c.Status == ChargeStatus.AwaitingValidation);
            ViewBag.OrdersToProcess = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Paid || o.Status == OrderStatus.Ready);
        }

        if (role == "Coach")
        {
            var coachedTeams = await _db.Teams
                .Where(t => t.CoachId == userId && t.Season.Active)
                .Include(t => t.Enrollments)
                .ToListAsync();

            ViewBag.CoachedTeams = coachedTeams;
            ViewBag.CoachedAthletesCount = coachedTeams.SelectMany(t => t.Enrollments).Count(e => e.Status == EnrollmentStatus.Active);
            ViewBag.PendingRsvps = await _db.Attendances
                .CountAsync(a => a.Convoked && a.Rsvp == RsvpStatus.Pending && a.Event.StartAt >= DateTime.Today && a.Event.Team!.CoachId == userId);
        }

        if (role == "Member")
        {
            var myAthletes = await _db.Athletes
                .Where(a => a.AccountId == userId)
                .Include(a => a.Enrollments).ThenInclude(e => e.Team)
                .ToListAsync();

            var athleteIds = myAthletes.Select(a => a.Id).ToList();

            ViewBag.MyAthletes = myAthletes;
            ViewBag.OpenCharges = await _db.Charges
                .Include(c => c.Athlete)
                .Where(c => athleteIds.Contains(c.AthleteId) && (c.Status == ChargeStatus.Pending || c.Status == ChargeStatus.AwaitingValidation))
                .OrderBy(c => c.DueDate)
                .ToListAsync();

            ViewBag.ConvocationsToRsvp = await _db.Attendances
                .Include(a => a.Event).ThenInclude(e => e.Venue)
                .Include(a => a.Athlete)
                .Where(a => athleteIds.Contains(a.AthleteId) && a.Convoked && a.Event.StartAt >= DateTime.Today)
                .OrderBy(a => a.Event.StartAt)
                .ToListAsync();
        }

        return View();
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunReminders()
    {
        var count = await _finance.RunPaymentRemindersAsync(force: true);
        TempData["SuccessMessage"] = $"Solleciti di pagamento eseguiti con successo: inviate {count} notifiche agli atleti/genitori.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rsvp(int eventId, int athleteId, RsvpStatus rsvp)
    {
        var att = await _db.Attendances.FirstOrDefaultAsync(a => a.EventId == eventId && a.AthleteId == athleteId);
        if (att != null)
        {
            att.Rsvp = rsvp;
            att.RespondedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = rsvp == RsvpStatus.Confirmed ? "Presenza confermata!" : "Assenza comunicata.";
        }
        return RedirectToAction(nameof(Index));
    }
}


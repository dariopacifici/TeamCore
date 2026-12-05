using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize]
public class AthletesController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IFinanceService _finance;
    private readonly IAuditService _audit;

    public AthletesController(TeamCoreDbContext db, IFinanceService finance, IAuditService audit)
    {
        _db = db;
        _finance = finance;
        _audit = audit;
    }

    public async Task<IActionResult> Index(int? teamId, string? search)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Member";
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var query = _db.Athletes
            .Include(a => a.Account)
            .Include(a => a.Enrollments).ThenInclude(e => e.Team).ThenInclude(t => t.Section)
            .AsQueryable();

        // RBAC: I genitori vedono solo i propri atleti; gli allenatori vedono gli atleti delle proprie squadre
        if (role == "Member")
        {
            query = query.Where(a => a.AccountId == userId);
        }
        else if (role == "Coach")
        {
            query = query.Where(a => a.Enrollments.Any(e => e.Team.CoachId == userId && e.Status != EnrollmentStatus.Withdrawn));
        }

        if (teamId.HasValue)
        {
            query = query.Where(a => a.Enrollments.Any(e => e.TeamId == teamId.Value));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(a => a.FirstName.ToLower().Contains(s) || a.LastName.ToLower().Contains(s) || (a.FiscalCode != null && a.FiscalCode.ToLower().Contains(s)));
        }

        ViewBag.Teams = await _db.Teams.Where(t => t.Season.Active).OrderBy(t => t.Name).ToListAsync();
        ViewBag.Parents = await _db.Users.Where(u => u.Role == UserRole.Member).OrderBy(u => u.LastName).ToListAsync();
        ViewBag.SelectedTeamId = teamId;
        ViewBag.Search = search;

        var athletes = await query.OrderBy(a => a.LastName).ThenBy(a => a.FirstName).ToListAsync();
        return View(athletes);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string firstName, string lastName, DateTime birthDate, string? fiscalCode, string? gender, int? accountId, DateTime? medicalCertExpiry, string? defaultSize, string? notes)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            TempData["ErrorMessage"] = "Nome e cognome sono campi obbligatori.";
            return RedirectToAction(nameof(Index));
        }

        var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var targetAccountId = accountId ?? currentUserId;

        var athlete = new Athlete
        {
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            BirthDate = birthDate,
            FiscalCode = fiscalCode?.Trim().ToUpper(),
            Gender = gender,
            AccountId = targetAccountId,
            MedicalCertExpiry = medicalCertExpiry,
            DefaultSize = defaultSize,
            Notes = notes?.Trim()
        };

        _db.Athletes.Add(athlete);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("CREATE_ATHLETE", "Athlete", athlete.Id.ToString(), $"Creata anagrafica atleta: {athlete.FullName}");

        TempData["SuccessMessage"] = $"Atleta {athlete.FullName} inserito con successo nell'anagrafica.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string firstName, string lastName, DateTime birthDate, string? fiscalCode, string? gender, DateTime? medicalCertExpiry, string? defaultSize, string? notes)
    {
        var athlete = await _db.Athletes.FindAsync(id);
        if (athlete == null)
        {
            TempData["ErrorMessage"] = "Atleta non trovato.";
            return RedirectToAction(nameof(Index));
        }

        athlete.FirstName = firstName.Trim();
        athlete.LastName = lastName.Trim();
        athlete.BirthDate = birthDate;
        athlete.FiscalCode = fiscalCode?.Trim().ToUpper();
        athlete.Gender = gender;
        athlete.MedicalCertExpiry = medicalCertExpiry;
        athlete.DefaultSize = defaultSize;
        athlete.Notes = notes?.Trim();

        await _db.SaveChangesAsync();

        await _audit.LogAsync("EDIT_ATHLETE", "Athlete", athlete.Id.ToString(), $"Modificati dati anagrafici atleta: {athlete.FullName}");

        TempData["SuccessMessage"] = $"Dati anagrafici di {athlete.FullName} aggiornati con successo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string confirmLastName)
    {
        var athlete = await _db.Athletes
            .Include(a => a.Enrollments)
            .Include(a => a.Charges)
            .Include(a => a.Attendances)
            .Include(a => a.Orders)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (athlete == null)
        {
            TempData["ErrorMessage"] = "Atleta non trovato.";
            return RedirectToAction(nameof(Index));
        }

        // DOPPIA CONFERMA: verifica che il cognome digitato corrisponda
        if (string.IsNullOrWhiteSpace(confirmLastName) || !string.Equals(confirmLastName.Trim(), athlete.LastName.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = $"Cancellazione annullata: per la doppia conferma è necessario digitare esattamente il cognome dell'atleta ('{athlete.LastName}').";
            return RedirectToAction(nameof(Index));
        }

        var athleteName = athlete.FullName;

        // Rimuove o disaccoppia entità correlate
        _db.Attendances.RemoveRange(athlete.Attendances);
        _db.Charges.RemoveRange(athlete.Charges);
        _db.Enrollments.RemoveRange(athlete.Enrollments);
        _db.Athletes.Remove(athlete);

        await _db.SaveChangesAsync();

        await _audit.LogAsync("DELETE_ATHLETE", "Athlete", id.ToString(), $"Eliminata definitivamente anagrafica atleta: {athleteName}");

        TempData["SuccessMessage"] = $"L'atleta {athleteName} e tutti i dati associati sono stati eliminati definitivamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Enroll()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        ViewBag.MyAthletes = await _db.Athletes.Where(a => a.AccountId == userId).ToListAsync();
        ViewBag.Teams = await _db.Teams
            .Include(t => t.Section)
            .Include(t => t.Season)
            .Where(t => t.Season.Active)
            .OrderBy(t => t.Name)
            .ToListAsync();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(int? existingAthleteId, string? newFirstName, string? newLastName, DateTime? newBirthDate, string? newFiscalCode, int teamId, string baseKitSize, DateTime? medicalCertExpiry, string? notes)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        Athlete? athlete;

        if (existingAthleteId.HasValue && existingAthleteId.Value > 0)
        {
            athlete = await _db.Athletes.FirstOrDefaultAsync(a => a.Id == existingAthleteId.Value && a.AccountId == userId);
            if (athlete == null)
            {
                TempData["ErrorMessage"] = "Atleta non trovato.";
                return RedirectToAction(nameof(Enroll));
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(newFirstName) || string.IsNullOrWhiteSpace(newLastName) || !newBirthDate.HasValue)
            {
                TempData["ErrorMessage"] = "Compila tutti i dati anagrafici dell'atleta.";
                return RedirectToAction(nameof(Enroll));
            }

            athlete = new Athlete
            {
                FirstName = newFirstName.Trim(),
                LastName = newLastName.Trim(),
                BirthDate = newBirthDate.Value,
                FiscalCode = newFiscalCode?.Trim().ToUpper(),
                AccountId = userId,
                DefaultSize = baseKitSize,
                MedicalCertExpiry = medicalCertExpiry
            };
            _db.Athletes.Add(athlete);
            await _db.SaveChangesAsync();
        }

        // Verifica duplicato iscrizione
        var exists = await _db.Enrollments.AnyAsync(e => e.AthleteId == athlete.Id && e.TeamId == teamId && e.Status != EnrollmentStatus.Withdrawn);
        if (exists)
        {
            TempData["ErrorMessage"] = "L'atleta è già iscritto a questa squadra per la stagione attiva.";
            return RedirectToAction(nameof(Index));
        }

        var enrollment = new Enrollment
        {
            AthleteId = athlete.Id,
            TeamId = teamId,
            BaseKitSize = baseKitSize,
            Notes = notes,
            Status = EnrollmentStatus.Pending
        };
        _db.Enrollments.Add(enrollment);
        await _db.SaveChangesAsync();

        // Genera rate quota con sconto fratelli automatico
        await _finance.CreateEnrollmentChargesAsync(enrollment);

        // Genera automaticamente ordine di magazzino per il Kit Gara Ufficiale di tesseramento
        var kitProduct = await _db.Products
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Name.Contains("Kit Gara"));
        if (kitProduct != null)
        {
            var variant = kitProduct.Variants.FirstOrDefault(v => v.Size == baseKitSize)
                          ?? kitProduct.Variants.FirstOrDefault();
            if (variant != null)
            {
                var order = new Order
                {
                    AthleteId = athlete.Id,
                    PlacedById = userId,
                    Reason = OrderReason.Enrollment,
                    Status = OrderStatus.Paid, // Compreso nella quota di iscrizione
                    TotalCents = kitProduct.PriceCents,
                    Notes = $"Kit gara di base tesseramento stagionale (Taglia: {baseKitSize})",
                    CreatedAt = DateTime.UtcNow,
                    Items = new List<OrderItem>
                    {
                        new OrderItem
                        {
                            VariantId = variant.Id,
                            Quantity = 1,
                            UnitPriceCents = kitProduct.PriceCents
                        }
                    }
                };
                if (variant.Stock > 0)
                {
                    variant.Stock--;
                }
                _db.Orders.Add(order);
                await _db.SaveChangesAsync();
            }
        }

        await _audit.LogAsync("ENROLLMENT", "Enrollment", enrollment.Id.ToString(), $"Nuovo tesseramento atleta {athlete.FullName} nella squadra ID {teamId}", userId);

        TempData["SuccessMessage"] = $"Tesseramento di {athlete.FullName} completato! Le rate della quota associativa sono state generate.";
        return RedirectToAction("Index", "Payments");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCertificate(int athleteId, DateTime medicalCertExpiry)
    {
        var athlete = await _db.Athletes.FindAsync(athleteId);
        if (athlete == null) return NotFound();

        athlete.MedicalCertExpiry = medicalCertExpiry;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Data visita medica aggiornata al {medicalCertExpiry:dd/MM/yyyy} per {athlete.FullName}.";
        return RedirectToAction(nameof(Index));
    }
}

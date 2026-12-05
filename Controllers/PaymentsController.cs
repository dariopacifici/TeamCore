using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize]
public class PaymentsController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IFinanceService _finance;
    private readonly IAuditService _audit;
    private readonly IWebHostEnvironment _env;

    public PaymentsController(TeamCoreDbContext db, IFinanceService finance, IAuditService audit, IWebHostEnvironment env)
    {
        _db = db;
        _finance = finance;
        _audit = audit;
        _env = env;
    }

    public async Task<IActionResult> Index(string? status, string? search)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Member";
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        if (role == "Director")
        {
            TempData["ErrorMessage"] = "L'area pagamenti e tesoreria è riservata all'amministrazione.";
            return RedirectToAction("Index", "Dashboard");
        }

        var query = _db.Charges
            .Include(c => c.Athlete).ThenInclude(a => a.Account)
            .Include(c => c.Athlete).ThenInclude(a => a.Enrollments).ThenInclude(e => e.Team)
            .AsQueryable();

        if (role == "Member")
        {
            query = query.Where(c => c.Athlete.AccountId == userId);
        }
        else if (role == "Coach")
        {
            query = query.Where(c => c.Athlete.Enrollments.Any(e => e.Team.CoachId == userId && e.Status != EnrollmentStatus.Withdrawn));
        }

        if (status == "Overdue")
        {
            query = query.Where(c => c.Status == ChargeStatus.Pending && c.DueDate < DateTime.Today);
        }
        else if (status == "Pending")
        {
            query = query.Where(c => c.Status == ChargeStatus.Pending);
        }
        else if (status == "AwaitingValidation")
        {
            query = query.Where(c => c.Status == ChargeStatus.AwaitingValidation);
        }
        else if (status == "Paid")
        {
            query = query.Where(c => c.Status == ChargeStatus.Paid);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(c => c.Description.ToLower().Contains(s) ||
                                     c.Athlete.FirstName.ToLower().Contains(s) ||
                                     c.Athlete.LastName.ToLower().Contains(s) ||
                                     (c.ReceiptNumber != null && c.ReceiptNumber.ToLower().Contains(s)));
        }

        // Summary KPI per Tesoriere
        if (role == "Admin" || role == "Treasurer")
        {
            var all = await _db.Charges.ToListAsync();
            ViewBag.TotalCollected = all.Where(c => c.Status == ChargeStatus.Paid).Sum(c => c.AmountCents);
            ViewBag.TotalPending = all.Where(c => c.Status == ChargeStatus.Pending).Sum(c => c.AmountCents);
            ViewBag.TotalOverdue = all.Where(c => c.Status == ChargeStatus.Pending && c.DueDate < DateTime.Today).Sum(c => c.AmountCents);
            ViewBag.AwaitingCount = all.Count(c => c.Status == ChargeStatus.AwaitingValidation);
            ViewBag.Athletes = await _db.Athletes.OrderBy(a => a.LastName).ThenBy(a => a.FirstName).ToListAsync();
        }

        ViewBag.SelectedStatus = status;
        ViewBag.Search = search;

        var charges = await query.OrderBy(c => c.DueDate).ToListAsync();
        return View(charges);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCharge(int athleteId, string description, decimal amountEuros, DateTime dueDate, ChargeType type)
    {
        if (string.IsNullOrWhiteSpace(description) || amountEuros <= 0)
        {
            TempData["ErrorMessage"] = "Descrizione e importo valido sono obbligatori.";
            return RedirectToAction(nameof(Index));
        }

        var athlete = await _db.Athletes.FindAsync(athleteId);
        if (athlete == null)
        {
            TempData["ErrorMessage"] = "Atleta non trovato.";
            return RedirectToAction(nameof(Index));
        }

        var charge = new Charge
        {
            AthleteId = athleteId,
            Description = description.Trim(),
            AmountCents = (int)Math.Round(amountEuros * 100),
            DueDate = dueDate,
            Type = type,
            Status = ChargeStatus.Pending
        };

        _db.Charges.Add(charge);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("CREATE_CHARGE", "Charge", charge.Id.ToString(), $"Creata quota personalizzata per {athlete.FullName}: {charge.Description} (€ {amountEuros:F2})");

        TempData["SuccessMessage"] = $"Quota di € {amountEuros:F2} creata per {athlete.FullName}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCharge(int id, string description, decimal amountEuros, DateTime dueDate, ChargeStatus status, PaymentMethod? method, string? receiptNumber)
    {
        var charge = await _db.Charges.Include(c => c.Athlete).FirstOrDefaultAsync(c => c.Id == id);
        if (charge == null)
        {
            TempData["ErrorMessage"] = "Quota non trovata.";
            return RedirectToAction(nameof(Index));
        }

        charge.Description = description.Trim();
        charge.AmountCents = (int)Math.Round(amountEuros * 100);
        charge.DueDate = dueDate;
        charge.Status = status;
        charge.Method = method;
        charge.ReceiptNumber = receiptNumber?.Trim();

        if (status == ChargeStatus.Paid && !charge.PaidAt.HasValue)
        {
            charge.PaidAt = DateTime.UtcNow;
            if (string.IsNullOrEmpty(charge.ReceiptNumber))
            {
                var year = DateTime.UtcNow.Year;
                var count = await _db.Charges.CountAsync(c => c.ReceiptNumber != null && c.ReceiptNumber.StartsWith(year.ToString()));
                charge.ReceiptNumber = $"{year}/{(count + 1):D5}";
            }
        }

        await _db.SaveChangesAsync();

        await _audit.LogAsync("EDIT_CHARGE", "Charge", charge.Id.ToString(), $"Modificata quota #{charge.Id} ({charge.Description}) per {charge.Athlete?.FullName}");

        TempData["SuccessMessage"] = $"Quota #{charge.Id} modificata con successo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCharge(int id)
    {
        var charge = await _db.Charges.Include(c => c.Athlete).FirstOrDefaultAsync(c => c.Id == id);
        if (charge == null)
        {
            TempData["ErrorMessage"] = "Quota non trovata.";
            return RedirectToAction(nameof(Index));
        }

        var desc = charge.Description;
        var athleteName = charge.Athlete?.FullName ?? "N/A";

        _db.Charges.Remove(charge);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("DELETE_CHARGE", "Charge", id.ToString(), $"Eliminata quota #{id} ({desc}) di {athleteName}");

        TempData["SuccessMessage"] = $"La quota '{desc}' è stata eliminata definitivamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayOnline(int chargeId, PaymentMethod method)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var charge = await _finance.MarkChargePaidAsync(chargeId, method, $"SIM-{method}-{DateTime.UtcNow.Ticks % 1000000:D6}", userId);

        TempData["SuccessMessage"] = $"Pagamento di € {((charge.AmountCents / 100.0)).ToString("F2")} registrato con successo! È stata emessa la ricevuta n. {charge.ReceiptNumber}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadTransfer(int chargeId, IFormFile? transferReceipt, string? cro)
    {
        var charge = await _db.Charges.FindAsync(chargeId);
        if (charge == null) return NotFound();

        string? fileName = null;
        if (transferReceipt != null && transferReceipt.Length > 0)
        {
            var uploads = Path.Combine(_env.WebRootPath, "uploads", "receipts");
            Directory.CreateDirectory(uploads);
            fileName = $"{Guid.NewGuid()}_{Path.GetFileName(transferReceipt.FileName)}";
            var filePath = Path.Combine(uploads, fileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await transferReceipt.CopyToAsync(stream);
            }
        }

        charge.Status = ChargeStatus.AwaitingValidation;
        charge.Method = PaymentMethod.BankTransfer;
        charge.ProofFileName = fileName;
        charge.TransactionRef = cro;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Distinta bonifico caricata con successo! La tesoreria verificherà l'accredito a breve.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValidateTransfer(int chargeId, bool approve)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var charge = await _db.Charges.Include(c => c.Athlete).FirstOrDefaultAsync(c => c.Id == chargeId);
        if (charge == null) return NotFound();

        if (approve)
        {
            await _finance.MarkChargePaidAsync(chargeId, PaymentMethod.BankTransfer, charge.TransactionRef, userId);
            TempData["SuccessMessage"] = $"Bonifico approvato per {charge.Athlete.FullName}! Ricevuta generata.";
        }
        else
        {
            charge.Status = ChargeStatus.Pending;
            charge.Method = null;
            await _db.SaveChangesAsync();
            TempData["ErrorMessage"] = $"Distinta rifiutata per {charge.Athlete.FullName}. L'addebito è tornato in stato Da Saldare.";
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Receipt(int id)
    {
        var charge = await _db.Charges
            .Include(c => c.Athlete).ThenInclude(a => a.Account)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (charge == null || charge.Status != ChargeStatus.Paid)
        {
            TempData["ErrorMessage"] = "Ricevuta contabile non disponibile per questo addebito.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Club = await _db.Clubs.FirstOrDefaultAsync();
        return View(charge);
    }
}

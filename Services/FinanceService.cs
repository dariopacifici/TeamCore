using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;

namespace TeamCore.Services;

public interface IFinanceService
{
    Task<List<Charge>> CreateEnrollmentChargesAsync(Enrollment enrollment);
    Task<Charge> MarkChargePaidAsync(int chargeId, PaymentMethod method, string? transactionRef, int? validatedById = null);
    Task<string> GetNextReceiptNumberAsync();
    Task<int> RunPaymentRemindersAsync(bool force = false);
}

public class FinanceService : IFinanceService
{
    private readonly TeamCoreDbContext _db;

    public FinanceService(TeamCoreDbContext db)
    {
        _db = db;
    }

    public async Task<List<Charge>> CreateEnrollmentChargesAsync(Enrollment enrollment)
    {
        var team = await _db.Teams
            .Include(t => t.Season)
            .FirstOrDefaultAsync(t => t.Id == enrollment.TeamId);
        var athlete = await _db.Athletes
            .FirstOrDefaultAsync(a => a.Id == enrollment.AthleteId);
        var club = await _db.Clubs.FirstOrDefaultAsync();

        if (team == null || athlete == null) return new List<Charge>();

        // Calcolo sconto fratelli: controlla se lo stesso account ha già altri atleti iscritti nella stessa stagione
        var siblingCount = await _db.Enrollments
            .CountAsync(e => e.Id != enrollment.Id &&
                             e.Team.SeasonId == team.SeasonId &&
                             e.Status != EnrollmentStatus.Withdrawn &&
                             e.Athlete.AccountId == athlete.AccountId &&
                             e.AthleteId != athlete.Id);

        var discountPct = siblingCount > 0 ? (club?.SiblingDiscountPct ?? 10) : 0;
        var gross = team.AnnualFeeCents;
        var discount = (gross * discountPct) / 100;
        var net = gross - discount;

        var installments = Math.Max(1, team.Installments ?? club?.DefaultInstallments ?? 2);
        var baseAmount = net / installments;
        var remainder = net % installments;

        var charges = new List<Charge>();
        var firstDue = DateTime.Today.AddDays(14);

        for (int i = 0; i < installments; i++)
        {
            var amount = baseAmount + (i == 0 ? remainder : 0);
            var charge = new Charge
            {
                AthleteId = athlete.Id,
                EnrollmentId = enrollment.Id,
                Type = ChargeType.Membership,
                Description = $"Quota associativa {team.Name} ({team.Season.Name})" +
                              (installments > 1 ? $" – rata {i + 1}/{installments}" : "") +
                              (discountPct > 0 ? $" (sconto famiglia {discountPct}%)" : ""),
                AmountCents = amount,
                DiscountCents = (discount / installments),
                DueDate = firstDue.AddMonths(i * 3),
                Status = ChargeStatus.Pending
            };
            charges.Add(charge);
        }

        _db.Charges.AddRange(charges);
        await _db.SaveChangesAsync();
        return charges;
    }

    public async Task<string> GetNextReceiptNumberAsync()
    {
        var prefix = $"{DateTime.Today.Year}/";
        var last = await _db.Charges
            .Where(c => c.ReceiptNumber != null && c.ReceiptNumber.StartsWith(prefix))
            .OrderByDescending(c => c.ReceiptNumber)
            .Select(c => c.ReceiptNumber)
            .FirstOrDefaultAsync();

        var n = 1;
        if (last != null && last.Contains('/'))
        {
            var part = last.Split('/')[1];
            if (int.TryParse(part, out int val))
            {
                n = val + 1;
            }
        }
        return $"{prefix}{n:D5}";
    }

    public async Task<Charge> MarkChargePaidAsync(int chargeId, PaymentMethod method, string? transactionRef, int? validatedById = null)
    {
        var charge = await _db.Charges
            .Include(c => c.Enrollment)
            .Include(c => c.Order)
            .FirstOrDefaultAsync(c => c.Id == chargeId);

        if (charge == null) throw new InvalidOperationException("Addebito non trovato");

        charge.Status = ChargeStatus.Paid;
        charge.Method = method;
        charge.PaidAt = DateTime.UtcNow;
        charge.TransactionRef = transactionRef ?? $"TX-{method}-{DateTime.UtcNow.Ticks % 1000000:D6}";
        charge.ReceiptNumber = await GetNextReceiptNumberAsync();
        charge.ValidatedById = validatedById;

        if (charge.Enrollment != null && charge.Enrollment.Status == EnrollmentStatus.Pending)
        {
            charge.Enrollment.Status = EnrollmentStatus.Active;
        }

        if (charge.Order != null && charge.Order.Status == OrderStatus.PendingPayment)
        {
            charge.Order.Status = OrderStatus.Paid;
        }

        await _db.SaveChangesAsync();
        return charge;
    }

    public async Task<int> RunPaymentRemindersAsync(bool force = false)
    {
        var club = await _db.Clubs.FirstOrDefaultAsync();
        var horizon = DateTime.Today.AddDays(club?.ReminderDaysBefore ?? 7);

        var query = _db.Charges
            .Include(c => c.Athlete)
            .Where(c => c.Status == ChargeStatus.Pending && c.DueDate <= horizon);

        if (!force)
        {
            var threeDaysAgo = DateTime.UtcNow.AddDays(-3);
            query = query.Where(c => c.LastReminderAt == null || c.LastReminderAt < threeDaysAgo);
        }

        var charges = await query.ToListAsync();
        var count = 0;

        foreach (var c in charges)
        {
            var isOverdue = c.DueDate < DateTime.Today;
            _db.Notifications.Add(new Notification
            {
                UserId = c.Athlete.AccountId,
                Title = isOverdue ? "Sollecito di Pagamento Quota" : "Promemoria Scadenza Quota",
                Body = $"{c.Athlete.FullName}: {c.Description} – € {c.AmountCents / 100.0:F2} con scadenza il {c.DueDate:dd/MM/yyyy}.",
                Link = "/Payments",
                IsRead = false
            });

            c.LastReminderAt = DateTime.UtcNow;
            count++;
        }

        if (count > 0)
        {
            await _db.SaveChangesAsync();
        }

        return count;
    }
}


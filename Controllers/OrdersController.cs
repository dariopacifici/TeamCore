using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IAuditService _audit;

    public OrdersController(TeamCoreDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<IActionResult> Index(OrderStatus? status)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Member";
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var query = _db.Orders
            .Include(o => o.Athlete).ThenInclude(a => a.Account)
            .Include(o => o.Items).ThenInclude(i => i.Variant).ThenInclude(v => v.Product)
            .Include(o => o.Charge)
            .AsQueryable();

        if (role == "Member")
        {
            query = query.Where(o => o.Athlete.AccountId == userId);
        }

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        ViewBag.SelectedStatus = status;
        ViewBag.Athletes = await _db.Athletes
            .Include(a => a.Enrollments).ThenInclude(e => e.Team)
            .OrderBy(a => a.LastName).ThenBy(a => a.FirstName)
            .ToListAsync();

        ViewBag.Variants = await _db.ProductVariants
            .Include(v => v.Product)
            .Where(v => v.Product.Active)
            .OrderBy(v => v.Product.Name).ThenBy(v => v.Size)
            .ToListAsync();

        var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
        return View(orders);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int athleteId, int variantId, int quantity, OrderReason reason, OrderStatus status, string? notes)
    {
        if (quantity <= 0)
        {
            TempData["ErrorMessage"] = "La quantità deve essere maggiore di zero.";
            return RedirectToAction(nameof(Index));
        }

        var athlete = await _db.Athletes.FindAsync(athleteId);
        var variant = await _db.ProductVariants.Include(v => v.Product).FirstOrDefaultAsync(v => v.Id == variantId);

        if (athlete == null || variant == null)
        {
            TempData["ErrorMessage"] = "Atleta o articolo non trovato.";
            return RedirectToAction(nameof(Index));
        }

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // Controllo e decremento giacenza magazzino
        if (status != OrderStatus.Cancelled)
        {
            variant.Stock = Math.Max(0, variant.Stock - quantity);
        }

        var total = variant.Product.PriceCents * quantity;

        var order = new Order
        {
            AthleteId = athleteId,
            PlacedById = userId,
            Reason = reason,
            Status = status,
            TotalCents = total,
            Notes = notes,
            CreatedAt = DateTime.UtcNow,
            Items = new List<OrderItem>
            {
                new OrderItem
                {
                    VariantId = variant.Id,
                    Quantity = quantity,
                    UnitPriceCents = variant.Product.PriceCents
                }
            }
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        // Se in attesa di pagamento, crea il relativo addebito contabile
        if (status == OrderStatus.PendingPayment)
        {
            var charge = new Charge
            {
                AthleteId = athleteId,
                OrderId = order.Id,
                Type = ChargeType.Merchandise,
                Description = $"Ordine materiale #{order.Id} – {variant.Product.Name} ({variant.Size}) x{quantity}",
                AmountCents = total,
                DueDate = DateTime.Today.AddDays(7),
                Status = ChargeStatus.Pending
            };
            _db.Charges.Add(charge);
            await _db.SaveChangesAsync();
        }

        await _audit.LogAsync("CREATE_ORDER", "Order", order.Id.ToString(), $"Creato ordine #{order.Id} per {athlete.FullName} ({variant.Product.Name} {variant.Size} x{quantity})", userId);

        TempData["SuccessMessage"] = $"Ordine #{order.Id} creato con successo per {athlete.FullName}!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OrderStatus status, string? notes)
    {
        var order = await _db.Orders
            .Include(o => o.Athlete)
            .Include(o => o.Items).ThenInclude(i => i.Variant)
            .Include(o => o.Charge)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            TempData["ErrorMessage"] = "Ordine non trovato.";
            return RedirectToAction(nameof(Index));
        }

        var oldStatus = order.Status;

        // Se viene annullato adesso, ripristina scorte
        if (status == OrderStatus.Cancelled && oldStatus != OrderStatus.Cancelled)
        {
            foreach (var it in order.Items)
            {
                it.Variant.Stock += it.Quantity;
            }
            if (order.Charge != null && order.Charge.Status != ChargeStatus.Paid)
            {
                order.Charge.Status = ChargeStatus.Cancelled;
            }
        }

        // Se era annullato e viene riattivato, riduci scorte
        if (oldStatus == OrderStatus.Cancelled && status != OrderStatus.Cancelled)
        {
            foreach (var it in order.Items)
            {
                it.Variant.Stock = Math.Max(0, it.Variant.Stock - it.Quantity);
            }
        }

        order.Status = status;
        order.Notes = notes;
        await _db.SaveChangesAsync();

        // Invia notifica se pronto per il ritiro
        if (status == OrderStatus.Ready && oldStatus != OrderStatus.Ready)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = order.Athlete.AccountId,
                Title = "Materiale Pronto per il Ritiro!",
                Body = $"L'ordine #{order.Id} per {order.Athlete.FullName} è pronto per essere ritirato in segreteria presso il Palazzetto dello Sport.",
                Link = "/Orders",
                IsRead = false
            });
            await _db.SaveChangesAsync();
        }

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _audit.LogAsync("EDIT_ORDER", "Order", order.Id.ToString(), $"Aggiornato stato ordine #{order.Id} da {oldStatus} a {status}", userId);

        TempData["SuccessMessage"] = $"Ordine #{order.Id} aggiornato con successo!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int orderId, OrderStatus status)
    {
        return await Edit(orderId, status, null);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Variant)
            .Include(o => o.Charge)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            TempData["ErrorMessage"] = "Ordine non trovato.";
            return RedirectToAction(nameof(Index));
        }

        // Ripristina scorte di magazzino se l'ordine non era ancora consegnato o annullato
        if (order.Status != OrderStatus.Delivered && order.Status != OrderStatus.Cancelled)
        {
            foreach (var it in order.Items)
            {
                it.Variant.Stock += it.Quantity;
            }
        }

        if (order.Charge != null)
        {
            if (order.Charge.Status == ChargeStatus.Paid)
            {
                order.Charge.OrderId = null; // Stacca il riferimento mantenendo la ricevuta contabile
            }
            else
            {
                _db.Charges.Remove(order.Charge);
            }
        }

        var orderId = order.Id;
        _db.Orders.Remove(order);
        await _db.SaveChangesAsync();

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _audit.LogAsync("DELETE_ORDER", "Order", orderId.ToString(), $"Cancellato ordine #{orderId} e ripristinate scorte magazzino", userId);

        TempData["SuccessMessage"] = $"Ordine #{orderId} eliminato con successo dal magazzino.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> DeliverySlip(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Athlete).ThenInclude(a => a.Account)
            .Include(o => o.Items).ThenInclude(i => i.Variant).ThenInclude(v => v.Product)
            .Include(o => o.Charge)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();

        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        if (role == "Member" && order.Athlete.AccountId != userId)
        {
            return Forbid();
        }

        ViewBag.Club = await _db.Clubs.FirstOrDefaultAsync();
        return View(order);
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize]
public class ShopController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IAuditService _audit;

    public ShopController(TeamCoreDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<IActionResult> Index()
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Member";
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var products = await _db.Products
            .Include(p => p.Variants.OrderBy(v => v.Id))
            .Where(p => p.Active)
            .OrderByDescending(p => p.RequiredAtEnrollment)
            .ThenBy(p => p.Name)
            .ToListAsync();

        ViewBag.MyAthletes = await _db.Athletes.Where(a => a.AccountId == userId).ToListAsync();
        return View(products);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(string name, string category, decimal priceEuros, string description, string? imageUrl, bool requiredAtEnrollment)
    {
        if (string.IsNullOrWhiteSpace(name) || priceEuros < 0)
        {
            TempData["ErrorMessage"] = "Nome e prezzo valido sono obbligatori.";
            return RedirectToAction(nameof(Index));
        }

        var product = new Product
        {
            Name = name.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "Materiale" : category.Trim(),
            PriceCents = (int)Math.Round(priceEuros * 100),
            Description = description?.Trim() ?? string.Empty,
            ImageUrl = imageUrl?.Trim(),
            RequiredAtEnrollment = requiredAtEnrollment,
            Active = true
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        // Aggiunge una taglia standard predefinita (Unica)
        var defaultVariant = new ProductVariant
        {
            ProductId = product.Id,
            Size = "Taglia Unica",
            Stock = 10,
            LowStockThreshold = 3
        };
        _db.ProductVariants.Add(defaultVariant);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("CREATE_PRODUCT", "Product", product.Id.ToString(), $"Aggiunto nuovo articolo: {product.Name} (€ {priceEuros:F2})");

        TempData["SuccessMessage"] = $"Articolo '{product.Name}' aggiunto con successo al catalogo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(int id, string name, string category, decimal priceEuros, string description, string? imageUrl, bool requiredAtEnrollment)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null)
        {
            TempData["ErrorMessage"] = "Articolo non trovato.";
            return RedirectToAction(nameof(Index));
        }

        product.Name = name.Trim();
        product.Category = string.IsNullOrWhiteSpace(category) ? "Materiale" : category.Trim();
        product.PriceCents = (int)Math.Round(priceEuros * 100);
        product.Description = description?.Trim() ?? string.Empty;
        product.ImageUrl = imageUrl?.Trim();
        product.RequiredAtEnrollment = requiredAtEnrollment;

        await _db.SaveChangesAsync();

        await _audit.LogAsync("EDIT_PRODUCT", "Product", product.Id.ToString(), $"Modificato articolo: {product.Name}");

        TempData["SuccessMessage"] = $"Articolo '{product.Name}' aggiornato con successo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _db.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
        {
            TempData["ErrorMessage"] = "Articolo non trovato.";
            return RedirectToAction(nameof(Index));
        }

        var productName = product.Name;
        // Soft-delete per preservare storico ordini
        product.Active = false;
        await _db.SaveChangesAsync();

        await _audit.LogAsync("DELETE_PRODUCT", "Product", id.ToString(), $"Rimosso articolo dal catalogo: {productName}");

        TempData["SuccessMessage"] = $"L'articolo '{productName}' è stato eliminato dal catalogo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVariant(int productId, string size, int stock, int lowStockThreshold)
    {
        if (string.IsNullOrWhiteSpace(size))
        {
            TempData["ErrorMessage"] = "Specifica la taglia.";
            return RedirectToAction(nameof(Index));
        }

        var variant = new ProductVariant
        {
            ProductId = productId,
            Size = size.Trim().ToUpper(),
            Stock = Math.Max(0, stock),
            LowStockThreshold = Math.Max(1, lowStockThreshold)
        };

        _db.ProductVariants.Add(variant);
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Nuova taglia {variant.Size} aggiunta (Giacenza: {variant.Stock} pz).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVariant(int variantId)
    {
        var variant = await _db.ProductVariants.FindAsync(variantId);
        if (variant != null)
        {
            _db.ProductVariants.Remove(variant);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Taglia {variant.Size} rimossa.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OrderItem(int athleteId, int variantId, int quantity, OrderReason reason, string? notes)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var variant = await _db.ProductVariants.Include(v => v.Product).FirstOrDefaultAsync(v => v.Id == variantId);
        if (variant == null || !variant.Product.Active)
        {
            TempData["ErrorMessage"] = "Articolo non disponibile.";
            return RedirectToAction(nameof(Index));
        }

        if (variant.Stock < quantity)
        {
            TempData["ErrorMessage"] = $"Disponibilità insufficiente per {variant.Product.Name} (Taglia: {variant.Size}). Rimanenti: {variant.Stock} pz.";
            return RedirectToAction(nameof(Index));
        }

        // Decrementa giacenza magazzino
        variant.Stock -= quantity;

        var total = variant.Product.PriceCents * quantity;

        var order = new Order
        {
            AthleteId = athleteId,
            PlacedById = userId,
            Reason = reason,
            Status = OrderStatus.PendingPayment,
            TotalCents = total,
            Notes = notes,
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

        // Genera corrispondente addebito contabile
        var charge = new Charge
        {
            AthleteId = athleteId,
            OrderId = order.Id,
            Type = ChargeType.Merchandise,
            Description = $"Ordine materiale #{order.Id} – {variant.Product.Name} ({variant.Size})",
            AmountCents = total,
            DueDate = DateTime.Today.AddDays(7),
            Status = ChargeStatus.Pending
        };
        _db.Charges.Add(charge);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("ORDER", "Order", order.Id.ToString(), $"Nuovo ordine materiale {variant.Product.Name} per € {((total / 100.0)).ToString("F2")}", userId);

        TempData["SuccessMessage"] = $"Ordine #{order.Id} registrato! È stato generato l'addebito di € {((total / 100.0)).ToString("F2")}.";
        return RedirectToAction("Index", "Payments");
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Treasurer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStock(int variantId, int stock, int lowStockThreshold)
    {
        var variant = await _db.ProductVariants.FindAsync(variantId);
        if (variant == null) return NotFound();

        variant.Stock = Math.Max(0, stock);
        variant.LowStockThreshold = lowStockThreshold;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Giacenza aggiornata a {variant.Stock} pz per taglia {variant.Size}.";
        return RedirectToAction(nameof(Index));
    }
}

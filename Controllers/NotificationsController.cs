using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;

namespace TeamCore.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly TeamCoreDbContext _db;

    public NotificationsController(TeamCoreDbContext db)
    {
        _db = db;
    }

    private int GetCurrentUserId()
    {
        var uidStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(uidStr, out int id) ? id : 0;
    }

    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();
        var notifications = await _db.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var userId = GetCurrentUserId();
        var notif = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);
        if (notif != null)
        {
            notif.IsRead = true;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = GetCurrentUserId();
        var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        foreach (var n in unread)
        {
            n.IsRead = true;
        }
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Tutte le notifiche sono state contrassegnate come lette.";
        return RedirectToAction(nameof(Index));
    }
}


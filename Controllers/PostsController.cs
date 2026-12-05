using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

[Authorize]
public class PostsController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IAuditService _audit;

    public PostsController(TeamCoreDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<IActionResult> Index(int? teamId)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Member";
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var query = _db.Posts
            .Include(p => p.Author)
            .Include(p => p.Team)
            .AsQueryable();

        if (teamId.HasValue)
        {
            query = query.Where(p => p.TeamId == teamId.Value);
        }

        ViewBag.Teams = await _db.Teams
            .Include(t => t.Section)
            .Where(t => t.Season.Active)
            .OrderBy(t => t.Name)
            .ToListAsync();
        ViewBag.SelectedTeamId = teamId;

        var posts = await query
            .OrderByDescending(p => p.Pinned)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();

        return View(posts);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director,Coach")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string title, string body, int? teamId, bool pinned, bool notify)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var post = new Post
        {
            Title = title.Trim(),
            Body = body.Trim(),
            TeamId = teamId,
            Pinned = pinned,
            AuthorId = userId,
            CreatedAt = DateTime.UtcNow
        };
        _db.Posts.Add(post);
        await _db.SaveChangesAsync();

        if (notify)
        {
            // Invia notifiche agli utenti coinvolti
            var recipients = teamId.HasValue
                ? await _db.Enrollments.Where(e => e.TeamId == teamId.Value).Select(e => e.Athlete.AccountId).Distinct().ToListAsync()
                : await _db.Users.Where(u => u.Id != userId && u.Active).Select(u => u.Id).ToListAsync();

            foreach (var uid in recipients)
            {
                _db.Notifications.Add(new Notification
                {
                    UserId = uid,
                    Title = $"Nuovo avviso: {post.Title}",
                    Body = post.Body.Length > 100 ? post.Body.Substring(0, 97) + "..." : post.Body,
                    Link = "/Posts",
                    IsRead = false
                });
            }
            await _db.SaveChangesAsync();
        }

        await _audit.LogAsync("CREATE_POST", "Post", post.Id.ToString(), $"Pubblicato post: {post.Title}", userId);

        TempData["SuccessMessage"] = "Comunicazione pubblicata con successo in bacheca!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director,Coach")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string title, string body, int? teamId, bool pinned)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post == null)
        {
            TempData["ErrorMessage"] = "Comunicazione non trovata.";
            return RedirectToAction(nameof(Index));
        }

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        if (role == "Coach" && post.AuthorId != userId)
        {
            TempData["ErrorMessage"] = "Puoi modificare solo gli avvisi pubblicati dal tuo account.";
            return RedirectToAction(nameof(Index));
        }

        post.Title = title.Trim();
        post.Body = body.Trim();
        post.TeamId = teamId;
        post.Pinned = pinned;
        await _db.SaveChangesAsync();

        await _audit.LogAsync("EDIT_POST", "Post", post.Id.ToString(), $"Modificato post: {post.Title}", userId);

        TempData["SuccessMessage"] = "Comunicazione aggiornata con successo!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Director,Coach")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post == null)
        {
            TempData["ErrorMessage"] = "Comunicazione non trovata.";
            return RedirectToAction(nameof(Index));
        }

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        if (role == "Coach" && post.AuthorId != userId)
        {
            TempData["ErrorMessage"] = "Puoi eliminare solo gli avvisi pubblicati dal tuo account.";
            return RedirectToAction(nameof(Index));
        }

        var title = post.Title;
        _db.Posts.Remove(post);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("DELETE_POST", "Post", id.ToString(), $"Eliminato post: {title}", userId);

        TempData["SuccessMessage"] = $"La comunicazione '{title}' è stata eliminata dalla bacheca.";
        return RedirectToAction(nameof(Index));
    }
}

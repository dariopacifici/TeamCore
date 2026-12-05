using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;

namespace TeamCore.Controllers;

[Authorize(Roles = "Admin")]
public class AuditController : Controller
{
    private readonly TeamCoreDbContext _db;

    public AuditController(TeamCoreDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search, string? entityFilter)
    {
        var query = _db.AuditLogs
            .Include(a => a.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(a => a.Action.ToLower().Contains(term) ||
                                     a.Entity.ToLower().Contains(term) ||
                                     (a.Details != null && a.Details.ToLower().Contains(term)) ||
                                     (a.User != null && (a.User.FirstName.ToLower().Contains(term) || a.User.LastName.ToLower().Contains(term))));
        }

        if (!string.IsNullOrWhiteSpace(entityFilter))
        {
            query = query.Where(a => a.Entity == entityFilter);
        }

        var logs = await query.OrderByDescending(a => a.CreatedAt).Take(200).ToListAsync();

        ViewBag.Search = search;
        ViewBag.EntityFilter = entityFilter;
        ViewBag.AvailableEntities = await _db.AuditLogs.Select(a => a.Entity).Distinct().ToListAsync();

        return View(logs);
    }
}


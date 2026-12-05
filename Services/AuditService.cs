using TeamCore.Data;
using TeamCore.Models;

namespace TeamCore.Services;

public interface IAuditService
{
    Task LogAsync(string action, string entity, string? entityId = null, string? details = null, int? userId = null, string? ip = null);
}

public class AuditService : IAuditService
{
    private readonly TeamCoreDbContext _db;

    public AuditService(TeamCoreDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(string action, string entity, string? entityId = null, string? details = null, int? userId = null, string? ip = null)
    {
        try
        {
            _db.AuditLogs.Add(new AuditLog
            {
                Action = action,
                Entity = entity,
                EntityId = entityId,
                Details = details,
                UserId = userId,
                IpAddress = ip,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }
        catch
        {
            // Fallback silenzioso per non bloccare operazioni
        }
    }
}


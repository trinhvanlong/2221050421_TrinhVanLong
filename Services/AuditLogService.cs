using BaiThi.Data;
using BaiThi.Models;
using System.Text.Json;

namespace BaiThi.Services;

public interface IAuditLogService
{
    Task RecordAsync(
        string action,
        string? entityName = null,
        string? entityKey = null,
        object? changes = null,
        string? userId = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
}

public sealed class AuditLogService(ApplicationDbContext db) : IAuditLogService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task RecordAsync(
        string action,
        string? entityName = null,
        string? entityKey = null,
        object? changes = null,
        string? userId = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        db.AuditLogs.Add(new AuditLog
        {
            Action = action,
            EntityName = entityName,
            EntityKey = entityKey,
            ChangesJson = changes is null ? null : JsonSerializer.Serialize(changes, JsonOptions),
            UserId = userId,
            IpAddress = ipAddress
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}

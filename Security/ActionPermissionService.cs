using BaiThi.Data;
using BaiThi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace BaiThi.Security;

public interface IActionPermissionService
{
    Task<bool> IsAllowedAsync(string controller, string action, string? area, IEnumerable<string> roleNames, CancellationToken cancellationToken = default);
    Task ReplaceRolePermissionsAsync(string roleId, IEnumerable<ActionPermission> permissions, string? userId, string? ipAddress, CancellationToken cancellationToken = default);
    void Invalidate();
}

public sealed class ActionPermissionService(ApplicationDbContext db, IMemoryCache cache) : IActionPermissionService
{
    private static long _generation;

    public async Task<bool> IsAllowedAsync(
        string controller,
        string action,
        string? area,
        IEnumerable<string> roleNames,
        CancellationToken cancellationToken = default)
    {
        var roles = roleNames.Where(role => !string.IsNullOrWhiteSpace(role))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (roles.Contains("Admin"))
        {
            return true;
        }
        if (roles.Count == 0)
        {
            return false;
        }

        var key = $"action-permissions:{Interlocked.Read(ref _generation)}:{area}:{controller}:{action}";
        if (!cache.TryGetValue<HashSet<string>>(key, out var allowedRoles))
        {
            allowedRoles = await db.ActionPermissions
                .AsNoTracking()
                .Where(permission =>
                    permission.ControllerName == controller &&
                    permission.ActionName == action &&
                    permission.AreaName == area &&
                    permission.IsAllowed)
                .Select(permission => permission.Role.Name!)
                .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);
            cache.Set(key, allowedRoles, TimeSpan.FromMinutes(5));
        }

        return allowedRoles!.Overlaps(roles);
    }

    public async Task ReplaceRolePermissionsAsync(
        string roleId,
        IEnumerable<ActionPermission> permissions,
        string? userId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roleId);
        ArgumentNullException.ThrowIfNull(permissions);
        var replacement = permissions
            .Where(permission => permission.IsAllowed)
            .Select(permission => new ActionPermission
            {
                RoleId = roleId,
                ControllerName = permission.ControllerName.Trim(),
                ActionName = permission.ActionName.Trim(),
                AreaName = string.IsNullOrWhiteSpace(permission.AreaName) ? null : permission.AreaName.Trim(),
                IsAllowed = true
            })
            .DistinctBy(permission => (permission.ControllerName, permission.ActionName, permission.AreaName))
            .ToArray();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.ActionPermissions
            .Where(permission => permission.RoleId == roleId)
            .ExecuteDeleteAsync(cancellationToken);
        db.ActionPermissions.AddRange(replacement);
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            IpAddress = ipAddress,
            Action = "RolePermissionsChanged",
            EntityName = nameof(ActionPermission),
            EntityKey = roleId,
            ChangesJson = JsonSerializer.Serialize(new { AllowedActionCount = replacement.Length })
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        Invalidate();
    }

    public void Invalidate() => Interlocked.Increment(ref _generation);
}

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Common;
using ReportTracker.Domain.Entities;
using ReportTracker.Infrastructure.Persistence;

namespace ReportTracker.Infrastructure.Services;

public sealed class AccessAdministration(ReportTrackerDbContext db, TrackingAccess access)
{
    public static void CheckVersion(Entity row,string version)
    {
        byte[] bytes;
        try { bytes=Convert.FromBase64String(version ?? ""); }
        catch (FormatException) { throw new TrackingValidationException("Refresh the record and try again."); }
        if (bytes.Length != 8) throw new TrackingValidationException("Refresh the record and try again.");
        if (!bytes.SequenceEqual(row.RowVersion)) throw new TrackingConflictException("This record changed. Refresh and try again.");
    }
    public async Task<IDbContextTransaction?> BeginMutationAsync(CancellationToken ct)
    {
        if (!db.Database.IsRelational()) return null;
        var transaction=await db.Database.BeginTransactionAsync(ct);
        if (db.Database.IsOracle()) await db.Database.ExecuteSqlRawAsync("LOCK TABLE \"rt_user_roles\" IN EXCLUSIVE MODE",ct);
        return transaction;
    }
    public async Task<List<Permission>> ValidatePermissionsAsync(IReadOnlyList<string>? codes, CancellationToken ct)
    {
        if (codes is null || codes.Count > 40 || codes.Distinct().Count() != codes.Count)
            throw new TrackingValidationException("Choose distinct permissions from the permission catalogue.");
        var permissions = codes.Count == 0 ? [] : await db.Permissions.Where(x => codes.Contains(x.Code)).ToListAsync(ct);
        if (permissions.Count != codes.Count)
            throw new TrackingValidationException("Choose distinct permissions from the permission catalogue.");
        return permissions;
    }
    public async Task EnsureAdministratorRemainsAsync(CancellationToken ct,Guid? userId=null,IReadOnlyList<Guid>? roleIds=null,
        Guid? roleId=null,IReadOnlyList<string>? permissions=null,bool roleActive=true,Guid? deactivatedUserId=null)
    {
        var users=(await db.Users.AsNoTracking().Where(x => x.IsActive).Select(x => x.Id).ToListAsync(ct)).ToHashSet();
        if (deactivatedUserId.HasValue) users.Remove(deactivatedUserId.Value);
        var activeRoles=(await db.Roles.AsNoTracking().Where(x => x.IsActive).Select(x => x.Id).ToListAsync(ct)).ToHashSet();
        var managerRoles=(await (from mapping in db.RolePermissions join permission in db.Permissions on mapping.PermissionId equals permission.Id
                                where permission.Code == AccessPermissions.Roles select mapping.RoleId).ToListAsync(ct)).ToHashSet();
        managerRoles.IntersectWith(activeRoles);
        if (roleId.HasValue)
        {
            managerRoles.Remove(roleId.Value);
            if (roleActive && activeRoles.Contains(roleId.Value) && permissions?.Contains(AccessPermissions.Roles) == true) managerRoles.Add(roleId.Value);
        }
        var grants=await db.UserRoles.AsNoTracking().Where(x => x.IsActive).ToListAsync(ct);
        var survives=grants.Any(x => (!userId.HasValue || x.UserId != userId) && users.Contains(x.UserId) && managerRoles.Contains(x.RoleId));
        survives |= userId.HasValue && users.Contains(userId.Value) && roleIds?.Any(managerRoles.Contains) == true;
        if (!survives) throw new TrackingConflictException("Keep at least one active user with permission to manage roles and access.");
    }
    public async Task ReplaceAssignmentsAsync(AppUser user, IReadOnlyList<Guid> roleIds, CancellationToken ct)
    {
        var existing = await db.UserRoles.Where(x => x.UserId == user.Id).ToDictionaryAsync(x => x.RoleId, ct);
        var previous = existing.Values.Where(x => x.IsActive).Select(x => x.RoleId).ToArray();
        var selected = roleIds.ToHashSet();
        foreach (var row in existing.Values) row.IsActive = selected.Contains(row.RoleId);
        foreach (var roleId in selected.Except(existing.Keys))
            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId });
        user.UpdatedAtUtc = DateTime.UtcNow;
        db.AuditEvents.Add(new AuditEvent { EntityType = nameof(AppUser), EntityId = user.Id, ActorUserId = access.UserId,
            Action = "UserAccessChanged", DataJson = JsonSerializer.Serialize(new { Previous = previous, RoleIds = roleIds }) });
    }
}

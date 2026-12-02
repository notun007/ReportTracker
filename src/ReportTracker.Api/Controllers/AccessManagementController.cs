using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Infrastructure.Persistence;
using ReportTracker.Infrastructure.Services;

namespace ReportTracker.Api.Controllers;

[ApiController,Authorize,Route("api/access")]
public sealed class AccessManagementController(ReportTrackerDbContext db,TrackingAccess access) : ControllerBase
{
    private AccessAdministration Administration => new(db,access);
    [HttpGet("users/{userId:guid}/roles")]
    public async Task<ActionResult<UserRoleMappingDirectory>> UserRoles(Guid userId, CancellationToken ct)
    {
        await access.RequireAsync(AccessPermissions.Roles, ct);
        var user=await db.Users.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==userId,ct);
        if(user is null)return NotFound();
        var selected=await db.UserRoles.Where(x=>x.UserId==userId&&x.IsActive).Select(x=>x.RoleId).Distinct().ToListAsync(ct);
        var roles=await db.Roles.AsNoTracking().Where(x=>x.IsActive||selected.Contains(x.Id)).OrderBy(x=>x.Name).ToListAsync(ct);
        var permissions=await (from mapping in db.RolePermissions join permission in db.Permissions on mapping.PermissionId equals permission.Id
                              select new {mapping.RoleId,permission.Code}).ToListAsync(ct);
        return Ok(new UserRoleMappingDirectory(user.Id,user.DisplayName,Convert.ToBase64String(user.RowVersion),selected,
            roles.Select(r=>new AccessRole(r.Id,r.Code,r.Name,r.Description,r.IsActive,r.IsSystem,
                permissions.Where(p=>p.RoleId==r.Id).Select(p=>p.Code).Order().ToArray(),Convert.ToBase64String(r.RowVersion))).ToArray()));
    }
    [HttpPut("users/{userId:guid}/roles")]
    public async Task<IActionResult> SaveUserRoles(Guid userId, SaveUserRoleMappingRequest request, CancellationToken ct)
    {
        await access.RequireAsync(AccessPermissions.Roles, ct);
        await using var transaction=await Administration.BeginMutationAsync(ct);
        await access.RequireAsync(AccessPermissions.Roles, ct);
        var user=await db.Users.SingleOrDefaultAsync(x=>x.Id==userId,ct);
        if(user is null)return NotFound();
        AccessAdministration.CheckVersion(user,request.RowVersion);
        if(request.RoleIds is null||request.RoleIds.Count>50||request.RoleIds.Contains(Guid.Empty)||request.RoleIds.Distinct().Count()!=request.RoleIds.Count)
            throw new TrackingValidationException("Choose up to 50 distinct roles.");
        var existing=await db.UserRoles.Where(x=>x.UserId==userId&&x.IsActive).ToListAsync(ct);
        var previous=existing.Select(x=>x.RoleId).ToHashSet();
        var available=await db.Roles.AsNoTracking().Where(x=>request.RoleIds.Contains(x.Id)).ToListAsync(ct);
        if(available.Count!=request.RoleIds.Count||available.Any(x=>!x.IsActive&&!previous.Contains(x.Id)))
            throw new TrackingValidationException("Choose existing active roles.");
        if (previous.SetEquals(request.RoleIds)) return NoContent();
        await Administration.EnsureAdministratorRemainsAsync(ct, userId: userId, roleIds: request.RoleIds);
        await Administration.ReplaceAssignmentsAsync(user, request.RoleIds, ct);
        await db.SaveChangesAsync(ct);
        if(transaction is not null)await transaction.CommitAsync(ct);
        return NoContent();
    }
    [HttpGet("catalog")]
    public async Task<ActionResult<AccessCatalogDirectory>> Catalog(CancellationToken ct)
    {
        await access.EnsureActiveAsync(ct);
        if (!await access.HasAsync(AccessPermissions.Roles, ct) && !await access.HasAsync(AccessPermissions.Users, ct)) return Forbid();
        var mappings=await (from mapping in db.RolePermissions join permission in db.Permissions on mapping.PermissionId equals permission.Id
                            select new { mapping.RoleId,permission.Code }).ToListAsync(ct);
        var roles=await db.Roles.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
        var catalogue = await db.Permissions.AsNoTracking().OrderBy(x => x.GroupName).ThenBy(x => x.Name)
            .Select(x => new AccessPermission(x.Code, x.Name, x.GroupName ?? "Additional access", x.Description ?? "", x.GlobalOnly)).ToListAsync(ct);
        return Ok(new AccessCatalogDirectory(roles.Select(x => new AccessRole(x.Id,x.Code,x.Name,x.Description,x.IsActive,x.IsSystem,
            mappings.Where(p => p.RoleId == x.Id).Select(p => p.Code).Order().ToArray(),Convert.ToBase64String(x.RowVersion))).ToArray(), catalogue));
    }
    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole(CreateAccessRoleRequest request,CancellationToken ct)
    {
        await access.RequireAsync(AccessPermissions.Roles, ct);
        var code=request.Code.Trim().ToUpperInvariant(); var name=request.Name.Trim();
        if (!Regex.IsMatch(code,"^[A-Z][A-Z0-9_]{2,63}$") || string.IsNullOrWhiteSpace(name)) throw new TrackingValidationException("Use a role code of 3–64 uppercase letters, numbers or underscores, starting with a letter, and enter a role name.");
        if (await db.Roles.AnyAsync(x => x.Code == code || x.Name.ToUpper() == name.ToUpper(),ct)) throw new TrackingConflictException("A role with this code or name already exists.");
        var permissions=await Administration.ValidatePermissionsAsync(request.Permissions,ct);
        var role=new AppRole { Code=code,Name=name,Description=request.Description?.Trim() };
        db.Roles.Add(role);
        db.RolePermissions.AddRange(permissions.Select(p => new RolePermission { RoleId=role.Id,PermissionId=p.Id }));
        Audit(role.Id,"RoleCreated",new { role.Code,role.Name,Permissions=request.Permissions }); await db.SaveChangesAsync(ct);
        return Created($"/api/access/roles/{role.Id}",new { role.Id });
    }
    [HttpPut("roles/{roleId:guid}")]
    public async Task<IActionResult> UpdateRole(Guid roleId,UpdateAccessRoleRequest request,CancellationToken ct)
    {
        await access.RequireAsync(AccessPermissions.Roles, ct);
        await using var transaction=await Administration.BeginMutationAsync(ct);
        await access.RequireAsync(AccessPermissions.Roles, ct);
        var role=await db.Roles.SingleOrDefaultAsync(x => x.Id == roleId,ct); if (role is null) return NotFound();
        AccessAdministration.CheckVersion(role,request.RowVersion);
        if (role.IsSystem && !request.IsActive) throw new TrackingValidationException("Core roles cannot be deactivated. Manage their user assignments instead.");
        var name=request.Name.Trim(); if (name.Length == 0) throw new TrackingValidationException("Enter a role name.");
        if (await db.Roles.AnyAsync(x => x.Id != roleId && x.Name.ToUpper() == name.ToUpper(),ct)) throw new TrackingConflictException("A role with this name already exists.");
        var selectedPermissions=await Administration.ValidatePermissionsAsync(request.Permissions,ct);
        var permissions = selectedPermissions.Select(x => x.Code).ToArray();
        await Administration.EnsureAdministratorRemainsAsync(ct,roleId:roleId,permissions:permissions,roleActive:request.IsActive);
        var before=new { role.Name,role.Description,role.IsActive,Permissions=await RoleCodes(roleId,ct) };
        var existingMappings=await db.RolePermissions.Where(x => x.RoleId == roleId).ToListAsync(ct);
        db.RolePermissions.RemoveRange(existingMappings.Where(x => !selectedPermissions.Any(p => p.Id == x.PermissionId)));
        role.Name=name; role.Description=request.Description?.Trim(); role.IsActive=request.IsActive;
        role.UpdatedAtUtc=DateTime.UtcNow;
        db.RolePermissions.AddRange(selectedPermissions.Where(p => !existingMappings.Any(x => x.PermissionId == p.Id))
            .Select(p => new RolePermission { RoleId=roleId,PermissionId=p.Id }));
        Audit(roleId,"RoleUpdated",new { Previous=before,role.Code,role.Name,role.Description,role.IsActive,Permissions=permissions });
        await db.SaveChangesAsync(ct); if (transaction is not null) await transaction.CommitAsync(ct);
        return NoContent();
    }
    [HttpGet("users/{userId:guid}")]
    public async Task<ActionResult<UserAccessDirectory>> UserAccess(Guid userId,CancellationToken ct)
    {
        await access.RequireAsync(AccessPermissions.Roles, ct);
        var user=await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId,ct); if (user is null) return NotFound();
        var roles=await db.Roles.AsNoTracking().ToDictionaryAsync(x => x.Id,ct);
        var grants=await db.UserRoles.AsNoTracking().Where(x => x.UserId == userId && x.IsActive).ToListAsync(ct);
        var mappings=await (from mapping in db.RolePermissions join permission in db.Permissions on mapping.PermissionId equals permission.Id
                            select new { mapping.RoleId,permission.Code }).ToListAsync(ct);
        var effective = grants.Where(g => user.IsActive && roles[g.RoleId].IsActive)
            .SelectMany(g => mappings.Where(p => p.RoleId == g.RoleId)
                .Select(p => new { p.Code, Source = roles[g.RoleId].Name }))
            .GroupBy(x => x.Code)
            .Select(g => new UserPermission(g.Key, g.Select(x => x.Source).Distinct().Order().ToArray()))
            .OrderBy(x => x.Code).ToArray();
        return Ok(new UserAccessDirectory(user.Id, user.DisplayName, Convert.ToBase64String(user.RowVersion),
            grants.Select(g => new UserRoleAssignment(g.RoleId, roles[g.RoleId].Code, roles[g.RoleId].Name, roles[g.RoleId].IsActive)).ToArray(), effective));
    }

    [HttpPut("users/{userId:guid}")]
    public Task<IActionResult> SaveUserAccess(Guid userId, SaveUserRoleMappingRequest request, CancellationToken ct) =>
        SaveUserRoles(userId, request, ct);

    private async Task<string[]> RoleCodes(Guid roleId,CancellationToken ct) => await (from mapping in db.RolePermissions
        join permission in db.Permissions on mapping.PermissionId equals permission.Id where mapping.RoleId == roleId select permission.Code).ToArrayAsync(ct);
    private void Audit(Guid roleId,string action,object data) => db.AuditEvents.Add(new AuditEvent { EntityType=nameof(AppRole),EntityId=roleId,ActorUserId=access.UserId,Action=action,DataJson=JsonSerializer.Serialize(data) });
}

using Microsoft.EntityFrameworkCore;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure.Persistence;

namespace ReportTracker.Infrastructure.Services;

public static class AccessControlSeed
{
    // Explicit deployment/initial-setup operation. Never run this on ordinary requests:
    // administrators' later permission changes and revocations must remain effective.
    public static async Task<IReadOnlyDictionary<string,AppRole>> PrepareAsync(ReportTrackerDbContext db, bool migrateExisting, CancellationToken ct = default)
    {
        var defaults = AccessDefaults.Read();
        var permissions = await db.Permissions.ToDictionaryAsync(x => x.Code, ct);
        foreach (var permission in defaults.Permissions)
            if (!permissions.ContainsKey(permission.Code))
            {
                var row = NewPermission(permission);
                permissions.Add(row.Code, row); db.Permissions.Add(row);
            }
        var roles = await db.Roles.ToListAsync(ct);
        var core = new Dictionary<string,AppRole>();
        var created = new HashSet<Guid>();
        foreach (var template in defaults.Roles.Where(x => !x.InstallSeparately))
        {
            var (code,name,description,_,_,_) = template;
            var row = roles.FirstOrDefault(x => x.Code == code) ?? roles.FirstOrDefault(x =>
                x.Name.Equals(name,StringComparison.OrdinalIgnoreCase) || code == "REPORT_ADMIN" &&
                    x.Code != defaults.Roles.Single(role => role.InstallSeparately).Code && x.Name == "Report Coordinator");
            if (row is null) { row = new AppRole { Code=code, Name=name }; roles.Add(row); db.Roles.Add(row); created.Add(row.Id); }
            row.Code=code; row.Name=name; row.Description ??= description; row.IsSystem=true; row.IsActive=true;
            core.Add(code,row);
        }
        foreach (var role in roles.Where(x => string.IsNullOrWhiteSpace(x.Code))) role.Code="ROLE_"+role.Id.ToString("N").ToUpperInvariant();
        var mappings = await db.RolePermissions.ToListAsync(ct);
        var pairs = mappings.Select(x => (x.RoleId,x.PermissionId)).ToHashSet();
        void Map(AppRole role,string code)
        {
            if (pairs.Add((role.Id,permissions[code].Id))) db.RolePermissions.Add(new RolePermission { RoleId=role.Id, PermissionId=permissions[code].Id });
        }
        foreach (var (code,_,_,codes,_,_) in defaults.Roles)
            if (core.ContainsKey(code) && (!migrateExisting || created.Contains(core[code].Id) || code is "REPORT_PREPARER" or "COMPONENT_RECEIVER" or "FINAL_SUBMITTER"))
                foreach (var permission in codes) Map(core[code],permission);
        await EnsureCoordinatorAsync(db, ct);
        if (!migrateExisting) return core;
        // Translate legacy permission codes for existing roles.
        foreach (var role in roles)
        {
            if (mappings.Any(x => x.RoleId == role.Id && x.PermissionId == permissions[AccessPermissions.Reference].Id))
                foreach (var code in new[] { AccessPermissions.Users,AccessPermissions.Divisions,AccessPermissions.Roles }) Map(role,code);
            if (mappings.Any(x => x.RoleId == role.Id && x.PermissionId == permissions[AccessPermissions.Reports].Id))
                foreach (var code in defaults.Roles.Single(x => x.Code == "REPORT_ADMIN").Permissions.Where(x => x != AccessPermissions.LegacyRead)) Map(role,code);
            if (mappings.Any(x => x.RoleId == role.Id && x.PermissionId == permissions[AccessPermissions.LegacyRecord].Id)) Map(role,AccessPermissions.Upload);
        }

        // Legacy workflow duties can restore operational roles only when every grant still requires assigned work.
        var operationalCodes = new[] { "REPORT_PREPARER", "COMPONENT_RECEIVER", "FINAL_SUBMITTER" };
        var operationalRoles = defaults.Roles.Where(role => operationalCodes.Contains(role.Code))
            .Where(role =>
            {
                var allowed = role.Permissions.Select(code => permissions[code].Id).ToHashSet();
                return pairs.Where(pair => pair.RoleId == core[role.Code].Id).All(pair => allowed.Contains(pair.PermissionId));
            }).ToDictionary(role => role.Code, role => core[role.Code].Id);
        var userIds = (await db.Users.Select(x => x.Id).ToListAsync(ct)).ToHashSet();
        var existing = (await db.UserRoles.Select(row => new { row.UserId, row.RoleId }).ToListAsync(ct))
            .Select(row => (row.UserId, row.RoleId)).ToHashSet();
        void Assign(Guid? userId, string code)
        {
            if (userId is not { } id || !userIds.Contains(id) || !operationalRoles.TryGetValue(code, out var roleId) ||
                !existing.Add((id, roleId))) return;
            db.UserRoles.Add(new UserRole { UserId = id, RoleId = roleId });
        }

        foreach (var component in await db.ComponentDefinitions.AsNoTracking().ToListAsync(ct))
            foreach (var member in ComponentValidation.AssignedContributors(component.ContributorsJson, component.PrimaryAssigneeId, component.AlternateAssigneeId))
                Assign(member.UserId, "REPORT_PREPARER");
        foreach (var task in await db.TrackingObligations.AsNoTracking().ToListAsync(ct))
        {
            var code = task.Type == ObligationType.External ? "FINAL_SUBMITTER" : "REPORT_PREPARER";
            Assign(task.PrimaryAssigneeId, code);
            Assign(task.AlternateAssigneeId, code);
            foreach (var member in ComponentValidation.AssignedContributors(task.ContributorsJson, task.PrimaryAssigneeId, task.AlternateAssigneeId))
                Assign(member.UserId, code);
        }
        foreach (var responsibility in await db.ResponsibilityAssignments.AsNoTracking().ToListAsync(ct))
            if (responsibility.ResponsibilityType is "MainSender" or TrackingAccess.ComponentReceiverResponsibility)
            {
                var code = responsibility.ResponsibilityType == "MainSender" ? "FINAL_SUBMITTER" : "COMPONENT_RECEIVER";
                Assign(responsibility.PrimaryAssigneeId, code);
                Assign(responsibility.AlternateAssigneeId, code);
            }
        return core;
    }

    public static async Task<bool> EnsureCoordinatorAsync(ReportTrackerDbContext db, CancellationToken ct)
    {
        var defaults = AccessDefaults.Read();
        var template = defaults.Roles.Single(x => x.InstallSeparately);
        var existing = await db.Roles.SingleOrDefaultAsync(x => x.Code == template.Code, ct);
        if (existing is not null)
        {
            if (!existing.IsSystem)
                throw new InvalidOperationException("The REPORT_COORDINATOR code is already in use by a different role. Review that role before installing the built-in coordinator role.");
            return false;
        }
        var matchingNames = await db.Roles.Where(x => x.Name.ToUpper() == "REPORT COORDINATOR").ToListAsync(ct);
        if (matchingNames.Any(x => x.Name.Equals("Report Coordinator", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("An existing role is named Report Coordinator. Review and rename that role before installing the built-in coordinator role.");

        var role = new AppRole { Code = template.Code, Name = template.Name,
            Description = template.Description, IsSystem = true, IsActive = true };
        db.Roles.Add(role);
        foreach (var code in template.Permissions)
        {
            var permission = db.Permissions.Local.FirstOrDefault(x => x.Code == code) ??
                await db.Permissions.SingleOrDefaultAsync(x => x.Code == code, ct);
            if (permission is null)
            {
                permission = NewPermission(defaults.Permissions.Single(x => x.Code == code));
                db.Permissions.Add(permission);
            }
            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
        }
        return true;
    }

    private static Permission NewPermission(AccessPermission definition) => new() { Code = definition.Code,
        Name = definition.Name, GroupName = definition.Group, Description = definition.Description, GlobalOnly = definition.GlobalOnly };

    public static async Task<string[]> PrepareOwnerAsync(ReportTrackerDbContext db, AppUser owner, CancellationToken ct)
    {
        var roles = await PrepareAsync(db, false, ct);
        var ownerRoles = AccessDefaults.Read().Roles.Where(role => role.AssignToOwner).Select(role => roles[role.Code]).ToArray();
        db.UserRoles.AddRange(ownerRoles.Select(role => new UserRole { UserId = owner.Id, RoleId = role.Id }));
        return ownerRoles.Select(role => role.Name).ToArray();
    }
}

using Microsoft.EntityFrameworkCore;
using ReportTracker.Application.Abstractions;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure.Persistence;

namespace ReportTracker.Infrastructure.Services;

public sealed class TrackingAccess(ReportTrackerDbContext db, ICurrentUser currentUser)
{
    public const string ComponentReceiverResponsibility = "ComponentReceiver";
    public const string ReportCoordinatorResponsibility = "ReportController";
    public const string FinalSubmissionResponsibility = "MainSender";
    public Guid UserId => currentUser.UserId;

    public async Task EnsureActiveAsync(CancellationToken ct)
    {
        if (UserId == Guid.Empty || !await db.Users.AnyAsync(x => x.Id == UserId && x.IsActive, ct))
            throw new UnauthorizedAccessException("An active user account is required.");
    }

    public IQueryable<UserRole> Grants(string permission) => GrantsAny(permission);
    public IQueryable<UserRole> GrantsAny(params string[] permissions) => EffectiveGrants(UserId)
        .Where(x => permissions.Contains(x.Code)).Select(x => x.Assignment);

    private sealed record PermissionGrant
    {
        public required UserRole Assignment { get; init; }
        public required string Code { get; init; }
    }

    private IQueryable<PermissionGrant> EffectiveGrants(Guid userId) =>
        from assignment in db.UserRoles
        join role in db.Roles on assignment.RoleId equals role.Id
        join user in db.Users on assignment.UserId equals user.Id
        join mapping in db.RolePermissions on assignment.RoleId equals mapping.RoleId
        join grant in db.Permissions on mapping.PermissionId equals grant.Id
        where assignment.UserId == userId && assignment.IsActive && role.IsActive && user.IsActive
        select new PermissionGrant { Assignment = assignment, Code = grant.Code };

    public async Task<SessionUser> SessionUserAsync(AppUser user, CancellationToken ct)
    {
        var permissions = await EffectiveGrants(user.Id).Select(x => x.Code).Distinct().ToListAsync(ct);
        var granted = permissions.ToHashSet(StringComparer.Ordinal);
        var rules = await db.AccessUiRules.AsNoTracking().Where(x => x.IsEnabled).OrderBy(x => x.DisplayOrder).ThenBy(x => x.Key).ToListAsync(ct);
        var visible = rules.Where(rule => rule.AllowAll || rule.PermissionCodes?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Any(granted.Contains) == true).ToArray();
        var navigation = visible.Where(x => x.GroupId is not null).GroupBy(x => x.GroupId!).Select(group =>
        {
            var first = group.First();
            return new AccessMenuGroup(group.Key, first.GroupTitle ?? group.Key, first.GroupIcon ?? "", first.GroupTone ?? "",
                group.Select(item => new AccessMenuItem(item.Key, item.Label ?? item.Key, item.Icon ?? "", item.AdministrationScreen)).ToArray());
        }).ToArray();
        return new(user.Id, user.DisplayName, user.Email, user.DivisionId, permissions, navigation,
            visible.Where(x => x.GroupId is null).Select(x => x.Key).ToArray());
    }
    public IQueryable<UserRole> ConfigurationGrants() => GrantsAny(AccessPermissions.Configuration);
    public IQueryable<Guid> CoordinatedReportIds()
    {
        var grants = Grants(AccessPermissions.Coordinate);
        var divisions = ActiveUserDivisions();
        var assignments = CurrentAssignments(ReportCoordinatorResponsibility);
        return db.ReportDefinitions.Where(report => report.IsActive && grants.Any() && divisions.Contains(report.OwnerDivisionId) &&
            (!assignments.Any(a => a.ReportDefinitionId == report.Id && a.DivisionId == report.OwnerDivisionId) ||
              assignments.Any(a => a.ReportDefinitionId == report.Id && a.DivisionId == report.OwnerDivisionId &&
                  (a.PrimaryAssigneeId == UserId || a.AlternateAssigneeId == UserId)))).Select(report => report.Id);
    }

    public async Task RequireReportReadAsync(Guid reportId, string managementPermission, CancellationToken ct)
    {
        if (!await HasAsync(managementPermission, ct) && !await CoordinatedReportIds().ContainsAsync(reportId, ct))
            throw new UnauthorizedAccessException("You do not have permission to view this report.");
    }

    private IQueryable<Guid> ActiveUserDivisions() => db.Users.Where(x => x.Id == UserId && x.IsActive)
        .Select(x => x.DivisionId);

    private IQueryable<ResponsibilityAssignment> CurrentAssignments(string type)
    {
        var now = DateTime.UtcNow;
        return db.ResponsibilityAssignments.Where(x => x.ResponsibilityType == type &&
            x.EffectiveFromUtc <= now && (!x.EffectiveToUtc.HasValue || x.EffectiveToUtc > now));
    }

    public Task<bool> HasAsync(string permission, CancellationToken ct) => Grants(permission).AnyAsync(ct);

    public IQueryable<TrackingObligation> AssignedObligations(bool includeContributors = true)
    {
        var active = db.Users.Where(x => x.Id == UserId && x.IsActive);
        var liveFinalIds = PendingFinalTasks().Select(x => x.Id);
        var finalAssignments = AssignedPendingFinalTasks().Select(x => x.Id);
        var liveTaskIds = ComponentContributorAccess.CurrentTeamTasks(db).Select(x => x.Id);
        var liveAssignments = ComponentContributorAccess.AssignedCurrentTasks(db, UserId, includeContributors).Select(x => x.Id);
        var direct = db.TrackingObligations.Where(x => active.Any() &&
            (liveAssignments.Contains(x.Id) ||
                finalAssignments.Contains(x.Id) ||
                (!liveTaskIds.Contains(x.Id) && !liveFinalIds.Contains(x.Id) &&
                    (x.PrimaryAssigneeId == UserId || x.AlternateAssigneeId == UserId))));
        if (!includeContributors) return direct;
        var componentIds = ComponentContributorAccess.AssignedComponents(db, UserId)
            .Where(x => !liveTaskIds.Contains(x.Id)).Select(x => x.Id);
        return db.TrackingObligations.Where(x => active.Any() &&
            (direct.Select(a => a.Id).Contains(x.Id) || componentIds.Contains(x.Id)));
    }

    private IQueryable<TrackingObligation> PendingFinalTasks() =>
        db.TrackingObligations.Where(task => task.Type == ObligationType.External && task.SendingStatus != SendingStatus.Sent &&
            (task.ReportCycle.ReportDefinition.SubmittingDivisionId.HasValue || !task.PrimaryAssigneeId.HasValue));

    private IQueryable<TrackingObligation> AssignedPendingFinalTasks()
    {
        var grants = Grants(AccessPermissions.ReportSubmit);
        var divisions = ActiveUserDivisions();
        var assignments = FinalSubmissionAssignments.Configured(db, DateTime.UtcNow);
        return from task in PendingFinalTasks()
               let report = task.ReportCycle.ReportDefinition
               let division = report.SubmittingDivisionId ?? task.AccountableDivisionId
               where grants.Any() && divisions.Contains(division) && db.Divisions.Any(d => d.Id == division && d.IsActive) &&
                   (report.SubmittingDivisionId.HasValue && !assignments.Any(a => a.ReportDefinitionId == report.Id && a.DivisionId == division) ||
                    assignments.Any(a => a.ReportDefinitionId == report.Id && a.DivisionId == division &&
                        (a.PrimaryAssigneeId == UserId || a.AlternateAssigneeId == UserId)))
               select task;
    }

    public IQueryable<ComponentDefinition> ManageableComponentTeams()
    {
        var grants = Grants(AccessPermissions.Teams);
        return from component in db.ComponentDefinitions
               join version in db.DefinitionVersions on component.DefinitionVersionId equals version.Id
               join report in db.ReportDefinitions on version.ReportDefinitionId equals report.Id
               join division in db.Divisions on component.ProviderDivisionId equals division.Id
               where report.IsActive && division.IsActive &&
                   !db.DefinitionVersions.Any(v => v.ReportDefinitionId == report.Id && v.VersionNumber > version.VersionNumber) &&
                   grants.Any()
               select component;
    }

    public IQueryable<TrackingObligation> AuthorizedObligations(bool writing = false)
    {
        var broad = Grants(writing ? AccessPermissions.LegacyRecord : AccessPermissions.LegacyRead);
        var monitors = GrantsAny(AccessPermissions.Monitor, AccessPermissions.EvidenceReview, AccessPermissions.Extensions);
        var preparing = writing ? GrantsAny(AccessPermissions.ComponentSubmit) : GrantsAny(AccessPermissions.ComponentRead, AccessPermissions.ComponentSubmit);
        var submitting = writing ? GrantsAny(AccessPermissions.ReportSubmit) : GrantsAny(AccessPermissions.ReportRead, AccessPermissions.ReportSubmit);
        var active = db.Users.Where(x => x.Id == UserId && x.IsActive);
        var incomingIds = AssignedReceivingObligations().Select(x => x.Id);
        var coordinatedReportIds = CoordinatedReportIds();
        var liveFinalIds = PendingFinalTasks().Select(x => x.Id);
        var finalAssignments = AssignedPendingFinalTasks().Select(x => x.Id);
        var assignedIds = AssignedObligations(includeContributors: !writing).Select(x => x.Id);
        return db.TrackingObligations.Where(x => active.Any() &&
            (!writing || x.Type != ObligationType.External ||
                (liveFinalIds.Contains(x.Id) ? finalAssignments.Contains(x.Id) : x.PrimaryAssigneeId.HasValue)) && (
            (assignedIds.Contains(x.Id) && (
                (x.Type == ObligationType.External && submitting.Any()) ||
                (x.Type != ObligationType.External && preparing.Any()))) ||
            broad.Any() ||
            (!writing && (incomingIds.Contains(x.Id) || coordinatedReportIds.Contains(x.ReportCycle.ReportDefinitionId) || monitors.Any()))));
    }

    public IQueryable<TrackingObligation> AssignedReceivingObligations()
    {
        var permissions = GrantsAny(AccessPermissions.Receive);
        var divisions = ActiveUserDivisions();
        var assignments = CurrentAssignments(ComponentReceiverResponsibility);
        return db.TrackingObligations.Where(x => x.Type == ObligationType.Internal && x.ReceivingDivisionId.HasValue &&
            divisions.Contains(x.ReceivingDivisionId.Value) && permissions.Any() &&
            (!assignments.Any(a => a.ReportDefinitionId == x.ReportCycle.ReportDefinitionId && a.DivisionId == x.ReceivingDivisionId) ||
              assignments.Any(a => a.ReportDefinitionId == x.ReportCycle.ReportDefinitionId && a.DivisionId == x.ReceivingDivisionId &&
                  (a.PrimaryAssigneeId == UserId || a.AlternateAssigneeId == UserId))));
    }

    public IQueryable<TrackingObligation> AuthorizedReceiptObligations()
    {
        var active = db.Users.Where(x => x.Id == UserId && x.IsActive);
        var incomingIds = AssignedReceivingObligations().Select(x => x.Id);
        var preparingIds = AssignedObligations().Select(x => x.Id);
        var coordinators = Grants(AccessPermissions.Responsibilities);
        return db.TrackingObligations.Where(x => active.Any() && x.PrimaryAssigneeId != UserId && x.AlternateAssigneeId != UserId &&
            !x.SendingEvents.Any(s => !s.IsReversed && s.ActingUserId == UserId) &&
            ((incomingIds.Contains(x.Id) && !preparingIds.Contains(x.Id)) ||
             (x.Type == ObligationType.External && coordinators.Any())));
    }

    public async Task RequireAsync(string permission, CancellationToken ct)
    {
        await EnsureActiveAsync(ct);
        if (!await HasAsync(permission, ct)) throw new UnauthorizedAccessException("You do not have permission for this action.");
    }
}

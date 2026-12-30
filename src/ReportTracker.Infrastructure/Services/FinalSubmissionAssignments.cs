using Microsoft.EntityFrameworkCore;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure.Persistence;

namespace ReportTracker.Infrastructure.Services;

public static class FinalSubmissionAssignments
{
    public static IQueryable<ResponsibilityAssignment> Current(ReportTrackerDbContext db, DateTime now) =>
        db.ResponsibilityAssignments.Where(a => a.ResponsibilityType == TrackingAccess.FinalSubmissionResponsibility &&
            a.EffectiveFromUtc <= now && (!a.EffectiveToUtc.HasValue || a.EffectiveToUtc > now) &&
            db.Users.Any(u => u.Id == a.PrimaryAssigneeId && u.IsActive && u.DivisionId == a.DivisionId) &&
            (!a.AlternateAssigneeId.HasValue || db.Users.Any(u => u.Id == a.AlternateAssigneeId && u.IsActive && u.DivisionId == a.DivisionId)));

    public static async Task<IReadOnlyDictionary<(Guid, Guid), ResponsibilityAssignment>> LoadPendingAsync(
        ReportTrackerDbContext db, IEnumerable<TrackingObligation> tasks, DateTime now, CancellationToken ct)
    {
        var reportIds = tasks.Where(NeedsAssignment).Select(x => x.ReportCycle.ReportDefinitionId).Distinct().ToArray();
        if (reportIds.Length == 0) return new Dictionary<(Guid, Guid), ResponsibilityAssignment>();
        var assignments = await Current(db, now).AsNoTracking().Where(a => reportIds.Contains(a.ReportDefinitionId))
            .OrderByDescending(a => a.EffectiveFromUtc).ThenBy(a => a.Id).ToListAsync(ct);
        return assignments.GroupBy(a => (a.ReportDefinitionId, a.DivisionId)).ToDictionary(group => group.Key, group => group.First());
    }

    public static ResponsibilityAssignment? ForTask(TrackingObligation task,
        IReadOnlyDictionary<(Guid, Guid), ResponsibilityAssignment> assignments) =>
        NeedsAssignment(task) ? assignments.GetValueOrDefault((task.ReportCycle.ReportDefinitionId, task.AccountableDivisionId)) : null;

    private static bool NeedsAssignment(TrackingObligation task) =>
        task.Type == ObligationType.External && !task.PrimaryAssigneeId.HasValue && task.SendingStatus != SendingStatus.Sent;
}

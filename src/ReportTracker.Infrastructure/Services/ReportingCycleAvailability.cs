using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure.Persistence;

namespace ReportTracker.Infrastructure.Services;

public static class ReportingCycleAvailability
{
    private static readonly Expression<Func<ReportCycle, bool>> Open =
        cycle => !cycle.Obligations.Any(task => task.Type == ObligationType.External && task.SendingStatus == SendingStatus.Sent);

    public static readonly Func<ReportCycle, bool> IsOpen = Open.Compile();

    public static async Task EnsureNoOpenCycleAsync(ReportTrackerDbContext db, Guid reportId, CancellationToken ct)
    {
        var openPeriod = await db.ReportCycles.AsNoTracking().Where(cycle => cycle.ReportDefinitionId == reportId)
            .Where(Open).OrderBy(cycle => cycle.PeriodStart).Select(cycle => cycle.PeriodLabel).FirstOrDefaultAsync(ct);
        if (openPeriod is not null)
            throw new TrackingConflictException($"Complete final submission for {openPeriod} before opening another cycle.");
    }
}

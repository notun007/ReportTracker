using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReportTracker.Application.Abstractions;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure.Persistence;
using static ReportTracker.Infrastructure.Services.ReportCycleSchedule;

namespace ReportTracker.Infrastructure.Services;

internal sealed class CycleGenerationService(ReportTrackerDbContext db) : ICycleGenerationService
{
    public async Task<GenerateCycleResult> GenerateOneAsync(Guid reportId, CancellationToken ct)
    {
        var latest = await db.ReportCycles.AsNoTracking().Where(x => x.ReportDefinitionId == reportId)
            .Include(x => x.Obligations).OrderByDescending(x => x.PeriodStart).FirstOrDefaultAsync(ct);
        var report = await LoadReportAsync(reportId, ct)
            ?? throw new TrackingValidationException("Choose an active report.");
        if (latest is not null && !latest.Obligations.Any(x => x.Type == ObligationType.External && x.SendingStatus == SendingStatus.Sent))
            return new(latest.Id, latest.PeriodLabel, false);

        var result = await PrepareCycleAsync(report, latest, ct)
            ?? throw new TrackingValidationException("No eligible period can be generated from the report's saved rule. Use manual creation for ad-hoc periods.");
        if (result.Created) await db.SaveChangesAsync(ct);
        return result;
    }

    internal async Task PrepareNextAfterSubmissionAsync(ReportCycle previous, CancellationToken ct)
    {
        var report = await LoadReportAsync(previous.ReportDefinitionId, ct);
        if (report is null) return;
        try
        {
            await PrepareCycleAsync(report, previous, ct);
        }
        catch (TrackingValidationException exception)
        {
            db.AuditEvents.Add(new AuditEvent { EntityType = nameof(ReportCycle), EntityId = previous.Id,
                Action = "NextCycleGenerationSkipped", DataJson = JsonSerializer.Serialize(new { exception.Message }) });
        }
    }

    private Task<ReportDefinition?> LoadReportAsync(Guid reportId, CancellationToken ct) =>
        db.ReportDefinitions.Include(x => x.Versions).ThenInclude(x => x.CycleRuleName)
            .Include(x => x.SubmissionRecipient).Include(x => x.SubmissionDepartments).ThenInclude(x => x.Department)
            .AsSplitQuery().SingleOrDefaultAsync(x => x.Id == reportId && x.IsActive, ct);

    private async Task<GenerateCycleResult?> PrepareCycleAsync(ReportDefinition report, ReportCycle? previous, CancellationToken ct)
    {
        if (previous?.PeriodEnd.Year >= 9999) return null;
        var from = previous is null ? DhakaDate(DateTime.UtcNow) : previous.PeriodEnd.AddDays(1);
        var presets = await db.SchedulePresets.AsNoTracking().OrderByDescending(x => x.Version).ToListAsync(ct);
        var candidates = new List<(DefinitionVersion Version, (string Key, string Label, DateOnly Start, DateOnly End) Period)>();
        foreach (var version in report.Versions.Where(x => x.Frequency != Frequency.AdHoc && Enum.IsDefined(x.Frequency) &&
            (x.EffectiveTo == null || x.EffectiveTo >= from)))
        {
            var anchor = from > version.EffectiveFrom ? from : version.EffectiveFrom;
            if (anchor.Year > 9998) continue;
            var through = LastStart(version, new DateOnly(Math.Min(anchor.Year + 1, 9998), 12, 31));
            if (through < anchor) continue;
            var yearStart = previous is null && version.CycleRuleName?.WeeklySchedule(version.EffectiveFrom) is not null
                ? anchor.Year - 1 : anchor.Year;
            var periods = version.Frequency == Frequency.Daily ? Periods(Frequency.Daily, anchor, through)
                : Enumerable.Range(yearStart, through.Year - yearStart + 1)
                    .SelectMany(year => ForYear(version, year, presets));
            foreach (var period in periods.Where(x => x.Start >= version.EffectiveFrom && x.Start <= through &&
                (previous is null ? x.End >= from : x.Start >= from)))
            {
                // A newer version takes over from its effective start, including periods the older rule would generate.
                if (VersionAt(report.Versions, period.Start)?.Id != version.Id) continue;
                candidates.Add((version, period));
                break;
            }
        }
        var candidate = candidates.OrderBy(x => x.Period.Start).ThenByDescending(x => x.Version.VersionNumber).FirstOrDefault();
        if (candidate.Version is null) return null;
        var (selectedVersion, planned) = candidate;
        var existing = await db.ReportCycles.AsNoTracking().Where(x => x.ReportDefinitionId == report.Id &&
            (x.PeriodKey == planned.Key || (x.PeriodStart <= planned.End && x.PeriodEnd >= planned.Start)))
            .OrderBy(x => x.PeriodStart).FirstOrDefaultAsync(ct);
        if (existing is not null) return new(existing.Id, existing.PeriodLabel, false);

        var components = await db.ComponentDefinitions.AsNoTracking().Where(x => x.DefinitionVersionId == selectedVersion.Id)
            .OrderBy(x => x.Name).ToListAsync(ct);
        var divisions = await db.Divisions.AsNoTracking().Where(x => x.IsActive).ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        if (!divisions.ContainsKey(report.OwnerDivisionId) || report.SubmittingDivisionId is not Guid submitting || !divisions.ContainsKey(submitting) ||
            components.Any(x => !divisions.ContainsKey(x.ProviderDivisionId) || !divisions.ContainsKey(report.ReceivingDivisionId ?? x.ReceivingDivisionId)))
            throw new TrackingValidationException("Configure active coordinating, submitting, and component preparing and receiving divisions.");
        var deadline = await db.ScheduleRules.AsNoTracking().Where(x => x.DefinitionVersionId == selectedVersion.Id)
            .OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync(ct);
        var assignment = await FinalSubmissionAssignments.Current(db, DateTime.UtcNow).AsNoTracking()
            .Where(x => x.ReportDefinitionId == report.Id && x.DivisionId == submitting)
            .OrderByDescending(x => x.EffectiveFromUtc).ThenBy(x => x.Id).FirstOrDefaultAsync(ct);
        var cycle = StageCycle(report, selectedVersion, planned, DeadlineDate(planned.End, deadline), components,
            divisions, assignment, previous is null ? "FirstCycleGenerated" : "NextCycleGenerated");
        return new(cycle.Id, cycle.PeriodLabel, true);
    }

    private ReportCycle StageCycle(ReportDefinition report, DefinitionVersion version,
        (string Key, string Label, DateOnly Start, DateOnly End) period, DateOnly deadline,
        IReadOnlyCollection<ComponentDefinition> components, IReadOnlyDictionary<Guid, string> divisions,
        ResponsibilityAssignment? submitter, string auditAction)
    {
        var localDue = DateTime.SpecifyKind(deadline.ToDateTime(version.DueTime), DateTimeKind.Unspecified);
        var due = TimeZoneInfo.ConvertTimeToUtc(localDue, TrackingRules.Dhaka);
        var cycle = new ReportCycle { ReportDefinitionId = report.Id, DefinitionVersionId = version.Id, PeriodKey = period.Key,
            PeriodLabel = period.Label, PeriodStart = period.Start, PeriodEnd = period.End };
        var main = new TrackingObligation { ReportCycleId = cycle.Id, Type = ObligationType.External, Name = TrackingRules.FinalSubmissionName,
            AccountableDivisionId = report.SubmittingDivisionId!.Value, PrimaryAssigneeId = submitter?.PrimaryAssigneeId,
            AlternateAssigneeId = submitter?.AlternateAssigneeId, Recipient = report.SubmissionDestination(),
            OriginalDueAtUtc = due, EffectiveDueAtUtc = due,
            ReceiptStatus = version.ReceiptConfirmationRequired ? ReceiptStatus.AwaitingConfirmation : ReceiptStatus.NotRequired,
            EvidenceStatus = EvidenceStatus.Missing };
        cycle.Obligations.Add(main);
        foreach (var component in components)
        {
            var receiving = report.ReceivingDivisionId ?? component.ReceivingDivisionId;
            var componentDue = due.AddDays(-ComponentValidation.DeadlineLeadDays(component, version.ComponentDeadlineOffsetDays));
            cycle.Obligations.Add(new TrackingObligation { ReportCycleId = cycle.Id, ParentObligationId = main.Id, Type = ObligationType.Internal,
                ComponentDefinitionId = component.Id, Name = component.Name, AccountableDivisionId = component.ProviderDivisionId,
                ReceivingDivisionId = receiving, Recipient = divisions[receiving], OriginalDueAtUtc = componentDue, EffectiveDueAtUtc = componentDue,
                ReceiptStatus = ReceiptStatus.NotRequired, EvidenceStatus = EvidenceStatus.NotRequired });
        }
        report.UpdatedAtUtc = DateTime.UtcNow;
        db.ReportCycles.Add(cycle);
        db.AuditEvents.Add(new AuditEvent { EntityType = nameof(ReportCycle), EntityId = cycle.Id, Action = auditAction,
            DataJson = JsonSerializer.Serialize(new { report.Id, period.Key, period.Start, period.End, ComponentCount = components.Count }) });
        return cycle;
    }

    public async Task<YearlyCyclePreview> PreviewYearAsync(int year, Guid? reportId, CancellationToken ct)
    {
        ValidateYear(year);
        var reports = await db.ReportDefinitions.AsNoTracking().Where(x => x.IsActive && (!reportId.HasValue || x.Id == reportId.Value))
            .Include(x => x.Versions).ThenInclude(x => x.CycleRuleName).OrderBy(x => x.Code).ToListAsync(ct);
        var versionIds = reports.SelectMany(x => x.Versions).Select(x => x.Id).ToArray();
        var savedSchedules = await db.ScheduleRules.AsNoTracking().Where(x => versionIds.Contains(x.DefinitionVersionId))
            .OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        var schedules = savedSchedules.GroupBy(x => x.DefinitionVersionId).ToDictionary(x => x.Key, x => x.First());
        var savedComponents = await db.ComponentDefinitions.AsNoTracking().Where(x => versionIds.Contains(x.DefinitionVersionId))
            .OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(ct);
        var components = savedComponents.GroupBy(x => x.DefinitionVersionId).ToDictionary(x => x.Key, x => x.ToArray());
        var presets = await db.SchedulePresets.AsNoTracking().OrderByDescending(x => x.Version).ToListAsync(ct);
        var reportIds = reports.Select(x => x.Id).ToArray();
        var existing = await db.ReportCycles.AsNoTracking().Where(x => reportIds.Contains(x.ReportDefinitionId))
            .Include(x => x.Obligations).ToListAsync(ct);
        var existingCycles = existing.GroupBy(x => $"{x.ReportDefinitionId:N}:{x.PeriodKey}")
            .ToDictionary(x => x.Key, x => x.First());
        var items = new List<YearlyCyclePlanItem>();
        YearlyCyclePreviewSchedule? previewSchedule = null;

        foreach (var report in reports)
        {
            var version = report.Versions.Where(x => x.EffectiveFrom.Year <= year && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value.Year >= year))
                .OrderByDescending(x => x.VersionNumber).FirstOrDefault();
            if (version is null)
            {
                items.Add(new(report.Id, report.Code, report.Name, "Unconfigured", $"{year}", $"{year}", new(year, 1, 1), new(year, 12, 31),
                    "Skipped", "No report definition version is effective for this year."));
                continue;
            }
            var supportsYearlyGeneration = version.Frequency is not (Frequency.AdHoc or Frequency.Daily);
            var schedule = supportsYearlyGeneration ? version.CycleRuleName?.WeeklySchedule(version.EffectiveFrom) : null;
            if (reportId.HasValue)
            {
                DateOnly? firstPeriodStart = schedule is not null && schedule.FirstStart <= LastStart(version, DateOnly.MaxValue)
                    ? schedule.FirstStart : null;
                previewSchedule = new(version.Frequency.ToString(), supportsYearlyGeneration
                    ? version.CycleRuleName?.Name ?? "Regular Rule"
                    : null, firstPeriodStart);
            }
            if (!supportsYearlyGeneration)
            {
                items.Add(new(report.Id, report.Code, report.Name, version.Frequency.ToString(), $"{year}", $"{year}", new(year, 1, 1), new(year, 12, 31),
                    "Skipped", version.Frequency == Frequency.AdHoc ? "Ad-hoc reports are not generated yearly." : "Daily bulk generation is not supported."));
                continue;
            }
            var ruleCode = RuleCode(version.Frequency);
            var preset = presets.FirstOrDefault(x => x.RuleCode == ruleCode);
            var periods = schedule is null ? PeriodsForYear(version.Frequency, year, preset)
                : schedule.Periods(new(year, 1, 1), LastStart(version, new(year, 12, 31)));
            foreach (var period in periods)
            {
                var key = $"{report.Id:N}:{period.Key}";
                existingCycles.TryGetValue(key, out var existingCycle);
                if (schedule is not null)
                    existingCycle ??= existing.FirstOrDefault(x => x.ReportDefinitionId == report.Id &&
                        x.PeriodStart <= period.End && x.PeriodEnd >= period.Start);
                var status = existingCycle is null ? "New" : "Existing";
                var savedMain = existingCycle?.Obligations.FirstOrDefault(x => x.Type == ObligationType.External);
                var finalDeadline = savedMain is null
                    ? DeadlineDate(period.End, schedules.GetValueOrDefault(version.Id))
                    : DhakaDate(savedMain.OriginalDueAtUtc);
                var defaultComponentDeadline = finalDeadline.AddDays(-version.ComponentDeadlineOffsetDays);
                var componentDeadlines = existingCycle is null
                    ? components.GetValueOrDefault(version.Id, [])
                        .Select(component => new ComponentDeadlinePlanItem(component.Id, component.Name,
                            finalDeadline.AddDays(-ComponentValidation.DeadlineLeadDays(component, version.ComponentDeadlineOffsetDays))))
                        .ToArray()
                    : existingCycle.Obligations.Where(x => x.Type == ObligationType.Internal).OrderBy(x => x.Name)
                        .Select(component => new ComponentDeadlinePlanItem(component.Id, component.Name, DhakaDate(component.OriginalDueAtUtc)))
                        .ToArray();
                items.Add(new(report.Id, report.Code, report.Name, version.Frequency.ToString(), period.Key, period.Label,
                    period.Start, period.End, status, null, finalDeadline, defaultComponentDeadline, componentDeadlines));
            }
        }
        return new(year, reports.Count, items.Count(x => x.Status != "Skipped"), items.Count(x => x.Status == "New"),
            items.Count(x => x.Status == "Existing"), items.Count(x => x.Status == "Skipped"), items, previewSchedule);
    }

    public async Task<YearlyCycleGenerationResult> GenerateYearAsync(int year, Guid? reportId,
        IReadOnlyCollection<string>? periodKeys, CancellationToken ct)
    {
        ValidateYear(year);
        var reports = await db.ReportDefinitions.Where(x => x.IsActive && (!reportId.HasValue || x.Id == reportId.Value))
            .Include(x => x.Versions).ThenInclude(x => x.CycleRuleName).Include(x => x.SubmissionRecipient)
            .Include(x => x.SubmissionDepartments).ThenInclude(x => x.Department)
            .AsSplitQuery().ToDictionaryAsync(x => x.Id, ct);
        var preview = await PreviewYearAsync(year, reportId, ct);
        var selectedKeys = periodKeys?.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var planned = preview.Items.Where(x => x.Status == "New" && (selectedKeys is null || selectedKeys.Contains(x.PeriodKey))).ToList();
        var reportIds = planned.Select(x => x.ReportId).Distinct().ToArray();
        var assignments = await db.ResponsibilityAssignments.Where(x => reportIds.Contains(x.ReportDefinitionId) && x.ResponsibilityType == "MainSender" &&
            x.EffectiveFromUtc <= DateTime.UtcNow && (!x.EffectiveToUtc.HasValue || x.EffectiveToUtc >= DateTime.UtcNow))
            .OrderByDescending(x => x.EffectiveFromUtc).ToListAsync(ct);
        var activeUsers = await db.Users.Where(x => x.IsActive).ToListAsync(ct);
        var activeDivisions = await db.Divisions.Where(x => x.IsActive).ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var warnings = preview.Items.Where(x => x.Status == "Skipped").Select(x => $"{x.ReportCode}: {x.Reason}").Distinct().ToList();
        var cyclesCreated = 0; var componentsCreated = 0; var skipped = preview.SkippedCycles;

        foreach (var item in planned)
        {
            if (!reports.TryGetValue(item.ReportId, out var report))
                throw new TrackingConflictException("Report configuration changed during generation. Refresh the preview and try again.");
            var version = report.Versions.Where(x => x.EffectiveFrom.Year <= year && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value.Year >= year))
                .OrderByDescending(x => x.VersionNumber).FirstOrDefault();
            var assignment = ResolveFinalAssignment(report, assignments, activeUsers);
            if (version is null || !activeDivisions.ContainsKey(report.OwnerDivisionId) || !report.SubmittingDivisionId.HasValue ||
                !activeDivisions.ContainsKey(report.SubmittingDivisionId.Value))
            {
                warnings.Add($"{report.Code} / {item.PeriodKey}: check the report's coordinating and final submitting divisions."); skipped++; continue;
            }
            var components = await db.ComponentDefinitions.Where(x => x.DefinitionVersionId == version.Id).OrderBy(x => x.Name).ToListAsync(ct);
            if (components.Any(c => !activeDivisions.ContainsKey(c.ProviderDivisionId) || !activeDivisions.ContainsKey(report.ReceivingDivisionId ?? c.ReceivingDivisionId)))
            {
                warnings.Add($"{report.Code} / {item.PeriodKey}: complete component responsibilities before generating this cycle."); skipped++; continue;
            }
            StageCycle(report, version, (item.PeriodKey, item.PeriodLabel, item.PeriodStart, item.PeriodEnd),
                item.FinalDeadline ?? item.PeriodEnd, components, activeDivisions, assignment, "YearlyCyclesManuallyGenerated");
            componentsCreated += components.Count;
            cyclesCreated++;
        }
        if (cyclesCreated > 0) await db.SaveChangesAsync(ct);
        return new(year, preview.ReportsEvaluated, cyclesCreated, preview.ExistingCycles, skipped, componentsCreated, warnings.Distinct().ToArray());
    }

    public async Task<GenerationResult> GenerateAsync(DateOnly throughLocalDate, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TrackingRules.Dhaka));
        if (throughLocalDate < today || throughLocalDate > today.AddYears(2)) throw new TrackingValidationException("Generate cycles from today through at most two years ahead.");
        var reports = await db.ReportDefinitions.Where(x => x.IsActive).Include(x => x.Versions).ThenInclude(x => x.CycleRuleName).Include(x => x.SubmissionRecipient)
            .Include(x => x.SubmissionDepartments).ThenInclude(x => x.Department).AsSplitQuery().ToListAsync(ct);
        var reportIds = reports.Select(x => x.Id).ToArray();
        var versionIds = reports.SelectMany(x => x.Versions).Select(x => x.Id).ToArray();
        var savedSchedules = await db.ScheduleRules.AsNoTracking().Where(x => versionIds.Contains(x.DefinitionVersionId))
            .OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        var schedules = savedSchedules.GroupBy(x => x.DefinitionVersionId).ToDictionary(x => x.Key, x => x.First());
        var assignments = await db.ResponsibilityAssignments.Where(x => reportIds.Contains(x.ReportDefinitionId) && x.ResponsibilityType == "MainSender" &&
            x.EffectiveFromUtc <= DateTime.UtcNow && (!x.EffectiveToUtc.HasValue || x.EffectiveToUtc >= DateTime.UtcNow)).ToListAsync(ct);
        var activeUsers = await db.Users.Where(x => x.IsActive).ToListAsync(ct);
        var activeDivisions = await db.Divisions.Where(x => x.IsActive).ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var existing = await db.ReportCycles.Where(x => reportIds.Contains(x.ReportDefinitionId)).Select(x => new { x.ReportDefinitionId, x.PeriodKey, x.PeriodStart, x.PeriodEnd }).ToListAsync(ct);
        var existingKeys = existing.Select(x => $"{x.ReportDefinitionId:N}:{x.PeriodKey}").ToHashSet();
        var warnings = new List<string>();
        var cyclesCreated = 0; var componentsCreated = 0;

        foreach (var report in reports)
        {
            var version = report.Versions.Where(x => x.EffectiveFrom <= throughLocalDate && (!x.EffectiveTo.HasValue || x.EffectiveTo >= today))
                .OrderByDescending(x => x.VersionNumber).FirstOrDefault();
            if (version is null || version.Frequency == Frequency.AdHoc) continue;
            var components = await db.ComponentDefinitions.Where(x => x.DefinitionVersionId == version.Id).OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(ct);
            var mainAssignment = ResolveFinalAssignment(report, assignments, activeUsers);
            if (!activeDivisions.ContainsKey(report.OwnerDivisionId) || !report.SubmittingDivisionId.HasValue || !activeDivisions.ContainsKey(report.SubmittingDivisionId.Value))
            { warnings.Add($"{report.Code}: check the coordinating and final submitting divisions in the report definition."); continue; }
            if (components.Any(c => !activeDivisions.ContainsKey(c.ProviderDivisionId) || !activeDivisions.ContainsKey(report.ReceivingDivisionId ?? c.ReceivingDivisionId)))
            { warnings.Add($"{report.Code}: components need active preparing and receiving divisions."); continue; }
            var schedule = version.CycleRuleName?.WeeklySchedule(version.EffectiveFrom);
            var periods = schedule is null ? Periods(version.Frequency, today, throughLocalDate)
                : schedule.Periods(today, LastStart(version, throughLocalDate), includeInProgress: true);
            foreach (var period in periods)
            {
                var key = $"{report.Id:N}:{period.Key}";
                if (existingKeys.Contains(key) || (schedule is not null && existing.Any(x => x.ReportDefinitionId == report.Id &&
                    x.PeriodStart <= period.End && x.PeriodEnd >= period.Start))) continue;
                StageCycle(report, version, period, DeadlineDate(period.End, schedules.GetValueOrDefault(version.Id)),
                    components, activeDivisions, mainAssignment, "CycleAutomaticallyGenerated");
                componentsCreated += components.Count;
                existingKeys.Add(key); cyclesCreated++;
            }
        }
        if (cyclesCreated > 0) await db.SaveChangesAsync(ct);
        return new(reports.Count, cyclesCreated, componentsCreated, warnings);
    }

    private static DateOnly DhakaDate(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(
        utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc), TrackingRules.Dhaka));

    private static void ValidateYear(int year)
    {
        if (year is < 2000 or > 9998) throw new TrackingValidationException("Choose a year between 2000 and 9998.");
    }

    private static ResponsibilityAssignment? ResolveFinalAssignment(ReportDefinition report,
        IEnumerable<ResponsibilityAssignment> assignments, IReadOnlyCollection<AppUser> activeUsers) =>
        assignments.Where(a => a.ReportDefinitionId == report.Id && a.DivisionId == report.SubmittingDivisionId &&
            activeUsers.Any(u => u.Id == a.PrimaryAssigneeId && u.DivisionId == a.DivisionId) &&
            (!a.AlternateAssigneeId.HasValue || activeUsers.Any(u => u.Id == a.AlternateAssigneeId && u.DivisionId == a.DivisionId)))
            .OrderByDescending(a => a.EffectiveFromUtc).ThenBy(a => a.Id).FirstOrDefault();

    private static DateOnly LastStart(DefinitionVersion version, DateOnly through) =>
        version.EffectiveTo is DateOnly effectiveTo && effectiveTo < through ? effectiveTo : through;

    private static IEnumerable<(string Key, string Label, DateOnly Start, DateOnly End)> Periods(Frequency frequency, DateOnly from, DateOnly through)
    {
        var cursor = from;
        while (cursor <= through)
        {
            var period = Period(frequency, cursor);
            yield return period;
            cursor = period.End.AddDays(1);
        }
    }

    private static (string Key, string Label, DateOnly Start, DateOnly End) Period(Frequency frequency, DateOnly date)
    {
        DateOnly start; DateOnly end; string key; string label;
        switch (frequency)
        {
            case Frequency.Daily: start = end = date; key = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); label = date.ToString("dd MMMM yyyy", CultureInfo.InvariantCulture); break;
            case Frequency.Weekly:
                start = date.AddDays(-(int)date.DayOfWeek); end = start.AddDays(6); key = $"{start:yyyy-MM-dd}"; label = $"Week of {start:dd MMM yyyy}"; break;
            case Frequency.Biweekly:
                var anchor = new DateOnly(2026, 1, 4); var block = (date.DayNumber - anchor.DayNumber) / 14; start = anchor.AddDays(block * 14); if (start > date) start = start.AddDays(-14); end = start.AddDays(13); key = $"BW-{start:yyyy-MM-dd}"; label = $"{start:dd MMM} - {end:dd MMM yyyy}"; break;
            case Frequency.Monthly:
                start = new(date.Year, date.Month, 1); end = start.AddMonths(1).AddDays(-1); key = $"{date:yyyy-MM}"; label = date.ToString("MMMM yyyy", CultureInfo.InvariantCulture); break;
            case Frequency.Quarterly:
                var quarter = (date.Month - 1) / 3 + 1; start = new(date.Year, (quarter - 1) * 3 + 1, 1); end = start.AddMonths(3).AddDays(-1); key = $"{date.Year}-Q{quarter}"; label = $"Q{quarter} {date.Year}"; break;
            case Frequency.HalfYearly:
                var half = date.Month <= 6 ? 1 : 2; start = new(date.Year, half == 1 ? 1 : 7, 1); end = start.AddMonths(6).AddDays(-1); key = $"{date.Year}-H{half}"; label = $"H{half} {date.Year}"; break;
            default:
                start = new(date.Year, 1, 1); end = new(date.Year, 12, 31); key = date.Year.ToString(CultureInfo.InvariantCulture); label = date.Year.ToString(CultureInfo.InvariantCulture); break;
        }
        return (key, label, start, end);
    }
}

internal sealed class OperationsAutomationWorker(IServiceScopeFactory scopeFactory, ILogger<OperationsAutomationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var generator = scope.ServiceProvider.GetRequiredService<ICycleGenerationService>();
                await generator.GenerateAsync(DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TrackingRules.Dhaka)).AddDays(60), stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested) { logger.LogError(ex, "Scheduled ReportTracker automation failed."); }
            await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
        }
    }
}

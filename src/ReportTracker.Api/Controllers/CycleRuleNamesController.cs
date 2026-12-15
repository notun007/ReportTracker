using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure.Persistence;
using ReportTracker.Infrastructure.Services;

namespace ReportTracker.Api.Controllers;

[ApiController, Authorize, Route("api/setup/cycle-rule-names")]
public sealed class CycleRuleNamesController(ReportTrackerDbContext db, TrackingAccess access) : ControllerBase
{
    private const string DefaultName = "Regular Rule";
    private static readonly Frequency[] Frequencies =
    [
        Frequency.Daily, Frequency.Weekly, Frequency.Biweekly, Frequency.Monthly,
        Frequency.Quarterly, Frequency.HalfYearly, Frequency.Yearly
    ];

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CycleRuleNameItem>>> List(CancellationToken ct)
    {
        await access.EnsureActiveAsync(ct);
        var canManage = await access.HasAsync(AccessPermissions.Reference, ct);
        if (!canManage && !await access.ConfigurationGrants().AnyAsync(ct)) return Forbid();

        var saved = await db.CycleRuleNames.AsNoTracking()
            .Where(x => canManage || x.Calculation != null).OrderBy(x => x.Name).ToListAsync(ct);
        return Ok(Frequencies.SelectMany(frequency => new[] { new CycleRuleNameItem(null, frequency.ToString(), DefaultName, "Regular", true) }
                .Concat(saved.Where(x => x.Frequency == frequency).Select(ToItem))).ToArray());
    }

    [HttpPost]
    public async Task<ActionResult<CycleRuleNameItem>> Create(CreateCycleRuleNameRequest request, CancellationToken ct)
    {
        await access.RequireAsync(AccessPermissions.Reference, ct);
        if (!Enum.TryParse<Frequency>(request.Frequency, out var frequency) ||
            Enum.GetName(frequency) != request.Frequency || !Frequencies.Contains(frequency))
            throw new TrackingValidationException("Choose a supported reporting frequency.");

        var name = request.Name.Trim();
        if (name.Length == 0) throw new TrackingValidationException("Enter a rule name.");
        var normalizedName = name.ToUpperInvariant();
        if (normalizedName.Length > 100) throw new TrackingValidationException("Use at most 100 characters.");
        if (normalizedName == DefaultName.ToUpperInvariant() ||
            await db.CycleRuleNames.AnyAsync(x => x.Frequency == frequency && x.NormalizedName == normalizedName, ct))
            throw new TrackingConflictException("A rule with this name already exists for the selected frequency.");

        var rule = new CycleRuleName { Frequency = frequency, Name = name, NormalizedName = normalizedName };
        db.CycleRuleNames.Add(rule);
        await db.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, ToItem(rule));
    }

    [HttpPut("{id:guid}/calculation")]
    public async Task<ActionResult<CycleRuleNameItem>> Configure(Guid id, ConfigureCycleRuleNameRequest request, CancellationToken ct)
    {
        await access.RequireAsync(AccessPermissions.Reference, ct);
        var rule = await db.CycleRuleNames.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (rule is null) return NotFound();
        var calculation = CyclePeriodCalculation.Regular;
        DayOfWeek? startWeekday = null;
        int? daysAfterStart = null;
        if (rule.Frequency == Frequency.Weekly)
        {
            startWeekday = ValidateWeeklySettings(request.StartWeekday, request.DaysAfterStart);
            calculation = CyclePeriodCalculation.WeekdayBased;
            daysAfterStart = request.DaysAfterStart;
        }
        else if (request.StartWeekday is not null || request.DaysAfterStart is not null)
            throw new TrackingValidationException("A start weekday and day offset apply only to weekly rules.");

        var updated = await db.CycleRuleNames.Where(x => x.Id == id && x.Calculation == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Calculation, calculation)
                .SetProperty(x => x.StartWeekday, startWeekday)
                .SetProperty(x => x.DaysAfterStart, daysAfterStart), ct);
        if (updated == 0 && !await db.CycleRuleNames.AnyAsync(x => x.Id == id &&
            x.Calculation == calculation && x.StartWeekday == startWeekday && x.DaysAfterStart == daysAfterStart, ct))
            throw new TrackingConflictException("A calculation has already been configured for this rule. Create a new rule for a different calculation.");

        rule.Calculation = calculation;
        rule.StartWeekday = startWeekday;
        rule.DaysAfterStart = daysAfterStart;
        return Ok(ToItem(rule));
    }

    [HttpGet("{id:guid}/preview")]
    public async Task<ActionResult<IReadOnlyList<CycleRulePreviewItem>>> Preview(Guid id, DateOnly month, DateOnly? effectiveFrom, CancellationToken ct, int monthCount = 1, string? startWeekday = null, int? daysAfterStart = null)
    {
        await access.RequireAsync(AccessPermissions.Reference, ct);
        if (month.Year is < 2000 or > 9998)
            throw new TrackingValidationException("Choose a preview month between 2000 and 9998.");
        var rule = await db.CycleRuleNames.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (rule is null) return NotFound();
        var firstOfMonth = new DateOnly(month.Year, month.Month, 1);
        if (monthCount is < 1 or > 12)
            throw new TrackingValidationException("Choose between 1 and 12 preview months.");
        var lastDay = firstOfMonth.AddMonths(monthCount).AddDays(-1);
        if (lastDay.Year > 9998)
            throw new TrackingValidationException("The last preview month must be in 9998 or earlier.");
        var firstEligibleDate = effectiveFrom ?? firstOfMonth;
        if (firstEligibleDate.Year is < 2000 or > 9998)
            throw new TrackingValidationException("Choose an effective date between 2000 and 9998.");
        var schedule = rule.WeeklySchedule(firstEligibleDate);
        if (startWeekday is not null || daysAfterStart.HasValue)
        {
            if (rule.Frequency != Frequency.Weekly || rule.Calculation is not null)
                throw new TrackingValidationException("Draft settings apply only to unconfigured weekly rules.");
            var weekday = ValidateWeeklySettings(startWeekday, daysAfterStart);
            schedule = new WeeklyCycle(firstEligibleDate, weekday, daysAfterStart!.Value);
        }
        if (schedule is null)
            throw new TrackingValidationException("Choose a configured weekly rule or enter its draft settings.");

        return Ok(schedule.Periods(firstOfMonth, lastDay)
            .Select(period => new CycleRulePreviewItem(schedule.Number(period.Start), period.Start, period.End)).ToArray());
    }

    private static DayOfWeek ValidateWeeklySettings(string? startWeekday, int? daysAfterStart)
    {
        if (!Enum.TryParse<DayOfWeek>(startWeekday, out var weekday) || Enum.GetName(weekday) != startWeekday)
            throw new TrackingValidationException("Choose the first cycle's start weekday.");
        if (daysAfterStart is not (>= 0 and <= WeeklyCycle.MaximumDaysAfterStart))
            throw new TrackingValidationException($"Enter days after start between 0 and {WeeklyCycle.MaximumDaysAfterStart}.");
        return weekday;
    }

    private static CycleRuleNameItem ToItem(CycleRuleName rule) =>
        new(rule.Id, rule.Frequency.ToString(), rule.Name, rule.Calculation?.ToString(), false, rule.StartWeekday?.ToString(), rule.DaysAfterStart);
}
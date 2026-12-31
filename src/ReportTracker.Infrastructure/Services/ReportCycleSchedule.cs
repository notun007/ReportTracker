using System.Globalization;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;

namespace ReportTracker.Infrastructure.Services;

public static class ReportCycleSchedule
{
    public static bool UsesScheduledPeriods(Frequency frequency) =>
        frequency is Frequency.Weekly or Frequency.Biweekly or Frequency.Monthly or Frequency.Quarterly or Frequency.HalfYearly or Frequency.Yearly;

    public static DefinitionVersion? VersionAt(IEnumerable<DefinitionVersion> versions, DateOnly start) =>
        versions.Where(x => x.EffectiveFrom <= start && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= start))
            .OrderByDescending(x => x.VersionNumber).FirstOrDefault();

    public static IEnumerable<(string Key, string Label, DateOnly Start, DateOnly End)> ForYear(
        DefinitionVersion version, int year, IReadOnlyList<SchedulePreset> presets)
    {
        if (!UsesScheduledPeriods(version.Frequency)) return [];
        var first = new DateOnly(year, 1, 1);
        var last = new DateOnly(year, 12, 31);
        var lastStart = version.EffectiveTo is DateOnly end && end < last ? end : last;
        var schedule = version.CycleRuleName?.WeeklySchedule(version.EffectiveFrom);
        var periods = schedule is null
            ? PeriodsForYear(version.Frequency, year, presets.FirstOrDefault(x => x.RuleCode == RuleCode(version.Frequency)))
            : schedule.Periods(first, lastStart);
        return periods.Where(x => x.Start >= version.EffectiveFrom && x.Start >= first && x.Start <= lastStart);
    }

    public static DateTime FinalDueUtc(DefinitionVersion version, DateOnly periodEnd, ScheduleRule? schedule) =>
        TimeZoneInfo.ConvertTimeToUtc(DeadlineDate(periodEnd, schedule).ToDateTime(version.DueTime), TrackingRules.Dhaka);

    internal static DateOnly DeadlineDate(DateOnly periodEnd, ScheduleRule? schedule) =>
        schedule?.FixedDay is int fixedDay
            ? new DateOnly(periodEnd.Year, periodEnd.Month, Math.Min(fixedDay, DateTime.DaysInMonth(periodEnd.Year, periodEnd.Month)))
            : periodEnd.AddDays(schedule?.OffsetDays ?? 0);

    internal static string RuleCode(Frequency frequency) => frequency switch
    {
        Frequency.Weekly => "weekly", Frequency.Biweekly => "twice-monthly", Frequency.Monthly => "monthly",
        Frequency.Quarterly => "quarterly", Frequency.HalfYearly => "half-yearly", Frequency.Yearly => "yearly",
        _ => throw new TrackingValidationException("This reporting frequency cannot use yearly bulk generation.")
    };

    internal static IReadOnlyList<(string Key, string Label, DateOnly Start, DateOnly End)> PeriodsForYear(Frequency frequency, int year, SchedulePreset? preset)
    {
        var configured = ReadConfiguredPeriods(preset);
        var periods = new List<(string, string, DateOnly, DateOnly)>();
        if (frequency is Frequency.Weekly or Frequency.Biweekly)
        {
            var count = frequency == Frequency.Weekly ? 4 : 2;
            var defaults = frequency == Frequency.Weekly ? new (int, int?)[] { (1, 7), (8, 15), (16, 21), (22, null) } : [(1, 15), (16, null)];
            for (var month = 1; month <= 12; month++) for (var index = 0; index < count; index++)
            {
                var source = configured?[index]; var start = ResolveDate(year, month, source?.StartDay ?? defaults[index].Item1);
                var end = ResolveDate(year, month, source?.EndDay ?? defaults[index].Item2);
                var suffix = frequency == Frequency.Weekly ? $"W{index + 1}" : $"P{index + 1}";
                periods.Add(($"{year}-{month:00}-{suffix}", $"{start:dd MMM} - {end:dd MMM yyyy}", start, end));
            }
            return periods;
        }
        var monthsPerPeriod = frequency switch { Frequency.Monthly => 1, Frequency.Quarterly => 3, Frequency.HalfYearly => 6, _ => 12 };
        var countPeriods = 12 / monthsPerPeriod;
        for (var index = 0; index < countPeriods; index++)
        {
            var firstMonth = index * monthsPerPeriod + 1; var lastMonth = firstMonth + monthsPerPeriod - 1; var source = configured?[index];
            var startMonth = source?.StartMonth ?? firstMonth; var endMonth = source?.EndMonth ?? lastMonth;
            var start = ResolveDate(year, startMonth, source?.StartDay ?? 1); var end = ResolveDate(year, endMonth, source?.EndDay);
            var key = frequency switch { Frequency.Monthly => $"{year}-{firstMonth:00}", Frequency.Quarterly => $"{year}-Q{index + 1}",
                Frequency.HalfYearly => $"{year}-H{index + 1}", _ => $"{year}" };
            var label = frequency switch { Frequency.Monthly => start.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
                Frequency.Quarterly => $"Q{index + 1} {year}", Frequency.HalfYearly => $"H{index + 1} {year}", _ => year.ToString(CultureInfo.InvariantCulture) };
            periods.Add((key, label, start, end));
        }
        return periods;
    }

    private static DateOnly ResolveDate(int year, int month, int? day) =>
        new(year, month, Math.Min(day ?? DateTime.DaysInMonth(year, month), DateTime.DaysInMonth(year, month)));

    private static WeeklyPresetPeriod[]? ReadConfiguredPeriods(SchedulePreset? preset)
    {
        if (preset?.WeeklyStartDays is null) return null;
        return preset.WeeklyStartDays.Split(',').Zip(preset.PeriodEndDays.Split(','), (start, end) =>
        {
            var (startDay, startMonth) = DecodeDay(start); var (endDay, endMonth) = DecodeDay(end);
            return new WeeklyPresetPeriod(startDay!.Value, endDay, startMonth, endMonth);
        }).ToArray();
    }

    private static (int? Day, int? Month) DecodeDay(string value)
    {
        var parts = value.Split('-');
        return (parts[^1] == "end" ? null : int.Parse(parts[^1], CultureInfo.InvariantCulture),
            parts.Length == 2 ? int.Parse(parts[0], CultureInfo.InvariantCulture) : null);
    }

}

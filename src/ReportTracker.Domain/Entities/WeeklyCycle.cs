using System.Globalization;

namespace ReportTracker.Domain.Entities;

public sealed class WeeklyCycle(DateOnly effectiveFrom, DayOfWeek startWeekday, int daysAfterStart)
{
    public const int MaximumDaysAfterStart = 365;

    public DateOnly FirstStart { get; } =
        effectiveFrom.AddDays((7 + (int)startWeekday - (int)effectiveFrom.DayOfWeek) % 7);

    private int Length => daysAfterStart + 1;

    public bool IsStart(DateOnly date) =>
        date >= FirstStart && (date.DayNumber - FirstStart.DayNumber) % Length == 0;

    public IEnumerable<(string Key, string Label, DateOnly Start, DateOnly End)> Periods(
        DateOnly from, DateOnly through, bool includeInProgress = false)
    {
        var elapsed = Math.Max(0, from.DayNumber - FirstStart.DayNumber);
        var index = includeInProgress ? elapsed / Length : (elapsed + Length - 1) / Length;
        for (var day = FirstStart.DayNumber + index * Length; day <= through.DayNumber; day += Length)
            yield return Period(DateOnly.FromDayNumber(day));
    }

    public int Number(DateOnly start)
    {
        var monthStart = new DateOnly(start.Year, start.Month, 1);
        var earlierStarts = Math.Max(0, monthStart.DayNumber - FirstStart.DayNumber);
        var firstIndexInMonth = (earlierStarts + Length - 1) / Length;
        return (start.DayNumber - FirstStart.DayNumber) / Length - firstIndexInMonth + 1;
    }

    public (string Key, string Label, DateOnly Start, DateOnly End) Period(DateOnly start)
    {
        var end = start.AddDays(daysAfterStart);
        // Keep the keys used for previously saved weekly cycles.
        var prefix = start.DayOfWeek == DayOfWeek.Sunday ? "SW" : "WW";
        return ($"{prefix}-{start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}",
            FormattableString.Invariant($"Cycle {Number(start)} · {start:dd MMM}–{end:dd MMM yyyy}"), start, end);
    }
}

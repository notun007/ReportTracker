using ReportTracker.Domain.Enums;

namespace ReportTracker.Domain.Entities;

public enum CyclePeriodCalculation { Regular = 1, WeekdayBased = 2 }

public sealed class CycleRuleName
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Frequency Frequency { get; set; }
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }
    public CyclePeriodCalculation? Calculation { get; set; }
    public DayOfWeek? StartWeekday { get; set; }
    public int? DaysAfterStart { get; set; }

    public WeeklyCycle? WeeklySchedule(DateOnly effectiveFrom) =>
        StartWeekday is DayOfWeek weekday && DaysAfterStart is int days
            ? new(effectiveFrom, weekday, days) : null;
}
using ReportTracker.Domain.Common;
using ReportTracker.Domain.Enums;

namespace ReportTracker.Domain.Entities;

public sealed class AppRole : Entity
{
    public string Code { get; set; } = "";
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsSystem { get; set; }
}
public sealed class Permission : Entity
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string? GroupName { get; set; }
    public string? Description { get; set; }
    public bool GlobalOnly { get; set; }
}

public sealed class AccessUiRule
{
    public required string Key { get; set; }
    public string? GroupId { get; set; }
    public string? GroupTitle { get; set; }
    public string? GroupIcon { get; set; }
    public string? GroupTone { get; set; }
    public string? Label { get; set; }
    public string? Icon { get; set; }
    public string? AdministrationScreen { get; set; }
    public int DisplayOrder { get; set; }
    public string? PermissionCodes { get; set; }
    public bool AllowAll { get; set; }
    public bool IsEnabled { get; set; } = true;
}
public sealed class UserRole : Entity { public Guid UserId { get; set; } public Guid RoleId { get; set; } public bool IsActive { get; set; } = true; }
public sealed class RolePermission : Entity { public Guid RoleId { get; set; } public Guid PermissionId { get; set; } }

public sealed class ResponsibilityAssignment : Entity
{
    public Guid ReportDefinitionId { get; set; }
    public Guid DivisionId { get; set; }
    public Guid PrimaryAssigneeId { get; set; }
    public Guid? AlternateAssigneeId { get; set; }
    public required string ResponsibilityType { get; set; }
    public DateTime EffectiveFromUtc { get; set; }
    public DateTime? EffectiveToUtc { get; set; }
}

public sealed class ScheduleRule : Entity
{
    public Guid DefinitionVersionId { get; set; }
    public required string PeriodConvention { get; set; }
    public int? FixedDay { get; set; }
    public int? OffsetDays { get; set; }
    public bool UsesBusinessDays { get; set; }
    public bool HolidayAdjustmentAuthorized { get; set; }
}

public sealed class ReportingFrequency
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class SchedulePreset : Entity
{
    public required string RuleCode { get; set; }
    public required string Name { get; set; }
    public int DisplayOrder { get; set; }
    public int Version { get; set; }
    public int MonthsPerPeriod { get; set; }
    public required string PeriodEndDays { get; set; }
    public string? WeeklyStartDays { get; set; }
    public int DeadlineMonthOffset { get; set; }
    public int? FixedDeadlineDay { get; set; }
}

public sealed class StatusAmendment : Entity
{
    public Guid TrackingObligationId { get; set; }
    public Guid? ReplacedSendingEventId { get; set; }
    public required string PreviousStatus { get; set; }
    public required string ReplacementStatus { get; set; }
    public required string Reason { get; set; }
    public Guid ActingUserId { get; set; }
}

public sealed class ExtensionDecision : Entity
{
    public Guid ExtensionRequestId { get; set; }
    public Guid DecidedByUserId { get; set; }
    public ExtensionStatus Decision { get; set; }
    public required string Reason { get; set; }
    public DateTime DecidedAtUtc { get; set; }
}

public sealed class ReminderPolicy : Entity
{
    public required string Name { get; set; }
    public Guid? ReportDefinitionId { get; set; }
    public required string ObligationCategory { get; set; }
    public string LeadDaysCsv { get; set; } = "2,1,0";
    public TimeOnly DispatchTime { get; set; }
    public string TimeZoneId { get; set; } = "Asia/Dhaka";
    public required string ChannelsCsv { get; set; }
    public string RecipientsCsv { get; set; } = "Primary,Alternate";
    public bool DailyOverdueReminders { get; set; } = true;
    public string WorkingDaysCsv { get; set; } = "Sun,Mon,Tue,Wed,Thu";
    public TimeOnly? QuietHoursStart { get; set; }
    public TimeOnly? QuietHoursEnd { get; set; }
    public int EscalationAfterDays { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class NotificationJob : Entity
{
    public Guid TrackingObligationId { get; set; }
    public Guid ReminderPolicyId { get; set; }
    public required string LogicalKey { get; set; }
    public DateOnly LocalDate { get; set; }
    public required string Channel { get; set; }
    public required string Recipient { get; set; }
    public DateTime DueAtUtc { get; set; }
    public string Status { get; set; } = "Pending";
    public int AttemptCount { get; set; }
}

public sealed class NotificationDelivery : Entity
{
    public Guid NotificationJobId { get; set; }
    public DateTime AttemptedAtUtc { get; set; }
    public bool Succeeded { get; set; }
    public string? ProviderReference { get; set; }
    public string? FailureReason { get; set; }
}

public sealed class CalendarLink : Entity
{
    public Guid TrackingObligationId { get; set; }
    public Guid UserId { get; set; }
    public required string Provider { get; set; }
    public required string ExternalEventId { get; set; }
    public DateTime LastSynchronizedAtUtc { get; set; }
}

public sealed class HolidayCalendar : Entity
{
    public required string Name { get; set; }
    public int Year { get; set; }
    public string TimeZoneId { get; set; } = "Asia/Dhaka";
    public ICollection<HolidayDate> Dates { get; set; } = [];
}

public sealed class HolidayDate : Entity
{
    public Guid HolidayCalendarId { get; set; }
    public HolidayCalendar HolidayCalendar { get; set; } = null!;
    public DateOnly Date { get; set; }
    public required string Name { get; set; }
}

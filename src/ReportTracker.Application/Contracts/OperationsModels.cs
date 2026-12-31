using System.ComponentModel.DataAnnotations;
using ReportTracker.Domain.Enums;

namespace ReportTracker.Application.Contracts;

public sealed record EvidenceItem(Guid Id, Guid TrackingObligationId, string OriginalFileName, string ContentType,
    long SizeBytes, string Sha256, string Status, string Purpose, DateTime UploadedAtUtc, string UploadedBy,
    Guid UploadedByUserId = default, bool CanReview = false);
public sealed record ObligationActions(bool CanUploadEvidence, bool CanConfirmReceipt, bool CanReviewEvidence, bool CanAmendStatus,
    bool IsExternalReceipt, bool HasSending, Guid? ReceivingDivisionId, string? ReceivingDivisionName, bool CanAssignReceiver,
    IReadOnlyList<LookupItem> ReceivingDivisions, bool CanManageReceivingOfficers = false,
    ReceiptStatus? ReceiptState = null, ComponentDispatchSummary? LatestDispatch = null);
public sealed record ComponentDispatchSummary(Guid Id, DateTime ActualSentAtUtc, string Channel, string? Reference, bool IsPartial);

public sealed record ReceivingOfficerDirectory(Guid ReportId, Guid DivisionId, string Division,
    IReadOnlyList<LookupItem> Officers, IReadOnlyList<Guid> SelectedOfficerIds, string RowVersion);
public sealed record SetReceivingOfficersRequest(Guid DivisionId, [Required, MaxLength(50)] IReadOnlyList<Guid> OfficerIds,
    [Required] string RowVersion);
public sealed record AssignReceivingDivisionRequest(Guid ReceivingDivisionId);
public sealed record EvidenceDecisionRequest([Required] string Decision, [StringLength(1000)] string? Reason);

public sealed record ReceiptRequest(DateTime ReceivedAtUtc, bool IsDisputed, [StringLength(1000)] string? Reason);
public sealed record ReceiptItem(Guid Id, Guid SendingEventId, DateTime ReceivedAtUtc, bool IsDisputed, string? Reason,
    DateTime RecordedAtUtc, string Actor);

public sealed record CreateExtensionRequest(DateTime RequestedDueAtUtc, [Required, StringLength(1000)] string Reason,
    [StringLength(250)] string? PermissionReference);
public sealed record DecideExtensionRequest([Required] string Decision, [Required, StringLength(1000)] string Reason);
public sealed record ExtensionItem(Guid Id, Guid TrackingObligationId, string Report, string Obligation, string Period,
    DateTime OriginalDueAtUtc, DateTime RequestedDueAtUtc, string Reason, string? PermissionReference,
    string RequestedBy, string Status, DateTime CreatedAtUtc, DateTime? DecidedAtUtc, string? DecisionReason);

public sealed record AmendmentRequest([Required] string ReplacementStatus, [Required, StringLength(1000)] string Reason);

public sealed record SaveReminderPolicyRequest([Required, StringLength(150)] string Name, Guid? ReportDefinitionId,
    [Required, StringLength(60)] string ObligationCategory, [Required, StringLength(100)] string LeadDaysCsv,
    TimeOnly DispatchTime, [Required, StringLength(100)] string ChannelsCsv, [StringLength(100)] string? RecipientsCsv,
    bool DailyOverdueReminders, [StringLength(100)] string? WorkingDaysCsv, TimeOnly? QuietHoursStart,
    TimeOnly? QuietHoursEnd, [Range(0, 365)] int EscalationAfterDays, bool IsActive);
public sealed record ReminderPolicyItem(Guid Id, string Name, Guid? ReportDefinitionId, string Report,
    string ObligationCategory, string LeadDaysCsv, TimeOnly DispatchTime, string ChannelsCsv, string RecipientsCsv,
    bool DailyOverdueReminders, string WorkingDaysCsv, TimeOnly? QuietHoursStart, TimeOnly? QuietHoursEnd,
    int EscalationAfterDays, bool IsActive);
public sealed record NotificationItem(Guid JobId, Guid ObligationId, string Report, string Obligation, string Recipient,
    string Channel, DateTime DueAtUtc, string Status, int AttemptCount, DateTime? AttemptedAtUtc,
    bool? Succeeded, string? ProviderReference, string? FailureReason);

public sealed record CalendarItem(Guid ObligationId, Guid CycleId, string Report, string Obligation, string Period,
    string Type, string Owner, DateTime DueAtUtc, string Timeliness, string SendingStatus, bool HasApprovedExtension);
public sealed record DivisionPerformanceItem(string Division, int Total, int SentOnTime, int SentLate, int Overdue);
public sealed record ManagementAnalyticsDto(int Total, int Submitted, int Overdue, int ReportsAtRisk,
    int PendingExtensions, int FailedNotifications, decimal OnTimeRate, IReadOnlyList<DivisionPerformanceItem> Divisions);
public sealed record GenerationResult(int ReportsEvaluated, int CyclesCreated, int ComponentsCreated, IReadOnlyList<string> Warnings);
public sealed record ComponentDeadlinePlanItem(Guid ComponentId, string ComponentName, DateOnly Deadline);
public sealed record YearlyCyclePlanItem(Guid ReportId, string ReportCode, string ReportName, string Frequency,
    string PeriodKey, string PeriodLabel, DateOnly PeriodStart, DateOnly PeriodEnd, string Status, string? Reason = null,
    DateOnly? FinalDeadline = null, DateOnly? DefaultComponentDeadline = null,
    IReadOnlyList<ComponentDeadlinePlanItem>? ComponentDeadlines = null);
public sealed record YearlyCyclePreviewSchedule(string Frequency, string? CycleRuleName, DateOnly? FirstPeriodStart = null);
public sealed record YearlyCyclePreview(int Year, int ReportsEvaluated, int TotalCycles, int NewCycles, int ExistingCycles,
    int SkippedCycles, IReadOnlyList<YearlyCyclePlanItem> Items, YearlyCyclePreviewSchedule? Schedule = null);
public sealed record GenerateYearlyCyclesRequest(Guid? ReportId, IReadOnlyList<string>? PeriodKeys = null);
public sealed record GenerateCycleResult(Guid CycleId, string PeriodLabel, bool Created);
public sealed record YearlyCycleGenerationResult(int Year, int ReportsEvaluated, int CyclesCreated, int ExistingCycles,
    int SkippedCycles, int ComponentsCreated, IReadOnlyList<string> Warnings);

public sealed record ChangeUserStatusRequest(bool IsActive);
public sealed record ResetPasswordRequest([Required, StringLength(128, MinimumLength = 12)] string NewPassword);

using System.ComponentModel.DataAnnotations;

namespace ReportTracker.Application.Contracts;

public sealed record LoginRequest([Required, EmailAddress, StringLength(254)] string Email, [Required, StringLength(128)] string Password);
public sealed record SetupRequest(
    [Required, StringLength(40)] string DivisionCode, [Required, StringLength(150)] string DivisionName,
    [Required, StringLength(40)] string EmployeeId, [Required, StringLength(150)] string DisplayName,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 12)] string Password, string? SetupKey);
public sealed record SessionUser(Guid Id, string DisplayName, string Email, Guid DivisionId, IReadOnlyList<string> Permissions,
    IReadOnlyList<AccessMenuGroup>? Navigation = null, IReadOnlyList<string>? Capabilities = null);
public sealed record AccessMenuGroup(string Id, string Title, string Icon, string Tone, IReadOnlyList<AccessMenuItem> Items);
public sealed record AccessMenuItem(string Title, string Label, string Icon, string? AdministrationScreen = null);
public sealed record SessionResponse(bool SetupRequired, SessionUser? User);
public sealed record LookupItem(Guid Id, string Name);
public sealed record DivisionItem(Guid Id, string Code, string Name, bool IsActive);
public sealed record ReportTypeItem(int Id, string Name);
public sealed record ReportingFrequencyItem(int Id, string Code, string Name, int DisplayOrder);
public sealed record CreateReportingFrequencyRequest(
    [Required, StringLength(32)] string Code,
    [Required, StringLength(100)] string Name,
    [Range(0, 9999)] int DisplayOrder);
public sealed record UpdateReportingFrequencyRequest(
    [Required, StringLength(100)] string Name,
    [Range(0, 9999)] int DisplayOrder);
public sealed record SchedulePresetRule(string Code, string Name, int DisplayOrder, string ReportingPeriod, string FinalDeadline,
    int MonthsPerPeriod, string PeriodEndDays, int DeadlineMonthOffset, int? FixedDeadlineDay);
public sealed record SchedulePresetItem(Guid Id, string RuleCode, string Name, int Version, int DisplayOrder, string ReportingPeriod, string FinalDeadline,
    IReadOnlyList<WeeklyPresetPeriod>? WeeklyPeriods = null);
public sealed record SchedulePresetDirectory(IReadOnlyList<SchedulePresetRule> Rules, IReadOnlyList<SchedulePresetItem> Saved);
public sealed record SchedulePresetPeriod(DateOnly PeriodStart, DateOnly PeriodEnd, DateOnly FinalDeadline);
public sealed record CycleRuleNameItem(Guid? Id, string Frequency, string Name, string? Calculation, bool IsDefault, string? StartWeekday = null, int? DaysAfterStart = null);
public sealed record CreateCycleRuleNameRequest([Required] string Frequency, [Required, StringLength(100)] string Name);
public sealed record ConfigureCycleRuleNameRequest(string? StartWeekday = null, int? DaysAfterStart = null);
public sealed record CycleRulePreviewItem(int CycleNumber, DateOnly PeriodStart, DateOnly PeriodEnd);
public sealed record WeeklyPresetPeriod(int StartDay, int? EndDay, int? StartMonth = null, int? EndMonth = null);
public sealed record CreateSchedulePresetRequest([Required, StringLength(32)] string RuleCode, IReadOnlyList<WeeklyPresetPeriod>? WeeklyPeriods = null);
public sealed record UserItem(Guid Id, string EmployeeId, string DisplayName, string Email, string? MobileNumber, Guid DivisionId, bool IsActive, IReadOnlyList<string> Roles, string RowVersion = "");
public sealed record CreateUserRequest(
    [Required, StringLength(40)] string EmployeeId, [Required, StringLength(150)] string DisplayName,
    [Required, EmailAddress, StringLength(254)] string Email, [Phone, StringLength(30)] string? MobileNumber, Guid DivisionId,
    [Required, StringLength(128, MinimumLength = 12)] string Password);
public sealed record CreateDivisionRequest([Required, StringLength(40)] string Code, [Required, StringLength(150)] string Name);
public sealed record CreateReportRequest(
    [Required, StringLength(40)] string Code, [Required, StringLength(150)] string Name,
    [StringLength(1000)] string? Description, Guid OwnerDivisionId,
    [StringLength(250)] string? BbRecipient, [StringLength(250)] string? InstructionReference,
    string Frequency, TimeOnly? DueTime = null, int ComponentDeadlineOffsetDays = 1,
    Guid? SubmittingDivisionId = null, Guid? PrimarySubmittingAssigneeId = null, Guid? AlternateSubmittingAssigneeId = null,
    Guid? ReceivingDivisionId = null, [MaxLength(100)] IReadOnlyList<ReportComponentRequest>? Components = null,
    Guid? SubmissionRecipientId = null, [MaxLength(20)] IReadOnlyList<Guid>? SubmissionDepartmentIds = null,
    [Range(1, 2)] int ReportTypeId = 2,
    [Range(0, 365)] int ReportDeadlineOffsetDays = 0, Guid? CycleRuleNameId = null, bool UseSameResponsibleDivision = false);
public sealed record UpdateReportConfigurationRequest(
    [Required] string Frequency, Guid OwnerDivisionId, Guid? ReceivingDivisionId, Guid? SubmittingDivisionId,
    [Required] string RowVersion,
    string? Code = null, string? Name = null, int? ReportTypeId = null, TimeOnly? DueTime = null,
    int? ReportDeadlineOffsetDays = null, int? ComponentDeadlineOffsetDays = null,
    Guid? SubmissionRecipientId = null, IReadOnlyList<Guid>? SubmissionDepartmentIds = null,
    string? InstructionReference = null, string? Description = null, Guid? CycleRuleNameId = null);
public sealed record ReportComponentRequest(
    [Required, StringLength(250)] string Name, [StringLength(1000)] string? Description,
    Guid ProviderDivisionId, Guid? PrimaryAssigneeId, Guid? AlternateAssigneeId,
    [Range(0, 365)] int DeadlineOffsetDays = 1,
    [MaxLength(200)] IReadOnlyList<ComponentContributorItem>? Contributors = null);
public sealed record ComponentContributorItem(Guid UserId, string? Role);
public sealed record SetComponentContributorsRequest([Required, MaxLength(200)] IReadOnlyList<ComponentContributorItem> Contributors);
public sealed record ReportItem(Guid Id, string Code, string Name, Guid OwnerDivisionId, string BbRecipient, string Frequency, int CycleCount,
    int ReportTypeId = 2, string ReportTypeName = "None RIT",
    Guid? SubmittingDivisionId = null, Guid? PrimarySubmittingAssigneeId = null, Guid? AlternateSubmittingAssigneeId = null, Guid? ReceivingDivisionId = null,
    Guid? SubmissionRecipientId = null, IReadOnlyList<Guid>? SubmissionDepartmentIds = null, string? SubmissionDestination = null,
    TimeOnly? DueTime = null, int? ComponentDeadlineOffsetDays = null, string? TimeZoneId = null,
    string? InstructionReference = null, string? Description = null, int ReportDeadlineOffsetDays = 0,
    string RowVersion = "", bool CanEdit = false, ReportDivisionLocks? DivisionLocks = null, Guid? CycleRuleNameId = null,
    DateOnly? EffectiveFrom = null, bool UseSameResponsibleDivision = false, DateTime? CreatedAtUtc = null);
public sealed record ReportDivisionLocks(bool Coordinating, bool Receiving, bool FinalSubmitting);
public sealed record SubmissionRecipientItem(Guid Id, string Name, IReadOnlyList<LookupItem> Departments);
public sealed record CreateSubmissionRecipientRequest([Required, StringLength(250)] string Name);
public sealed record CreateSubmissionDepartmentRequest([Required, StringLength(150)] string Name);
public sealed record CreateSubmissionDepartmentsRequest([Required, MinLength(1), MaxLength(20)] IReadOnlyList<string> Names);
public sealed record SetSubmissionDestinationRequest(Guid SubmissionRecipientId, [Required, MinLength(1), MaxLength(20)] IReadOnlyList<Guid> SubmissionDepartmentIds);
public sealed record ReportResponsibilitiesRequest(Guid CoordinatingDivisionId, Guid SubmittingDivisionId, Guid PrimarySubmittingAssigneeId, Guid? AlternateSubmittingAssigneeId);
public sealed record CreateCycleRequest(
    [Required, StringLength(80)] string PeriodKey, [Required, StringLength(150)] string PeriodLabel,
    DateOnly PeriodStart, DateOnly PeriodEnd,
    [Required, MinLength(1), MaxLength(100)] IReadOnlyList<CreateObligationRequest> Obligations,
    [Range(2000, 9998)] int? ReportingYear = null);
public sealed record ReportingCycleItem(Guid Id, string PeriodKey, string PeriodLabel, DateOnly PeriodStart, DateOnly PeriodEnd,
    IReadOnlyList<CycleObligationItem> Obligations, string CycleRuleName = "Regular Rule", bool IsOpen = false);
public sealed record ManualCycleComponent(string Name, int DeadlineLeadDays);
public sealed record ManualCyclePeriod(string PeriodKey, string PeriodLabel, DateOnly PeriodStart, DateOnly PeriodEnd,
    string Frequency, string CycleRuleName, DateTime FinalDueAtUtc, bool ReceiptRequired, IReadOnlyList<ManualCycleComponent> Components);
public sealed record ManualCyclePeriods(int Year, string? SelectedPeriodKey, IReadOnlyList<ManualCyclePeriod> Periods);
public sealed record CycleObligationItem(string Name, string Type, Guid DivisionId, string DivisionName,
    Guid? PrimaryAssigneeId, string? PrimaryAssigneeName, Guid? AlternateAssigneeId, string? AlternateAssigneeName,
    string Recipient, DateTime DueAtUtc, bool ReceiptRequired, bool EvidenceRequired, Guid? ReceivingDivisionId = null,
    IReadOnlyList<ComponentContributorItem>? Contributors = null);
public sealed record CreateObligationRequest(
    [Required, StringLength(250)] string Name, string Type, Guid DivisionId, Guid? PrimaryAssigneeId,
    Guid? AlternateAssigneeId, [Required, StringLength(4000)] string Recipient, DateTime DueAtUtc,
    bool ReceiptRequired, bool EvidenceRequired, Guid? ReceivingDivisionId = null, Guid? ComponentDefinitionId = null);

public sealed record ComponentItem(
    Guid Id, Guid DefinitionVersionId, string Name, string? Description,
    Guid ProviderDivisionId, Guid? PrimaryAssigneeId, Guid? AlternateAssigneeId, Guid ReceivingDivisionId,
    int DeadlineOffsetDays, IReadOnlyList<ComponentContributorItem>? Contributors = null);

public sealed record SaveComponentRequest(
    [Required, StringLength(250)] string Name,
    [StringLength(1000)] string? Description,
    Guid ProviderDivisionId,
    Guid? PrimaryAssigneeId,
    Guid? AlternateAssigneeId,
    Guid ReceivingDivisionId,
    [Range(0, 365)] int DeadlineOffsetDays = 1, [MaxLength(200)] IReadOnlyList<ComponentContributorItem>? Contributors = null);

namespace ReportTracker.Application.Contracts;

public static class AccessPermissions
{
    public const string Users = "users.manage", Divisions = "divisions.manage", Roles = "roles.manage";
    public const string Reference = "administration.manage", Reports = "reports.manage", Cycles = "cycles.manage";
    public const string Components = "components.manage", Teams = "component.teams.manage", Responsibilities = "responsibilities.manage";
    public const string Monitor = "reports.monitor", EvidenceReview = "evidence.review", Extensions = "extensions.review", Reminders = "reminders.manage";
    public const string Coordinate = "reports.coordinate";
    public const string ComponentRead = "components.read", ComponentSubmit = "components.submit", Receive = "component.receive";
    public const string ReportRead = "reports.read", ReportSubmit = "report.submit", Upload = "evidence.upload";
    public const string LegacyRead = "tracking.read", LegacyRecord = "tracking.record";
    public static readonly string[] Configuration = [Reports, Cycles, Components, Responsibilities, Monitor, Reminders];
}

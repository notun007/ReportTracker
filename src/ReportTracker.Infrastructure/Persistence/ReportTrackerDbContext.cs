using Microsoft.EntityFrameworkCore;
using ReportTracker.Domain.Common;
using ReportTracker.Domain.Entities;
using System.Security.Cryptography;

namespace ReportTracker.Infrastructure.Persistence;

public sealed class ReportTrackerDbContext(DbContextOptions<ReportTrackerDbContext> options) : DbContext(options)
{
    public DbSet<Division> Divisions => Set<Division>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<LocalCredential> LocalCredentials => Set<LocalCredential>();
    public DbSet<Delegation> Delegations => Set<Delegation>();
    public DbSet<ReportDefinition> ReportDefinitions => Set<ReportDefinition>();
    public DbSet<ReportType> ReportTypes => Set<ReportType>();
    public DbSet<SubmissionRecipient> SubmissionRecipients => Set<SubmissionRecipient>();
    public DbSet<SubmissionRecipientDepartment> SubmissionRecipientDepartments => Set<SubmissionRecipientDepartment>();
    public DbSet<ReportSubmissionDepartment> ReportSubmissionDepartments => Set<ReportSubmissionDepartment>();
    public DbSet<DefinitionVersion> DefinitionVersions => Set<DefinitionVersion>();
    public DbSet<ComponentDefinition> ComponentDefinitions => Set<ComponentDefinition>();
    public DbSet<ReportCycle> ReportCycles => Set<ReportCycle>();
    public DbSet<TrackingObligation> TrackingObligations => Set<TrackingObligation>();
    public DbSet<ChannelRequirement> ChannelRequirements => Set<ChannelRequirement>();
    public DbSet<SendingEvent> SendingEvents => Set<SendingEvent>();
    public DbSet<ReceiptConfirmation> ReceiptConfirmations => Set<ReceiptConfirmation>();
    public DbSet<EvidenceDocument> EvidenceDocuments => Set<EvidenceDocument>();
    public DbSet<EvidenceDecision> EvidenceDecisions => Set<EvidenceDecision>();
    public DbSet<CorrectionCase> CorrectionCases => Set<CorrectionCase>();
    public DbSet<ExtensionRequest> ExtensionRequests => Set<ExtensionRequest>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<AppRole> Roles => Set<AppRole>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<AccessUiRule> AccessUiRules => Set<AccessUiRule>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<ResponsibilityAssignment> ResponsibilityAssignments => Set<ResponsibilityAssignment>();
    public DbSet<ScheduleRule> ScheduleRules => Set<ScheduleRule>();
    public DbSet<ReportingFrequency> ReportingFrequencies => Set<ReportingFrequency>();
    public DbSet<SchedulePreset> SchedulePresets => Set<SchedulePreset>();
    public DbSet<CycleRuleName> CycleRuleNames => Set<CycleRuleName>();
    public DbSet<StatusAmendment> StatusAmendments => Set<StatusAmendment>();
    public DbSet<ExtensionDecision> ExtensionDecisions => Set<ExtensionDecision>();
    public DbSet<ReminderPolicy> ReminderPolicies => Set<ReminderPolicy>();
    public DbSet<NotificationJob> NotificationJobs => Set<NotificationJob>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<CalendarLink> CalendarLinks => Set<CalendarLink>();
    public DbSet<HolidayCalendar> HolidayCalendars => Set<HolidayCalendar>();
    public DbSet<HolidayDate> HolidayDates => Set<HolidayDate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(x => typeof(Entity).IsAssignableFrom(x.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.RowVersion))
                .IsConcurrencyToken()
                .ValueGeneratedNever()
                .HasColumnType("RAW(8)");
        }

        modelBuilder.Entity<Division>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<AppUser>().HasIndex(x => x.EmployeeId).IsUnique();
        modelBuilder.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<LocalCredential>().HasIndex(x => x.UserId).IsUnique();
        modelBuilder.Entity<LocalCredential>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReportDefinition>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<ReportType>().Property(x => x.Name).HasMaxLength(50);
        modelBuilder.Entity<ReportType>().HasData(
            new ReportType { Id = 1, Name = "RIT" },
            new ReportType { Id = 2, Name = "None RIT" });
        modelBuilder.Entity<ReportDefinition>().Property(x => x.ReportTypeId).HasDefaultValue(2);
        modelBuilder.Entity<ReportDefinition>().HasOne(x => x.ReportType).WithMany()
            .HasForeignKey(x => x.ReportTypeId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SubmissionRecipient>().Property(x => x.Name).HasMaxLength(250);
        modelBuilder.Entity<SubmissionRecipient>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<SubmissionRecipientDepartment>().Property(x => x.Name).HasMaxLength(150);
        modelBuilder.Entity<SubmissionRecipientDepartment>().HasIndex(x => new { x.SubmissionRecipientId, x.Name }).IsUnique();
        modelBuilder.Entity<SubmissionRecipient>().HasMany(x => x.Departments).WithOne()
            .HasForeignKey(x => x.SubmissionRecipientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReportDefinition>().HasOne(x => x.SubmissionRecipient).WithMany()
            .HasForeignKey(x => x.SubmissionRecipientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReportSubmissionDepartment>().HasKey(x => new { x.ReportDefinitionId, x.DepartmentId });
        modelBuilder.Entity<ReportDefinition>().HasMany(x => x.SubmissionDepartments).WithOne()
            .HasForeignKey(x => x.ReportDefinitionId);
        modelBuilder.Entity<ReportSubmissionDepartment>().HasOne(x => x.Department).WithMany()
            .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DefinitionVersion>().HasIndex(x => new { x.ReportDefinitionId, x.VersionNumber }).IsUnique();
        modelBuilder.Entity<ReportingFrequency>().Property(x => x.Code).HasMaxLength(32);
        modelBuilder.Entity<ReportingFrequency>().Property(x => x.Name).HasMaxLength(100);
        modelBuilder.Entity<ReportingFrequency>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<SchedulePreset>().Property(x => x.RuleCode).HasMaxLength(32);
        modelBuilder.Entity<SchedulePreset>().Property(x => x.Name).HasMaxLength(100);
        modelBuilder.Entity<SchedulePreset>().Property(x => x.PeriodEndDays).HasMaxLength(47);
        modelBuilder.Entity<SchedulePreset>().Property(x => x.WeeklyStartDays).HasMaxLength(35);
        modelBuilder.Entity<SchedulePreset>().HasIndex(x => new { x.RuleCode, x.Version }).IsUnique();
        modelBuilder.Entity<CycleRuleName>().Property(x => x.Name).HasMaxLength(100);
        modelBuilder.Entity<CycleRuleName>().Property(x => x.NormalizedName).HasMaxLength(100);
        modelBuilder.Entity<CycleRuleName>().HasIndex(x => new { x.Frequency, x.NormalizedName }).IsUnique();
        modelBuilder.Entity<DefinitionVersion>().HasOne(x => x.CycleRuleName).WithMany()
            .HasForeignKey(x => x.CycleRuleNameId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CycleRuleName>().HasData(new CycleRuleName
        {
            Id = new Guid("fa04e757-e31b-4673-8cdf-2dfa379045d6"), Frequency = ReportTracker.Domain.Enums.Frequency.Weekly,
            Name = "Sunday Rule", NormalizedName = "SUNDAY RULE", Calculation = CyclePeriodCalculation.WeekdayBased, StartWeekday = DayOfWeek.Sunday, DaysAfterStart = 6
        });
        modelBuilder.Entity<ReportCycle>().HasIndex(x => new { x.ReportDefinitionId, x.PeriodKey }).IsUnique();
        modelBuilder.Entity<ReportCycle>().HasIndex(x => new { x.ReportDefinitionId, x.PeriodStart }).IsUnique();
        modelBuilder.Entity<ReportCycle>().HasIndex(x => new { x.ReportDefinitionId, x.PeriodEnd }).IsUnique();
        modelBuilder.Entity<ChannelRequirement>().HasIndex(x => new { x.TrackingObligationId, x.Channel }).IsUnique();
        modelBuilder.Entity<AppRole>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<AppRole>().Property(x => x.Code).HasMaxLength(64);
        modelBuilder.Entity<AppRole>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Permission>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<AccessUiRule>().HasKey(x => x.Key);
        modelBuilder.Entity<AccessUiRule>().Property(x => x.Key).HasMaxLength(100);
        modelBuilder.Entity<AccessUiRule>().Property(x => x.AdministrationScreen).HasMaxLength(30);
        modelBuilder.Entity<AccessUiRule>().HasData(AccessDefaults.UiRules());
        modelBuilder.Entity<UserRole>().HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
        modelBuilder.Entity<RolePermission>().HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
        modelBuilder.Entity<NotificationJob>().HasIndex(x => x.LogicalKey).IsUnique();
        modelBuilder.Entity<CalendarLink>().HasIndex(x => new { x.TrackingObligationId, x.UserId, x.Provider }).IsUnique();
        modelBuilder.Entity<HolidayCalendar>().HasIndex(x => new { x.Name, x.Year }).IsUnique();
        modelBuilder.Entity<HolidayDate>().HasIndex(x => new { x.HolidayCalendarId, x.Date }).IsUnique();

        modelBuilder.Entity<ReportDefinition>()
            .HasOne<Division>().WithMany().HasForeignKey(x => x.OwnerDivisionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReportDefinition>()
            .HasOne<Division>().WithMany().HasForeignKey(x => x.SubmittingDivisionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReportDefinition>()
            .HasOne<Division>().WithMany().HasForeignKey(x => x.ReceivingDivisionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TrackingObligation>()
            .HasOne<Division>().WithMany().HasForeignKey(x => x.AccountableDivisionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TrackingObligation>()
            .HasOne<Division>().WithMany().HasForeignKey(x => x.ReceivingDivisionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TrackingObligation>()
            .HasOne(x => x.ReportCycle).WithMany(x => x.Obligations).HasForeignKey(x => x.ReportCycleId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TrackingObligation>()
            .HasOne(x => x.ComponentDefinition).WithMany().HasForeignKey(x => x.ComponentDefinitionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SendingEvent>()
            .HasOne(x => x.TrackingObligation).WithMany(x => x.SendingEvents).HasForeignKey(x => x.TrackingObligationId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DefinitionVersion>().Property(x => x.TimeZoneId).HasMaxLength(64);
        modelBuilder.Entity<ReportDefinition>().Property(x => x.Code).HasMaxLength(40);
        modelBuilder.Entity<ReportCycle>().Property(x => x.PeriodKey).HasMaxLength(80);
        modelBuilder.Entity<TrackingObligation>().Property(x => x.Name).HasMaxLength(250);
        modelBuilder.Entity<TrackingObligation>().Property(x => x.IsRequired).HasDefaultValue(true);
        modelBuilder.Entity<SendingEvent>().Property(x => x.TrackingRemarks).HasMaxLength(1000);
        modelBuilder.Entity<CorrectionCase>().Property(x => x.Explanation).HasMaxLength(1000);
        modelBuilder.Entity<AuditEvent>().Property(x => x.DataJson).HasColumnType("NCLOB");

        modelBuilder.ApplyOracleConventions();
        modelBuilder.Entity<CycleRuleName>().ToTable(table => table.HasCheckConstraint("ck_rt_cycle_rule_names_weekday",
            "(\"calculation\" IS NOT NULL AND \"calculation\" = 2 AND \"frequency\" = 2 AND \"start_weekday\" IS NOT NULL AND \"start_weekday\" BETWEEN 0 AND 6 AND \"days_after_start\" IS NOT NULL AND \"days_after_start\" BETWEEN 0 AND 365) OR " +
            "((\"calculation\" IS NULL OR \"calculation\" <> 2) AND \"start_weekday\" IS NULL AND \"days_after_start\" IS NULL)"));
        modelBuilder.Entity<AccessUiRule>().ToTable(table => table.HasCheckConstraint("ck_rt_access_ui_rules_admin_screen",
            "\"administration_screen\" IN ('users', 'access', 'roles', 'divisions', 'recipients', 'departments', 'frequencies', 'schedules')"));
        modelBuilder.Entity<AuditEvent>().ToTable(table =>
            table.HasCheckConstraint("ck_rt_audit_events_data_json", "\"data_json\" IS JSON"));
        modelBuilder.Entity<DefinitionVersion>().ToTable(table =>
            table.HasCheckConstraint("ck_rt_definition_versions_schedule_json", "\"schedule_rule_json\" IS NULL OR \"schedule_rule_json\" IS JSON"));
        modelBuilder.Entity<ComponentDefinition>().ToTable(table =>
        {
            table.HasCheckConstraint("ck_rt_component_definitions_deadline_json", "\"deadline_rule_json\" IS NULL OR \"deadline_rule_json\" IS JSON");
            table.HasCheckConstraint("ck_rt_component_definitions_contributors_json", "\"contributors_json\" IS NULL OR \"contributors_json\" IS JSON");
        });
        modelBuilder.Entity<TrackingObligation>().ToTable(table =>
            table.HasCheckConstraint("ck_rt_tracking_obligations_contributors_json", "\"contributors_json\" IS NULL OR \"contributors_json\" IS JSON"));
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Entity>()
                     .Where(x => x.State is EntityState.Added or EntityState.Modified))
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAtUtc = DateTime.UtcNow;

            entry.Entity.RowVersion = RandomNumberGenerator.GetBytes(8);
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}

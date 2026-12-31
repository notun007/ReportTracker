using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReportTracker.Api.Controllers;
using ReportTracker.Application.Abstractions;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure.Persistence;
using ReportTracker.Infrastructure.Services;

namespace ReportTracker.Tests;

public sealed class ReportingCycleLookupTests
{
    [Fact]
    public async Task Saved_cycles_are_scoped_to_report_and_preserve_historical_assignments_and_effective_deadlines()
    {
        await using var db = CreateDb();
        var (actor, report, other, officer, division) = await Seed(db);
        var old = Cycle(report, "2026-10", new DateOnly(2026, 10, 1));
        var current = Cycle(report, "2026-11", new DateOnly(2026, 11, 1));
        var due = new DateTime(2026, 12, 3, 11, 0, 0, DateTimeKind.Utc);
        current.Obligations.Add(new TrackingObligation { Name = "Final BB task", Type = ObligationType.External,
            AccountableDivisionId = division.Id, PrimaryAssigneeId = officer.Id, Recipient = "BB",
            OriginalDueAtUtc = due.AddDays(-1), EffectiveDueAtUtc = due,
            ReceiptStatus = ReceiptStatus.ReceiptConfirmed, EvidenceStatus = EvidenceStatus.Verified });
        db.AddRange(old, current, Cycle(other, "2026-11", new DateOnly(2026, 11, 1)));
        await db.SaveChangesAsync();

        var response = await Controller(db, actor).Cycles(report.Id, default);

        var rows = Assert.IsType<List<ReportingCycleItem>>(Assert.IsType<OkObjectResult>(response.Result).Value);
        Assert.Equal(new[] { "2026-11", "2026-10" }, rows.Select(x => x.PeriodKey));
        var task = Assert.Single(rows[0].Obligations);
        Assert.Equal(officer.Id, task.PrimaryAssigneeId);
        Assert.Equal("Former officer", task.PrimaryAssigneeName);
        Assert.Equal(division.Name, task.DivisionName);
        Assert.Equal(due, task.DueAtUtc);
        Assert.Equal("BB", task.Type);
        Assert.True(task.ReceiptRequired);
        Assert.True(task.EvidenceRequired);
        Assert.Empty(await db.AuditEvents.ToListAsync());
    }

    [Fact]
    public async Task Saved_cycles_display_the_rule_from_their_own_report_version()
    {
        await using var db = CreateDb();
        var (actor, report, _, _, _) = await Seed(db);
        var sundayRule = new CycleRuleName { Name = "Sunday Rule", NormalizedName = "SUNDAY RULE", Frequency = Frequency.Weekly,
            Calculation = CyclePeriodCalculation.WeekdayBased, StartWeekday = DayOfWeek.Sunday, DaysAfterStart = 6 };
        var regularVersion = new DefinitionVersion { ReportDefinitionId = report.Id, VersionNumber = 1, Frequency = Frequency.Monthly,
            EffectiveFrom = new(2026, 12, 1), EffectiveTo = new(2026, 12, 31) };
        var customVersion = new DefinitionVersion { ReportDefinitionId = report.Id, VersionNumber = 2, Frequency = Frequency.Weekly,
            EffectiveFrom = new(2027, 1, 3), CycleRuleNameId = sundayRule.Id };
        var regular = Cycle(report, "2026-12", new(2026, 12, 1));
        regular.DefinitionVersionId = regularVersion.Id;
        var custom = Cycle(report, "SW-2027-01-03", new(2027, 1, 3));
        custom.PeriodEnd = new(2027, 1, 9);
        custom.DefinitionVersionId = customVersion.Id;
        db.AddRange(sundayRule, regularVersion, customVersion, regular, custom);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var response = await Controller(db, actor).Cycles(report.Id, default);

        var rows = Assert.IsType<List<ReportingCycleItem>>(Assert.IsType<OkObjectResult>(response.Result).Value);
        Assert.Collection(rows,
            row => { Assert.Equal(custom.Id, row.Id); Assert.Equal("Sunday Rule", row.CycleRuleName); },
            row => { Assert.Equal(regular.Id, row.Id); Assert.Equal("Regular Rule", row.CycleRuleName); });
    }

    [Fact]
    public async Task Cycle_permission_can_read_other_reports()
    {
        await using var db = CreateDb();
        var (actor, _, other, _, _) = await Seed(db);
        Assert.IsType<OkObjectResult>((await Controller(db, actor).Cycles(other.Id, default)).Result);
    }

    [Fact]
    public async Task Report_without_cycles_returns_empty_list()
    {
        await using var db = CreateDb();
        var (actor, report, _, _, _) = await Seed(db);
        var response = await Controller(db, actor).Cycles(report.Id, default);
        Assert.Empty(Assert.IsType<List<ReportingCycleItem>>(Assert.IsType<OkObjectResult>(response.Result).Value));
    }

    private static ReportTrackerDbContext CreateDb() => new(new DbContextOptionsBuilder<ReportTrackerDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private static SetupController Controller(ReportTrackerDbContext db, Guid actor) =>
        new(db, new TrackingAccess(db, new Actor(actor)), new PasswordHasher<AppUser>());
    private static ReportCycle Cycle(ReportDefinition report, string key, DateOnly start) => new()
    {
        ReportDefinitionId = report.Id, PeriodKey = key, PeriodLabel = key, PeriodStart = start, PeriodEnd = start.AddMonths(1).AddDays(-1)
    };
    private static async Task<(Guid Actor, ReportDefinition Report, ReportDefinition Other, AppUser Officer, Division Division)> Seed(ReportTrackerDbContext db)
    {
        var division = new Division { Code = "RIT", Name = "Reporting division" };
        var actor = new AppUser { EmployeeId = "COORD", DisplayName = "Coordinator", Email = "coord@example.test", DivisionId = division.Id };
        var officer = new AppUser { EmployeeId = "OLD", DisplayName = "Former officer", Email = "old@example.test", DivisionId = division.Id, IsActive = false };
        var report = new ReportDefinition { Code = "RD-1001", Name = "RIT", OwnerDivisionId = division.Id, BbRecipient = "BB" };
        var other = new ReportDefinition { Code = "OTHER", Name = "Other report", OwnerDivisionId = division.Id, BbRecipient = "BB" };
        var role = new AppRole { Name = "Scoped coordinator" };
        var permission = new Permission { Code = "reports.manage", Name = "Manage reports" };
        db.AddRange(division, actor, officer, report, other, role, permission,
            new UserRole { UserId = actor.Id, RoleId = role.Id},
            new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
        await db.SaveChangesAsync(); await AccessControlSeed.PrepareAsync(db,true); await db.SaveChangesAsync();
        return (actor.Id, report, other, officer, division);
    }
    private sealed record Actor(Guid UserId) : ICurrentUser;
}

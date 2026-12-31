using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ReportTracker.Api.Controllers;
using ReportTracker.Application.Abstractions;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure;
using ReportTracker.Infrastructure.Persistence;
using ReportTracker.Infrastructure.Services;

namespace ReportTracker.Tests;

public sealed class WeeklyCycleTests
{
    [Theory]
    [InlineData(DayOfWeek.Sunday, 2026, 11, 5, 29, 12, 5)]
    [InlineData(DayOfWeek.Sunday, 2026, 12, 4, 27, 1, 2)]
    [InlineData(DayOfWeek.Friday, 2026, 11, 4, 27, 12, 3)]
    [InlineData(DayOfWeek.Friday, 2027, 1, 5, 29, 2, 4)]
    public void Month_owns_every_week_that_starts_in_it(DayOfWeek weekday, int year, int month, int count, int lastDay, int endMonth, int endDay)
    {
        var first = new DateOnly(year, month, 1);
        var schedule = new WeeklyCycle(first, weekday, 6);
        var starts = schedule.Periods(first, first.AddMonths(1).AddDays(-1)).Select(period => period.Start).ToArray();
        Assert.Equal(count, starts.Length);
        Assert.All(starts, date => Assert.Equal(weekday, date.DayOfWeek));
        var last = schedule.Period(starts[^1]);
        Assert.Equal(lastDay, last.Start.Day);
        Assert.Equal(endMonth, last.End.Month);
        Assert.Equal(endDay, last.End.Day);
        Assert.Equal(count, schedule.Number(last.Start));
        Assert.Equal((DayOfWeek)(((int)weekday + 6) % 7), last.End.DayOfWeek);
    }

    [Fact]
    public void Eight_day_sequence_keeps_its_anchor_and_restarts_monthly_numbering()
    {
        var schedule = new WeeklyCycle(new(2026, 11, 27), DayOfWeek.Friday, 7);
        var november = Assert.Single(schedule.Periods(new(2026, 11, 1), new(2026, 11, 30)));
        var december = schedule.Periods(new(2026, 12, 1), new(2026, 12, 31)).ToArray();
        Assert.Equal(new DateOnly(2026, 12, 4), november.End);
        Assert.Equal(new DateOnly(2026, 12, 5), december[0].Start);
        Assert.Equal(1, schedule.Number(december[0].Start));
        Assert.Equal(2, schedule.Number(december[1].Start));
        Assert.Equal(november, Assert.Single(schedule.Periods(new(2026, 12, 2), new(2026, 12, 2), includeInProgress: true)));
        Assert.False(schedule.IsStart(new(2026, 12, 4)));
        Assert.True(schedule.IsStart(december[0].Start));
    }

    [Fact]
    public async Task Preview_returns_monthly_numbering_and_cross_month_dates_in_one_range()
    {
        await using var db = new ReportTrackerDbContext(new DbContextOptionsBuilder<ReportTrackerDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var user = new AppUser { EmployeeId = "ADMIN", DisplayName = "Administrator", Email = "admin@example.test" };
        var role = new AppRole { Name = "System Administrator" };
        var permission = new Permission { Code = "administration.manage", Name = "Manage administration" };
        var rule = new CycleRuleName { Frequency = Frequency.Weekly, Name = "Friday Rule", NormalizedName = "FRIDAY RULE",
            Calculation = CyclePeriodCalculation.WeekdayBased, StartWeekday = DayOfWeek.Friday, DaysAfterStart = 7 };
        db.AddRange(user, role, permission, rule, new UserRole { UserId = user.Id, RoleId = role.Id },
            new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
        await db.SaveChangesAsync();
        var controller = new CycleRuleNamesController(db, new TrackingAccess(db, new Actor(user.Id)));
        var month = new DateOnly(2026, 11, 1);
        var effectiveFrom = new DateOnly(2026, 11, 27);

        var preview = await controller.Preview(rule.Id, month, effectiveFrom, default, monthCount: 3);
        var rows = Assert.IsType<CycleRulePreviewItem[]>(Assert.IsType<OkObjectResult>(preview.Result).Value);
        Assert.Equal(new[] { 1, 4, 4 }, rows.GroupBy(row => row.PeriodStart.Month).Select(group => group.Count()));
        Assert.Equal(new CycleRulePreviewItem(1, new(2026, 11, 27), new(2026, 12, 4)), rows[0]);
        Assert.Equal(new CycleRulePreviewItem(1, new(2026, 12, 5), new(2026, 12, 12)), rows[1]);
        Assert.Equal(new CycleRulePreviewItem(1, new(2027, 1, 6), new(2027, 1, 13)), rows[5]);
        Assert.Equal(new CycleRulePreviewItem(4, new(2027, 1, 30), new(2027, 2, 6)), rows[^1]);

        var draft = new CycleRuleName { Frequency = Frequency.Weekly, Name = "Draft Friday Rule", NormalizedName = "DRAFT FRIDAY RULE" };
        db.CycleRuleNames.Add(draft);
        await db.SaveChangesAsync();
        var draftPreview = await controller.Preview(draft.Id, month, effectiveFrom, default, monthCount: 3,
            startWeekday: "Friday", daysAfterStart: 7);
        Assert.Equal(rows, Assert.IsType<CycleRulePreviewItem[]>(Assert.IsType<OkObjectResult>(draftPreview.Result).Value));
        var stored = await db.CycleRuleNames.AsNoTracking().SingleAsync(x => x.Id == draft.Id);
        Assert.Null(stored.Calculation);
        Assert.Null(stored.StartWeekday);
        Assert.Null(stored.DaysAfterStart);

        var singleMonth = await controller.Preview(rule.Id, month, effectiveFrom, default);
        Assert.Single(Assert.IsType<CycleRulePreviewItem[]>(Assert.IsType<OkObjectResult>(singleMonth.Result).Value));
        await Assert.ThrowsAsync<TrackingValidationException>(() =>
            controller.Preview(rule.Id, month, effectiveFrom, default, monthCount: 13));
    }

    private sealed record Actor(Guid UserId) : ICurrentUser;

    [Fact]
    public async Task Year_end_sunday_rule_first_offers_periods_in_the_following_year()
    {
        await using var provider = CreateGeneratorServices();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>();
        var generator = scope.ServiceProvider.GetRequiredService<ICycleGenerationService>();
        var division = new Division { Code = "D", Name = "Division" };
        var report = new ReportDefinition { Code = "YEAR-END", Name = "Year-end report", BbRecipient = "Recipient",
            OwnerDivisionId = division.Id, SubmittingDivisionId = division.Id };
        var rule = new CycleRuleName { Frequency = Frequency.Weekly, Name = "Sunday Rule", NormalizedName = "SUNDAY RULE",
            Calculation = CyclePeriodCalculation.WeekdayBased, StartWeekday = DayOfWeek.Sunday, DaysAfterStart = 6 };
        report.Versions.Add(new DefinitionVersion { Frequency = Frequency.Weekly, EffectiveFrom = new(2026, 12, 30),
            VersionNumber = 1, CycleRuleNameId = rule.Id, DueTime = new(17, 0) });
        db.AddRange(division, report, rule);
        await db.SaveChangesAsync();
        var firstStart = new DateOnly(2027, 1, 3);

        var empty = await generator.PreviewYearAsync(2026, report.Id, default);
        Assert.Equal(0, empty.TotalCycles);
        Assert.Equal(0, empty.ExistingCycles);
        Assert.Equal(firstStart, empty.Schedule?.FirstPeriodStart);

        var upcoming = await generator.PreviewYearAsync(2027, report.Id, default);
        Assert.Equal(firstStart, upcoming.Items[0].PeriodStart);
        Assert.Equal(new DateOnly(2027, 1, 9), upcoming.Items[0].PeriodEnd);
        Assert.Equal("New", upcoming.Items[0].Status);
        var result = await generator.GenerateYearAsync(2027, report.Id, [upcoming.Items[0].PeriodKey], default);
        Assert.Equal(1, result.CyclesCreated);
        Assert.Equal(firstStart, (await db.ReportCycles.SingleAsync()).PeriodStart);
    }

    [Theory]
    [InlineData(DayOfWeek.Sunday, 6, 8, 2027, 1, 2, "SW-2026-11-08")]
    [InlineData(DayOfWeek.Friday, 6, 6, 2026, 12, 31, "WW-2026-11-06")]
    [InlineData(DayOfWeek.Friday, 7, 6, 2026, 12, 31, "WW-2026-11-06")]
    public async Task Yearly_generation_starts_on_first_eligible_weekday_and_is_idempotent(
        DayOfWeek weekday, int daysAfterStart, int firstDay, int endYear, int endMonth, int endDay, string firstKey)
    {
        await using var provider = CreateGeneratorServices();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>();
        var generator = scope.ServiceProvider.GetRequiredService<ICycleGenerationService>();
        var division = new Division { Code = "D", Name = "Division" };
        var officer = new AppUser { EmployeeId = "1", DisplayName = "Officer", Email = "officer@example.test", DivisionId = division.Id };
        var report = new ReportDefinition { Code = "WEEKLY", Name = "Weekly report", BbRecipient = "Recipient",
            OwnerDivisionId = division.Id, SubmittingDivisionId = division.Id };
        var rule = new CycleRuleName { Frequency = Frequency.Weekly, Name = weekday + " Rule", NormalizedName = weekday.ToString().ToUpperInvariant() + " RULE",
            Calculation = CyclePeriodCalculation.WeekdayBased, StartWeekday = weekday, DaysAfterStart = daysAfterStart };
        report.Versions.Add(new DefinitionVersion { Frequency = Frequency.Monthly, EffectiveFrom = new(2025, 1, 1),
            EffectiveTo = new(2025, 12, 31), VersionNumber = 1, DueTime = new(17, 0) });
        report.Versions.Add(new DefinitionVersion { Frequency = Frequency.Weekly, EffectiveFrom = new(2026, 11, 3),
            VersionNumber = 2, CycleRuleNameId = rule.Id, DueTime = new(17, 0) });
        db.AddRange(division, officer, report, rule, new ResponsibilityAssignment
        {
            ReportDefinitionId = report.Id, DivisionId = division.Id, PrimaryAssigneeId = officer.Id,
            ResponsibilityType = "MainSender", EffectiveFromUtc = DateTime.UtcNow.AddDays(-1)
        });
        await db.SaveChangesAsync();

        var historicalPreview = await generator.PreviewYearAsync(2025, report.Id, default);
        Assert.Equal("Monthly", historicalPreview.Schedule?.Frequency);
        Assert.Equal("Regular Rule", historicalPreview.Schedule?.CycleRuleName);

        var preview = await generator.PreviewYearAsync(2026, report.Id, default);
        Assert.Equal("Weekly", preview.Schedule?.Frequency);
        Assert.Equal(rule.Name, preview.Schedule?.CycleRuleName);
        Assert.Equal(new DateOnly(2026, 11, firstDay), preview.Items[0].PeriodStart);
        Assert.Equal(firstKey, preview.Items[0].PeriodKey);
        Assert.Equal(new DateOnly(endYear, endMonth, endDay), preview.Items[^1].PeriodEnd);
        Assert.Equal(preview.Items.Count, (await generator.GenerateYearAsync(2026, report.Id, null, default)).CyclesCreated);
        Assert.Equal(0, (await generator.GenerateYearAsync(2026, report.Id, null, default)).CyclesCreated);
        Assert.Equal(preview.Items.Count, await db.ReportCycles.CountAsync());
    }

    private static ServiceProvider CreateGeneratorServices()
    {
        var services = new ServiceCollection();
        services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Oracle"] = "User Id=unused;Password=unused;Data Source=unused",
            ["Automation:Enabled"] = "false"
        }).Build());
        services.RemoveAll<DbContextOptions<ReportTrackerDbContext>>();
        services.AddSingleton(new DbContextOptionsBuilder<ReportTrackerDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        return services.BuildServiceProvider();
    }
}

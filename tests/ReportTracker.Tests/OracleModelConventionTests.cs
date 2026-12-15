using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Oracle.EntityFrameworkCore;
using ReportTracker.Application.Abstractions;
using ReportTracker.Domain.Common;
using ReportTracker.Domain.Entities;
using ReportTracker.Infrastructure.Persistence;
using ReportTracker.Infrastructure.Services;

namespace ReportTracker.Tests;

public sealed class OracleModelConventionTests
{
    [Fact]
    public void Model_uses_rt_prefixed_snake_case_identifiers_and_oracle_types()
    {
        var options = new DbContextOptionsBuilder<ReportTrackerDbContext>()
            .UseOracle(
                "User Id=model_test;Password=model_test;Data Source=localhost/model_test",
                oracle => oracle.UseOracleSQLCompatibility(OracleSQLCompatibility.DatabaseVersion19))
            .Options;

        using var db = new ReportTrackerDbContext(options);
        var entityTypes = db.Model.GetEntityTypes().ToArray();

        Assert.Equal(40, entityTypes.Length);
        var cycleRuleName = db.Model.FindEntityType(typeof(CycleRuleName))!;
        Assert.Equal("rt_cycle_rule_names", cycleRuleName.GetTableName());
        Assert.Contains(cycleRuleName.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(property => property.Name).SequenceEqual(new[] { nameof(CycleRuleName.Frequency), nameof(CycleRuleName.NormalizedName) }));
        Assert.Equal("rt_access_ui_rules", db.Model.FindEntityType(typeof(AccessUiRule))!.GetTableName());
        var accessSql = new TrackingAccess(db, new Actor(Guid.NewGuid())).AuthorizedObligations().ToQueryString();
        Assert.Contains("rt_user_roles", accessSql);
        var userRole = db.Model.FindEntityType(typeof(UserRole))!;
        Assert.Null(userRole.FindProperty("DivisionId"));
        Assert.Null(userRole.FindProperty("ReportDefinitionId"));
        Assert.Contains(userRole.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(property => property.Name).SequenceEqual(new[] { nameof(UserRole.UserId), nameof(UserRole.RoleId) }));
        Assert.All(entityTypes, entityType =>
        {
            var tableName = Assert.IsType<string>(entityType.GetTableName());
            Assert.StartsWith("rt_", tableName);
            Assert.Equal(tableName.ToLowerInvariant(), tableName);
            Assert.DoesNotContain(entityType.GetProperties(), property =>
                property.GetColumnName().Any(char.IsUpper));
        });

        var report = db.Model.FindEntityType(typeof(ReportDefinition))!;
        Assert.Equal("rt_report_definitions", report.GetTableName());
        Assert.Equal("owner_division_id", report.FindProperty(nameof(ReportDefinition.OwnerDivisionId))!.GetColumnName());
        Assert.Equal("RAW(16)", report.FindProperty(nameof(ReportDefinition.Id))!.GetColumnType());
        Assert.Equal("NUMBER(1)", report.FindProperty(nameof(ReportDefinition.IsActive))!.GetColumnType());
        Assert.Equal("report_type_id", report.FindProperty(nameof(ReportDefinition.ReportTypeId))!.GetColumnName());
        Assert.Equal("rt_report_types", db.Model.FindEntityType(typeof(ReportType))!.GetTableName());

        var rowVersion = report.FindProperty(nameof(Entity.RowVersion))!;
        Assert.Equal("RAW(8)", rowVersion.GetColumnType());
        Assert.True(rowVersion.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.Never, rowVersion.ValueGenerated);

        var version = db.Model.FindEntityType(typeof(DefinitionVersion))!;
        Assert.Equal("DATE", version.FindProperty(nameof(DefinitionVersion.EffectiveFrom))!.GetColumnType());
        Assert.Equal("INTERVAL DAY(0) TO SECOND(6)", version.FindProperty(nameof(DefinitionVersion.DueTime))!.GetColumnType());

        foreach (var type in new[] { typeof(ComponentDefinition), typeof(TrackingObligation), typeof(ResponsibilityAssignment) })
        {
            var entity = db.Model.FindEntityType(type)!;
            Assert.Equal("primary_assignee_id", entity.FindProperty("PrimaryAssigneeId")!.GetColumnName());
            Assert.Equal("alternate_assignee_id", entity.FindProperty("AlternateAssigneeId")!.GetColumnName());
            Assert.Null(entity.FindProperty("PrimaryOfficerId"));
            Assert.Null(entity.FindProperty("DeputyOfficerId"));
        }
    }

    private sealed record Actor(Guid UserId) : ICurrentUser;
}

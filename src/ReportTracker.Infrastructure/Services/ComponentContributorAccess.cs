using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure.Persistence;

namespace ReportTracker.Infrastructure.Services;

internal static class ComponentContributorAccess
{
    public static IQueryable<TrackingObligation> CurrentTeamTasks(ReportTrackerDbContext db) =>
        db.TrackingObligations.Where(x => x.Type == ObligationType.Internal && x.ComponentDefinitionId.HasValue &&
            x.SendingStatus == SendingStatus.NotSent);

    public static IQueryable<TrackingObligation> AssignedCurrentTasks(ReportTrackerDbContext db, Guid userId, bool includeContributors)
    {
        var contributorDefinitions = db.ComponentDefinitions.Where(x => false);
        if (includeContributors)
        {
            var actor = userId.ToString();
            contributorDefinitions = db.Database.IsOracle()
                ? db.ComponentDefinitions.FromSqlInterpolated($"""
                    SELECT c.* FROM "rt_component_definitions" c
                    WHERE JSON_EXISTS(TO_CLOB(c."contributors_json"),
                        '$[*]?(@.UserId == $actor && (@.Role == "LeadPreparer" || @.Role == "Preparer" || @.Role == "BackupPreparer" || @.Role == "Reviewer"))'
                        PASSING CAST({actor} AS VARCHAR2(36)) AS "actor" FALSE ON ERROR)
                    """)
                : db.ComponentDefinitions.Where(x => HasAssignment(x.ContributorsJson, userId));
        }
        var divisions = db.Users.Where(x => x.Id == userId && x.IsActive).Select(x => x.DivisionId);
        return from task in CurrentTeamTasks(db)
               join component in db.ComponentDefinitions on task.ComponentDefinitionId equals (Guid?)component.Id
               where task.AccountableDivisionId == component.ProviderDivisionId && divisions.Contains(component.ProviderDivisionId) &&
                   db.Divisions.Any(x => x.Id == component.ProviderDivisionId && x.IsActive) &&
                   (component.PrimaryAssigneeId == userId || component.AlternateAssigneeId == userId ||
                    contributorDefinitions.Any(x => x.Id == component.Id))
               select task;
    }

    public static ComponentDefinition? CurrentTeam(TrackingObligation task) =>
        task.Type == ObligationType.Internal && task.SendingStatus == SendingStatus.NotSent &&
        task.ComponentDefinition?.ProviderDivisionId == task.AccountableDivisionId ? task.ComponentDefinition : null;

    public static IQueryable<TrackingObligation> AssignedComponents(ReportTrackerDbContext db, Guid userId)
    {
        if (db.Database.IsOracle())
        {
            // Query the period snapshot, never the current component definition. TO_CLOB handles
            // the existing NCLOB column without truncating contributor lists. Keep the actor bound.
            var actor = userId.ToString();
            return db.TrackingObligations.FromSqlInterpolated($"""
                SELECT o.* FROM "rt_tracking_obligations" o
                WHERE JSON_EXISTS(TO_CLOB(o."contributors_json"),
                    '$[*]?(@.UserId == $actor && (@.Role == "LeadPreparer" || @.Role == "Preparer" || @.Role == "BackupPreparer" || @.Role == "Reviewer"))'
                    PASSING CAST({actor} AS VARCHAR2(36)) AS "actor" FALSE ON ERROR)
                """).Where(x => x.Type == ObligationType.Internal);
        }

        // The in-memory test provider cannot execute Oracle JSON predicates.
        return db.TrackingObligations.Where(x => x.Type == ObligationType.Internal && HasAssignment(x.ContributorsJson, userId));
    }

    private static bool HasAssignment(string? json, Guid userId)
    {
        if (json is null || userId == Guid.Empty) return false;
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.EnumerateArray().Any(x =>
                x.ValueKind == JsonValueKind.Object && x.TryGetProperty("UserId", out var id) &&
                id.ValueKind == JsonValueKind.String && id.GetString() == userId.ToString() &&
                x.TryGetProperty("Role", out var role) && role.ValueKind == JsonValueKind.String &&
                role.GetString() is "LeadPreparer" or "Preparer" or "BackupPreparer" or "Reviewer");
        }
        catch (JsonException)
        {
            // Invalid historical metadata must never create an authorization grant.
            return false;
        }
    }
}

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Infrastructure.Persistence;

namespace ReportTracker.Infrastructure.Services;

public static class ComponentValidation
{
    public static int DeadlineLeadDays(ComponentDefinition component, int fallback)
    {
        if (component.DeadlineRuleJson is null) return fallback;
        try
        {
            using var document = JsonDocument.Parse(component.DeadlineRuleJson);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("offsetDays", out var offset) &&
                offset.ValueKind == JsonValueKind.Number && offset.TryGetInt32(out var days) && days is >= 0 and <= 365
                ? days : fallback;
        }
        catch (JsonException) { return fallback; }
    }

    public static IReadOnlyList<ComponentContributorItem> Contributors(string? json, Guid? primary, Guid? deputy)
    {
        if (json is not null) return JsonSerializer.Deserialize<ComponentContributorItem[]>(json) ?? [];
        var rows = new List<ComponentContributorItem>();
        if (primary.HasValue) rows.Add(new(primary.Value, "LeadPreparer"));
        if (deputy.HasValue && deputy != primary) rows.Add(new(deputy.Value, "BackupPreparer"));
        return rows;
    }

    public static async Task<(Guid? Primary, Guid? Deputy)> ValidateContributorsAsync(
        ReportTrackerDbContext db, Guid divisionId, IReadOnlyList<ComponentContributorItem> contributors, CancellationToken ct,
        bool allowDraft = false)
    {
        if (allowDraft && contributors.Count == 0) return (null, null);
        if (contributors.Count is < 1 or > 200 || contributors.Any(x => x is null ||
            !(x.Role is "LeadPreparer" or "Preparer" or "BackupPreparer" or "Reviewer" || allowDraft && x.Role is null)) ||
            contributors.Select(x => (x.UserId, x.Role)).Distinct().Count() != contributors.Count)
            throw new TrackingValidationException("Choose valid contributor roles and assign each role at most once per team member.");
        var leads = contributors.Where(x => x.Role == "LeadPreparer").ToArray();
        if (leads.Length > 1 || (!allowDraft && leads.Length == 0))
            throw new TrackingValidationException(allowDraft ? "Clear the current Lead Preparer role before assigning a new one." :
                "Choose exactly one Lead Preparer.");
        var members = contributors.GroupBy(x => x.UserId).ToArray();
        if (members.Length > 50) throw new TrackingValidationException("Choose up to 50 team members.");
        var ids = members.Select(member => member.Key).ToArray();
        if (await db.Users.CountAsync(x => ids.Contains(x.Id) && x.DivisionId == divisionId && x.IsActive, ct) != ids.Length)
            throw new TrackingValidationException("All contributors must be active team members of the preparing division.");
        return (leads.SingleOrDefault()?.UserId, null);
    }

    public static IEnumerable<ComponentContributorItem> AssignedContributors(string? json, Guid? primary, Guid? deputy) =>
        Contributors(json, primary, deputy).Where(contributor => contributor.Role is not null);

    public static async Task ValidateAsync(ReportTrackerDbContext db, string name, string? description,
        Guid preparingDivisionId, Guid receivingDivisionId, Guid? primaryAssigneeId, Guid? alternateAssigneeId, int leadDays, CancellationToken ct,
        bool allowUnassigned = false)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 250 || description?.Length > 1000 || leadDays is < 0 or > 365)
            throw new TrackingValidationException("Enter a component name and deadline lead days from 0 to 365.");
        if (!await db.Divisions.AnyAsync(x => x.Id == preparingDivisionId && x.IsActive, ct) ||
            !await db.Divisions.AnyAsync(x => x.Id == receivingDivisionId && x.IsActive, ct))
            throw new TrackingValidationException("Choose active preparing and receiving divisions.");
        if (allowUnassigned && !primaryAssigneeId.HasValue && !alternateAssigneeId.HasValue) return;
        if (!primaryAssigneeId.HasValue || !await db.Users.AnyAsync(x => x.Id == primaryAssigneeId && x.DivisionId == preparingDivisionId && x.IsActive, ct) ||
            (alternateAssigneeId.HasValue && !await db.Users.AnyAsync(x => x.Id == alternateAssigneeId && x.DivisionId == preparingDivisionId && x.IsActive, ct)))
            throw new TrackingValidationException("Component assignees must be active members of the preparing division, with a primary assignee assigned.");
        if (primaryAssigneeId == alternateAssigneeId) throw new TrackingValidationException("Choose a different alternate assignee.");
    }
}

using System.Text.Json;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;

namespace ReportTracker.Infrastructure.Persistence;

// Templates for initial setup and migrations. Runtime access reads the persisted rows.
internal sealed record AccessDefaults(AccessPermission[] Permissions, AccessDefaults.InitialRole[] Roles,
    AccessDefaults.InitialGroup[] Groups, Dictionary<string, string[]> Capabilities)
{
    private const string Resource = "ReportTracker.Infrastructure.Persistence.AccessDefaults.json";

    internal static AccessDefaults Read()
    {
        using var stream = typeof(AccessDefaults).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException("The access setup template is missing.");
        return JsonSerializer.Deserialize<AccessDefaults>(stream, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException("The access setup template is empty.");
    }

    internal static IEnumerable<AccessUiRule> UiRules()
    {
        var defaults = Read();
        var order = 0;
        foreach (var group in defaults.Groups)
        foreach (var item in group.Items)
            yield return new AccessUiRule { Key = item.Target, GroupId = group.Id, GroupTitle = group.Title,
                GroupIcon = group.Icon, GroupTone = group.Tone, Label = item.Target, Icon = item.Icon,
                AdministrationScreen = item.AdministrationScreen,
                DisplayOrder = ++order, PermissionCodes = string.Join(',', item.Permissions), AllowAll = item.Permissions.Length == 0 };

        foreach (var (key, permissions) in defaults.Capabilities)
            yield return new AccessUiRule { Key = key, PermissionCodes = string.Join(',', permissions) };
    }

    public sealed record InitialRole(string Code, string Name, string Description, string[] Permissions,
        bool InstallSeparately = false, bool AssignToOwner = false);
    public sealed record InitialGroup(string Id, string Title, string Icon, string Tone, InitialScreen[] Items);
    public sealed record InitialScreen(string Target, string Icon, string[] Permissions, string? AdministrationScreen = null);
}

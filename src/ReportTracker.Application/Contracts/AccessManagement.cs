using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ReportTracker.Application.Contracts;

public sealed record AccessPermission(string Code, string Name, string Group, string Description, bool GlobalOnly = false);
public sealed record AccessRole(Guid Id, string Code, string Name, string? Description, bool IsActive, bool IsSystem,
    IReadOnlyList<string> Permissions, string RowVersion);
public sealed record AccessCatalogDirectory(IReadOnlyList<AccessRole> Roles, IReadOnlyList<AccessPermission> Permissions);
public sealed record UserRoleAssignment(Guid RoleId, string Code, string Name, bool IsRoleActive);
public sealed record UserAccessDirectory(Guid UserId, string User, string RowVersion,
    IReadOnlyList<UserRoleAssignment> Assignments, IReadOnlyList<UserPermission> EffectivePermissions);
public sealed record UserPermission(string Code, IReadOnlyList<string> Sources);
public sealed record UserRoleMappingDirectory(Guid UserId, string User, string RowVersion,
    IReadOnlyList<Guid> RoleIds, IReadOnlyList<AccessRole> Roles);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SaveUserRoleMappingRequest([Required, MaxLength(50)] IReadOnlyList<Guid> RoleIds, [Required] string RowVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateAccessRoleRequest([Required, StringLength(64)] string Code, [Required, StringLength(100)] string Name,
    [StringLength(500)] string? Description, [Required, MaxLength(40)] IReadOnlyList<string> Permissions);
public sealed record UpdateAccessRoleRequest([Required, StringLength(100)] string Name, [StringLength(500)] string? Description,
    bool IsActive, [Required, MaxLength(40)] IReadOnlyList<string> Permissions, [Required] string RowVersion);
public sealed record UpdateAccessUserRequest([Required, StringLength(150)] string DisplayName,
    [Required, EmailAddress, StringLength(254)] string Email, [Phone, StringLength(30)] string? MobileNumber,
    Guid DivisionId, [Required] string RowVersion);

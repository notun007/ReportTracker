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
public sealed class AccessManagementTests
{
    [Fact]
    public async Task Role_permission_alone_does_not_expose_unassigned_components_and_revocation_is_immediate()
    {
        await using var f=await Fixture.Create(); var access=new TrackingAccess(f.Db,new Actor(f.Member.Id));
        var grant=new UserRole {UserId=f.Member.Id,RoleId=f.Roles["REPORT_PREPARER"].Id};f.Db.Add(grant);await f.Db.SaveChangesAsync();
        Assert.Empty(await access.AuthorizedObligations().ToListAsync());
        f.Task.PrimaryAssigneeId=f.Member.Id;await f.Db.SaveChangesAsync();
        Assert.Single(await access.AuthorizedObligations().ToListAsync());Assert.Single(await access.AuthorizedObligations(true).ToListAsync());
        grant.IsActive=false;await f.Db.SaveChangesAsync();Assert.Empty(await access.AuthorizedObligations().ToListAsync());
        grant.IsActive=true;f.Roles["REPORT_PREPARER"].IsActive=false;await f.Db.SaveChangesAsync();Assert.Empty(await access.AuthorizedObligations().ToListAsync());
        f.Roles["REPORT_PREPARER"].IsActive=true;f.Member.IsActive=false;await f.Db.SaveChangesAsync();Assert.Empty(await access.AuthorizedObligations().ToListAsync());
    }
    [Fact]
    public async Task Access_replacement_retains_revoked_history_and_rejects_stale_edits()
    {
        await using var f=await Fixture.Create();var role=f.Roles["REPORT_PREPARER"].Id;
        var token=Convert.ToBase64String(f.Member.RowVersion);
        await f.Controller.SaveUserAccess(f.Member.Id,new([role],token),default);
        await Assert.ThrowsAsync<TrackingConflictException>(()=>f.Controller.SaveUserAccess(f.Member.Id,new([],token),default));
        await f.Controller.SaveUserAccess(f.Member.Id,new([],Convert.ToBase64String(f.Member.RowVersion)),default);
        var historic=Assert.Single(await f.Db.UserRoles.Where(x=>x.UserId==f.Member.Id).ToListAsync());Assert.False(historic.IsActive);
        await f.Controller.SaveUserAccess(f.Member.Id,new([role],Convert.ToBase64String(f.Member.RowVersion)),default);
        Assert.Equal(historic.Id,Assert.Single(await f.Db.UserRoles.Where(x=>x.UserId==f.Member.Id).ToListAsync()).Id);Assert.True(historic.IsActive);
        Assert.Equal(3,await f.Db.AuditEvents.CountAsync(x=>x.Action=="UserAccessChanged"));
    }
    [Fact]
    public async Task Last_access_administrator_cannot_remove_their_access_or_permission()
    {
        await using var f=await Fixture.Create();
        await Assert.ThrowsAsync<TrackingConflictException>(()=>f.Controller.SaveUserAccess(f.Admin.Id,new([],Convert.ToBase64String(f.Admin.RowVersion)),default));
        var role=f.Roles["SYS_ADMIN"];
        await Assert.ThrowsAsync<TrackingConflictException>(()=>f.Controller.UpdateRole(role.Id,new(role.Name,null,true,[AccessPermissions.Users],Convert.ToBase64String(role.RowVersion)),default));
        await Assert.ThrowsAsync<TrackingConflictException>(()=>f.Service.EnsureAdministratorRemainsAsync(default,deactivatedUserId:f.Admin.Id));
        Assert.Empty(f.Db.AuditEvents);
    }
    [Fact]
    public async Task Effective_permission_sources_are_combined()
    {
        await using var f=await Fixture.Create();
        await f.Controller.CreateRole(new("CUSTOM_PREP","Extra preparer",null,[AccessPermissions.ComponentRead]),default);
        var custom=await f.Db.Roles.SingleAsync(x=>x.Code=="CUSTOM_PREP");
        await f.Controller.SaveUserAccess(f.Member.Id,new([f.Roles["REPORT_PREPARER"].Id, custom.Id], Convert.ToBase64String(f.Member.RowVersion)), default);
        var view = Assert.IsType<UserAccessDirectory>(Assert.IsType<OkObjectResult>((await f.Controller.UserAccess(f.Member.Id, default)).Result).Value);
        Assert.Equal(2, view.EffectivePermissions.Single(x => x.Code == AccessPermissions.ComponentRead).Sources.Count);
    }
    [Fact]
    public async Task User_management_permission_cannot_grant_roles_and_system_admin_has_no_business_access()
    {
        await using var f=await Fixture.Create();
        Assert.False(await f.Access.HasAsync(AccessPermissions.Reports, default));
        await f.Controller.CreateRole(new("USER_MANAGER","User manager",null,[AccessPermissions.Users]),default);
        var role=await f.Db.Roles.SingleAsync(x=>x.Code=="USER_MANAGER");f.Db.UserRoles.Add(new(){UserId=f.Member.Id,RoleId=role.Id});await f.Db.SaveChangesAsync();
        var limited=new AccessManagementController(f.Db,new TrackingAccess(f.Db,new Actor(f.Member.Id)));
        Assert.IsType<OkObjectResult>((await limited.Catalog(default)).Result);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>limited.CreateRole(new("ESCALATED","Escalated",null,[AccessPermissions.Roles]),default));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>limited.SaveUserAccess(f.Member.Id,new([],Convert.ToBase64String(f.Member.RowVersion)),default));
    }
    [Fact]
    public async Task Unknown_permissions_are_rejected()
    {
        await using var f = await Fixture.Create();
        await Assert.ThrowsAsync<TrackingValidationException>(() => f.Service.ValidatePermissionsAsync(["everything.manage"], default));
    }

    [Fact]
    public async Task Migration_preserves_old_role_ids_and_workflow_assignments()
    {
        await using var f=await Fixture.Create();
        var legacy=new AppRole{Name="Report Coordinator"};var grant=new UserRole{UserId=f.Member.Id,RoleId=legacy.Id};
        f.Db.Roles.Remove(f.Roles["REPORT_ADMIN"]);f.Db.AddRange(legacy,grant,new RolePermission{RoleId=legacy.Id,PermissionId=(await f.Db.Permissions.SingleAsync(x=>x.Code==AccessPermissions.Reports)).Id});f.Task.PrimaryAssigneeId=f.Member.Id;
        await f.Db.SaveChangesAsync();var version=f.Task.RowVersion.ToArray();
        await AccessControlSeed.PrepareAsync(f.Db,true);await f.Db.SaveChangesAsync();
        Assert.Equal(legacy.Id,(await f.Db.Roles.SingleAsync(x=>x.Code=="REPORT_ADMIN")).Id);Assert.Equal("Reporting Administrator",legacy.Name);
        Assert.True(grant.IsActive);Assert.Equal(version,f.Task.RowVersion);
        var access=new TrackingAccess(f.Db,new Actor(f.Member.Id));Assert.True(await access.HasAsync(AccessPermissions.Cycles, default));
        Assert.Contains(await f.Db.UserRoles.ToListAsync(), x => x.UserId == f.Member.Id && x.RoleId == f.Roles["REPORT_PREPARER"].Id);
    }
    [Fact]
    public async Task Granular_cycle_role_can_load_configuration_reference_data_without_report_edit_permission()
    {
        await using var f=await Fixture.Create();
        await f.Controller.CreateRole(new("CYCLE_MANAGER","Cycle manager",null,[AccessPermissions.Cycles]),default);
        var role=await f.Db.Roles.SingleAsync(x=>x.Code=="CYCLE_MANAGER");
        f.Db.UserRoles.Add(new(){UserId=f.Member.Id,RoleId=role.Id});await f.Db.SaveChangesAsync();
        var access=new TrackingAccess(f.Db,new Actor(f.Member.Id));
        Assert.False(await access.HasAsync(AccessPermissions.Reports, default));
        Assert.IsType<OkObjectResult>((await new ReportingFrequenciesController(f.Db,access).List(default)).Result);
        Assert.IsType<OkObjectResult>((await new SubmissionRecipientsController(f.Db,access).List(default)).Result);
    }
    [Fact]
    public async Task Report_reminder_access_excludes_global_policy_without_reference_permission()
    {
        await using var f=await Fixture.Create();
        var other=new ReportDefinition{Code="OTHER",Name="Other report",OwnerDivisionId=f.Division.Id,BbRecipient="BB"};
        f.Db.AddRange(other,new ReminderPolicy{Name="Visible",ReportDefinitionId=f.Report.Id,ObligationCategory="All",ChannelsCsv="Email"},new ReminderPolicy{Name="Hidden",ReportDefinitionId=other.Id,ObligationCategory="All",ChannelsCsv="Email"},new ReminderPolicy{Name="Global",ObligationCategory="All",ChannelsCsv="Email"});
        f.Db.UserRoles.Add(new(){UserId=f.Member.Id,RoleId=f.Roles["REPORT_ADMIN"].Id});await f.Db.SaveChangesAsync();
        var controller=new RemindersController(f.Db,new TrackingAccess(f.Db,new Actor(f.Member.Id)),null!);
        var rows=Assert.IsAssignableFrom<IEnumerable<ReminderPolicyItem>>(Assert.IsType<OkObjectResult>((await controller.Policies(default)).Result).Value);
        Assert.Equal(new[] { "Hidden", "Visible" }, rows.Select(row => row.Name));
    }
    [Fact]
    public async Task Permission_only_role_changes_advance_the_concurrency_token()
    {
        await using var f=await Fixture.Create();var role=f.Roles["REPORT_PREPARER"];var token=Convert.ToBase64String(role.RowVersion);
        var request=new UpdateAccessRoleRequest(role.Name,role.Description,true,[AccessPermissions.ComponentRead],token);
        await f.Controller.UpdateRole(role.Id,request,default);
        Assert.NotEqual(token,Convert.ToBase64String(role.RowVersion));
        await Assert.ThrowsAsync<TrackingConflictException>(()=>f.Controller.UpdateRole(role.Id,request,default));
    }
    [Fact]
    public async Task Checklist_returns_role_ids_and_reuses_existing_assignments()
    {
        await using var f=await Fixture.Create();var preparer=f.Roles["REPORT_PREPARER"].Id;
        var original=new UserRole{UserId=f.Member.Id,RoleId=preparer};f.Db.Add(original);await f.Db.SaveChangesAsync();
        var receiver=f.Roles["COMPONENT_RECEIVER"].Id;
        await f.Controller.SaveUserRoles(f.Member.Id,new([preparer,receiver],Convert.ToBase64String(f.Member.RowVersion)),default);
        Assert.True(original.IsActive);
        Assert.Single(await f.Db.UserRoles.Where(x => x.UserId == f.Member.Id && x.RoleId == receiver).ToListAsync());
        var result=Assert.IsType<UserRoleMappingDirectory>(Assert.IsType<OkObjectResult>((await f.Controller.UserRoles(f.Member.Id,default)).Result).Value);
        Assert.Equal(2,result.RoleIds.Count);var json=System.Text.Json.JsonSerializer.Serialize(result);
        Assert.DoesNotContain("\"Scope\"",json);Assert.DoesNotContain("DivisionId",json);Assert.DoesNotContain("ReportDefinitionId",json);
        await f.Controller.SaveUserRoles(f.Member.Id,new([receiver],result.RowVersion),default);Assert.False(original.IsActive);
    }
    [Fact]
    public async Task Checklist_rejects_stale_edits_and_preserves_history_on_reassignment()
    {
        await using var f=await Fixture.Create();var role=f.Roles["REPORT_PREPARER"].Id;var token=Convert.ToBase64String(f.Member.RowVersion);
        await f.Controller.SaveUserRoles(f.Member.Id,new([role],token),default);
        await Assert.ThrowsAsync<TrackingConflictException>(()=>f.Controller.SaveUserRoles(f.Member.Id,new([],token),default));
        var grant=await f.Db.UserRoles.SingleAsync(x=>x.UserId==f.Member.Id);
        await f.Controller.SaveUserRoles(f.Member.Id,new([],Convert.ToBase64String(f.Member.RowVersion)),default);Assert.False(grant.IsActive);
        await f.Controller.SaveUserRoles(f.Member.Id,new([role],Convert.ToBase64String(f.Member.RowVersion)),default);Assert.True(grant.IsActive);Assert.Single(await f.Db.UserRoles.Where(x=>x.UserId==f.Member.Id).ToListAsync());
        Assert.Equal(3,await f.Db.AuditEvents.CountAsync(x=>x.Action=="UserAccessChanged"));
    }
    [Fact]
    public async Task Checklist_cannot_remove_the_last_administrator_or_be_used_by_an_unauthorized_user()
    {
        await using var f=await Fixture.Create();
        await Assert.ThrowsAsync<TrackingConflictException>(()=>f.Controller.SaveUserRoles(f.Admin.Id,new([],Convert.ToBase64String(f.Admin.RowVersion)),default));
        var limited=new AccessManagementController(f.Db,new TrackingAccess(f.Db,new Actor(f.Member.Id)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>limited.UserRoles(f.Admin.Id,default));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>limited.SaveUserRoles(f.Member.Id,new([f.Roles["SYS_ADMIN"].Id],Convert.ToBase64String(f.Member.RowVersion)),default));
        Assert.Empty(f.Db.AuditEvents);
    }
    [Fact]
    public async Task Checklist_does_not_expose_unassigned_components_and_noop_does_not_rewrite_bindings()
    {
        await using var f=await Fixture.Create();var id=f.Roles["REPORT_PREPARER"].Id;
        await f.Controller.SaveUserRoles(f.Member.Id,new([id],Convert.ToBase64String(f.Member.RowVersion)),default);
        var access=new TrackingAccess(f.Db,new Actor(f.Member.Id));Assert.Empty(await access.AuthorizedObligations().ToListAsync());
        var token=f.Member.RowVersion.ToArray();await f.Controller.SaveUserRoles(f.Member.Id,new([id],Convert.ToBase64String(token)),default);Assert.Equal(token,f.Member.RowVersion);Assert.Single(f.Db.AuditEvents);
        f.Task.PrimaryAssigneeId=f.Member.Id;await f.Db.SaveChangesAsync();Assert.Single(await access.AuthorizedObligations().ToListAsync());
    }
    [Theory]
    [InlineData("unknown")][InlineData("duplicate")][InlineData("inactive")][InlineData("empty-id")]
    public async Task Checklist_rejects_invalid_new_role_selections(string scenario)
    {
        await using var f=await Fixture.Create();var role=f.Roles["REPORT_PREPARER"];if(scenario=="inactive"){role.IsActive=false;await f.Db.SaveChangesAsync();}
        Guid[] selected=scenario=="unknown"?[Guid.NewGuid()]:scenario=="duplicate"?[role.Id,role.Id]:scenario=="empty-id"?[Guid.Empty]:[role.Id];
        await Assert.ThrowsAsync<TrackingValidationException>(()=>f.Controller.SaveUserRoles(f.Member.Id,new(selected,Convert.ToBase64String(f.Member.RowVersion)),default));Assert.Empty(f.Db.AuditEvents);
    }
    [Fact]
    public async Task Operational_role_applies_to_assigned_work()
    {
        await using var f=await Fixture.Create();f.Db.UserRoles.Add(new(){UserId=f.Member.Id,RoleId=f.Roles["REPORT_PREPARER"].Id});await f.Db.SaveChangesAsync();
        var access=new TrackingAccess(f.Db,new Actor(f.Member.Id));Assert.Empty(await access.AuthorizedObligations().ToListAsync());
        f.Task.PrimaryAssigneeId=f.Member.Id;await f.Db.SaveChangesAsync();Assert.Single(await access.AuthorizedObligations().ToListAsync());Assert.Single(await access.AuthorizedObligations(true).ToListAsync());Assert.True(await access.HasAsync(AccessPermissions.Upload, default));
    }
    [Fact]
    public async Task Report_coordinator_can_monitor_and_manage_teams_but_cannot_manage_cycles_or_submit()
    {
        await using var f = await Fixture.Create();
        var role = await f.Db.Roles.SingleAsync(x => x.Code == "REPORT_COORDINATOR");
        Assert.False(await AccessControlSeed.EnsureCoordinatorAsync(f.Db, default));
        Assert.Empty(await f.Db.UserRoles.Where(x => x.RoleId == role.Id).ToListAsync());

        var version = new DefinitionVersion { ReportDefinitionId = f.Report.Id, VersionNumber = 1 };
        var component = new ComponentDefinition { DefinitionVersionId = version.Id, Name = "Component", ProviderDivisionId = f.Division.Id, ReceivingDivisionId = f.Division.Id };
        f.Db.AddRange(version, component);
        await f.Db.SaveChangesAsync();
        await f.Controller.SaveUserRoles(f.Member.Id, new([role.Id], Convert.ToBase64String(f.Member.RowVersion)), default);

        var access = new TrackingAccess(f.Db, new Actor(f.Member.Id));
        Assert.Single(await access.AuthorizedObligations().ToListAsync());
        Assert.Single(await access.ManageableComponentTeams().ToListAsync());
        Assert.Empty(await access.AuthorizedObligations(true).ToListAsync());
        Assert.Empty(await access.AuthorizedReceiptObligations().ToListAsync());
        foreach (var permission in new[] { AccessPermissions.Cycles, AccessPermissions.Components, AccessPermissions.Responsibilities,
                     AccessPermissions.Extensions, AccessPermissions.ReportSubmit, AccessPermissions.Reference })
            Assert.False(await access.HasAsync(permission, default));

        var setup = new SetupController(f.Db, access, new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>());
        Assert.IsType<OkObjectResult>(await setup.CoordinatorProfile(f.Report.Id, default));
        Assert.IsType<OkObjectResult>((await setup.Cycles(f.Report.Id, default)).Result);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => setup.CreateCycle(f.Report.Id, default!, default));

        var outside = new Division { Code = "OUT", Name = "Outside division" };
        var outsideReport = new ReportDefinition { Code = "OUT", Name = "Outside report", OwnerDivisionId = outside.Id, BbRecipient = "BB" };
        var restricted = new ReportDefinition { Code = "NAMED", Name = "Named report", OwnerDivisionId = f.Division.Id, BbRecipient = "BB" };
        var named = new AppUser { EmployeeId = "COORD2", DisplayName = "Named coordinator", Email = "coord2@example.test", DivisionId = f.Division.Id };
        var assignment = new ResponsibilityAssignment { ReportDefinitionId = restricted.Id, DivisionId = f.Division.Id,
            PrimaryAssigneeId = named.Id, ResponsibilityType = TrackingAccess.ReportCoordinatorResponsibility,
            EffectiveFromUtc = DateTime.UtcNow.AddMinutes(-1) };
        f.Db.AddRange(outside, outsideReport, restricted, named, assignment);
        await f.Db.SaveChangesAsync();
        Assert.Equal(f.Report.Id, Assert.Single(await access.CoordinatedReportIds().ToListAsync()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => setup.Cycles(restricted.Id, default));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new ComponentsController(f.Db, access).Get(outsideReport.Id, default));
        assignment.AlternateAssigneeId = f.Member.Id;
        await f.Db.SaveChangesAsync();
        Assert.Contains(restricted.Id, await access.CoordinatedReportIds().ToListAsync());
        Assert.DoesNotContain(outsideReport.Id, await access.CoordinatedReportIds().ToListAsync());
    }

    [Fact]
    public async Task Database_rules_control_session_navigation()
    {
        await using var f = await Fixture.Create();
        await f.Controller.CreateRole(new("CUSTOM_PREP", "Custom preparer", null, [AccessPermissions.ComponentRead]), default);
        var role = await f.Db.Roles.SingleAsync(x => x.Code == "CUSTOM_PREP");
        var otherReport = new ReportDefinition { Code = "OTHER", Name = "Other report", OwnerDivisionId = f.Division.Id, BbRecipient = "BB" };
        var otherTask = new TrackingObligation { ReportCycle = new ReportCycle { ReportDefinition = otherReport, PeriodKey = "2026-12", PeriodLabel = "December" },
            Name = "Other component", Recipient = "BB", AccountableDivisionId = f.Division.Id, Type = ObligationType.Internal };
        var menu = new AccessUiRule { Key = "Custom directory", GroupId = "directory", Label = "Assigned work",
            AdministrationScreen = "users", PermissionCodes = AccessPermissions.ComponentRead };
        var control = new AccessUiRule { Key = "submit", PermissionCodes = AccessPermissions.ComponentSubmit };
        f.Task.PrimaryAssigneeId = f.Member.Id;
        f.Db.AddRange(otherTask, menu, control);
        await f.Db.SaveChangesAsync();

        await f.Controller.SaveUserRoles(f.Member.Id, new([role.Id], Convert.ToBase64String(f.Member.RowVersion)), default);
        var access = new TrackingAccess(f.Db, new Actor(f.Member.Id));
        var session = await access.SessionUserAsync(f.Member, default);
        var item = Assert.Single(Assert.Single(session.Navigation!).Items);
        Assert.Equal("Assigned work", item.Label);
        Assert.Equal("users", item.AdministrationScreen);
        Assert.Empty(session.Capabilities!);
        Assert.Equal(f.Task.Id, Assert.Single(await access.AuthorizedObligations().ToListAsync()).Id);

        menu.AdministrationScreen = "roles";
        await f.Db.SaveChangesAsync();
        session = await access.SessionUserAsync(f.Member, default);
        Assert.Equal("roles", Assert.Single(Assert.Single(session.Navigation!).Items).AdministrationScreen);

        menu.IsEnabled = false;
        control.PermissionCodes = AccessPermissions.ComponentRead;
        await f.Db.SaveChangesAsync();
        session = await access.SessionUserAsync(f.Member, default);
        Assert.Empty(session.Navigation!);
        Assert.Contains("submit", session.Capabilities!);
        Assert.False(await access.HasAsync(AccessPermissions.ComponentSubmit, default));
    }

    private sealed record Actor(Guid UserId):ICurrentUser;
    private sealed class Fixture:IAsyncDisposable
    {
        public ReportTrackerDbContext Db {get;}=new(new DbContextOptionsBuilder<ReportTrackerDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        public Division Division=new(){Code="D",Name="Division"};public AppUser Admin=null!,Member=null!;public ReportDefinition Report=null!;public TrackingObligation Task=null!;
        public IReadOnlyDictionary<string,AppRole> Roles=null!;
        public TrackingAccess Access=>new(Db,new Actor(Admin.Id));public AccessAdministration Service=>new(Db,Access);public AccessManagementController Controller=>new(Db,Access);
        public static async Task<Fixture> Create(){var f=new Fixture();f.Admin=new(){EmployeeId="ADMIN",DisplayName="Admin",Email="admin@example.test",DivisionId=f.Division.Id};f.Member=new(){EmployeeId="MEMBER",DisplayName="Member",Email="member@example.test",DivisionId=f.Division.Id};f.Report=new(){Code="R",Name="Report",OwnerDivisionId=f.Division.Id,BbRecipient="BB"};var cycle=new ReportCycle{ReportDefinition=f.Report,PeriodKey="2026-11",PeriodLabel="November"};f.Task=new(){ReportCycle=cycle,Name="Component",Recipient="Receiver",AccountableDivisionId=f.Division.Id,Type=ObligationType.Internal};f.Db.AddRange(f.Division,f.Admin,f.Member,f.Task);await f.Db.SaveChangesAsync();f.Roles=await AccessControlSeed.PrepareAsync(f.Db,false);f.Db.UserRoles.Add(new(){UserId=f.Admin.Id,RoleId=f.Roles["SYS_ADMIN"].Id});await f.Db.SaveChangesAsync();return f;}
        public ValueTask DisposeAsync()=>Db.DisposeAsync();
    }
}

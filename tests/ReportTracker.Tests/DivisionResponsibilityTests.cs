using Microsoft.AspNetCore.Identity;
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

public sealed class DivisionResponsibilityTests
{
    [Fact]
    public async Task Frequency_can_change_until_a_cycle_exists()
    {
        using var provider = Provider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>();
        var f = await Seed(db);
        var controller = Controller(db, f.Coordinator.Id);
        UpdateReportConfigurationRequest Request(string frequency) => new(frequency, f.Report.OwnerDivisionId,
            f.Report.ReceivingDivisionId, f.Report.SubmittingDivisionId, Convert.ToBase64String(f.Report.RowVersion));

        var codeChange = Assert.IsType<BadRequestObjectResult>(await controller.UpdateReportConfiguration(
            f.Report.Id, Request("Monthly") with { Code = "REPLACEMENT" }, default));
        Assert.Equal("Report code cannot be changed after creation.", Assert.Single(
            Assert.IsType<ValidationProblemDetails>(codeChange.Value).Errors["code"]));

        Assert.IsType<NoContentResult>(await controller.UpdateReportConfiguration(f.Report.Id, Request("Weekly"), default));
        var version = Assert.Single(f.Report.Versions);
        Assert.Equal(Frequency.Weekly, version.Frequency);

        var day = Today();
        db.ReportCycles.Add(new ReportCycle { ReportDefinitionId = f.Report.Id, DefinitionVersionId = version.Id,
            PeriodKey = "first", PeriodLabel = "First", PeriodStart = day, PeriodEnd = day });
        await db.SaveChangesAsync();

        var blocked = Assert.IsType<BadRequestObjectResult>(
            await controller.UpdateReportConfiguration(f.Report.Id, Request("Monthly"), default));
        Assert.Contains("at least one reporting cycle exists", Assert.Single(
            Assert.IsType<ValidationProblemDetails>(blocked.Value).Errors["frequency"]));
        Assert.Equal(Frequency.Weekly, version.Frequency);
        Assert.IsType<NoContentResult>(await controller.UpdateReportConfiguration(f.Report.Id,
            Request("Weekly") with { ReceivingDivisionId = f.B.Id }, default));
    }

    [Fact]
    public async Task Other_report_fields_can_change_after_a_cycle_exists()
    {
        using var provider = Provider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>();
        var f = await Seed(db);
        var version = Assert.Single(f.Report.Versions);
        var recipient = new SubmissionRecipient { Name = "New recipient" };
        var department = new SubmissionRecipientDepartment { Name = "New department", SubmissionRecipientId = recipient.Id };
        var day = Today();
        var due = DateTime.UtcNow.AddDays(1);
        var cycle = new ReportCycle { ReportDefinitionId = f.Report.Id, DefinitionVersionId = version.Id,
            PeriodKey = "existing", PeriodLabel = "Existing", PeriodStart = day, PeriodEnd = day };
        var obligation = new TrackingObligation { ReportCycleId = cycle.Id, Type = ObligationType.External,
            Name = "Final submission", Recipient = "Previous destination", AccountableDivisionId = f.D.Id,
            OriginalDueAtUtc = due, EffectiveDueAtUtc = due };
        cycle.Obligations.Add(obligation);
        var component = await db.ComponentDefinitions.SingleAsync(x => x.Name == "Component A");
        component.DeadlineRuleJson = """{"offsetDays":1}""";
        db.AddRange(recipient, department, cycle);
        await db.SaveChangesAsync();

        var request = new UpdateReportConfigurationRequest("Monthly", f.C.Id, f.Report.ReceivingDivisionId, f.D.Id,
            Convert.ToBase64String(f.Report.RowVersion), Name: "Changed report", ReportTypeId: 1,
            DueTime: new TimeOnly(16, 30), ReportDeadlineOffsetDays: 4, ComponentDeadlineOffsetDays: 3,
            SubmissionRecipientId: recipient.Id, SubmissionDepartmentIds: [department.Id],
            InstructionReference: "Policy 9", Description: "Updated instructions");
        var controller = Controller(db, f.Coordinator.Id);
        var rejected = Assert.IsType<BadRequestObjectResult>(
            await controller.UpdateReportConfiguration(f.Report.Id, request with { Code = "REPLACEMENT", SubmissionDepartmentIds = [] }, default));
        var errors = Assert.IsType<ValidationProblemDetails>(rejected.Value).Errors;
        Assert.Contains("code", errors.Keys);
        Assert.Contains("submissionDepartmentIds", errors.Keys);
        Assert.Equal("RIT", f.Report.Code);

        Assert.IsType<NoContentResult>(await controller.UpdateReportConfiguration(f.Report.Id, request, default));
        Assert.Equal("RIT", f.Report.Code);
        Assert.Equal("Changed report", f.Report.Name);
        Assert.Equal(1, f.Report.ReportTypeId);
        Assert.Equal("Policy 9", f.Report.InstructionReference);
        Assert.Equal("Updated instructions", f.Report.Description);
        Assert.Equal(recipient.Id, f.Report.SubmissionRecipientId);
        Assert.Equal(department.Id, Assert.Single(f.Report.SubmissionDepartments).DepartmentId);
        Assert.Equal(new TimeOnly(16, 30), version.DueTime);
        Assert.Equal(3, version.ComponentDeadlineOffsetDays);
        Assert.Equal(4, (await db.ScheduleRules.SingleAsync()).OffsetDays);
        Assert.Equal("""{"offsetDays":3}""", component.DeadlineRuleJson);
        Assert.Equal(due, obligation.OriginalDueAtUtc);
        Assert.Equal("Previous destination", obligation.Recipient);
    }

    [Theory]
    [InlineData("ReportController", "ownerDivisionId")]
    [InlineData("ComponentReceiver", "receivingDivisionId")]
    [InlineData("MainSender", "submittingDivisionId")]
    public async Task Division_change_requires_its_responsibility_to_be_unassigned_in_the_proposed_division(string type, string field)
    {
        using var provider = Provider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>();
        var f = await Seed(db);
        (await db.ResponsibilityAssignments.SingleAsync(x => x.ReportDefinitionId == f.Report.Id && x.ResponsibilityType == "MainSender"))
            .EffectiveToUtc = DateTime.UtcNow.AddMinutes(-1);
        var officer = await db.Users.SingleAsync(x => x.DivisionId == f.A.Id);
        var assignment = new ResponsibilityAssignment { ReportDefinitionId = f.Report.Id, DivisionId = f.A.Id,
            PrimaryAssigneeId = officer.Id, ResponsibilityType = type, EffectiveFromUtc = DateTime.UtcNow.AddDays(-2) };
        db.ResponsibilityAssignments.Add(assignment);
        await db.SaveChangesAsync();

        var request = new UpdateReportConfigurationRequest("Weekly", f.A.Id, f.A.Id, f.A.Id,
            Convert.ToBase64String(f.Report.RowVersion));
        var controller = Controller(db, f.Coordinator.Id);
        var blocked = Assert.IsType<BadRequestObjectResult>(
            await controller.UpdateReportConfiguration(f.Report.Id, request, default));
        Assert.Equal(field, Assert.Single(Assert.IsType<ValidationProblemDetails>(blocked.Value).Errors).Key);
        Assert.Equal(Frequency.Monthly, Assert.Single(f.Report.Versions).Frequency);
        Assert.Equal(f.C.Id, f.Report.OwnerDivisionId);
        Assert.Equal(f.D.Id, f.Report.SubmittingDivisionId);

        assignment.EffectiveToUtc = DateTime.UtcNow.AddDays(-1);
        await db.SaveChangesAsync();
        Assert.IsType<NoContentResult>(await controller.UpdateReportConfiguration(f.Report.Id, request, default));
        Assert.Equal(f.A.Id, f.Report.OwnerDivisionId);
        Assert.Equal(f.A.Id, f.Report.ReceivingDivisionId);
        Assert.Equal(f.A.Id, f.Report.SubmittingDivisionId);
        Assert.Single(await db.AuditEvents.Where(x => x.Action == "ReportConfigurationChanged").ToListAsync());
        await Assert.ThrowsAsync<TrackingConflictException>(() =>
            controller.UpdateReportConfiguration(f.Report.Id, request, default));
    }

    [Fact]
    public async Task Existing_responsibilities_lock_only_their_current_report_divisions()
    {
        using var provider = Provider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>();
        var f = await Seed(db);
        f.Report.ReceivingDivisionId = f.C.Id;
        var now = DateTime.UtcNow;
        db.ResponsibilityAssignments.AddRange(
            new ResponsibilityAssignment { ReportDefinitionId = f.Report.Id, DivisionId = f.C.Id,
                PrimaryAssigneeId = f.Coordinator.Id, ResponsibilityType = "ReportController", EffectiveFromUtc = now.AddDays(-1) },
            new ResponsibilityAssignment { ReportDefinitionId = f.Report.Id, DivisionId = f.C.Id,
                PrimaryAssigneeId = f.Coordinator.Id, ResponsibilityType = TrackingAccess.ComponentReceiverResponsibility,
                EffectiveFromUtc = now.AddDays(-2), EffectiveToUtc = now.AddDays(-1) });
        await db.SaveChangesAsync();
        var controller = Controller(db, f.Coordinator.Id);
        var reports = Assert.IsAssignableFrom<IEnumerable<ReportItem>>(Assert.IsType<OkObjectResult>(await controller.Reports(default)).Value);
        Assert.Equal(new ReportDivisionLocks(true, false, true), Assert.Single(reports).DivisionLocks);

        var request = new UpdateReportConfigurationRequest("Monthly", f.A.Id, f.B.Id, f.A.Id, Convert.ToBase64String(f.Report.RowVersion));
        var blocked = Assert.IsType<BadRequestObjectResult>(await controller.UpdateReportConfiguration(f.Report.Id, request, default));
        var errors = Assert.IsType<ValidationProblemDetails>(blocked.Value).Errors;
        Assert.Equal(new[] { "ownerDivisionId", "submittingDivisionId" }, errors.Keys.Order().ToArray());
        Assert.All(errors.Values, messages => Assert.Contains("assigned in the current division", Assert.Single(messages)));
        Assert.Contains("Report Coordinator", Assert.Single(errors["ownerDivisionId"]));
        Assert.Equal(f.C.Id, f.Report.ReceivingDivisionId);

        Assert.IsType<NoContentResult>(await controller.UpdateReportConfiguration(f.Report.Id,
            request with { OwnerDivisionId = f.C.Id, SubmittingDivisionId = f.D.Id }, default));
        Assert.Equal(f.B.Id, f.Report.ReceivingDivisionId);

        db.ResponsibilityAssignments.Add(new ResponsibilityAssignment { ReportDefinitionId = f.Report.Id, DivisionId = f.B.Id,
            PrimaryAssigneeId = (await db.Users.SingleAsync(x => x.DivisionId == f.B.Id)).Id,
            ResponsibilityType = TrackingAccess.ComponentReceiverResponsibility, EffectiveFromUtc = now.AddMinutes(-1) });
        await db.SaveChangesAsync();
        reports = Assert.IsAssignableFrom<IEnumerable<ReportItem>>(Assert.IsType<OkObjectResult>(await controller.Reports(default)).Value);
        Assert.Equal(new ReportDivisionLocks(true, true, true), Assert.Single(reports).DivisionLocks);
        var receiverBlocked = Assert.IsType<BadRequestObjectResult>(await controller.UpdateReportConfiguration(f.Report.Id,
            request with { OwnerDivisionId = f.C.Id, SubmittingDivisionId = f.D.Id, ReceivingDivisionId = f.C.Id,
                RowVersion = Convert.ToBase64String(f.Report.RowVersion) }, default));
        Assert.Contains("receivingDivisionId", Assert.IsType<ValidationProblemDetails>(receiverBlocked.Value).Errors.Keys);
    }

    [Fact]
    public async Task Pending_final_submission_follows_the_current_named_or_division_assignment()
    {
        var actor = new MutableActor();
        using var provider = Provider(actor); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        await db.SaveChangesAsync();
        var request = new CreateReportRequest("LATER", "Assign officers later", null, f.C.Id, "BB", null, "Monthly",
            SubmittingDivisionId: f.D.Id, ReceivingDivisionId: f.C.Id, ReportDeadlineOffsetDays: 2);
        Assert.IsType<CreatedResult>(await Controller(db, f.Coordinator.Id).CreateReport(request, default));
        var report = await db.ReportDefinitions.SingleAsync(x => x.Code == "LATER");
        Assert.False(await db.ResponsibilityAssignments.AnyAsync(x => x.ReportDefinitionId == report.Id));
        var generator = scope.ServiceProvider.GetRequiredService<ICycleGenerationService>();
        await generator.GenerateAsync(Today(), default);
        var task = await db.TrackingObligations.SingleAsync(x => x.ReportCycle.ReportDefinitionId == report.Id);
        Assert.Null(task.PrimaryAssigneeId);
        var submitterRole = await db.Roles.SingleAsync(x => x.Code == "FINAL_SUBMITTER");
        var peer = new AppUser { EmployeeId = "PEER", DisplayName = "Peer submitter", Email = "peer@example.test", DivisionId = f.D.Id };
        var withoutRole = new AppUser { EmployeeId = "NO-ROLE", DisplayName = "No role", Email = "no-role@example.test", DivisionId = f.D.Id };
        var foreign = new AppUser { EmployeeId = "FOREIGN", DisplayName = "Other submitter", Email = "foreign@example.test", DivisionId = f.A.Id };
        db.Users.AddRange(peer, withoutRole, foreign);
        db.UserRoles.AddRange(new UserRole { UserId = peer.Id, RoleId = submitterRole.Id },
            new UserRole { UserId = foreign.Id, RoleId = submitterRole.Id });
        await db.SaveChangesAsync();
        Task<bool> CanAccess(AppUser user, bool writing) =>
            new TrackingAccess(db, new Actor(user.Id)).AuthorizedObligations(writing).AnyAsync(x => x.Id == task.Id);
        foreach (var writing in new[] { false, true })
        {
            Assert.True(await CanAccess(f.Submitter, writing));
            Assert.True(await CanAccess(peer, writing));
            Assert.False(await CanAccess(withoutRole, writing));
            Assert.False(await CanAccess(foreign, writing));
        }

        var endpoint = new ReportResponsibilityAssignmentsController(db, new TrackingAccess(db, new Actor(f.Coordinator.Id)));
        var directory = Assert.IsType<ReportResponsibilityAssignments>(Assert.IsType<OkObjectResult>((await endpoint.Get(report.Id, default)).Result).Value);
        Assert.Null(directory.FinalSubmission.PrimaryAssigneeId);
        Assert.Equal(f.D.Id, directory.FinalSubmission.DivisionId);
        await endpoint.Save(report.Id, new(null, null, new(f.Submitter.Id, null), directory.RowVersion), default);
        Assert.True(await CanAccess(f.Submitter, writing: true));
        Assert.False(await CanAccess(peer, writing: false));
        task.PrimaryAssigneeId = f.Submitter.Id;
        await db.SaveChangesAsync();
        await endpoint.Save(report.Id, new(null, null, new(peer.Id, null), Convert.ToBase64String(report.RowVersion)), default);
        Assert.False(await CanAccess(f.Submitter, writing: false));
        Assert.True(await CanAccess(peer, writing: true));
        await endpoint.Save(report.Id, new(null, null, new(peer.Id, f.Submitter.Id), Convert.ToBase64String(report.RowVersion)), default);
        Assert.True(await CanAccess(f.Submitter, writing: true));
        await endpoint.Save(report.Id, new(null, null, null, Convert.ToBase64String(report.RowVersion)), default);
        Assert.True(await CanAccess(f.Submitter, writing: true));
        Assert.True(await CanAccess(peer, writing: true));

        actor.UserId = peer.Id;
        var service = scope.ServiceProvider.GetRequiredService<ITrackingService>();
        Assert.Equal("Division access", (await service.GetObligationAsync(task.Id, default))!.Owner);
        var command = new RecordSendingCommand(DateTime.UtcNow.AddMinutes(-1), "BB", "Email", null,
            false, null, null, Convert.ToBase64String(task.RowVersion));
        Assert.True(await service.RecordSendingAsync(task.Id, command, default));
        Assert.Equal(peer.Id, task.PrimaryAssigneeId);
        Assert.Equal(peer.Id, (await db.SendingEvents.SingleAsync(x => x.TrackingObligationId == task.Id)).ActingUserId);
        Assert.False(await CanAccess(f.Submitter, writing: false));
        var version = await db.DefinitionVersions.SingleAsync(x => x.ReportDefinitionId == report.Id);
        Assert.Equal(2, (await db.ScheduleRules.SingleAsync(x => x.DefinitionVersionId == version.Id)).OffsetDays);
    }

    [Fact]
    public async Task Unassigned_report_still_requires_active_divisions_and_rejects_a_deputy_without_primary()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        await db.SaveChangesAsync();
        var request = new CreateReportRequest("INVALID", "Invalid report", null, f.C.Id, "BB", null, "Monthly",
            SubmittingDivisionId: f.D.Id, ReceivingDivisionId: f.C.Id);
        var controller = Controller(db, f.Coordinator.Id);
        await Assert.ThrowsAsync<TrackingValidationException>(() => controller.CreateReport(request with { SubmittingDivisionId = null }, default));
        await Assert.ThrowsAsync<TrackingValidationException>(() => controller.CreateReport(request with { ReceivingDivisionId = null }, default));
        await Assert.ThrowsAsync<TrackingValidationException>(() => controller.CreateReport(request with { AlternateSubmittingAssigneeId = f.Submitter.Id }, default));
        Assert.False(await db.ReportDefinitions.AnyAsync(x => x.Code == "INVALID"));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task Report_creation_saves_the_requested_components_and_responsible_divisions(bool single, bool sameDivision)
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var coordinator = f.C.Id;
        var receiver = sameDivision ? coordinator : f.B.Id;
        var submitter = sameDivision ? coordinator : f.D.Id;
        var preparer = sameDivision ? coordinator : f.A.Id;
        var request = new CreateReportRequest("NEWFLOW", " New workflow report ", null, coordinator, "BB", null, "Monthly",
            SubmittingDivisionId: submitter, ReceivingDivisionId: receiver,
            Components: single ? [new(" New workflow report ", null, preparer, null, null)] : [],
            UseSameResponsibleDivision: sameDivision);
        var controller = Controller(db, f.Coordinator.Id);

        Assert.IsType<CreatedResult>(await controller.CreateReport(request, default));

        var report = await db.ReportDefinitions.Include(x => x.Versions).SingleAsync(x => x.Code == "NEWFLOW");
        Assert.Equal(coordinator, report.OwnerDivisionId);
        Assert.Equal(receiver, report.ReceivingDivisionId);
        Assert.Equal(submitter, report.SubmittingDivisionId);
        Assert.Equal(sameDivision, report.UseSameResponsibleDivision);
        var version = Assert.Single(report.Versions);
        var components = await db.ComponentDefinitions.Where(x => x.DefinitionVersionId == version.Id).ToListAsync();
        if (single)
        {
            var component = Assert.Single(components);
            Assert.Equal(report.Name, component.Name);
            Assert.Equal(preparer, component.ProviderDivisionId);
            Assert.Equal(receiver, component.ReceivingDivisionId);
            Assert.Null(component.PrimaryAssigneeId);
        }
        else
        {
            Assert.Empty(components);
        }
        Assert.False(await db.ResponsibilityAssignments.AnyAsync(x => x.ReportDefinitionId == report.Id));
        var reports = Assert.IsAssignableFrom<IEnumerable<ReportItem>>(Assert.IsType<OkObjectResult>(await controller.Reports(default)).Value);
        Assert.Equal(sameDivision, Assert.Single(reports, item => item.Id == report.Id).UseSameResponsibleDivision);
    }

    [Fact]
    public async Task Shared_division_creation_rejects_mismatches_without_saving_a_report()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var request = new CreateReportRequest("MISMATCH", "Mismatched divisions", null, f.C.Id, "BB", null, "Monthly",
            SubmittingDivisionId: f.C.Id, ReceivingDivisionId: f.C.Id, UseSameResponsibleDivision: true);
        var controller = Controller(db, f.Coordinator.Id);

        await Assert.ThrowsAsync<TrackingValidationException>(() => controller.CreateReport(request with { ReceivingDivisionId = f.B.Id }, default));
        await Assert.ThrowsAsync<TrackingValidationException>(() => controller.CreateReport(request with
        {
            Components = [new(request.Name, null, f.A.Id, null, null)]
        }, default));
        Assert.False(await db.ReportDefinitions.AnyAsync(x => x.Code == "MISMATCH"));
    }

    [Fact]
    public async Task Shared_division_update_requires_matching_divisions_and_preserves_assignment_locks()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        f.Report.UseSameResponsibleDivision = true;
        f.Report.ReceivingDivisionId = f.C.Id;
        await db.SaveChangesAsync();
        var controller = Controller(db, f.Coordinator.Id);
        var request = new UpdateReportConfigurationRequest("Monthly", f.A.Id, f.A.Id, f.D.Id,
            Convert.ToBase64String(f.Report.RowVersion));

        var mismatch = Assert.IsType<BadRequestObjectResult>(await controller.UpdateReportConfiguration(f.Report.Id, request, default));
        Assert.Contains("same division", Assert.Single(Assert.IsType<ValidationProblemDetails>(mismatch.Value).Errors["submittingDivisionId"]));
        Assert.Equal(f.C.Id, f.Report.OwnerDivisionId);
        Assert.Equal(f.D.Id, f.Report.SubmittingDivisionId);

        var shared = request with { SubmittingDivisionId = f.A.Id };
        var locked = Assert.IsType<BadRequestObjectResult>(await controller.UpdateReportConfiguration(f.Report.Id, shared, default));
        Assert.Contains("locked", Assert.Single(Assert.IsType<ValidationProblemDetails>(locked.Value).Errors["submittingDivisionId"]));
        var assignment = await db.ResponsibilityAssignments.SingleAsync(x => x.ReportDefinitionId == f.Report.Id);
        assignment.EffectiveToUtc = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();

        Assert.IsType<NoContentResult>(await controller.UpdateReportConfiguration(f.Report.Id, shared, default));
        Assert.Equal(f.A.Id, f.Report.OwnerDivisionId);
        Assert.Equal(f.A.Id, f.Report.ReceivingDivisionId);
        Assert.Equal(f.A.Id, f.Report.SubmittingDivisionId);
    }

    [Fact]
    public async Task New_components_are_required_and_historical_optional_obligations_do_not_block_readiness()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        await scope.ServiceProvider.GetRequiredService<ICycleGenerationService>().GenerateAsync(Today(), default);
        var required = await db.TrackingObligations.SingleAsync(x => x.Name == "Component A");
        var optional = await db.TrackingObligations.SingleAsync(x => x.Name == "Component B");
        Assert.True(optional.IsRequired); Assert.Equal(ReceiptStatus.NotRequired, optional.ReceiptStatus); Assert.Equal(EvidenceStatus.NotRequired, optional.EvidenceStatus); optional.IsRequired = false; required.SendingStatus = SendingStatus.Sent; required.EvidenceStatus = EvidenceStatus.NotRequired; required.ReceiptStatus = ReceiptStatus.NotRequired;
        await db.SaveChangesAsync();
        var response = await new ReadinessController(db, new TrackingAccess(db, new Actor(f.Coordinator.Id))).Get(required.ReportCycleId, default);
        var result = Assert.IsType<SubmissionReadinessDto>(Assert.IsType<OkObjectResult>(response.Result).Value);
        Assert.Equal(1, result.RequiredComponents); Assert.Equal(1, result.CompletedComponents); Assert.True(result.IsReady);
        Assert.True(Assert.Single(result.Components, x => x.Name == "Component A").IsRequired);
        var optionalResult = Assert.Single(result.Components, x => x.Name == "Component B");
        Assert.False(optionalResult.IsRequired);
        Assert.False(optionalResult.IsBlocking);
    }

    [Fact]
    public async Task Creating_report_persists_separate_coordinator_and_explicit_final_sender()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        await db.SaveChangesAsync();
        var request = new CreateReportRequest("NEW", "New report", null, f.C.Id, "BB", null, "Monthly",
            SubmittingDivisionId: f.D.Id, PrimarySubmittingAssigneeId: f.Submitter.Id, ReceivingDivisionId: f.C.Id, ReportTypeId: 1);
        await Assert.ThrowsAsync<TrackingValidationException>(() =>
            Controller(db, f.Coordinator.Id).CreateReport(request with { ReportTypeId = 3 }, default));
        Assert.IsType<CreatedResult>(await Controller(db, f.Coordinator.Id).CreateReport(request, default));
        var report = await db.ReportDefinitions.SingleAsync(x => x.Code == "NEW");
        Assert.Equal(f.C.Id, report.OwnerDivisionId); Assert.Equal(f.D.Id, report.SubmittingDivisionId); Assert.Equal(1, report.ReportTypeId);
        var assignment = await db.ResponsibilityAssignments.SingleAsync(x => x.ReportDefinitionId == report.Id);
        Assert.Equal(f.D.Id, assignment.DivisionId); Assert.Equal(f.Submitter.Id, assignment.PrimaryAssigneeId);
    }

    [Fact]
    public async Task Automatic_cycles_use_A_B_for_preparation_C_for_receiving_and_D_for_BB()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var generator = scope.ServiceProvider.GetRequiredService<ICycleGenerationService>();
        var result = await generator.GenerateAsync(Today().AddDays(60), default);
        Assert.True(result.CyclesCreated > 0); Assert.Empty(result.Warnings);
        var cycles = await db.ReportCycles.Include(x => x.Obligations).ToListAsync();
        foreach (var cycle in cycles)
        {
            var main = Assert.Single(cycle.Obligations, x => x.Type == ObligationType.External);
            Assert.Equal(f.D.Id, main.AccountableDivisionId); Assert.Equal(f.Submitter.Id, main.PrimaryAssigneeId);
            var components = cycle.Obligations.Where(x => x.Type == ObligationType.Internal).ToList();
            Assert.Equal(new[] { f.A.Id, f.B.Id }.Order(), components.Select(x => x.AccountableDivisionId).Order());
            Assert.All(components, x => { Assert.Equal(f.C.Id, x.ReceivingDivisionId); Assert.Equal(f.C.Name, x.Recipient); Assert.Equal(main.Id, x.ParentObligationId); });
        }
        Assert.Equal(f.C.Id, f.Report.OwnerDivisionId);
        Assert.Equal(0, (await generator.GenerateAsync(Today().AddDays(60), default)).CyclesCreated);
    }

    [Fact]
    public async Task Yearly_monthly_generation_creates_all_twelve_calendar_cycles_without_a_saved_preset()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var generator = scope.ServiceProvider.GetRequiredService<ICycleGenerationService>();
        var year = Today().Year;
        var version = await db.DefinitionVersions.SingleAsync(x => x.ReportDefinitionId == f.Report.Id);
        version.ComponentDeadlineOffsetDays = 1;
        db.ScheduleRules.Add(new ScheduleRule { DefinitionVersionId = version.Id, PeriodConvention = "PeriodEndPlusCalendarDays", OffsetDays = 2 });
        await db.SaveChangesAsync();

        var preview = await generator.PreviewYearAsync(year, f.Report.Id, default);

        Assert.Equal(12, preview.TotalCycles);
        Assert.Equal(12, preview.NewCycles);
        Assert.Equal(0, preview.SkippedCycles);
        Assert.Equal(new DateOnly(year, 1, 1), preview.Items.First().PeriodStart);
        Assert.Equal(new DateOnly(year, 12, 31), preview.Items.Last().PeriodEnd);
        Assert.Equal(new DateOnly(year, 2, 2), preview.Items.First().FinalDeadline);
        Assert.Equal(new DateOnly(year, 2, 1), preview.Items.First().DefaultComponentDeadline);
        Assert.Equal(2, preview.Items.First().ComponentDeadlines!.Count);
        Assert.All(preview.Items.First().ComponentDeadlines!, component =>
            Assert.Equal(new DateOnly(year, 2, 1), component.Deadline));

        var selected = preview.Items.Take(3).Select(x => x.PeriodKey).ToArray();
        var result = await generator.GenerateYearAsync(year, f.Report.Id, selected, default);

        Assert.Equal(3, result.CyclesCreated);
        Assert.Equal(3, await db.ReportCycles.CountAsync());
        Assert.Equal(0, result.SkippedCycles);
        var january = await db.ReportCycles.Include(x => x.Obligations).SingleAsync(x => x.PeriodKey == $"{year}-01");
        var main = Assert.Single(january.Obligations, x => x.Type == ObligationType.External);
        Assert.Equal(new DateTime(year, 2, 2, 11, 0, 0, DateTimeKind.Utc), main.OriginalDueAtUtc);
        Assert.All(january.Obligations.Where(x => x.Type == ObligationType.Internal),
            component => Assert.Equal(main.OriginalDueAtUtc.AddDays(-1), component.OriginalDueAtUtc));

        (await db.ScheduleRules.SingleAsync(x => x.DefinitionVersionId == version.Id)).OffsetDays = 5;
        await db.SaveChangesAsync();

        var remaining = await generator.PreviewYearAsync(year, f.Report.Id, default);
        Assert.Equal(3, remaining.ExistingCycles);
        Assert.Equal(9, remaining.NewCycles);
        Assert.Equal(new DateOnly(year, 2, 2), remaining.Items.Single(x => x.PeriodKey == $"{year}-01").FinalDeadline);
        Assert.Equal(new DateOnly(year, 5, 5), remaining.Items.Single(x => x.PeriodKey == $"{year}-04").FinalDeadline);
        var completed = await generator.GenerateYearAsync(year, f.Report.Id,
            remaining.Items.Where(x => x.Status == "New").Select(x => x.PeriodKey).ToArray(), default);
        Assert.Equal(9, completed.CyclesCreated);
        Assert.Equal(12, await db.ReportCycles.CountAsync());
    }

    [Fact]
    public async Task Yearly_preview_always_shows_the_default_component_deadline_when_no_components_exist()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var version = await db.DefinitionVersions.SingleAsync(x => x.ReportDefinitionId == f.Report.Id);
        version.ComponentDeadlineOffsetDays = 4;
        db.ComponentDefinitions.RemoveRange(await db.ComponentDefinitions.Where(x => x.DefinitionVersionId == version.Id).ToListAsync());
        db.ScheduleRules.Add(new ScheduleRule { DefinitionVersionId = version.Id, PeriodConvention = "PeriodEndPlusCalendarDays", OffsetDays = 10 });
        await db.SaveChangesAsync();

        var preview = await scope.ServiceProvider.GetRequiredService<ICycleGenerationService>()
            .PreviewYearAsync(Today().Year, f.Report.Id, default);
        var january = preview.Items.Single(x => x.PeriodKey == $"{Today().Year}-01");

        Assert.Equal(new DateOnly(Today().Year, 2, 10), january.FinalDeadline);
        Assert.Equal(new DateOnly(Today().Year, 2, 6), january.DefaultComponentDeadline);
        Assert.Empty(january.ComponentDeadlines!);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Generator_leaves_final_tasks_unassigned_when_the_assignment_is_missing_or_for_another_division(bool mismatch)
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var assignment = await db.ResponsibilityAssignments.SingleAsync();
        if (mismatch) assignment.DivisionId = f.C.Id; else db.Remove(assignment);
        await db.SaveChangesAsync();
        var result = await scope.ServiceProvider.GetRequiredService<ICycleGenerationService>().GenerateAsync(Today().AddDays(30), default);
        Assert.True(result.CyclesCreated > 0);
        Assert.All(await db.TrackingObligations.Where(x => x.Type == ObligationType.External).ToListAsync(),
            task => Assert.Null(task.PrimaryAssigneeId));
    }

    [Fact]
    public async Task Manual_cycle_periods_use_the_configured_rule_and_revalidate_the_selection()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var controller = Controller(db, f.Coordinator.Id);
        var version = Assert.Single(f.Report.Versions);
        version.EffectiveFrom = new(2027, 1, 1);
        version.Frequency = Frequency.Weekly;
        var rule = new CycleRuleName { Frequency = Frequency.Weekly, Name = "Friday Rule", NormalizedName = "FRIDAY RULE",
            Calculation = CyclePeriodCalculation.WeekdayBased, StartWeekday = DayOfWeek.Friday, DaysAfterStart = 6 };
        version.CycleRuleNameId = rule.Id;
        db.AddRange(rule, new ScheduleRule { DefinitionVersionId = version.Id, PeriodConvention = "PeriodEndPlusCalendarDays", OffsetDays = 2 });
        await db.SaveChangesAsync();

        var options = await GetPeriods(2027);
        var first = options.Periods[0];
        Assert.Equal("Friday Rule", first.CycleRuleName);
        Assert.Equal(new DateOnly(2027, 1, 1), first.PeriodStart);
        Assert.Equal(new DateOnly(2027, 1, 7), first.PeriodEnd);
        Assert.Equal(new DateTime(2027, 1, 9, 11, 0, 0, DateTimeKind.Utc), first.FinalDueAtUtc);
        Assert.Equal(2, first.Components.Count);
        var draft = new CreateCycleRequest("client-key", "Client label", first.PeriodStart, first.PeriodEnd,
            [new("Final report", "BB", f.D.Id, null, null, "BB", first.FinalDueAtUtc, false, true)], 2027);

        await Assert.ThrowsAsync<TrackingValidationException>(() =>
            controller.CreateCycle(f.Report.Id, draft with { PeriodEnd = draft.PeriodEnd.AddDays(1) }, default));
        Assert.IsType<CreatedResult>(await controller.CreateCycle(f.Report.Id, draft, default));
        Assert.Equal(first.PeriodKey, (await db.ReportCycles.SingleAsync()).PeriodKey);
        Assert.DoesNotContain((await GetPeriods(2027)).Periods, x => x.PeriodKey == first.PeriodKey);
        await Assert.ThrowsAsync<TrackingConflictException>(() => controller.CreateCycle(f.Report.Id, draft, default));

        async Task<ManualCyclePeriods> GetPeriods(int year) =>
            Assert.IsType<ManualCyclePeriods>(Assert.IsType<OkObjectResult>(
                (await controller.GetManualCyclePeriods(f.Report.Id, year, default)).Result).Value);
    }

    [Theory]
    [InlineData(Frequency.Weekly, 1, 7, 48)]
    [InlineData(Frequency.Biweekly, 1, 15, 24)]
    [InlineData(Frequency.Monthly, 1, 31, 12)]
    [InlineData(Frequency.Quarterly, 3, 31, 4)]
    [InlineData(Frequency.HalfYearly, 6, 30, 2)]
    [InlineData(Frequency.Yearly, 12, 31, 1)]
    public async Task Manual_period_options_follow_regular_frequency_boundaries(Frequency frequency, int endMonth, int endDay, int count)
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var version = Assert.Single(f.Report.Versions);
        version.EffectiveFrom = new(2027, 1, 1);
        version.Frequency = frequency;
        await db.SaveChangesAsync();

        var options = Assert.IsType<ManualCyclePeriods>(Assert.IsType<OkObjectResult>(
            (await Controller(db, f.Coordinator.Id).GetManualCyclePeriods(f.Report.Id, 2027, default)).Result).Value);
        Assert.Equal(count, options.Periods.Count);
        var first = options.Periods[0];
        Assert.Equal("Regular Rule", first.CycleRuleName);
        Assert.Equal(new DateOnly(2027, 1, 1), first.PeriodStart);
        Assert.Equal(new DateOnly(2027, endMonth, endDay), first.PeriodEnd);
    }

    [Fact]
    public async Task Manual_cycle_accepts_an_unassigned_component_and_rejects_a_preparer_from_another_division()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        Assert.Single(f.Report.Versions).Frequency = Frequency.AdHoc;
        await db.SaveChangesAsync();
        var year = Today().Year;
        var due = DateTime.UtcNow.AddDays(2);
        CreateCycleRequest Request(Guid? preparer) =>
            new("manual", "Manual cycle", new(year, 1, 1), new(year, 1, 31),
                [new("Final report", "BB", f.D.Id, null, null, "BB", due, false, true),
                 new("Component A", "Internal", f.A.Id, preparer, null, f.C.Name, due.AddDays(-1), false, false, f.C.Id)], year);
        var controller = Controller(db, f.Coordinator.Id);
        await Assert.ThrowsAsync<TrackingValidationException>(() => controller.CreateCycle(f.Report.Id, Request(f.Submitter.Id), default));
        Assert.Empty(await db.ReportCycles.ToListAsync());

        Assert.IsType<CreatedResult>(await controller.CreateCycle(f.Report.Id, Request(null), default));
        var task = await db.TrackingObligations.SingleAsync(x => x.Type == ObligationType.Internal && x.AccountableDivisionId == f.A.Id);
        Assert.Null(task.PrimaryAssigneeId);
        Assert.NotNull(task.ComponentDefinitionId);
        Assert.Equal(f.A.Id, task.AccountableDivisionId);
        Assert.Equal(f.C.Id, task.ReceivingDivisionId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Generation_creates_component_tasks_with_or_without_a_lead(bool yearly)
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var unassigned = await db.ComponentDefinitions.SingleAsync(x => x.ProviderDivisionId == f.A.Id);
        unassigned.PrimaryAssigneeId = null;
        var assigned = await db.ComponentDefinitions.SingleAsync(x => x.ProviderDivisionId == f.B.Id);
        await db.SaveChangesAsync();

        var generator = scope.ServiceProvider.GetRequiredService<ICycleGenerationService>();
        var today = Today();
        var created = yearly
            ? (await generator.GenerateYearAsync(today.Year, f.Report.Id, [today.ToString("yyyy-MM")], default)).CyclesCreated
            : (await generator.GenerateAsync(today, default)).CyclesCreated;

        Assert.Equal(1, created);
        var tasks = await db.TrackingObligations.Where(x => x.Type == ObligationType.Internal).ToListAsync();
        Assert.Equal(2, tasks.Count);
        Assert.All(tasks, task => Assert.Null(task.PrimaryAssigneeId));
        Assert.Equal(unassigned.Id, Assert.Single(tasks, x => x.AccountableDivisionId == f.A.Id).ComponentDefinitionId);
        Assert.Equal(assigned.Id, Assert.Single(tasks, x => x.AccountableDivisionId == f.B.Id).ComponentDefinitionId);
    }

    [Fact]
    public async Task Manual_cycles_match_the_configured_submitting_division()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        Assert.Single(f.Report.Versions).Frequency = Frequency.AdHoc;
        await db.SaveChangesAsync();
        var controller = Controller(db, f.Coordinator.Id);
        var year = Today().Year; var januaryStart = new DateOnly(year, 1, 1); var januaryEnd = new DateOnly(year, 1, 31);
        CreateCycleRequest Request(Guid division, Guid officer, string key = "manual", DateOnly? start = null, DateOnly? end = null, int? reportingYear = null) =>
            new(key, "Manual cycle", start ?? januaryStart, end ?? januaryEnd,
                [new CreateObligationRequest("BB", "BB", division, officer, null, "BB", DateTime.UtcNow.AddDays(1), false, true)], reportingYear ?? year);
        await Assert.ThrowsAsync<TrackingValidationException>(() => controller.CreateCycle(f.Report.Id, Request(f.C.Id, f.Coordinator.Id), default));
        Assert.Empty(await db.ReportCycles.ToListAsync());
        Assert.IsType<CreatedResult>(await controller.CreateCycle(f.Report.Id, Request(f.D.Id, f.Submitter.Id), default));
        Assert.Equal(f.D.Id, (await db.TrackingObligations.SingleAsync(x => x.Type == ObligationType.External)).AccountableDivisionId);
        Assert.Equal(2, await db.TrackingObligations.CountAsync(x => x.ComponentDefinitionId.HasValue));
        await Assert.ThrowsAsync<TrackingConflictException>(() =>
            controller.CreateCycle(f.Report.Id, Request(f.D.Id, f.Submitter.Id), default));
        var duplicateStart = await Assert.ThrowsAsync<TrackingConflictException>(() => controller.CreateCycle(f.Report.Id,
            Request(f.D.Id, f.Submitter.Id, "manual-start", januaryStart, new DateOnly(year, 2, 1)), default));
        Assert.Contains("starts", duplicateStart.Message);
        var duplicateEnd = await Assert.ThrowsAsync<TrackingConflictException>(() => controller.CreateCycle(f.Report.Id,
            Request(f.D.Id, f.Submitter.Id, "manual-end", new DateOnly(year, 1, 2), januaryEnd), default));
        Assert.Contains("ends", duplicateEnd.Message);
        var overlap = await Assert.ThrowsAsync<TrackingConflictException>(() => controller.CreateCycle(f.Report.Id,
            Request(f.D.Id, f.Submitter.Id, "manual-overlap", new DateOnly(year, 1, 15), new DateOnly(year, 2, 15)), default));
        Assert.Contains("overlaps", overlap.Message);
        await Assert.ThrowsAsync<TrackingValidationException>(() => controller.CreateCycle(f.Report.Id,
            Request(f.D.Id, f.Submitter.Id, "wrong-year", januaryStart, januaryEnd, year + 1), default));
        Assert.Single(await db.ReportCycles.ToListAsync());
    }

    [Fact]
    public async Task Responsibility_changes_preserve_existing_cycles_and_reject_officers_from_another_division()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        await scope.ServiceProvider.GetRequiredService<ICycleGenerationService>().GenerateAsync(Today(), default);
        var existing = await db.TrackingObligations.Where(x => x.Type == ObligationType.External).SingleAsync();
        var controller = Controller(db, f.Coordinator.Id);
        await Assert.ThrowsAsync<TrackingValidationException>(() => controller.SetResponsibilities(f.Report.Id,
            new(f.C.Id, f.D.Id, f.Coordinator.Id, null), default));
        Assert.IsType<NoContentResult>(await controller.SetResponsibilities(f.Report.Id, new(f.C.Id, f.C.Id, f.Coordinator.Id, null), default));
        Assert.Equal(f.D.Id, existing.AccountableDivisionId); Assert.Equal(f.Submitter.Id, existing.PrimaryAssigneeId);
        Assert.Equal(f.C.Id, f.Report.SubmittingDivisionId);
        Assert.Single(await db.ResponsibilityAssignments.Where(x => !x.EffectiveToUtc.HasValue).ToListAsync());
        Assert.True(await db.AuditEvents.AnyAsync(x => x.Action == "ReportResponsibilitiesChanged"));
    }

    private static DateOnly Today() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TrackingRules.Dhaka));

    [Fact]
    public async Task Unsent_component_tasks_follow_the_current_team_and_only_the_lead_can_send()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var component = await db.ComponentDefinitions.SingleAsync(x => x.Name == "Component A");
        var lead = component.PrimaryAssigneeId!.Value;
        var reviewer = new AppUser { EmployeeId = "reviewer", DisplayName = "Reviewer", Email = "reviewer@example.test", DivisionId = f.A.Id };
        var preparer = new AppUser { EmployeeId = "preparer", DisplayName = "Preparer", Email = "preparer@example.test", DivisionId = f.A.Id };
        db.Users.AddRange(reviewer, preparer);
        var preparerRole = await db.Roles.SingleAsync(x => x.Code == "REPORT_PREPARER");
        db.UserRoles.AddRange(new UserRole { UserId = preparer.Id, RoleId = preparerRole.Id },
            new UserRole { UserId = reviewer.Id, RoleId = preparerRole.Id });
        await db.SaveChangesAsync();
        var controller = new ComponentsController(db, new TrackingAccess(db, new Actor(f.Coordinator.Id)));
        var contributors = new ComponentContributorItem[] { new(lead, "LeadPreparer"), new(lead, "Preparer"),
            new(preparer.Id, "Preparer"), new(reviewer.Id, "Reviewer"), new(reviewer.Id, "BackupPreparer") };
        await Assert.ThrowsAsync<TrackingValidationException>(() =>
            controller.SetContributors(f.Report.Id, component.Id, new([new(lead, "LeadPreparer"), new(f.Submitter.Id, "Reviewer")]), default));
        await Assert.ThrowsAsync<TrackingValidationException>(() =>
            controller.SetContributors(f.Report.Id, component.Id, new([new(lead, "LeadPreparer"), new(lead, "Reviewer"), new(lead, "Reviewer")]), default));
        var saved = await controller.SetContributors(f.Report.Id, component.Id, new(contributors), default);
        Assert.Equal(contributors, Assert.IsType<ComponentItem>(Assert.IsType<OkObjectResult>(saved.Result).Value).Contributors);

        await scope.ServiceProvider.GetRequiredService<ICycleGenerationService>().GenerateAsync(Today(), default);
        var task = await db.TrackingObligations.SingleAsync(x => x.Name == "Component A");
        Assert.Equal(component.Id, task.ComponentDefinitionId);
        Assert.Null(task.ContributorsJson);
        Assert.True(await new TrackingAccess(db, new Actor(lead)).AuthorizedObligations(true).AnyAsync(x => x.Id == task.Id));
        Assert.False(await new TrackingAccess(db, new Actor(preparer.Id)).AuthorizedObligations(true).AnyAsync(x => x.Id == task.Id));
        Assert.False(await new TrackingAccess(db, new Actor(reviewer.Id)).AuthorizedObligations(true).AnyAsync(x => x.Id == task.Id));
        await controller.SetContributors(f.Report.Id, component.Id, new([new(preparer.Id, "LeadPreparer")]), default);
        Assert.False(await new TrackingAccess(db, new Actor(lead)).AuthorizedObligations().AnyAsync(x => x.Id == task.Id));
        Assert.True(await new TrackingAccess(db, new Actor(preparer.Id)).AuthorizedObligations(true).AnyAsync(x => x.Id == task.Id));
        Assert.Null(task.PrimaryAssigneeId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cycles_start_manually_and_only_advance_on_request_after_final_submission(bool manuallyOpened)
    {
        var actor = new MutableActor();
        using var provider = Provider(actor); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        actor.UserId = f.Submitter.Id;
        var version = Assert.Single(f.Report.Versions);
        var rule = new CycleRuleName { Name = "Sunday Rule", NormalizedName = "SUNDAY RULE", Frequency = Frequency.Weekly,
            Calculation = CyclePeriodCalculation.WeekdayBased, StartWeekday = DayOfWeek.Sunday, DaysAfterStart = 6 };
        db.CycleRuleNames.Add(rule);
        version.Frequency = Frequency.Weekly;
        version.EffectiveFrom = Today().AddDays(1);
        version.CycleRuleNameId = rule.Id;
        await db.SaveChangesAsync();
        var generator = scope.ServiceProvider.GetRequiredService<ICycleGenerationService>();
        var controller = Controller(db, f.Coordinator.Id);
        var firstRequired = await Assert.ThrowsAsync<TrackingValidationException>(() => generator.GenerateOneAsync(f.Report.Id, default));
        Assert.Equal("Please create the first cycle manually.", firstRequired.Message);
        Assert.Empty(await db.ReportCycles.ToListAsync());
        var firstStart = rule.WeeklySchedule(version.EffectiveFrom)!.FirstStart;
        CreateCycleRequest ManualPeriod(DateOnly start) => new("manual", "Manual", start, start.AddDays(rule.DaysAfterStart!.Value),
            [new("Final report", "BB", f.D.Id, null, null, "BB", DateTime.UtcNow.AddDays(2), false, true)], start.Year);
        Assert.IsType<CreatedResult>(await controller.CreateCycle(f.Report.Id, ManualPeriod(firstStart), default));
        var cycle = await db.ReportCycles.Include(x => x.Obligations).SingleAsync();
        Assert.Equal(firstStart, cycle.PeriodStart);
        var nextStart = cycle.PeriodEnd.AddDays(1);
        await Assert.ThrowsAsync<TrackingConflictException>(() => generator.GenerateOneAsync(f.Report.Id, default));
        await Assert.ThrowsAsync<TrackingConflictException>(() => controller.CreateCycle(f.Report.Id, ManualPeriod(nextStart), default));
        var main = Assert.Single(cycle.Obligations, x => x.Type == ObligationType.External);
        foreach (var task in cycle.Obligations.Where(x => x.Type == ObligationType.Internal)) task.SendingStatus = SendingStatus.Sent;
        await db.SaveChangesAsync();
        var service = scope.ServiceProvider.GetRequiredService<ITrackingService>();
        RecordSendingCommand Sending(bool partial) => new(DateTime.UtcNow.AddMinutes(-1), "BB", "Email", null,
            partial, partial ? ["Draft section"] : null, null, Convert.ToBase64String(main.RowVersion));
        Assert.True(await service.RecordSendingAsync(main.Id, Sending(true), default));
        Assert.Null((await service.GetObligationAsync(main.Id, default))!.ActualSentAtUtc);
        await Assert.ThrowsAsync<TrackingConflictException>(() => generator.GenerateOneAsync(f.Report.Id, default));
        Assert.Equal(1, await db.ReportCycles.CountAsync());
        Assert.True(await service.RecordSendingAsync(main.Id, Sending(false), default));
        var recorded = await db.SendingEvents.SingleAsync(x => x.TrackingObligationId == main.Id && !x.IsPartial);
        var sentAt = (await service.GetObligationAsync(main.Id, default))!.ActualSentAtUtc;
        Assert.Equal(recorded.ActualSentAtUtc, sentAt);
        Assert.Equal(DateTimeKind.Utc, sentAt!.Value.Kind);
        Assert.Equal(1, await db.ReportCycles.CountAsync());
        var manualOptions = Assert.IsType<ManualCyclePeriods>(Assert.IsType<OkObjectResult>(
            (await controller.GetManualCyclePeriods(f.Report.Id, null, default)).Result).Value);
        Assert.Equal(nextStart, manualOptions.Periods.Single(x => x.PeriodKey == manualOptions.SelectedPeriodKey).PeriodStart);
        if (manuallyOpened)
            Assert.IsType<CreatedResult>(await controller.CreateCycle(f.Report.Id, ManualPeriod(nextStart), default));
        else
            Assert.True((await generator.GenerateOneAsync(f.Report.Id, default)).Created);
        Assert.Equal(2, await db.ReportCycles.CountAsync());
        var next = await db.ReportCycles.Include(x => x.Obligations).SingleAsync(x => x.PeriodStart == nextStart);
        Assert.Equal(nextStart.AddDays(6), next.PeriodEnd);
        await Assert.ThrowsAsync<TrackingConflictException>(() => generator.GenerateOneAsync(f.Report.Id, default));
        var cycleList = Assert.IsType<List<ReportingCycleItem>>(Assert.IsType<OkObjectResult>(
            (await controller.Cycles(f.Report.Id, default)).Result).Value);
        Assert.Equal(next.Id, Assert.Single(cycleList, x => x.IsOpen).Id);
        Assert.Equal(2, next.Obligations.Count(x => x.ComponentDefinitionId.HasValue));
        Assert.All(await db.SendingEvents.Where(x => x.TrackingObligationId == main.Id).ToListAsync(),
            sending => Assert.Equal(f.Submitter.Id, sending.ActingUserId));
    }

    [Fact]
    public async Task Report_destinations_accept_multiple_departments_of_one_recipient_and_snapshot_new_cycles()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var recipient = new SubmissionRecipient { Name = "External Audit Office" };
        var first = new SubmissionRecipientDepartment { Name = "Audit", SubmissionRecipientId = recipient.Id };
        var second = new SubmissionRecipientDepartment { Name = "Supervision", SubmissionRecipientId = recipient.Id };
        var other = new SubmissionRecipient { Name = "Other organization" };
        var unrelated = new SubmissionRecipientDepartment { Name = "Audit", SubmissionRecipientId = other.Id };
        db.AddRange(recipient, first, second, other, unrelated);
        await db.SaveChangesAsync();
        var controller = Controller(db, f.Coordinator.Id);
        var request = new CreateReportRequest("AUDIT", "Audit Report", "Monthly audit summary", f.C.Id, null, "AUDIT-2026", "Monthly",
            DueTime: new TimeOnly(16, 30), ComponentDeadlineOffsetDays: 0,
            SubmittingDivisionId: f.D.Id, PrimarySubmittingAssigneeId: f.Submitter.Id, ReceivingDivisionId: f.C.Id,
            SubmissionRecipientId: recipient.Id, SubmissionDepartmentIds: [first.Id, second.Id]);
        await Assert.ThrowsAsync<TrackingValidationException>(() =>
            controller.CreateReport(request with { SubmissionDepartmentIds = [first.Id, unrelated.Id] }, default));
        await Assert.ThrowsAsync<TrackingValidationException>(() =>
            controller.CreateReport(request with { SubmissionDepartmentIds = [first.Id, first.Id] }, default));
        await Assert.ThrowsAsync<TrackingValidationException>(() =>
            controller.CreateReport(request with { SubmissionDepartmentIds = [] }, default));
        Assert.False(await db.ReportDefinitions.AnyAsync(x => x.Code == "AUDIT"));
        Assert.IsType<CreatedResult>(await controller.CreateReport(request, default));
        var report = await db.ReportDefinitions.SingleAsync(x => x.Code == "AUDIT");
        var items = Assert.IsAssignableFrom<IEnumerable<ReportItem>>(Assert.IsType<OkObjectResult>(await controller.Reports(default)).Value);
        var item = Assert.Single(items, x => x.Id == report.Id);
        Assert.Equal(request.DueTime, item.DueTime);
        Assert.Equal(request.ComponentDeadlineOffsetDays, item.ComponentDeadlineOffsetDays);
        Assert.Equal("Asia/Dhaka", item.TimeZoneId);
        Assert.Equal(request.InstructionReference, item.InstructionReference);
        Assert.Equal(request.Description, item.Description);
        Assert.Equal(recipient.Id, item.SubmissionRecipientId);
        Assert.Equal(new[] { first.Id, second.Id }.Order(), item.SubmissionDepartmentIds!.Order());
        Assert.Equal("External Audit Office — Audit; Supervision", item.SubmissionDestination);

        await scope.ServiceProvider.GetRequiredService<ICycleGenerationService>().GenerateAsync(Today(), default);
        var automatic = await db.TrackingObligations.SingleAsync(x => x.ReportCycle.ReportDefinitionId == report.Id);
        Assert.Equal(item.SubmissionDestination, automatic.Recipient);
        automatic.SendingStatus = SendingStatus.Sent;
        await db.SaveChangesAsync();
        Assert.IsType<NoContentResult>(await controller.SetSubmissionDestination(report.Id, new(other.Id, [unrelated.Id]), default));
        var manualDate = new DateOnly(Today().Year + 1, 1, 1);
        var manual = new CreateCycleRequest("new-destination", "New destination", manualDate, manualDate.AddMonths(1).AddDays(-1),
            [new CreateObligationRequest("Final submission", "BB", f.D.Id, f.Submitter.Id, null, "Client value", DateTime.UtcNow.AddDays(1), false, true)], manualDate.Year);
        Assert.IsType<CreatedResult>(await controller.CreateCycle(report.Id, manual, default));
        var saved = await db.TrackingObligations.SingleAsync(x => x.ReportCycle.ReportDefinitionId == report.Id &&
            x.ReportCycle.PeriodStart == manualDate && x.Type == ObligationType.External);
        Assert.Equal("Other organization — Audit", saved.Recipient);
        Assert.Equal("External Audit Office — Audit; Supervision", automatic.Recipient);
        Assert.Equal(unrelated.Id, (await db.ReportSubmissionDepartments.SingleAsync(x => x.ReportDefinitionId == report.Id)).DepartmentId);
    }

    [Fact]
    public async Task Recipient_directory_is_readable_by_report_managers_but_only_admins_can_add_entries()
    {
        using var provider = Provider(); await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>(); var f = await Seed(db);
        var directory = new SubmissionRecipientsController(db, new TrackingAccess(db, new Actor(f.Coordinator.Id)));
        Assert.IsType<OkObjectResult>((await directory.List(default)).Result);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => directory.Create(new("External auditor"), default));
        var role = new AppRole { Name = "Admin" };
        var permission = new Permission { Code = "administration.manage", Name = "Manage administration" };
        db.AddRange(role, permission, new RolePermission { RoleId = role.Id, PermissionId = permission.Id },
            new UserRole { RoleId = role.Id, UserId = f.Coordinator.Id });
        await db.SaveChangesAsync();
        await directory.Create(new(" External auditor "), default);
        var recipient = await db.SubmissionRecipients.SingleAsync();
        Assert.Equal("External auditor", recipient.Name);
        await Assert.ThrowsAsync<TrackingConflictException>(() => directory.Create(new("external auditor"), default));
        await directory.CreateDepartment(recipient.Id, new("Financial audit"), default);
        await Assert.ThrowsAsync<TrackingConflictException>(() => directory.CreateDepartment(recipient.Id, new("financial audit"), default));
        await Assert.ThrowsAsync<TrackingConflictException>(() =>
            directory.CreateDepartments(recipient.Id, new(["Supervision", "financial audit"]), default));
        Assert.Single(await db.SubmissionRecipientDepartments.ToListAsync());
        var batch = Assert.IsType<ObjectResult>(await directory.CreateDepartments(recipient.Id, new(["Supervision", " Risk "]), default));
        Assert.Equal(new[] { "Supervision", "Risk" }, Assert.IsAssignableFrom<IEnumerable<LookupItem>>(batch.Value).Select(x => x.Name));
        var rows = Assert.IsAssignableFrom<IEnumerable<SubmissionRecipientItem>>(Assert.IsType<OkObjectResult>((await directory.List(default)).Result).Value);
        Assert.Equal(new[] { "Financial audit", "Risk", "Supervision" }, Assert.Single(rows).Departments.Select(x => x.Name));
        Assert.Equal(4, await db.AuditEvents.CountAsync(x => x.Action.StartsWith("SubmissionRecipient")));
    }

    private static ServiceProvider Provider(ICurrentUser? actor = null)
    {
        var services = new ServiceCollection();
        services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["ConnectionStrings:Oracle"] = "User Id=unused;Password=unused;Data Source=unused",
            ["Automation:Enabled"] = "false"
        }).Build());
        services.RemoveAll<DbContextOptions<ReportTrackerDbContext>>();
        services.AddSingleton(new DbContextOptionsBuilder<ReportTrackerDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        if (actor is not null) services.AddSingleton(actor);
        return services.BuildServiceProvider();
    }
    [Fact]
    public async Task Directory_orders_by_creation_date_and_report_pickers_default_to_name()
    {
        using var provider = Provider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ReportTrackerDbContext>();
        var fixture = await Seed(db);
        db.ReportDefinitions.Add(new ReportDefinition
        {
            Code = "NEWER", Name = "Zebra", OwnerDivisionId = fixture.C.Id, BbRecipient = "BB",
            CreatedAtUtc = fixture.Report.CreatedAtUtc.AddHours(1)
        });
        await db.SaveChangesAsync();

        var controller = Controller(db, fixture.Coordinator.Id);
        var directory = Assert.IsAssignableFrom<IEnumerable<ReportItem>>(
            Assert.IsType<OkObjectResult>(await controller.Reports(default, newestFirst: true)).Value);
        var picker = Assert.IsAssignableFrom<IEnumerable<ReportItem>>(
            Assert.IsType<OkObjectResult>(await controller.Reports(default)).Value);

        Assert.Equal(new[] { "NEWER", "RIT" }, directory.Select(report => report.Code));
        Assert.Equal(new[] { "RIT", "NEWER" }, picker.Select(report => report.Code));
    }

    private static SetupController Controller(ReportTrackerDbContext db, Guid actor) => new(db, new TrackingAccess(db, new Actor(actor)), new PasswordHasher<AppUser>());
    private sealed record Actor(Guid UserId) : ICurrentUser;
    private sealed class MutableActor : ICurrentUser { public Guid UserId { get; set; } }
    private sealed record Fixture(Division A, Division B, Division C, Division D, ReportDefinition Report, AppUser Coordinator, AppUser Submitter);
    private static async Task<Fixture> Seed(ReportTrackerDbContext db)
    {
        Division Division(string code) => new() { Code = code, Name = "Division " + code };
        var a = Division("A"); var b = Division("B"); var c = Division("C"); var d = Division("D");
        AppUser User(string name, Division division) => new() { EmployeeId = name, DisplayName = name, Email = name + "@example.test", DivisionId = division.Id };
        var preparerA = User("PreparerA", a); var preparerB = User("PreparerB", b); var coordinator = User("Coordinator", c); var submitter = User("Submitter", d);
        var report = new ReportDefinition { Code = "RIT", Name = "RIT", OwnerDivisionId = c.Id, SubmittingDivisionId = d.Id, BbRecipient = "BB" };
        var version = new DefinitionVersion { ReportDefinitionId = report.Id, VersionNumber = 1, EffectiveFrom = Today().AddDays(-1), Frequency = Frequency.Monthly, DueTime = new TimeOnly(17, 0) };
        report.Versions.Add(version);
        var role = new AppRole { Name = "Coordinator" }; var permission = new Permission { Code = "reports.manage", Name = "Manage reports" };
        db.AddRange(a, b, c, d, preparerA, preparerB, coordinator, submitter, report, role, permission,
            new RolePermission { RoleId = role.Id, PermissionId = permission.Id }, new UserRole { UserId = coordinator.Id, RoleId = role.Id},
            new ResponsibilityAssignment { ReportDefinitionId = report.Id, DivisionId = d.Id, PrimaryAssigneeId = submitter.Id, ResponsibilityType = "MainSender", EffectiveFromUtc = DateTime.UtcNow.AddDays(-1) },
            new ComponentDefinition { DefinitionVersionId = version.Id, Name = "Component A", ProviderDivisionId = a.Id, ReceivingDivisionId = c.Id, PrimaryAssigneeId = preparerA.Id },
            new ComponentDefinition { DefinitionVersionId = version.Id, Name = "Component B", ProviderDivisionId = b.Id, ReceivingDivisionId = c.Id, PrimaryAssigneeId = preparerB.Id });
        await db.SaveChangesAsync(); await AccessControlSeed.PrepareAsync(db, true); await db.SaveChangesAsync(); return new(a, b, c, d, report, coordinator, submitter);
    }
}

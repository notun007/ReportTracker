using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ReportTracker.Api.Controllers;
using ReportTracker.Application.Abstractions;
using ReportTracker.Application.Contracts;
using ReportTracker.Domain.Entities;
using ReportTracker.Domain.Enums;
using ReportTracker.Infrastructure.Persistence;
using ReportTracker.Infrastructure.Services;

namespace ReportTracker.Tests;

public sealed class SubmissionResponsibilityTests
{
    [Fact]
    public async Task Receiving_division_membership_alone_grants_no_visibility_or_receipt_authority()
    {
        await using var db = Db(); var f = await Seed(db);
        var kanta = new AppUser { EmployeeId = "6030", DisplayName = "Kanta", Email = "kanta@example.test", DivisionId = f.Receiver.DivisionId };
        db.Users.Add(kanta); await db.SaveChangesAsync();
        var access = Access(db, kanta.Id);
        Assert.Empty(await access.AuthorizedObligations().ToListAsync());
        Assert.Empty(await access.AssignedReceivingObligations().ToListAsync());
        Assert.Empty(await access.AuthorizedReceiptObligations().ToListAsync());
        Assert.IsType<NotFoundResult>((await Controller(db, kanta.Id).Actions(f.Task.Id, default)).Result);
        Assert.IsType<NotFoundResult>((await Controller(db, kanta.Id).Evidence(f.Task.Id, default)).Result);
        Assert.IsType<NotFoundResult>((await Controller(db, kanta.Id).Receipts(f.Task.Id, default)).Result);
        Assert.IsType<NotFoundResult>((await Controller(db, kanta.Id).ConfirmReceipt(f.Task.Id, Receipt(), default)).Result);
    }

    [Theory]
    [InlineData("future")]
    [InlineData("expired")]
    [InlineData("other-report")]
    [InlineData("other-division")]
    [InlineData("inactive")]
    public async Task Receiving_falls_back_to_the_division_when_no_current_matching_assignment_exists(string scenario)
    {
        await using var db = Db(); var f = await Seed(db);
        var assignment = await db.ResponsibilityAssignments.SingleAsync();
        switch (scenario)
        {
            case "future": assignment.EffectiveFromUtc = DateTime.UtcNow.AddDays(1); break;
            case "expired": assignment.EffectiveToUtc = DateTime.UtcNow.AddMinutes(-1); break;
            case "other-report": assignment.ReportDefinitionId = Guid.NewGuid(); break;
            case "other-division": f.Receiver.DivisionId = f.Stranger.DivisionId; break;
            case "inactive": f.Receiver.IsActive = false; break;
        }
        await db.SaveChangesAsync();
        var allowed = scenario is "future" or "expired" or "other-report";
        Assert.Equal(allowed, await Access(db, f.Receiver.Id).AssignedReceivingObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.Equal(allowed, await Access(db, f.Receiver.Id).AuthorizedReceiptObligations().AnyAsync(x => x.Id == f.Task.Id));
    }

    [Fact]
    public async Task Receipt_controls_show_the_latest_active_dispatch_and_current_receipt_state()
    {
        await using var db = Db();
        var f = await Seed(db);
        var first = Assert.Single(f.Task.SendingEvents);
        var latest = new SendingEvent
        {
            TrackingObligationId = f.Task.Id, ActingUserId = f.Sender.Id, Recipient = "Receiving",
            ActualSentAtUtc = first.ActualSentAtUtc.AddMinutes(10), CreatedAtUtc = first.CreatedAtUtc.AddSeconds(1),
            Channel = "Portal", Reference = "DISPATCH-2", IsPartial = true
        };
        db.SendingEvents.AddRange(latest, new SendingEvent
        {
            TrackingObligationId = f.Task.Id, ActingUserId = f.Sender.Id, Recipient = "Receiving",
            ActualSentAtUtc = first.ActualSentAtUtc.AddMinutes(12), CreatedAtUtc = first.CreatedAtUtc.AddSeconds(2),
            Channel = "Email", IsReversed = true
        });
        await db.SaveChangesAsync();
        var endpoint = Controller(db, f.Receiver.Id);
        async Task<ObligationActions> GetActions() => Assert.IsType<ObligationActions>(
            Assert.IsType<OkObjectResult>((await endpoint.Actions(f.Task.Id, default)).Result).Value);

        var actions = await GetActions();
        Assert.True(actions.HasSending);
        Assert.True(actions.CanConfirmReceipt);
        Assert.Equal(ReceiptStatus.AwaitingConfirmation, actions.ReceiptState);
        var dispatch = Assert.IsType<ComponentDispatchSummary>(actions.LatestDispatch);
        Assert.Equal(latest.Id, dispatch.Id);
        Assert.Equal("DISPATCH-2", dispatch.Reference);
        Assert.True(dispatch.IsPartial);
        Assert.Equal(DateTimeKind.Utc, dispatch.ActualSentAtUtc.Kind);

        var receipt = Assert.IsType<ReceiptItem>(Assert.IsType<CreatedResult>(
            (await endpoint.ConfirmReceipt(f.Task.Id, Receipt(), default)).Result).Value);
        Assert.Equal(dispatch.Id, receipt.SendingEventId);
        Assert.Equal(ReceiptStatus.ReceiptConfirmed, (await GetActions()).ReceiptState);

        first.IsReversed = latest.IsReversed = true;
        await db.SaveChangesAsync();
        actions = await GetActions();
        Assert.False(actions.HasSending);
        Assert.False(actions.CanConfirmReceipt);
        Assert.Null(actions.LatestDispatch);
    }

    [Fact]
    public async Task Assigned_preparing_contributor_cannot_confirm_own_component_even_with_receiving_assignment()
    {
        await using var db = Db(); var f = await Seed(db);
        f.Task.ContributorsJson = System.Text.Json.JsonSerializer.Serialize(new[] { new ComponentContributorItem(f.Receiver.Id, "Preparer") });
        await db.SaveChangesAsync();
        Assert.True(await Access(db, f.Receiver.Id).AuthorizedObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.False(await Access(db, f.Receiver.Id).AuthorizedReceiptObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.IsType<NotFoundResult>((await Controller(db, f.Receiver.Id).ConfirmReceipt(f.Task.Id, Receipt(), default)).Result);
    }

    [Fact]
    public async Task Named_receivers_restrict_access_and_clearing_them_restores_division_access()
    {
        await using var db = Db(); var f = await Seed(db);
        var report = f.Task.ReportCycle.ReportDefinition;
        f.Stranger.DivisionId = f.Receiver.DivisionId;
        db.UserRoles.Add(new UserRole {UserId=f.Stranger.Id,RoleId=(await db.Roles.SingleAsync(x=>x.Code=="COMPONENT_RECEIVER")).Id});
        await db.SaveChangesAsync();
        var controller = new ReceivingOfficersController(db, Access(db, f.Coordinator.Id));
        var directory = Assert.IsType<ReceivingOfficerDirectory>(Assert.IsType<OkObjectResult>((await controller.Get(report.Id, f.Receiver.DivisionId, default)).Result).Value);
        Assert.Contains(directory.Officers, x => x.Id == f.Stranger.Id);
        Assert.Equal(new[] { f.Receiver.Id }, directory.SelectedOfficerIds);
        Assert.IsType<NoContentResult>(await controller.Set(report.Id, new(f.Receiver.DivisionId, [f.Stranger.Id], directory.RowVersion), default));
        Assert.False(await Access(db, f.Receiver.Id).AuthorizedObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.True(await Access(db, f.Stranger.Id).AssignedReceivingObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.False(await Access(db, f.Stranger.Id).AuthorizedObligations(true).AnyAsync(x => x.Id == f.Task.Id));
        Assert.IsType<CreatedResult>((await Controller(db, f.Stranger.Id).ConfirmReceipt(f.Task.Id, Receipt(), default)).Result);
        Assert.IsType<NoContentResult>(await controller.Set(report.Id,
            new(f.Receiver.DivisionId, [], Convert.ToBase64String(report.RowVersion)), default));
        Assert.True(await Access(db, f.Stranger.Id).AssignedReceivingObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.True(await Access(db, f.Receiver.Id).AssignedReceivingObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.Single(await db.ReceiptConfirmations.ToListAsync());
        Assert.Equal(2, await db.AuditEvents.CountAsync(x => x.Action == "ReceivingOfficersAssigned"));
        Assert.Equal(2, await db.ResponsibilityAssignments.CountAsync(x => x.EffectiveToUtc.HasValue));
    }

    [Fact]
    public async Task Receiving_assignments_require_responsibility_management_permission()
    {
        await using var db = Db(); var f = await Seed(db);
        var report = f.Task.ReportCycle.ReportDefinition;
        var controller = new ReceivingOfficersController(db, Access(db, f.Receiver.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => controller.Get(report.Id, f.Receiver.DivisionId, default));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => controller.Set(report.Id,
            new(f.Receiver.DivisionId, [f.Receiver.Id], Convert.ToBase64String(report.RowVersion)), default));
        var grant = await db.UserRoles.SingleAsync(x => x.UserId == f.Coordinator.Id);
        grant.IsActive = false; await db.SaveChangesAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new ReceivingOfficersController(db, Access(db, f.Coordinator.Id))
            .Get(report.Id, f.Receiver.DivisionId, default));
        Assert.Empty(db.AuditEvents);
    }

    [Theory]
    [InlineData("other-division")]
    [InlineData("inactive")]
    [InlineData("duplicate")]
    [InlineData("unrelated-route")]
    [InlineData("invalid-version")]
    public async Task Receiver_assignment_rejects_invalid_officers_routes_and_tokens(string scenario)
    {
        await using var db = Db(); var f = await Seed(db);
        var report = f.Task.ReportCycle.ReportDefinition;
        var division = f.Receiver.DivisionId;
        IReadOnlyList<Guid> ids = [f.Receiver.Id];
        var token = Convert.ToBase64String(report.RowVersion);
        switch (scenario)
        {
            case "other-division": ids = [f.Sender.Id]; break;
            case "inactive": f.Receiver.IsActive = false; break;
            case "duplicate": ids = [f.Receiver.Id, f.Receiver.Id]; break;
            case "unrelated-route": division = f.Stranger.DivisionId; ids = [f.Stranger.Id]; break;
            case "invalid-version": token = "not-base64"; break;
        }
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<TrackingValidationException>(() => new ReceivingOfficersController(db, Access(db, f.Coordinator.Id))
            .Set(report.Id, new(division, ids, token), default));
        Assert.Empty(db.AuditEvents);
    }

    [Fact]
    public async Task Receiving_officer_can_read_task_but_cannot_send_or_upload_evidence()
    {
        await using var db = Db(); var f = await Seed(db);
        var access = Access(db, f.Receiver.Id);
        Assert.True(await access.AuthorizedObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.False(await access.AuthorizedObligations(true).AnyAsync(x => x.Id == f.Task.Id));
        Assert.False(await Access(db, f.Stranger.Id).AuthorizedObligations().AnyAsync(x => x.Id == f.Task.Id));
        var result = await Controller(db, f.Receiver.Id).UploadEvidence(f.Task.Id, new FormFile(Stream.Null, 0, 0, "file", "proof.pdf"), default);
        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Sender_cannot_confirm_own_receipt_even_when_also_coordinator()
    {
        await using var db = Db(); var f = await Seed(db);
        var result = await Controller(db, f.Sender.Id).ConfirmReceipt(f.Task.Id, Receipt(), default);
        Assert.IsType<NotFoundResult>(result.Result);
        Assert.Empty(await db.ReceiptConfirmations.ToListAsync());
        Assert.Equal(ReceiptStatus.AwaitingConfirmation, f.Task.ReceiptStatus);
    }

    [Fact]
    public async Task Receiver_confirms_receipt_with_trusted_actor_and_sender_can_read_history()
    {
        await using var db = Db(); var f = await Seed(db);
        var result = await Controller(db, f.Receiver.Id).ConfirmReceipt(f.Task.Id, Receipt(), default);
        Assert.IsType<CreatedResult>(result.Result);
        Assert.Equal(f.Receiver.Id, (await db.ReceiptConfirmations.SingleAsync()).ActingUserId);
        Assert.Equal(ReceiptStatus.ReceiptConfirmed, f.Task.ReceiptStatus);
        var history = await Controller(db, f.Sender.Id).Receipts(f.Task.Id, default);
        Assert.Single(Assert.IsType<List<ReceiptItem>>(Assert.IsType<OkObjectResult>(history.Result).Value));
    }

    [Fact]
    public async Task Internal_receipt_requires_explicit_receiver_and_cannot_predate_sending()
    {
        await using var db = Db(); var f = await Seed(db);
        await Assert.ThrowsAsync<TrackingValidationException>(() => Controller(db, f.Receiver.Id).ConfirmReceipt(f.Task.Id,
            Receipt() with { ReceivedAtUtc = DateTime.UtcNow.AddDays(-1) }, default));
        f.Task.ReceivingDivisionId = null; await db.SaveChangesAsync();
        Assert.False(await Access(db, f.Receiver.Id).AuthorizedReceiptObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.Empty(await db.ReceiptConfirmations.ToListAsync());
    }

    [Fact]
    public async Task Evidence_uploader_cannot_verify_own_proof_but_another_scoped_coordinator_can()
    {
        await using var db = Db(); var f = await Seed(db);
        var evidence = new EvidenceDocument { TrackingObligationId = f.Task.Id, OriginalFileName = "proof.pdf", StorageKey = "test.pdf", ContentType = "application/pdf", SizeBytes = 10, UploadedByUserId = f.Sender.Id };
        db.Add(evidence); await db.SaveChangesAsync();
        var own = await Controller(db, f.Sender.Id).Evidence(f.Task.Id, default);
        Assert.False(Assert.Single(Assert.IsType<List<EvidenceItem>>(Assert.IsType<OkObjectResult>(own.Result).Value)).CanReview);
        var config = new ConfigurationBuilder().Build();
        await Assert.ThrowsAsync<TrackingConflictException>(() => new EvidenceController(db, Access(db, f.Sender.Id), config, null!).Decide(evidence.Id, new EvidenceDecisionRequest("Verified", null), default));
        Assert.Empty(await db.EvidenceDecisions.ToListAsync());
        var review = await Controller(db, f.Coordinator.Id).Evidence(f.Task.Id, default);
        Assert.True(Assert.Single(Assert.IsType<List<EvidenceItem>>(Assert.IsType<OkObjectResult>(review.Result).Value)).CanReview);
        Assert.IsType<NoContentResult>(await new EvidenceController(db, Access(db, f.Coordinator.Id), config, null!).Decide(evidence.Id, new EvidenceDecisionRequest("Verified", null), default));
        Assert.Equal(f.Coordinator.Id, (await db.EvidenceDecisions.SingleAsync()).DecidedByUserId);
    }

    [Fact]
    public async Task Revoked_review_permission_and_receipt_access_do_not_grant_review()
    {
        await using var db = Db(); var f = await Seed(db);
        var evidence = new EvidenceDocument { TrackingObligationId = f.Task.Id, OriginalFileName = "proof.pdf", StorageKey = "test.pdf", ContentType = "application/pdf", SizeBytes = 10, UploadedByUserId = f.Sender.Id };
        db.Add(evidence); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new EvidenceController(db, Access(db, f.Receiver.Id), new ConfigurationBuilder().Build(), null!).Decide(evidence.Id, new EvidenceDecisionRequest("Verified", null), default));
        var grant = await db.UserRoles.SingleAsync(x => x.UserId == f.Coordinator.Id);
        grant.IsActive = false; await db.SaveChangesAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new EvidenceController(db, Access(db, f.Coordinator.Id), new ConfigurationBuilder().Build(), null!).Decide(evidence.Id, new EvidenceDecisionRequest("Verified", null), default));
        Assert.Empty(await db.EvidenceDecisions.ToListAsync());
    }

    [Fact]
    public async Task BB_receipt_requires_separate_scoped_coordinator_and_receiver_assignment_is_audited()
    {
        await using var db = Db(); var f = await Seed(db);
        Assert.IsType<NoContentResult>(await Controller(db, f.Coordinator.Id).AssignReceiver(f.Task.Id, new AssignReceivingDivisionRequest(f.Receiver.DivisionId), default));
        Assert.Equal("ReceivingDivisionAssigned", (await db.AuditEvents.SingleAsync()).Action);
        f.Task.Type = ObligationType.External; f.Task.ReceivingDivisionId = null; await db.SaveChangesAsync();
        Assert.False(await Access(db, f.Receiver.Id).AuthorizedReceiptObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.True(await Access(db, f.Coordinator.Id).AuthorizedReceiptObligations().AnyAsync(x => x.Id == f.Task.Id));
        Assert.False(await Access(db, f.Sender.Id).AuthorizedReceiptObligations().AnyAsync(x => x.Id == f.Task.Id));
    }

    private static ReceiptRequest Receipt() => new(DateTime.UtcNow.AddMinutes(-15), false, null);
    private static ReportTrackerDbContext Db() => new(new DbContextOptionsBuilder<ReportTrackerDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private static TrackingAccess Access(ReportTrackerDbContext db, Guid actor) => new(db, new Actor(actor));
    private static ObligationOperationsController Controller(ReportTrackerDbContext db, Guid actor) => new(db, Access(db, actor), new ConfigurationBuilder().Build(), null!);
    private sealed record Actor(Guid UserId) : ICurrentUser;
    private sealed record Fixture(TrackingObligation Task, AppUser Sender, AppUser Receiver, AppUser Coordinator, AppUser Stranger);
    private static async Task<Fixture> Seed(ReportTrackerDbContext db)
    {
        var sendingDivision = new Division { Code = "SEND", Name = "Sending" };
        var receivingDivision = new Division { Code = "RECV", Name = "Receiving" };
        var otherDivision = new Division { Code = "OTHER", Name = "Other" };
        AppUser User(string code, Guid division) => new() { EmployeeId = code, DisplayName = code, Email = code + "@example.test", DivisionId = division };
        var sender = User("sender", sendingDivision.Id); var receiver = User("receiver", receivingDivision.Id);
        var coordinator = User("coordinator", sendingDivision.Id); var stranger = User("stranger", otherDivision.Id);
        var report = new ReportDefinition { Code = "RIT", Name = "RIT", OwnerDivisionId = sendingDivision.Id, BbRecipient = "BB" };
        var cycle = new ReportCycle { ReportDefinition = report, ReportDefinitionId = report.Id, PeriodKey = "2026-11", PeriodLabel = "November" };
        var task = new TrackingObligation { Name = "Internal figures", Type = ObligationType.Internal, ReportCycle = cycle, ReportCycleId = cycle.Id,
            AccountableDivisionId = sendingDivision.Id, ReceivingDivisionId = receivingDivision.Id, PrimaryAssigneeId = sender.Id, Recipient = "Receiving",
            ReceiptStatus = ReceiptStatus.AwaitingConfirmation, OriginalDueAtUtc = DateTime.UtcNow, EffectiveDueAtUtc = DateTime.UtcNow };
        task.SendingEvents.Add(new SendingEvent { ActingUserId = sender.Id, ActualSentAtUtc = DateTime.UtcNow.AddHours(-1), Recipient = "Receiving", Channel = "Email" });
        var role = new AppRole { Name = "Coordinator" }; var permission = new Permission { Code = "reports.manage", Name = "Manage reports" };
        db.AddRange(sendingDivision, receivingDivision, otherDivision, sender, receiver, coordinator, stranger, task, role, permission,
            new ResponsibilityAssignment { ReportDefinitionId = report.Id, DivisionId = receivingDivision.Id,
                PrimaryAssigneeId = receiver.Id, ResponsibilityType = TrackingAccess.ComponentReceiverResponsibility,
                EffectiveFromUtc = DateTime.UtcNow.AddDays(-1) },
            new RolePermission { RoleId = role.Id, PermissionId = permission.Id },
            new UserRole { UserId = sender.Id, RoleId = role.Id},
            new UserRole { UserId = coordinator.Id, RoleId = role.Id});
        await db.SaveChangesAsync(); await AccessControlSeed.PrepareAsync(db, true); await db.SaveChangesAsync(); return new(task, sender, receiver, coordinator, stranger);
    }
}

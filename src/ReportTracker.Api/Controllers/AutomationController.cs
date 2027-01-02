using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReportTracker.Application.Abstractions;
using ReportTracker.Application.Contracts;
using ReportTracker.Infrastructure.Services;
using ReportTracker.Infrastructure.Persistence;

namespace ReportTracker.Api.Controllers;

[ApiController, Authorize, Route("api/automation")]
public sealed class AutomationController(ICycleGenerationService generator, TrackingAccess access, ReportTrackerDbContext db) : ControllerBase
{
    [HttpPost("reports/{reportId:guid}/cycle")]
    public async Task<ActionResult<GenerateCycleResult>> GenerateOne(Guid reportId, CancellationToken ct)
    {
        await access.RequireAsync(AccessPermissions.Cycles, ct);
        return Ok(await generator.GenerateOneAsync(reportId, ct));
    }

    [HttpPost("generate-cycles")]
    public async Task<ActionResult<GenerationResult>> GenerateCycles(CancellationToken ct)
    {
        await access.RequireAsync(AccessPermissions.Reference, ct);
        return BulkGenerationDisabled();
    }

    [HttpGet("yearly-cycles/preview")]
    public async Task<ActionResult<YearlyCyclePreview>> PreviewYear([FromQuery] int year, [FromQuery] Guid? reportId, CancellationToken ct)
    {
        await AuthorizeYearlyGeneration(reportId, ct);
        return Ok(await generator.PreviewYearAsync(year, reportId, ct));
    }

    [HttpPost("yearly-cycles")]
    public async Task<ActionResult<YearlyCycleGenerationResult>> GenerateYear(
        GenerateYearlyCyclesRequest request, CancellationToken ct)
    {
        await AuthorizeYearlyGeneration(request.ReportId, ct);
        return BulkGenerationDisabled();
    }

    private ConflictObjectResult BulkGenerationDisabled() => Conflict(new ProblemDetails
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Bulk cycle generation is disabled.",
        Detail = "Use Create manually for the first cycle and Generate cycle after final submission is complete."
    });

    private async Task AuthorizeYearlyGeneration(Guid? reportId, CancellationToken ct)
    {
        await access.EnsureActiveAsync(ct);
        if (await access.HasAsync(AccessPermissions.Reference, ct)) return;
        if (!reportId.HasValue)
        {
            await access.RequireAsync(AccessPermissions.Reference, ct);
            return;
        }
        var report = await db.ReportDefinitions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == reportId.Value, ct)
            ?? throw new TrackingValidationException("Choose an active report.");
        await access.RequireAsync(AccessPermissions.Cycles, ct);
    }
}

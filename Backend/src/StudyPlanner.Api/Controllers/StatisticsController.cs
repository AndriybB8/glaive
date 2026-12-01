using Microsoft.AspNetCore.Mvc;
using StudyPlanner.Application.Statistics;

namespace StudyPlanner.Api.Controllers;

[ApiController]
[Route("api/statistics")]
public sealed class StatisticsController(StatisticsService statisticsService) : ControllerBase
{
    /// <summary>
    /// Podsumowanie postępów w nauce, np. GET api/statistics/summary?from=2026-11-01&amp;to=2026-11-30&amp;timeZone=Europe/Warsaw.
    /// </summary>
    [HttpGet("summary")]
    public async Task<ActionResult<StatisticsSummaryDto>> GetSummary(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? timeZone,
        CancellationToken cancellationToken)
    {
        var result = await statisticsService.GetSummaryAsync(from, to, timeZone, cancellationToken);
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        var problem = new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = result.Error!.Message };
        return new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
    }
}

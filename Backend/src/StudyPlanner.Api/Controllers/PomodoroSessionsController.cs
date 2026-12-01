using Microsoft.AspNetCore.Mvc;
using StudyPlanner.Application.Pomodoro;

namespace StudyPlanner.Api.Controllers;

[ApiController]
[Route("api/pomodoro-sessions")]
public sealed class PomodoroSessionsController(PomodoroSessionService sessionService) : ControllerBase
{
    /// <summary>
    /// Zapisuje ukończoną sesję pracy. 201 – nowa sesja, 200 – ta sama sesja była już zapisana (np. przez drugą kartę).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<PomodoroSessionDto>> Record(RecordPomodoroSessionRequest request, CancellationToken cancellationToken)
    {
        var result = await sessionService.RecordAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            var problem = new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = result.Error!.Message };
            return new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
        }

        var recorded = result.Value!;
        return recorded.Created
            ? StatusCode(StatusCodes.Status201Created, recorded.Session)
            : Ok(recorded.Session);
    }
}

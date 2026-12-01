using Microsoft.AspNetCore.Mvc;
using StudyPlanner.Application.Notifications;

namespace StudyPlanner.Api.Controllers;

[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController(NotificationService notificationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await notificationService.GetAllAsync(cancellationToken));
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
    {
        return Ok(await notificationService.GetUnreadCountAsync(cancellationToken));
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        var result = await notificationService.MarkAsReadAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : ToErrorResponse(result.Error!);
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        await notificationService.MarkAllAsReadAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("important")]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetImportant([FromQuery] int limit = 10, CancellationToken cancellationToken = default)
    {
        var effectiveLimit = Math.Clamp(limit, 1, 50);
        return Ok(await notificationService.GetImportantAsync(effectiveLimit, cancellationToken));
    }

    private static ObjectResult ToErrorResponse(NotificationError error)
    {
        var status = error.Type switch
        {
            NotificationErrorType.NotFound => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status400BadRequest,
        };

        var problem = new ProblemDetails { Status = status, Detail = error.Message };
        return new ObjectResult(problem) { StatusCode = status };
    }
}

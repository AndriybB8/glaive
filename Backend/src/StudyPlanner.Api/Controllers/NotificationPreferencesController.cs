using Microsoft.AspNetCore.Mvc;
using StudyPlanner.Application.Notifications;

namespace StudyPlanner.Api.Controllers;

/// <summary>Preferencje powiadomień zalogowanego użytkownika: o czym przypominać i ile dni wcześniej.</summary>
[ApiController]
[Route("api/notification-preferences")]
public sealed class NotificationPreferencesController(NotificationPreferencesService notificationPreferencesService) : ControllerBase
{
    /// <summary>Zapisane preferencje albo domyślne (zadania i wydarzenia, 3 dni wcześniej) z <c>isDefault: true</c>.</summary>
    [HttpGet]
    public async Task<ActionResult<NotificationPreferencesDto>> Get(CancellationToken cancellationToken)
    {
        return Ok(await notificationPreferencesService.GetAsync(cancellationToken));
    }

    /// <summary>Zapisuje pełny zestaw preferencji – przy pierwszym zapisie je tworzy.</summary>
    [HttpPut]
    public async Task<ActionResult<NotificationPreferencesDto>> Update(
        UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var result = await notificationPreferencesService.UpdateAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToErrorResponse(result.Error!);
    }

    private static ObjectResult ToErrorResponse(NotificationPreferencesError error)
    {
        var problem = new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = error.Message };
        return new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
    }
}

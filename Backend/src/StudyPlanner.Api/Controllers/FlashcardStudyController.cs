using Microsoft.AspNetCore.Mvc;
using StudyPlanner.Application.Flashcards;

namespace StudyPlanner.Api.Controllers;

/// <summary>Tryb nauki fiszek: kolejka na dziś i odpowiedzi „wiem” / „nie wiem” (powtórki rozłożone w czasie, SM-2).</summary>
[ApiController]
public sealed class FlashcardStudyController(FlashcardStudyService flashcardStudyService) : ControllerBase
{
    /// <summary>
    /// Talie użytkownika (od najnowszych, jak GET api/flashcard-decks) z licznikami na dziś (nowe, do powtórki, najbliższy termin) – do wyboru talii,
    /// np. GET api/flashcard-decks/study?timeZone=Europe/Warsaw.
    /// </summary>
    [HttpGet("api/flashcard-decks/study")]
    public async Task<ActionResult<IReadOnlyList<FlashcardDeckStudySummaryDto>>> GetDecks(
        [FromQuery] string? timeZone,
        CancellationToken cancellationToken)
    {
        var result = await flashcardStudyService.GetDecksAsync(timeZone, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToErrorResponse(result.Error!);
    }

    /// <summary>
    /// Sesja nauki talii na dziś, np. GET api/flashcard-decks/{deckId}/study?timeZone=Europe/Warsaw.
    /// Strefa (IANA, z przeglądarki) wyznacza, kiedy kończy się „dziś”.
    /// </summary>
    [HttpGet("api/flashcard-decks/{deckId:guid}/study")]
    public async Task<ActionResult<FlashcardStudyDto>> GetStudy(
        Guid deckId,
        [FromQuery] string? timeZone,
        CancellationToken cancellationToken)
    {
        var result = await flashcardStudyService.GetStudyAsync(deckId, timeZone, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToErrorResponse(result.Error!);
    }

    /// <summary>Odpowiedź na fiszkę: { "known": true } – „wiem”, { "known": false } – „nie wiem”. Zwraca termin następnej powtórki.</summary>
    [HttpPost("api/flashcards/{id:guid}/reviews")]
    public async Task<ActionResult<FlashcardReviewResultDto>> Review(
        Guid id,
        RecordFlashcardReviewRequest request,
        CancellationToken cancellationToken)
    {
        var result = await flashcardStudyService.ReviewAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToErrorResponse(result.Error!);
    }

    private static ObjectResult ToErrorResponse(FlashcardStudyError error)
    {
        var status = error.Type switch
        {
            FlashcardStudyErrorType.NotFound => StatusCodes.Status404NotFound,
            FlashcardStudyErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };

        var problem = new ProblemDetails { Status = status, Detail = error.Message };
        return new ObjectResult(problem) { StatusCode = status };
    }
}

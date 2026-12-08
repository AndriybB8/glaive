using Microsoft.AspNetCore.Mvc;
using StudyPlanner.Application.Flashcards;

namespace StudyPlanner.Api.Controllers;

[ApiController]
public sealed class FlashcardsController(FlashcardService flashcardService) : ControllerBase
{
    [HttpGet("api/flashcard-decks")]
    public async Task<ActionResult<IReadOnlyList<FlashcardDeckDto>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await flashcardService.GetAllAsync(cancellationToken));
    }

    [HttpGet("api/flashcard-decks/{id:guid}")]
    public async Task<ActionResult<FlashcardDeckWithCardsDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await flashcardService.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToErrorResponse(result.Error!);
    }

    [HttpPost("api/files/{fileId:guid}/flashcard-decks")]
    public async Task<ActionResult<FlashcardDeckWithCardsDto>> Generate(Guid fileId, CancellationToken cancellationToken)
    {
        var result = await flashcardService.GenerateAsync(fileId, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToErrorResponse(result.Error!);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Deck.Id }, result.Value);
    }

    [HttpPut("api/flashcard-decks/{deckId:guid}/flashcards/{cardId:guid}")]
    public async Task<ActionResult<FlashcardDto>> UpdateCard(
        Guid deckId, Guid cardId, UpdateFlashcardRequest request, CancellationToken cancellationToken)
    {
        var result = await flashcardService.UpdateCardAsync(deckId, cardId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToErrorResponse(result.Error!);
    }

    [HttpDelete("api/flashcard-decks/{deckId:guid}/flashcards/{cardId:guid}")]
    public async Task<IActionResult> DeleteCard(Guid deckId, Guid cardId, CancellationToken cancellationToken)
    {
        var result = await flashcardService.DeleteCardAsync(deckId, cardId, cancellationToken);
        return result.IsSuccess ? NoContent() : ToErrorResponse(result.Error!);
    }

    [HttpDelete("api/flashcard-decks/{id:guid}")]
    public async Task<IActionResult> DeleteDeck(Guid id, CancellationToken cancellationToken)
    {
        var result = await flashcardService.DeleteDeckAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : ToErrorResponse(result.Error!);
    }

    private static ObjectResult ToErrorResponse(FlashcardError error)
    {
        var status = error.Type switch
        {
            FlashcardErrorType.NotFound => StatusCodes.Status404NotFound,
            FlashcardErrorType.Conflict => StatusCodes.Status409Conflict,
            FlashcardErrorType.DailyLimitReached => StatusCodes.Status429TooManyRequests,
            FlashcardErrorType.GenerationFailed => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status400BadRequest,
        };

        var problem = new ProblemDetails { Status = status, Detail = error.Message };
        return new ObjectResult(problem) { StatusCode = status };
    }
}

namespace StudyPlanner.Application.Flashcards;

public interface IFlashcardGenerator
{
    Task<IReadOnlyList<GeneratedFlashcard>> GenerateAsync(string sourceText, CancellationToken cancellationToken);
}

public sealed record GeneratedFlashcard(string Question, string Answer);

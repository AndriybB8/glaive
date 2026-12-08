namespace StudyPlanner.Application.TextExtraction;

public interface ITextExtractor
{
    bool CanHandle(string contentType);

    Task<string> ExtractAsync(Stream stream, CancellationToken cancellationToken);
}

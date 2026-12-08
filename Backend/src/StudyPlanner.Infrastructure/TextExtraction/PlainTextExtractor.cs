using StudyPlanner.Application.TextExtraction;

namespace StudyPlanner.Infrastructure.TextExtraction;

public class PlainTextExtractor : ITextExtractor
{
    public bool CanHandle(string type) => type == "text/plain";

    public async Task<string> ExtractAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}

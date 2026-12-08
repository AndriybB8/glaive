namespace StudyPlanner.Application.TextExtraction;

public class TextExtractorResolver(IEnumerable<ITextExtractor> extractors)
{
    public ITextExtractor Resolve(string type) =>
        extractors.FirstOrDefault(e => e.CanHandle(type))
        ?? throw new InvalidOperationException($"Brak ekstraktora dla tekstu dla typu: {type}");
}

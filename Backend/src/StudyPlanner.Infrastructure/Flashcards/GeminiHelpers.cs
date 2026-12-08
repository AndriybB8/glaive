namespace StudyPlanner.Infrastructure.Flashcards;

internal sealed record GeminiRequest(GeminiContent[] Contents, GeminiGenerationConfig GenerationConfig);
internal sealed record GeminiContent(GeminiPart[] Parts);
internal sealed record GeminiPart(string Text);
internal sealed record GeminiGenerationConfig(string ResponseMimeType, object ResponseSchema);
internal sealed record GeminiResponse(GeminiCandidate[]? Candidates);
internal sealed record GeminiCandidate(GeminiContent Content);

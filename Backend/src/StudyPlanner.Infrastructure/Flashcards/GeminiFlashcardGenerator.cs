using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using StudyPlanner.Application.Flashcards;

namespace StudyPlanner.Infrastructure.Flashcards;

public sealed class GeminiFlashcardGenerator(HttpClient httpClient, IConfiguration configuration) : IFlashcardGenerator
{
    private const string Model = "gemini-3.5-flash-lite";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly object ResponseSchema = new
    {
        type = "ARRAY",
        items = new
        {
            type = "OBJECT",
            properties = new
            {
                question = new { type = "STRING" },
                answer = new { type = "STRING" },
            },
            required = new[] { "question", "answer" },
        },
    };

    public async Task<IReadOnlyList<GeneratedFlashcard>> GenerateAsync(string sourceText, CancellationToken cancellationToken)
    {
        var apiKey = configuration["Gemini:ApiKey"]
            ?? throw new InvalidOperationException("Brak Gemini:ApiKey. Ustaw: dotnet user-secrets set \"Gemini:ApiKey\" <klucz>");

        var request = new GeminiRequest(
            Contents: [new GeminiContent([new GeminiPart(BuildPrompt(sourceText))])],
            GenerationConfig: new GeminiGenerationConfig("application/json", ResponseSchema));

        const string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Model}:generateContent";

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(request, options: JsonOptions),
        };
        httpRequest.Headers.Add("X-goog-api-key", apiKey);

        using var response = await httpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<GeminiResponse>(JsonOptions, cancellationToken);
        var text = body?.Candidates?.FirstOrDefault()?.Content.Parts.FirstOrDefault()?.Text
            ?? throw new InvalidOperationException("Gemini nie zwróciło żadnej treści.");

        return JsonSerializer.Deserialize<List<GeneratedFlashcard>>(text, JsonOptions)
            ?? throw new InvalidOperationException("Nie udało się rozpoznać fiszek w odpowiedzi Gemini.");
    }

    private static string BuildPrompt(string sourceText) =>
        $"""
         Jesteś asystentem tworzącym fiszki edukacyjne na podstawie materiału źródłowego (notatki, wykład, podręcznik).

         Przeanalizuj poniższy tekst i wygeneruj zestaw fiszek (pytanie-odpowiedź) pomagających powtórzyć najważniejsze pojęcia i fakty.

         Zasady:
         - Pytania konkretne i jednoznaczne, sprawdzające zrozumienie, nie tylko pojedyncze słowa.
         - Odpowiedzi zwięzłe (1-3 zdania), ale kompletne.
         - Pomiń treści nieistotne merytorycznie (nagłówki, numerację stron, stopki).
         - Wygeneruj od 5 do 15 fiszek, zależnie od ilości materiału — nie twórz sztucznie większej liczby niż uzasadnia treść.
         - Pisz w języku tekstu źródłowego.

         Tekst źródłowy:
         ---
         {sourceText}
         ---
         """;
}

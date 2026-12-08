using System.Text;
using StudyPlanner.Application.TextExtraction;
using UglyToad.PdfPig;

namespace StudyPlanner.Infrastructure.TextExtraction;

public class PdfTextExtractor : ITextExtractor
{
    public bool CanHandle(string type) => type == "application/pdf";

    public Task<string> ExtractAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var document = PdfDocument.Open(stream);
        var builder = new StringBuilder();

        foreach (var page in document.GetPages(cancellationToken))
        {
            builder.AppendLine(page.Text);
        }

        return Task.FromResult(builder.ToString());
    }
}

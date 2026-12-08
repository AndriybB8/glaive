using NPOI.XWPF.Extractor;
using NPOI.XWPF.UserModel;
using StudyPlanner.Application.TextExtraction;

namespace StudyPlanner.Infrastructure.TextExtraction;

public sealed class DocxTextExtractor : ITextExtractor
{
    public bool CanHandle(string contentType) =>
        contentType == "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public Task<string> ExtractAsync(Stream content, CancellationToken cancellationToken)
    {
        using var document = new XWPFDocument(content);
        var extractor = new XWPFWordExtractor(document);

        return Task.FromResult(extractor.Text);
    }
}

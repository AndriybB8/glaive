using NPOI.XWPF.UserModel;
using StudyPlanner.Infrastructure.TextExtraction;

namespace StudyPlanner.UnitTests.TextExtraction;

public class DocxTextExtractorTests
{
    [Fact]
    public void CanHandle_OnlyDocx()
    {
        var extractor = new DocxTextExtractor();

        Assert.True(extractor.CanHandle("application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        Assert.False(extractor.CanHandle("application/msword"));
    }

    [Fact]
    public async Task ExtractAsync_ReturnsParagraphText()
    {
        byte[] bytes;
        using (var document = new XWPFDocument())
        {
            var paragraph = document.CreateParagraph();
            var run = paragraph.CreateRun();
            run.SetText("Treść wykładu o rekurencji.");

            using var buffer = new MemoryStream();
            document.Write(buffer);
            bytes = buffer.ToArray();
        }

        using var stream = new MemoryStream(bytes);
        var extractor = new DocxTextExtractor();

        var result = await extractor.ExtractAsync(stream, CancellationToken.None);

        Assert.Contains("Treść wykładu o rekurencji.", result);
    }
}

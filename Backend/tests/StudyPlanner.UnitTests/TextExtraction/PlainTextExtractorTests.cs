using System.Text;
using StudyPlanner.Infrastructure.TextExtraction;

namespace StudyPlanner.UnitTests.TextExtraction;

public class PlainTextExtractorTests
{
    [Fact]
    public void CanHandle_OnlyTextPlain()
    {
        var extractor = new PlainTextExtractor();

        Assert.True(extractor.CanHandle("text/plain"));
        Assert.False(extractor.CanHandle("application/pdf"));
    }

    [Fact]
    public async Task ExtractAsync_ReturnsStreamContentVerbatim()
    {
        var extractor = new PlainTextExtractor();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("Treść wykładu\ndrugi wiersz"));

        var result = await extractor.ExtractAsync(stream, CancellationToken.None);

        Assert.Equal("Treść wykładu\ndrugi wiersz", result);
    }
}

using StudyPlanner.Application.TextExtraction;

namespace StudyPlanner.UnitTests.TextExtraction;

public class TextExtractorResolverTests
{
    [Fact]
    public void Resolve_ReturnsMatchingExtractor()
    {
        var pdf = new FakeExtractor("application/pdf");
        var txt = new FakeExtractor("text/plain");
        var resolver = new TextExtractorResolver([pdf, txt]);

        var result = resolver.Resolve("text/plain");

        Assert.Same(txt, result);
    }

    [Fact]
    public void Resolve_NoMatch_Throws()
    {
        var resolver = new TextExtractorResolver([new FakeExtractor("application/pdf")]);

        Assert.Throws<InvalidOperationException>(() => resolver.Resolve("image/png"));
    }

    [Fact]
    public void Resolve_ReturnsFirstMatchWhenMultipleHandleSameType()
    {
        var first = new FakeExtractor("text/plain");
        var second = new FakeExtractor("text/plain");
        var resolver = new TextExtractorResolver([first, second]);

        var result = resolver.Resolve("text/plain");

        Assert.Same(first, result);
    }

    private sealed class FakeExtractor(string contentType) : ITextExtractor
    {
        public bool CanHandle(string ct) => ct == contentType;

        public Task<string> ExtractAsync(Stream content, CancellationToken cancellationToken) =>
            Task.FromResult(string.Empty);
    }
}

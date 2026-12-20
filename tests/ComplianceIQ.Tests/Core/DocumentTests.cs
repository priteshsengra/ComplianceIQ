using ComplianceIQ.Core.Entities;

namespace ComplianceIQ.Tests.Core;

public class DocumentTests
{
    [Fact]
    public void Create_WithValidInput_SetsDefaults()
    {
        var now = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);

        var doc = Document.Create("  AML Policy  ", "Some content", now);

        Assert.NotEqual(Guid.Empty, doc.Id);
        Assert.Equal("AML Policy", doc.Title);
        Assert.Equal("Some content", doc.Content);
        Assert.Equal(DocumentStatus.Uploaded, doc.Status);
        Assert.Equal(now, doc.CreatedAtUtc);
        Assert.Empty(doc.Chunks);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankTitle_Throws(string? title)
    {
        Assert.ThrowsAny<ArgumentException>(() => Document.Create(title!, "content"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankContent_Throws(string? content)
    {
        Assert.ThrowsAny<ArgumentException>(() => Document.Create("Title", content!));
    }

    [Fact]
    public void ReplaceChunks_SkipsBlanks_AndNumbersFromZero()
    {
        var doc = Document.Create("Policy", "content");

        doc.ReplaceChunks(new[] { " first ", "   ", "second" });

        Assert.Equal(2, doc.Chunks.Count);
        Assert.Equal(new[] { 0, 1 }, doc.Chunks.Select(c => c.Index));
        Assert.Equal(new[] { "first", "second" }, doc.Chunks.Select(c => c.Text));
        Assert.All(doc.Chunks, c => Assert.Equal(doc.Id, c.DocumentId));
        Assert.Equal(DocumentStatus.Chunked, doc.Status);
    }

    [Fact]
    public void ReplaceChunks_CalledTwice_ReplacesOldChunks()
    {
        var doc = Document.Create("Policy", "content");
        doc.ReplaceChunks(new[] { "a", "b", "c" });

        doc.ReplaceChunks(new[] { "x" });

        Assert.Single(doc.Chunks);
        Assert.Equal("x", doc.Chunks.Single().Text);
    }

    [Fact]
    public void ReplaceChunks_WithNoUsableText_ResetsStatusToUploaded()
    {
        var doc = Document.Create("Policy", "content");
        doc.ReplaceChunks(new[] { "a" });

        doc.ReplaceChunks(new[] { " ", "" });

        Assert.Empty(doc.Chunks);
        Assert.Equal(DocumentStatus.Uploaded, doc.Status);
    }
}
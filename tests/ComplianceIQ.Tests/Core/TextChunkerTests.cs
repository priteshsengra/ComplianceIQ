using ComplianceIQ.Core.Services;

namespace ComplianceIQ.Tests.Core;

public class TextChunkerTests
{
    [Fact]
    public void Split_ShortText_ReturnsSingleChunk()
    {
        var chunks = TextChunker.Split("one two three", maxWords: 10, overlapWords: 2);

        Assert.Single(chunks);
        Assert.Equal("one two three", chunks[0]);
    }

    [Fact]
    public void Split_LongText_ProducesOverlappingChunks()
    {
        var text = string.Join(' ', Enumerable.Range(0, 10).Select(i => $"w{i}"));

        var chunks = TextChunker.Split(text, maxWords: 4, overlapWords: 1);

        Assert.Equal(3, chunks.Count);
        Assert.Equal("w0 w1 w2 w3", chunks[0]);
        Assert.Equal("w3 w4 w5 w6", chunks[1]);
        Assert.Equal("w6 w7 w8 w9", chunks[2]);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 5)]
    [InlineData(5, -1)]
    public void Split_InvalidSizes_Throw(int max, int overlap)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TextChunker.Split("a b c", max, overlap));
    }

    [Fact]
    public void Split_BlankText_Throws()
    {
        Assert.ThrowsAny<ArgumentException>(() => TextChunker.Split("   "));
    }
}
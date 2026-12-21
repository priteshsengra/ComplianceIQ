namespace ComplianceIQ.Core.Services;

public static class TextChunker
{
    /// <summary>Word-based chunking with overlap so ideas crossing a boundary are not lost.</summary>
    public static IReadOnlyList<string> Split(string text, int maxWords = 120, int overlapWords = 20)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (maxWords <= 0) throw new ArgumentOutOfRangeException(nameof(maxWords));
        if (overlapWords < 0 || overlapWords >= maxWords)
            throw new ArgumentOutOfRangeException(nameof(overlapWords));

        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var chunks = new List<string>();
        var step = maxWords - overlapWords;

        for (var start = 0; start < words.Length; start += step)
        {
            var count = Math.Min(maxWords, words.Length - start);
            chunks.Add(string.Join(' ', words, start, count));
            if (start + count >= words.Length) break;
        }

        return chunks;
    }
}
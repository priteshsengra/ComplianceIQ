namespace ComplianceIQ.Core.Entities;

/// <summary>
/// Aggregate root: a compliance document and the chunks derived from it.
/// </summary>
public class Document
{
    private readonly List<Chunk> _chunks = new();

    // Required by EF Core
    private Document() { }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public DocumentStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<Chunk> Chunks => _chunks.AsReadOnly();

    public static Document Create(string title, string content, DateTime? nowUtc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        return new Document
        {
            Id = Guid.CreateVersion7(),
            Title = title.Trim(),
            Content = content,
            Status = DocumentStatus.Uploaded,
            CreatedAtUtc = nowUtc ?? DateTime.UtcNow
        };
    }

    /// <summary>
    /// Replaces all chunks. Blank texts are skipped and indexes are re-numbered from 0.
    /// </summary>
    public void ReplaceChunks(IEnumerable<string> chunkTexts)
    {
        ArgumentNullException.ThrowIfNull(chunkTexts);

        _chunks.Clear();
        var index = 0;
        foreach (var text in chunkTexts)
        {
            if (string.IsNullOrWhiteSpace(text)) continue;
            _chunks.Add(Chunk.Create(Id, index++, text));
        }

        Status = _chunks.Count > 0 ? DocumentStatus.Chunked : DocumentStatus.Uploaded;
    }

    public void MarkEmbedded()
    {
        if (_chunks.Count == 0)
            throw new InvalidOperationException("Cannot mark a document with no chunks as embedded.");

        Status = DocumentStatus.Embedded;
    }
}
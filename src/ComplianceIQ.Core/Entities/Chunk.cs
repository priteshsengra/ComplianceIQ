namespace ComplianceIQ.Core.Entities;

public class Chunk
{
    // Required by EF Core
    private Chunk() { }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public int Index { get; private set; }
    public string Text { get; private set; } = string.Empty;

    internal static Chunk Create(Guid documentId, int index, string text) => new()
    {
        Id = Guid.CreateVersion7(),
        DocumentId = documentId,
        Index = index,
        Text = text.Trim()
    };
}
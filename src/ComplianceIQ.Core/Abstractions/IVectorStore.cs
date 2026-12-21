namespace ComplianceIQ.Core.Abstractions;

public sealed record VectorRecord(
    Guid ChunkId,
    Guid DocumentId,
    string DocumentTitle,
    int Index,
    string Text,
    float[] Vector);

public sealed record ScoredChunk(
    Guid ChunkId,
    Guid DocumentId,
    string DocumentTitle,
    int Index,
    string Text,
    float Score);

public interface IVectorStore
{
    Task UpsertAsync(VectorRecord record, CancellationToken ct = default);
    Task<IReadOnlyList<ScoredChunk>> SearchAsync(float[] queryVector, int topK, CancellationToken ct = default);
}
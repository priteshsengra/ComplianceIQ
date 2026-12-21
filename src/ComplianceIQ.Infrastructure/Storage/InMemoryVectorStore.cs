using System.Collections.Concurrent;
using ComplianceIQ.Core.Abstractions;
using ComplianceIQ.Core.Services;

namespace ComplianceIQ.Infrastructure.Storage;

public class InMemoryVectorStore : IVectorStore
{
    private readonly ConcurrentDictionary<Guid, VectorRecord> _records = new();

    public Task UpsertAsync(VectorRecord record, CancellationToken ct = default)
    {
        _records[record.ChunkId] = record;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ScoredChunk>> SearchAsync(float[] queryVector, int topK, CancellationToken ct = default)
    {
        IReadOnlyList<ScoredChunk> results = _records.Values
            .Select(r => new ScoredChunk(
                r.ChunkId, r.DocumentId, r.DocumentTitle, r.Index, r.Text,
                VectorMath.CosineSimilarity(queryVector, r.Vector)))
            .OrderByDescending(s => s.Score)
            .Take(topK)
            .ToList();

        return Task.FromResult(results);
    }
}
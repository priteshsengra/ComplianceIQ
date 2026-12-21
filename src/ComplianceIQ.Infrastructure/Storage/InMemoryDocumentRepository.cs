using System.Collections.Concurrent;
using ComplianceIQ.Core.Abstractions;
using ComplianceIQ.Core.Entities;

namespace ComplianceIQ.Infrastructure.Storage;

public class InMemoryDocumentRepository : IDocumentRepository
{
    private readonly ConcurrentDictionary<Guid, Document> _documents = new();

    public Task AddAsync(Document document, CancellationToken ct = default)
    {
        _documents[document.Id] = document;
        return Task.CompletedTask;
    }

    public Task<Document?> GetByIdAsync(Guid id, bool includeChunks = false, CancellationToken ct = default)
        => Task.FromResult(_documents.GetValueOrDefault(id));

    public Task<IReadOnlyList<Document>> ListAsync(int skip, int take, CancellationToken ct = default)
    {
        IReadOnlyList<Document> page = _documents.Values
            .OrderBy(d => d.CreatedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToList();
        return Task.FromResult(page);
    }

    public Task UpdateAsync(Document document, CancellationToken ct = default)
    {
        _documents[document.Id] = document;
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(_documents.TryRemove(id, out _));
}
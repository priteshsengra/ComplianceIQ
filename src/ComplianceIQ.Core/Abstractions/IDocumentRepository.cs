using ComplianceIQ.Core.Entities;

namespace ComplianceIQ.Core.Abstractions;

public interface IDocumentRepository
{
    Task AddAsync(Document document, CancellationToken ct = default);
    Task<Document?> GetByIdAsync(Guid id, bool includeChunks = false, CancellationToken ct = default);
    Task<IReadOnlyList<Document>> ListAsync(int skip, int take, CancellationToken ct = default);
    Task UpdateAsync(Document document, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
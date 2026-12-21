using ComplianceIQ.Core.Abstractions;
using ComplianceIQ.Core.Entities;

namespace ComplianceIQ.Core.Services;

public class IngestionService(
    IDocumentRepository repository,
    IEmbeddingService embedder,
    IVectorStore vectorStore)
{
    public async Task<Document> IngestAsync(string title, string content, CancellationToken ct = default)
    {
        var document = Document.Create(title, content);
        document.ReplaceChunks(TextChunker.Split(content));

        foreach (var chunk in document.Chunks)
        {
            var vector = await embedder.EmbedAsync(chunk.Text, ct);
            await vectorStore.UpsertAsync(
                new VectorRecord(chunk.Id, document.Id, document.Title, chunk.Index, chunk.Text, vector), ct);
        }

        document.MarkEmbedded();
        await repository.AddAsync(document, ct);
        return document;
    }
}
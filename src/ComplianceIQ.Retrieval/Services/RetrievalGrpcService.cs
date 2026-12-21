using ComplianceIQ.Contracts;
using ComplianceIQ.Core.Abstractions;
using ComplianceIQ.Core.Services;
using Grpc.Core;

namespace ComplianceIQ.Retrieval.Services;

public class RetrievalGrpcService(
    IngestionService ingestion,
    IEmbeddingService embedder,
    IVectorStore vectorStore,
    IDocumentRepository repository) : RetrievalService.RetrievalServiceBase
{
    public override async Task<IngestReply> IngestDocument(IngestRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Title and content are required."));

        var document = await ingestion.IngestAsync(request.Title, request.Content, context.CancellationToken);

        return new IngestReply
        {
            DocumentId = document.Id.ToString(),
            Title = document.Title,
            ChunkCount = document.Chunks.Count
        };
    }

    public override async Task<SearchReply> Search(SearchRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Query is required."));

        var topK = request.TopK <= 0 ? 4 : Math.Min(request.TopK, 20);
        var queryVector = await embedder.EmbedAsync(request.Query, context.CancellationToken);
        var hits = await vectorStore.SearchAsync(queryVector, topK, context.CancellationToken);

        var reply = new SearchReply();
        reply.Hits.AddRange(hits.Select(h => new SearchHit
        {
            ChunkId = h.ChunkId.ToString(),
            DocumentId = h.DocumentId.ToString(),
            DocumentTitle = h.DocumentTitle,
            Index = h.Index,
            Text = h.Text,
            Score = h.Score
        }));
        return reply;
    }

    public override async Task<ListDocumentsReply> ListDocuments(ListDocumentsRequest request, ServerCallContext context)
    {
        var take = request.Take <= 0 ? 20 : Math.Min(request.Take, 100);
        var documents = await repository.ListAsync(Math.Max(0, request.Skip), take, context.CancellationToken);

        var reply = new ListDocumentsReply();
        reply.Documents.AddRange(documents.Select(d => new DocumentSummary
        {
            Id = d.Id.ToString(),
            Title = d.Title,
            Status = d.Status.ToString(),
            ChunkCount = d.Chunks.Count
        }));
        return reply;
    }
}
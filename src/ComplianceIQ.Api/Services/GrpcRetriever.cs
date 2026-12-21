using ComplianceIQ.Contracts;

namespace ComplianceIQ.Api.Services;

public class GrpcRetriever(RetrievalService.RetrievalServiceClient client) : IRetriever
{
    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string query, int topK, CancellationToken ct)
    {
        var reply = await client.SearchAsync(
            new SearchRequest { Query = query, TopK = topK },
            deadline: DateTime.UtcNow.AddSeconds(5),   // always set a deadline on gRPC calls
            cancellationToken: ct);

        return reply.Hits
            .Select(h => new RetrievedChunk(h.DocumentTitle, h.Index, h.Text, h.Score))
            .ToList();
    }
}
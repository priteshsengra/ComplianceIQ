using ComplianceIQ.Core.Entities;
using ComplianceIQ.Core.Services;
using ComplianceIQ.Infrastructure.Embeddings;
using ComplianceIQ.Infrastructure.Storage;

namespace ComplianceIQ.Tests;

public class RetrievalTests
{
    private readonly HashingEmbeddingService _embedder = new();
    private readonly InMemoryVectorStore _store = new();
    private readonly InMemoryDocumentRepository _repo = new();

    [Fact]
    public async Task Embedder_IsDeterministic_AndNormalised()
    {
        var a = await _embedder.EmbedAsync("Politically exposed persons require enhanced due diligence");
        var b = await _embedder.EmbedAsync("Politically exposed persons require enhanced due diligence");

        Assert.Equal(_embedder.Dimensions, a.Length);
        Assert.Equal(a, b);
        Assert.Equal(1f, MathF.Sqrt(a.Sum(v => v * v)), 3);
    }

    [Fact]
    public async Task Ingest_ThenSearch_ReturnsMostRelevantChunkFirst()
    {
        var ingestion = new IngestionService(_repo, _embedder, _store);

        await ingestion.IngestAsync("PEP Policy",
            "Enhanced due diligence is required for politically exposed persons before onboarding.");
        await ingestion.IngestAsync("Sanctions Policy",
            "Sanctions screening must be performed against all watchlists at customer onboarding.");
        await ingestion.IngestAsync("Privacy Policy",
            "Employees must complete annual data privacy training and report breaches immediately.");

        var query = await _embedder.EmbedAsync("What is required for politically exposed persons?");
        var results = await _store.SearchAsync(query, topK: 2);

        Assert.Equal(2, results.Count);
        Assert.Equal("PEP Policy", results[0].DocumentTitle);
        Assert.True(results[0].Score > results[1].Score);
    }

    [Fact]
    public async Task Ingest_MarksDocumentEmbedded_AndStoresIt()
    {
        var ingestion = new IngestionService(_repo, _embedder, _store);

        var doc = await ingestion.IngestAsync("Policy", "Some compliance text about onboarding.");

        Assert.Equal(DocumentStatus.Embedded, doc.Status);
        Assert.NotNull(await _repo.GetByIdAsync(doc.Id));
    }
}
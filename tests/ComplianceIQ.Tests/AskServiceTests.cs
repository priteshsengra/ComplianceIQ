using ComplianceIQ.Api.Services;

namespace ComplianceIQ.Tests;

public class AskServiceTests
{
    private static readonly RetrievedChunk Pep = new("PEP Policy", 0, "EDD is required for PEPs.", 0.9f);
    private static readonly RetrievedChunk Sanctions = new("Sanctions Policy", 2, "Screen against watchlists.", 0.4f);

    private sealed class FakeRetriever(params RetrievedChunk[] chunks) : IRetriever
    {
        public Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string query, int topK, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<RetrievedChunk>>(chunks);
    }

    private sealed class FakeGenerator(LlmAnswer answer) : IAnswerGenerator
    {
        public int Calls { get; private set; }

        public Task<LlmAnswer> GenerateAsync(string q, IReadOnlyList<RetrievedChunk> ctx, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(answer);
        }
    }

    [Fact]
    public async Task Ask_WithNoRetrievedChunks_DoesNotCallModel()
    {
        var generator = new FakeGenerator(new LlmAnswer(true, "x", [1], "high"));
        var service = new AskService(new FakeRetriever(), generator);

        var result = await service.AskAsync("What is required for PEPs?", 4, default);

        Assert.False(result.Answerable);
        Assert.Equal(0, generator.Calls);
    }

    [Fact]
    public async Task Ask_MapsSourceNumbersToCitations()
    {
        var generator = new FakeGenerator(new LlmAnswer(true, "Do EDD.", [1], "high"));
        var service = new AskService(new FakeRetriever(Pep, Sanctions), generator);

        var result = await service.AskAsync("What is required for PEPs?", 4, default);

        Assert.True(result.Answerable);
        var citation = Assert.Single(result.Citations);
        Assert.Equal("PEP Policy", citation.DocumentTitle);
        Assert.Equal(0, citation.ChunkIndex);
    }

    [Fact]
    public async Task Ask_DropsOutOfRangeCitations()
    {
        var generator = new FakeGenerator(new LlmAnswer(true, "Do EDD.", [1, 7, 0, -2], "medium"));
        var service = new AskService(new FakeRetriever(Pep, Sanctions), generator);

        var result = await service.AskAsync("What is required for PEPs?", 4, default);

        Assert.Single(result.Citations);
    }

    [Fact]
    public async Task Ask_AnswerableButNoValidCitation_IsWithheld()
    {
        var generator = new FakeGenerator(new LlmAnswer(true, "Made-up answer", [9], "high"));
        var service = new AskService(new FakeRetriever(Pep), generator);

        var result = await service.AskAsync("What is required for PEPs?", 4, default);

        Assert.False(result.Answerable);
        Assert.Empty(result.Citations);
        Assert.DoesNotContain("Made-up", result.Answer);
    }

    [Fact]
    public async Task Ask_BlankQuestion_Throws()
    {
        var service = new AskService(new FakeRetriever(Pep), new FakeGenerator(new LlmAnswer(false, "", [], "low")));

        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.AskAsync("  ", 4, default));
    }
}
using ComplianceIQ.Api.Services;

namespace ComplianceIQ.Tests;

public class ExtractiveAnswerGeneratorTests
{
    private readonly ExtractiveAnswerGenerator _generator = new();

    [Fact]
    public async Task Generate_RelevantChunk_IsAnswerableAndCited()
    {
        var context = new[] { new RetrievedChunk("PEP Policy", 0, "EDD is required for PEPs.", 0.45f) };

        var answer = await _generator.GenerateAsync("What is required for PEPs?", context, default);

        Assert.True(answer.Answerable);
        Assert.Equal("EDD is required for PEPs.", answer.Answer);
        Assert.Equal(new[] { 1 }, answer.Sources);
        Assert.Equal("medium", answer.Confidence);
    }

    [Fact]
    public async Task Generate_AllChunksBelowThreshold_IsNotAnswerable()
    {
        var context = new[] { new RetrievedChunk("Privacy Policy", 0, "Annual training.", 0.05f) };

        var answer = await _generator.GenerateAsync("What is the dress code?", context, default);

        Assert.False(answer.Answerable);
        Assert.Empty(answer.Sources);
    }

    [Fact]
    public async Task Generate_PicksBestChunk_AndKeepsOriginalPassageNumber()
    {
        var context = new[]
        {
            new RetrievedChunk("A", 0, "weak match", 0.25f),
            new RetrievedChunk("B", 3, "strong match", 0.80f)
        };

        var answer = await _generator.GenerateAsync("question", context, default);

        Assert.Equal("strong match", answer.Answer);
        Assert.Equal(2, answer.Sources[0]);   // passage number 2 = second item sent
        Assert.Equal("high", answer.Confidence);
    }
}
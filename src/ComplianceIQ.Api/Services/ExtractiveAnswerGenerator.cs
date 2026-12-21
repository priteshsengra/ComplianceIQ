namespace ComplianceIQ.Api.Services;

/// <summary>
/// Offline stand-in for the LLM so the pipeline can run without an API key or credits.
/// It does NOT generate text: it returns the best-matching chunk and cites it.
/// </summary>
public class ExtractiveAnswerGenerator : IAnswerGenerator
{
    public const float MinScore = 0.2f;

    public Task<LlmAnswer> GenerateAsync(
        string question, IReadOnlyList<RetrievedChunk> context, CancellationToken ct)
    {
        var relevant = context
            .Select((chunk, i) => (Chunk: chunk, Number: i + 1))
            .Where(x => x.Chunk.Score >= MinScore)
            .OrderByDescending(x => x.Chunk.Score)
            .Take(2)
            .ToList();

        if (relevant.Count == 0)
            return Task.FromResult(new LlmAnswer(
                false, "I could not find this in the ingested documents.", [], "low"));

        var best = relevant[0];
        var confidence = best.Chunk.Score >= 0.5f ? "high"
                       : best.Chunk.Score >= 0.3f ? "medium"
                       : "low";

        return Task.FromResult(new LlmAnswer(
            true, best.Chunk.Text, relevant.Select(x => x.Number).ToList(), confidence));
    }
}
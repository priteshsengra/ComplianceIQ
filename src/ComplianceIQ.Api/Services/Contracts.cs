namespace ComplianceIQ.Api.Services;

public sealed record RetrievedChunk(string DocumentTitle, int Index, string Text, float Score);

public sealed record LlmAnswer(bool Answerable, string Answer, IReadOnlyList<int> Sources, string Confidence);

public sealed record Citation(string DocumentTitle, int ChunkIndex, string Excerpt, float Score);

public sealed record AskResponse(string Answer, bool Answerable, string Confidence, IReadOnlyList<Citation> Citations);

public interface IRetriever
{
    Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string query, int topK, CancellationToken ct);
}

public interface IAnswerGenerator
{
    Task<LlmAnswer> GenerateAsync(string question, IReadOnlyList<RetrievedChunk> context, CancellationToken ct);
}
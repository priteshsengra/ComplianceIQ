namespace ComplianceIQ.Api.Services;

public class AskService(IRetriever retriever, IAnswerGenerator generator)
{
    public async Task<AskResponse> AskAsync(string question, int topK, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);

        var chunks = await retriever.SearchAsync(question, topK, ct);
        if (chunks.Count == 0)
            return new AskResponse("No documents have been ingested yet.", false, "low", []);

        var llm = await generator.GenerateAsync(question, chunks, ct);

        // Guardrail: keep only citations that point at passages we really sent.
        var citations = llm.Sources
            .Distinct()
            .Where(n => n >= 1 && n <= chunks.Count)
            .Select(n => chunks[n - 1])
            .Select(c => new Citation(c.DocumentTitle, c.Index, Excerpt(c.Text), c.Score))
            .ToList();

        // Guardrail: an "answerable" answer with no valid source is withheld.
        if (llm.Answerable && citations.Count == 0)
            return new AskResponse(
                "The answer could not be tied to a source document, so it was withheld.", false, "low", []);

        return new AskResponse(llm.Answer, llm.Answerable, llm.Confidence, citations);
    }

    private static string Excerpt(string text) => text.Length <= 200 ? text : text[..200] + "...";
}
namespace ComplianceIQ.Core.Services;

/// <summary>
/// Retrieval quality metrics. With one relevant document per question,
/// Hit Rate@K equals Recall@K.
/// </summary>
public static class RetrievalMetrics
{
    /// <summary>1-based rank of the first relevant result, or null if it is not retrieved.</summary>
    public static int? FirstRelevantRank(IReadOnlyList<string> retrieved, string expected)
    {
        for (var i = 0; i < retrieved.Count; i++)
            if (string.Equals(retrieved[i], expected, StringComparison.OrdinalIgnoreCase))
                return i + 1;

        return null;
    }

    public static double HitRateAtK(IReadOnlyCollection<int?> ranks, int k)
        => ranks.Count == 0 ? 0 : ranks.Count(r => r.HasValue && r.Value <= k) / (double)ranks.Count;

    public static double MeanReciprocalRank(IReadOnlyCollection<int?> ranks)
        => ranks.Count == 0 ? 0 : ranks.Average(r => r.HasValue ? 1.0 / r.Value : 0.0);
}
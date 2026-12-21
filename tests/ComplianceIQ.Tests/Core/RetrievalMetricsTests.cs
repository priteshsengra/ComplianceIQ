using ComplianceIQ.Core.Services;

namespace ComplianceIQ.Tests.Core;

public class RetrievalMetricsTests
{
    [Fact]
    public void FirstRelevantRank_Found_ReturnsOneBasedRank()
        => Assert.Equal(2, RetrievalMetrics.FirstRelevantRank(new[] { "A", "B", "C" }, "B"));

    [Fact]
    public void FirstRelevantRank_IsCaseInsensitive()
        => Assert.Equal(1, RetrievalMetrics.FirstRelevantRank(new[] { "PEP Policy" }, "pep policy"));

    [Fact]
    public void FirstRelevantRank_NotFound_ReturnsNull()
        => Assert.Null(RetrievalMetrics.FirstRelevantRank(new[] { "A", "B" }, "Z"));

    [Fact]
    public void HitRateAtK_CountsOnlyRanksWithinK()
    {
        var ranks = new int?[] { 1, 2, null, 5 };

        Assert.Equal(0.5, RetrievalMetrics.HitRateAtK(ranks, 3), 3);
    }

    [Fact]
    public void MeanReciprocalRank_AveragesInverseRanks()
    {
        var ranks = new int?[] { 1, 2, null, 5 };

        Assert.Equal(0.425, RetrievalMetrics.MeanReciprocalRank(ranks), 3);
    }

    [Fact]
    public void Metrics_WithNoQuestions_AreZero()
    {
        var ranks = Array.Empty<int?>();

        Assert.Equal(0, RetrievalMetrics.HitRateAtK(ranks, 3));
        Assert.Equal(0, RetrievalMetrics.MeanReciprocalRank(ranks));
    }
}
using ComplianceIQ.Core.Services;

namespace ComplianceIQ.Tests.Core;

public class VectorMathTests
{
    [Fact]
    public void Cosine_IdenticalVectors_IsOne()
        => Assert.Equal(1f, VectorMath.CosineSimilarity(new[] { 1f, 2f, 3f }, new[] { 1f, 2f, 3f }), 4);

    [Fact]
    public void Cosine_OrthogonalVectors_IsZero()
        => Assert.Equal(0f, VectorMath.CosineSimilarity(new[] { 1f, 0f }, new[] { 0f, 1f }), 4);

    [Fact]
    public void Cosine_ZeroVector_IsZero()
        => Assert.Equal(0f, VectorMath.CosineSimilarity(new[] { 0f, 0f }, new[] { 1f, 1f }));

    [Fact]
    public void Cosine_DifferentLengths_Throws()
        => Assert.Throws<ArgumentException>(() => VectorMath.CosineSimilarity(new[] { 1f }, new[] { 1f, 2f }));
}
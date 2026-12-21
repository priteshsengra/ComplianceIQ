using System.Text.RegularExpressions;
using ComplianceIQ.Core.Abstractions;

namespace ComplianceIQ.Infrastructure.Embeddings;

/// <summary>
/// Local, key-free embedder for the POC: hashes words into a fixed-size vector (bag of words),
/// then L2-normalises it. Lexical, not semantic. Swap for a real model behind IEmbeddingService.
/// </summary>
public partial class HashingEmbeddingService(int dimensions = 512) : IEmbeddingService
{
    public int Dimensions { get; } = dimensions;

    public Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        var vector = new float[Dimensions];

        foreach (Match match in WordRegex().Matches(text.ToLowerInvariant()))
        {
            var token = match.Value;
            if (token.Length < 3) continue;
            vector[(int)(Fnv1a(token) % (uint)Dimensions)] += 1f;
        }

        var norm = MathF.Sqrt(vector.Sum(v => v * v));
        if (norm > 0)
            for (var i = 0; i < vector.Length; i++) vector[i] /= norm;

        return Task.FromResult(vector);
    }

    // Stable across runs (string.GetHashCode is randomised per process)
    private static uint Fnv1a(string s)
    {
        var hash = 2166136261u;
        foreach (var c in s)
        {
            hash ^= c;
            hash *= 16777619u;
        }
        return hash;
    }

    [GeneratedRegex("[a-z0-9]+")]
    private static partial Regex WordRegex();
}
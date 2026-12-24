using System;
using SlidingRank.FastOps;

namespace GameAI.Net.Utility
{
    /// <summary>
    /// High-throughput utility scoring for many agents:
    /// score[i] = dot(features[i],weights)
    /// Uses SlidingRank.FastOps SIMD dot.
    /// </summary>
    public static class UtilityScorer
    {
        /// <summary>
        /// Compute dot(features.Row(i),weights) for i in [0..Count).
        /// features:EmbeddingMatrix where Dim == weights.Length.
        /// outScores length must be >= features.Count.
        /// </summary>
        public static void ScoreAll(in EmbeddingMatrix features, ReadOnlySpan<float> weights, Span<float> outScores)
        {
            if (weights.Length != features.Dim) throw new ArgumentException("weights dim mismatch");
            if (outScores.Length < features.Count) throw new ArgumentException("outScores too small");

            // Use SIMD dot from SlidingRank.FastOps
            ReadOnlySpan<float> data = features.Data;
            int dim = features.Dim;

            for (int i = 0; i < features.Count; i++)
            {
                int off = i * dim;
                outScores[i] = SimdFloatMath.Dot(data, off, weights, 0, dim);
            }
        }

        /// <summary>
        /// Compute score for one agent row.
        /// </summary>
        public static float ScoreOne(in EmbeddingMatrix features, int rowIndex, ReadOnlySpan<float> weights)
        {
            if ((uint)rowIndex >= (uint)features.Count) throw new ArgumentOutOfRangeException(nameof(rowIndex));
            if (weights.Length != features.Dim) throw new ArgumentException("weights dim mismatch");

            int off = rowIndex * features.Dim;
            return SimdFloatMath.Dot(features.Data, off, weights, 0, features.Dim);
        }
    }
}

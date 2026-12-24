using SlidingRank.FastOps;
using System;
using System.Threading.Tasks;

namespace GameAI.Net.Utility
{
    public static class UtilityScorerParallel
    {
        public static void ScoreAllParallel(
        in EmbeddingMatrix features,
        float[] weights,
        float[] outScores,
        int maxDegreeOfParallelism = 0,
        int minCountForParallel = 50_000)
        {
            if (weights.Length != features.Dim) throw new ArgumentException("weights dim mismatch");
            if (outScores.Length < features.Count) throw new ArgumentException("outScores too small");

            int n = features.Count;
            if (n < minCountForParallel)
            {
                UtilityScorer.ScoreAll(features, weights, outScores);
                return;
            }

            int dim = features.Dim;
            var data = features.Data;

            var po = new ParallelOptions
            {
                MaxDegreeOfParallelism = maxDegreeOfParallelism > 0 ? maxDegreeOfParallelism : Environment.ProcessorCount
            };

            System.Threading.Tasks.Parallel.For(0, n, po, i =>
            {
                int off = i * dim;
                outScores[i] = SimdFloatMath.Dot(data, off, weights, 0, dim);
            });
        }
    }
}

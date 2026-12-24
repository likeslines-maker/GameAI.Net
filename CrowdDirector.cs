using System;
using System.Buffers;
using System.Collections.Generic;

namespace GameAI.Net.Crowd
{
    public static class CrowdDirector
    {
        public readonly struct Candidate
        {
            public readonly int Id;
            public readonly int Group;
            public readonly float Score;
            public Candidate(int id, int group, float score) { Id = id; Group = group; Score = score; }
        }

        /// <summary>
        /// Zero-alloc selection into output span.
        /// Returns number of written ids.
        /// Output must have capacity >= sum(quotas).
        /// </summary>
        /// 

        private static int SelectWithQuotasIntoSmall(
 ReadOnlySpan<Candidate> candidates,
 ReadOnlySpan<int> groupQuotas,
 Span<int> output,
 int totalQuota)
        {
            int groups = groupQuotas.Length;

            Span<int> baseOff = stackalloc int[groups];
            Span<int> qArr = stackalloc int[groups];
            Span<int> cntArr = stackalloc int[groups];
            Span<float> minSc = stackalloc float[groups];
            Span<int> minPos = stackalloc int[groups];

            int off = 0;
            for (int g = 0; g < groups; g++)
            {
                int q = groupQuotas[g] > 0 ? groupQuotas[g] : 0;
                qArr[g] = q;
                baseOff[g] = off;
                cntArr[g] = 0;
                minSc[g] = float.PositiveInfinity;
                minPos[g] = -1;
                off += q;
            }

            Span<int> topIds = stackalloc int[128];
            Span<float> topScores = stackalloc float[128];

            for (int i = 0; i < candidates.Length; i++)
            {
                var c = candidates[i];
                int g = c.Group;
                if ((uint)g >= (uint)groups) continue;

                int q = qArr[g];
                if (q <= 0) continue;

                int baseIdx = baseOff[g];
                int cnt = cntArr[g];

                if (cnt < q)
                {
                    int pos = baseIdx + cnt;
                    topIds[pos] = c.Id;
                    topScores[pos] = c.Score;
                    cntArr[g] = cnt + 1;

                    if (cnt == 0 || c.Score < minSc[g])
                    {
                        minSc[g] = c.Score;
                        minPos[g] = cnt;
                    }
                }
                else if (c.Score > minSc[g])
                {
                    int replacePos = baseIdx + minPos[g];
                    topIds[replacePos] = c.Id;
                    topScores[replacePos] = c.Score;

                    float m = topScores[baseIdx];
                    int mp = 0;
                    for (int k = 1; k < q; k++)
                    {
                        float s = topScores[baseIdx + k];
                        if (s < m) { m = s; mp = k; }
                    }
                    minSc[g] = m;
                    minPos[g] = mp;
                }
            }

            int written = 0;
            for (int g = 0; g < groups; g++)
            {
                int cnt = cntArr[g];
                int baseIdx = baseOff[g];
                for (int i = 0; i < cnt; i++)
                    output[written++] = topIds[baseIdx + i];
            }

            return written;
        }

        public static int SelectWithQuotasInto(
        ReadOnlySpan<Candidate> candidates,
        ReadOnlySpan<int> groupQuotas,
        Span<int> output)
        {
            int groups = groupQuotas.Length;

            int totalQuota = 0;
            for (int g = 0; g < groups; g++)
            {
                int q = groupQuotas[g];
                if (q > 0) totalQuota += q;
            }
            if (totalQuota <= 128 && groupQuotas.Length <= 16)
            {
                return SelectWithQuotasIntoSmall(candidates, groupQuotas, output, totalQuota);
            }

            if (output.Length < totalQuota)
                throw new ArgumentException("output is too small for quotas");

            // prefix offsets
            Span<int> baseOff = groups <= 64 ? stackalloc int[groups] : new int[groups];
            Span<int> qArr = groups <= 64 ? stackalloc int[groups] : new int[groups];
            Span<int> cntArr = groups <= 64 ? stackalloc int[groups] : new int[groups];
            Span<float> minSc = groups <= 64 ? stackalloc float[groups] : new float[groups];
            Span<int> minPos = groups <= 64 ? stackalloc int[groups] : new int[groups];

            int off = 0;
            for (int g = 0; g < groups; g++)
            {
                int q = groupQuotas[g] > 0 ? groupQuotas[g] : 0;
                qArr[g] = q;
                baseOff[g] = off;
                cntArr[g] = 0;
                minSc[g] = float.PositiveInfinity;
                minPos[g] = -1;
                off += q;
            }

            // pooled buffers for per-group tops (flattened)
            int[] topIds = ArrayPool<int>.Shared.Rent(Math.Max(1, totalQuota));
            float[] topScores = ArrayPool<float>.Shared.Rent(Math.Max(1, totalQuota));

            try
            {
                for (int i = 0; i < candidates.Length; i++)
                {
                    var c = candidates[i];
                    int g = c.Group;
                    if ((uint)g >= (uint)groups) continue;

                    int q = qArr[g];
                    if (q <= 0) continue;

                    int baseIdx = baseOff[g];
                    int cnt = cntArr[g];

                    if (cnt < q)
                    {
                        int pos = baseIdx + cnt;
                        topIds[pos] = c.Id;
                        topScores[pos] = c.Score;
                        cntArr[g] = cnt + 1;

                        if (cnt == 0 || c.Score < minSc[g])
                        {
                            minSc[g] = c.Score;
                            minPos[g] = cnt; // within group
                        }
                    }
                    else if (c.Score > minSc[g])
                    {
                        int replacePos = baseIdx + minPos[g];
                        topIds[replacePos] = c.Id;
                        topScores[replacePos] = c.Score;

                        // recompute min within group
                        float m = topScores[baseIdx];
                        int mp = 0;
                        for (int k = 1; k < q; k++)
                        {
                            float s = topScores[baseIdx + k];
                            if (s < m) { m = s; mp = k; }
                        }
                        minSc[g] = m;
                        minPos[g] = mp;
                    }
                }

                // write to output
                int written = 0;
                for (int g = 0; g < groups; g++)
                {
                    int q = qArr[g];
                    int cnt = cntArr[g];
                    int baseIdx = baseOff[g];

                    for (int i = 0; i < cnt; i++)
                        output[written++] = topIds[baseIdx + i];
                }
                return written;
            }
            finally
            {
                ArrayPool<int>.Shared.Return(topIds, clearArray: false);
                ArrayPool<float>.Shared.Return(topScores, clearArray: false);
            }
        }

        // (Optional) keep your old allocating API for convenience
        public static List<int> SelectWithQuotas(
        ReadOnlySpan<Candidate> candidates,
        ReadOnlySpan<int> groupQuotas)
        {
            int total = 0;
            for (int i = 0; i < groupQuotas.Length; i++)
                if (groupQuotas[i] > 0) total += groupQuotas[i];

            int[] tmp = new int[Math.Max(1, total)];
            int written = SelectWithQuotasInto(candidates, groupQuotas, tmp);
            var res = new List<int>(written);
            for (int i = 0; i < written; i++) res.Add(tmp[i]);
            return res;
        }
    }
}

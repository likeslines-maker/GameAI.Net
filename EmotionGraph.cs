using System;

namespace GameAI.Net.Emotion
{
    public sealed class EmotionGraph
    {
        // CSR-like adjacency
        private readonly int[] _start;
        private readonly int[] _to;
        private readonly float[] _w;

        // emotion value per npc
        private readonly float[] _emotion;

        // reused delta buffer (no ArrayPool overhead)
        private readonly float[] _delta;

        public int Count => _emotion.Length;

        public EmotionGraph(int npcCount, int[] start, int[] to, float[] w)
        {
            _emotion = new float[npcCount];
            _delta = new float[npcCount];

            _start = start ?? throw new ArgumentNullException(nameof(start));
            _to = to ?? throw new ArgumentNullException(nameof(to));
            _w = w ?? throw new ArgumentNullException(nameof(w));

            if (_to.Length != _w.Length) throw new ArgumentException("to/w length mismatch");
            if (_start.Length != npcCount + 1) throw new ArgumentException("start length must be npcCount+1");
        }

        public float Get(int npc) => _emotion[npc];
        public void Set(int npc, float value) => _emotion[npc] = value;

        /// <summary>
        /// One-step propagation:
        /// delta[dst] += (emotion[src]-emotion[dst])  w  dt
        /// then emotion = (emotion + delta) * damping
        /// </summary>
        public void Step(float dt, float damping = 0.98f)
        {
            int n = _emotion.Length;
            Array.Clear(_delta, 0, n);

            for (int src = 0; src < n; src++)
            {
                float es = _emotion[src];
                int a = _start[src];
                int b = _start[src + 1];

                for (int ei = a; ei < b; ei++)
                {
                    int dst = _to[ei];
                    float ed = _emotion[dst];
                    float infl = (es - ed) * _w[ei] * dt;
                    _delta[dst] += infl;
                }
            }

            for (int i = 0; i < n; i++)
                _emotion[i] = (_emotion[i] + _delta[i]) * damping;
        }

        public void StepActive(ReadOnlySpan<int> activeSources, float dt, float damping = 0.98f)
        {
            int n = _emotion.Length;
            Array.Clear(_delta, 0, n);

            for (int si = 0; si < activeSources.Length; si++)
            {
                int src = activeSources[si];
                if ((uint)src >= (uint)n) continue;

                float es = _emotion[src];
                int a = _start[src];
                int b = _start[src + 1];

                for (int ei = a; ei < b; ei++)
                {
                    int dst = _to[ei];
                    float ed = _emotion[dst];
                    float infl = (es - ed) * _w[ei] * dt;
                    _delta[dst] += infl;
                }
            }

            for (int i = 0; i < n; i++)
                _emotion[i] = (_emotion[i] + _delta[i]) * damping;
        }


        

    }
}

using System;

namespace GameAI.Net.Core
{
    /// <summary>
    /// Cache-friendly blackboard storage for many agents (Structure-of-Arrays).
    /// floats are stored as:base = agent*FloatSlots,index = base+key.
    /// ints similarly.
    /// </summary>
    public sealed class BlackboardSoA
    {
        private readonly float[] _floats;
        private readonly int[] _ints;

        public int AgentCount { get; }
        public int FloatSlots { get; }
        public int IntSlots { get; }

        public BlackboardSoA(int agentCount, int floatSlots, int intSlots)
        {
            if (agentCount <= 0) throw new ArgumentOutOfRangeException(nameof(agentCount));
            if (floatSlots < 0) throw new ArgumentOutOfRangeException(nameof(floatSlots));
            if (intSlots < 0) throw new ArgumentOutOfRangeException(nameof(intSlots));

            AgentCount = agentCount;
            FloatSlots = floatSlots;
            IntSlots = intSlots;

            _floats = floatSlots == 0 ? Array.Empty<float>() : new float[agentCount * floatSlots];
            _ints = intSlots == 0 ? Array.Empty<int>() : new int[agentCount * intSlots];
        }

        public float GetFloat(int agent, int key) => _floats[agent * FloatSlots + key];
        public void SetFloat(int agent, int key, float v) => _floats[agent * FloatSlots + key] = v;

        public int GetInt(int agent, int key) => _ints[agent * IntSlots + key];
        public void SetInt(int agent, int key, int v) => _ints[agent * IntSlots + key] = v;
    }
}

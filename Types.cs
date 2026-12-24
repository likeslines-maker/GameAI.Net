using System;
using System.Diagnostics;

namespace GameAI.Net.Core
{
    public enum NodeStatus : byte
    {
        Failure = 0,
        Success = 1,
        Running = 2
    }

    public readonly struct NpcId
    {
        public readonly int Value;
        public NpcId(int value) => Value = value;
        public override string ToString() => Value.ToString();
    }

    /// <summary>Контекст тика. Должен быть максимально лёгким.</summary>
    public readonly ref struct TickContext
    {
        public readonly float DeltaTime;
        public readonly Blackboard Blackboard;
        public TickContext(float deltaTime, Blackboard blackboard)
        {
            DeltaTime = deltaTime;
            Blackboard = blackboard;
        }
    }

    public sealed class EngineMetrics
    {
        public long TicksTotal;
        public long NodesEvaluated;
        public long ActionsExecuted;

        public double LastTickMs;
        public double AvgTickMs;

        internal void RecordTick(long startTicks, long endTicks, long nodes, long actions)
        {
            TicksTotal++;
            NodesEvaluated += nodes;
            ActionsExecuted += actions;

            double ms = (endTicks - startTicks) * 1000.0 / Stopwatch.Frequency;
            LastTickMs = ms;
            AvgTickMs = AvgTickMs == 0 ? ms : (AvgTickMs * 0.95 + ms * 0.05);
        }
    }
}

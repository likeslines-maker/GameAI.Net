using System;
using System.Diagnostics;
using GameAI.Net.Core;
using GameAI.Net.FastCalc;

namespace GameAI.Net.BehaviorTree
{
    public enum NodeKind : byte
    {
        Selector,
        Sequence,
        Condition,
        Action
    }

    public readonly struct Node
    {
        public readonly NodeKind Kind;
        public readonly int A; // meaning depends on kind
        public readonly int B; // meaning depends on kind

        public Node(NodeKind kind, int a, int b)
        {
            Kind = kind;
            A = a;
            B = b;
        }
    }

    public interface IActionHandler
    {
        /// <summary>Выполнить действие. Должно быть без аллокаций.</summary>
        NodeStatus Execute(int actionId, in TickContext ctx);
    }

    /// <summary>
    /// BehaviorTree:узлы в массиве + дети как диапазоны в отдельном массиве.
    /// Никаких объектов node'ов в runtime.
    /// </summary>
    public sealed class BehaviorTree
    {
        private readonly Node[] _nodes;
        private readonly int[] _children; // packed children indices
        private readonly int[] _childStart;
        private readonly int[] _childCount;

        private readonly ConditionProgram[] _conditions;
        private readonly IActionHandler _actions;

        public EngineMetrics Metrics { get; } = new();

        public BehaviorTree(
        Node[] nodes,
        int[] children,
        int[] childStart,
        int[] childCount,
        ConditionProgram[] conditions,
        IActionHandler actions)
        {
            _nodes = nodes ?? throw new ArgumentNullException(nameof(nodes));
            _children = children ?? throw new ArgumentNullException(nameof(children));
            _childStart = childStart ?? throw new ArgumentNullException(nameof(childStart));
            _childCount = childCount ?? throw new ArgumentNullException(nameof(childCount));
            _conditions = conditions ?? Array.Empty<ConditionProgram>();
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
        }

        public NodeStatus Tick(in TickContext ctx)
        {
            long t0 = Stopwatch.GetTimestamp();
            long nodesEval = 0;
            long actionsExec = 0;

            NodeStatus st = EvalNode(0, ctx, ref nodesEval, ref actionsExec);

            long t1 = Stopwatch.GetTimestamp();
            Metrics.RecordTick(t0, t1, nodesEval, actionsExec);
            return st;
        }

        public NodeStatus TickFast(in TickContext ctx)
        {
            // No Stopwatch,no metrics — pure execution hot path
            return EvalNode(0, ctx);
        }
        private NodeStatus EvalNode(int nodeIndex, in TickContext ctx)
        {
            var n = _nodes[nodeIndex];

            switch (n.Kind)
            {
                case NodeKind.Condition:
                    {
                        int condId = n.A;
                        var v = _conditions[condId].Eval(ctx);
                        return v != 0f ? NodeStatus.Success : NodeStatus.Failure;
                    }

                case NodeKind.Action:
                    return _actions.Execute(n.A, ctx);

                case NodeKind.Sequence:
                    {
                        int start = _childStart[nodeIndex];
                        int cnt = _childCount[nodeIndex];
                        for (int i = 0; i < cnt; i++)
                        {
                            var st = EvalNode(_children[start + i], ctx);
                            if (st != NodeStatus.Success) return st;
                        }
                        return NodeStatus.Success;
                    }

                case NodeKind.Selector:
                    {
                        int start = _childStart[nodeIndex];
                        int cnt = _childCount[nodeIndex];
                        for (int i = 0; i < cnt; i++)
                        {
                            var st = EvalNode(_children[start + i], ctx);
                            if (st != NodeStatus.Failure) return st;
                        }
                        return NodeStatus.Failure;
                    }

                default:
                    throw new InvalidOperationException($"Unknown node kind:{n.Kind}");
            }
        }

        private NodeStatus EvalNode(int nodeIndex, in TickContext ctx, ref long nodesEval, ref long actionsExec)
        {
            nodesEval++;
            var n = _nodes[nodeIndex];

            switch (n.Kind)
            {
                case NodeKind.Condition:
                    {
                        int condId = n.A;
                        var v = _conditions[condId].Eval(ctx);
                        return v != 0f ? NodeStatus.Success : NodeStatus.Failure;
                    }

                case NodeKind.Action:
                    {
                        actionsExec++;
                        return _actions.Execute(n.A, ctx);
                    }

                case NodeKind.Sequence:
                    {
                        int start = _childStart[nodeIndex];
                        int cnt = _childCount[nodeIndex];
                        for (int i = 0; i < cnt; i++)
                        {
                            var st = EvalNode(_children[start + i], ctx, ref nodesEval, ref actionsExec);
                            if (st != NodeStatus.Success) return st;
                        }
                        return NodeStatus.Success;
                    }

                case NodeKind.Selector:
                    {
                        int start = _childStart[nodeIndex];
                        int cnt = _childCount[nodeIndex];
                        for (int i = 0; i < cnt; i++)
                        {
                            var st = EvalNode(_children[start + i], ctx, ref nodesEval, ref actionsExec);
                            if (st != NodeStatus.Failure) return st;
                        }
                        return NodeStatus.Failure;
                    }

                default:
                    throw new InvalidOperationException($"Unknown node kind:{n.Kind}");
            }
        }
    }
}

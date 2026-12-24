using System;
using GameAI.Net.Core;
using GameAI.Net.FastCalc;

namespace GameAI.Net.BehaviorTree
{
    /// <summary>
    /// Same node format as BehaviorTree,but uses SoA blackboard for cache efficiency.
    /// Root index is 0.
    /// </summary>
    public sealed class BehaviorTreeSoA
    {
        private readonly Node[] _nodes;
        private readonly int[] _children;
        private readonly int[] _childStart;
        private readonly int[] _childCount;

        private readonly ConditionProgram[] _conditions;
        private readonly IActionHandlerSoA _actions;

        public BehaviorTreeSoA(
        Node[] nodes,
        int[] children,
        int[] childStart,
        int[] childCount,
        ConditionProgram[] conditions,
        IActionHandlerSoA actions)
        {
            _nodes = nodes ?? throw new ArgumentNullException(nameof(nodes));
            _children = children ?? throw new ArgumentNullException(nameof(children));
            _childStart = childStart ?? throw new ArgumentNullException(nameof(childStart));
            _childCount = childCount ?? throw new ArgumentNullException(nameof(childCount));
            _conditions = conditions ?? Array.Empty<ConditionProgram>();
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
        }

        public NodeStatus TickFast(float deltaTime, BlackboardSoA bb, int agent)
        {
            var ctx = new TickContextSoA(deltaTime, bb, agent);
            return EvalNode(0, ctx);
        }

        private NodeStatus EvalNode(int nodeIndex, in TickContextSoA ctx)
        {
            var n = _nodes[nodeIndex];

            switch (n.Kind)
            {
                case NodeKind.Condition:
                    {
                        int condId = n.A;
                        float v = _conditions[condId].Eval(ctx);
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
    }
}

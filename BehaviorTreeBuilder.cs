using System;
using System.Collections.Generic;
using GameAI.Net.FastCalc;

namespace GameAI.Net.BehaviorTree
{
    public sealed class BehaviorTreeBuilder
    {
        private readonly List<Node> _nodes = new();
        private readonly List<int> _children = new();
        private readonly List<int> _childStart = new();
        private readonly List<int> _childCount = new();

        private readonly List<ConditionProgram> _conditions = new();

        public int AddCondition(ConditionProgram program)
        {
            _conditions.Add(program);
            return _conditions.Count - 1;
        }

        public int AddAction(int actionId)
        => AddNode(NodeKind.Action, actionId, 0, Array.Empty<int>());

        public int AddConditionNode(int conditionId)
        => AddNode(NodeKind.Condition, conditionId, 0, Array.Empty<int>());

        public int AddSequence(params int[] childNodeIndices)
        => AddNode(NodeKind.Sequence, 0, 0, childNodeIndices);

        public int AddSelector(params int[] childNodeIndices)
        => AddNode(NodeKind.Selector, 0, 0, childNodeIndices);

        private int AddNode(NodeKind kind, int a, int b, int[] children)
        {
            int idx = _nodes.Count;
            _nodes.Add(new Node(kind, a, b));

            _childStart.Add(_children.Count);
            _childCount.Add(children.Length);

            for (int i = 0; i < children.Length; i++)
                _children.Add(children[i]);

            return idx;
        }

        public BehaviorTree Build(IActionHandler actions)
        {
            if (_nodes.Count == 0) throw new InvalidOperationException("Tree has no nodes.");
            // convention:node 0 is root
            return new BehaviorTree(
            _nodes.ToArray(),
            _children.ToArray(),
            _childStart.ToArray(),
            _childCount.ToArray(),
            _conditions.ToArray(),
            actions);
        }
    }
}

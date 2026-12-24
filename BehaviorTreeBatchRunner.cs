using GameAI.Net.BehaviorTree;
using GameAI.Net.Core;
using System;
using System.Threading.Tasks;


namespace GameAI.Net.Parallel
{
    public static class BehaviorTreeBatchRunner
    {
        /// <summary>
        /// Ticks many agents in parallel.
        /// REQUIREMENT:BehaviorTree is read-only; IActionHandler must be thread-safe (no shared mutable state),
        /// or it must only mutate the agent's own blackboard.
        /// </summary>
        public static void TickAllParallel(
        GameAI.Net.BehaviorTree.BehaviorTree tree,
        Blackboard[] blackboards,
        float deltaTime,
        int maxDegreeOfParallelism = 0,
        int minBatchForParallel = 2048)
        {
            if (tree == null) throw new ArgumentNullException(nameof(tree));

            int n = blackboards.Length;
            if (n == 0) return;

            // Avoid Parallel overhead for small N
            if (n < minBatchForParallel)
            {
                for (int i = 0; i < n; i++)
                {
                    var ctx = new TickContext(deltaTime, blackboards[i]);
                    tree.TickFast(ctx);
                }
                return;
            }

            var po = new ParallelOptions
            {
                MaxDegreeOfParallelism = maxDegreeOfParallelism > 0 ? maxDegreeOfParallelism : Environment.ProcessorCount
            };

            System.Threading.Tasks.Parallel.For(0, n, po, i =>
            {
                var ctx = new TickContext(deltaTime, blackboards[i]);
                tree.TickFast(ctx);
            });
        }
    }
}

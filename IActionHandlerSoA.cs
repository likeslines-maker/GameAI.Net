using GameAI.Net.Core;

namespace GameAI.Net.BehaviorTree
{
    public interface IActionHandlerSoA
    {
        NodeStatus Execute(int actionId, in TickContextSoA ctx);
    }
}

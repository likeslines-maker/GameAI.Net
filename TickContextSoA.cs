namespace GameAI.Net.Core
{
    public readonly ref struct TickContextSoA
    {
        public readonly float DeltaTime;
        public readonly BlackboardSoA Blackboard;
        public readonly int Agent;

        public TickContextSoA(float deltaTime, BlackboardSoA blackboard, int agent)
        {
            DeltaTime = deltaTime;
            Blackboard = blackboard;
            Agent = agent;
        }
    }
}

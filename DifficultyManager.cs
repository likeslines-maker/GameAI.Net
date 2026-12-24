using System;

namespace GameAI.Net.Difficulty
{
    /// <summary>
    /// Простейший адаптивный контроллер сложности:
    /// поддерживает коэффициент difficulty в [min,max],
    /// обновляется по error между "целевой" и "наблюдаемой" метрикой.
    /// </summary>
    public sealed class DifficultyManager
    {
        private readonly float _min;
        private readonly float _max;
        private readonly float _rate;

        public float Difficulty { get; private set; } = 1f;

        public DifficultyManager(float min = 0.5f, float max = 2.0f, float rate = 0.2f)
        {
            _min = min;
            _max = max;
            _rate = rate;
        }

        /// <summary>
        /// observed:например,средний урон игрока в секунду
        /// target:желаемая нагрузка
        /// </summary>
        public void Update(float observed, float target, float dt)
        {
            if (dt <= 0) return;
            if (target <= 0) return;

            float err = (observed - target) / target; // >0 => игрок слишком силён
            Difficulty = Clamp(Difficulty*(1f + err * _rate * dt), _min, _max);
        }

        private static float Clamp(float x, float a, float b)
        => x < a ? a : (x > b ? b : x);
    }
}

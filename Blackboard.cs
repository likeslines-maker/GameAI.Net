using System;

namespace GameAI.Net.Core
{
    /// <summary>
    /// Быстрый blackboard с доступом по int ключам (slot id).
    /// Для удобства создавайте ключи на этапе билдера/инициализации.
    /// </summary>
    public readonly struct Blackboard
    {
        private readonly float[] _f;
        private readonly int[] _i;

        public Blackboard(float[] floats, int[] ints)
        {
            _f = floats ?? throw new ArgumentNullException(nameof(floats));
            _i = ints ?? throw new ArgumentNullException(nameof(ints));
        }

        public int FloatCapacity => _f.Length;
        public int IntCapacity => _i.Length;

        public float GetFloat(int key) => _f[key];
        public void SetFloat(int key, float v) => _f[key] = v;

        public int GetInt(int key) => _i[key];
        public void SetInt(int key, int v) => _i[key] = v;
    }
}

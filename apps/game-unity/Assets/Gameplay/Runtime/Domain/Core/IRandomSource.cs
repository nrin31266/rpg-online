using System;

namespace HuyenLo.Gameplay.Domain
{
    /// <summary>
    /// Deterministic/injectable random source for pure gameplay simulation and tests.
    /// </summary>
    public interface IRandomSource
    {
        float NextFloat();
        float Range(float min, float max);
        int Range(int minInclusive, int maxExclusive);
    }

    /// <summary>
    /// Reproducible seeded RNG backed by <see cref="System.Random"/>.
    /// </summary>
    public sealed class SeededRandomSource : IRandomSource
    {
        private readonly Random rng;

        public SeededRandomSource(int seed)
        {
            rng = new Random(seed);
        }

        public float NextFloat() => (float)rng.NextDouble();

        public float Range(float min, float max)
        {
            if (max <= min) return min;
            return min + (float)rng.NextDouble() * (max - min);
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return rng.Next(minInclusive, maxExclusive);
        }
    }

    /// <summary>
    /// Default runtime RNG backed by <see cref="System.Random"/> with thread-safe access.
    /// </summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        public static readonly SystemRandomSource Shared = new SystemRandomSource();

        private readonly Random rng = new Random();
        private readonly object gate = new object();

        public float NextFloat()
        {
            lock (gate) return (float)rng.NextDouble();
        }

        public float Range(float min, float max)
        {
            if (max <= min) return min;
            lock (gate) return min + (float)rng.NextDouble() * (max - min);
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            lock (gate) return rng.Next(minInclusive, maxExclusive);
        }
    }
}

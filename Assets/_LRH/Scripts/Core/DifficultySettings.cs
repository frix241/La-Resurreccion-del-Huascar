using System;

namespace LRH.Core
{
    public enum Difficulty { Easy, Normal, Hard }

    public sealed class DifficultySettings
    {
        public Difficulty Level { get; }
        public string Name { get; }
        public float EnemyHealth { get; }
        public float EnemyDamage { get; }
        public float EnemySpeed { get; }
        public float EnemyCooldown { get; }

        private DifficultySettings(Difficulty level, string name, float health, float damage,
            float speed, float cooldown)
        {
            Level = level;
            Name = name;
            EnemyHealth = health;
            EnemyDamage = damage;
            EnemySpeed = speed;
            EnemyCooldown = cooldown;
        }

        public static DifficultySettings For(Difficulty level)
        {
            switch (level)
            {
                case Difficulty.Easy: return new DifficultySettings(level, "Fácil", 1, 1, 1, 1);
                case Difficulty.Normal: return new DifficultySettings(level, "Normal", 1.25f, 1.2f, 1.1f, .9f);
                case Difficulty.Hard: return new DifficultySettings(level, "Difícil", 1.5f, 1.4f, 1.2f, .8f);
                default: throw new ArgumentOutOfRangeException(nameof(level));
            }
        }

        public double TimeLimitFor(int mission)
        {
            if (mission < 1 || mission > 3) throw new ArgumentOutOfRangeException(nameof(mission));
            if (mission == 3) return Level == Difficulty.Easy ? 300 : Level == Difficulty.Normal ? 240 : 180;
            return Level == Difficulty.Easy ? 180 : Level == Difficulty.Normal ? 120 : 90;
        }
    }
}

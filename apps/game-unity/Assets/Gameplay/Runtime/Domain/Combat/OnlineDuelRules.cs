namespace HuyenLo.Gameplay.Domain
{
    public static class OnlineDuelRules
    {
        public const int PotionLimit = 3;
        public const float DamageScale = .20f;

        public static bool CanStake(int gold, int levelGap) =>
            gold >= 1000 && gold <= 10000 && gold % 1000 == 0 && levelGap >= -5 && levelGap <= 5;

        // Both hit queues must be resolved before this decision. A null outcome keeps the match running.
        public static (string outcome, long winner) ResolveTick(
            (long id, bool connected, int hp) a, (long id, bool connected, int hp) b, bool timedOut)
        {
            if (!a.connected && !b.connected) return ("SYSTEM_ABORT", 0);
            if (!a.connected || !b.connected) return ("FORFEIT", a.connected ? a.id : b.id);
            if (a.hp <= 0 && b.hp <= 0) return ("DRAW", 0);
            if (a.hp <= 0 || b.hp <= 0) return ("WIN", a.hp > 0 ? a.id : b.id);
            return (timedOut ? "DRAW" : null, 0);
        }
    }
}

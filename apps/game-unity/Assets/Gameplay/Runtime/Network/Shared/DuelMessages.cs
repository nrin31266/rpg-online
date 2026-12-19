using FishNet.Broadcast;

namespace HuyenLo.Probes.Network
{
    public struct ChatIntent : IBroadcast { public int epoch; public string text; }
    public struct MapLine : IBroadcast { public int epoch; public uint spawn; public string sender, text; }

    public enum DuelOp : byte { Invite, ViaHaoVu, Accept, Decline, Cast, Surrender, Return }
    public enum DuelPhase : byte { None, Sent, Received, Holding, Loading, Prepare, Opening, Active, Settling, Result }

    public static class DuelControls
    {
        // Opening waits for the backend ACK. Movement continues, combat still waits for Active.
        public static bool AllowsMovement(this DuelPhase phase) =>
            phase is DuelPhase.Prepare or DuelPhase.Opening or DuelPhase.Active;
    }

    public struct DuelIntent : IBroadcast
    {
        public int epoch, stake, skill;
        public uint target;
        public DuelOp op;
        public string invite;
    }

    public struct DuelView : IBroadcast
    {
        public int epoch, stake, seconds, hpUsed, mpUsed, opponentHp, maxHp, level;
        public long fee, payout;
        public string invite, opponent, outcome, message;
        public bool won, slowed, q9Ready;
        public DuelPhase phase;
    }
}

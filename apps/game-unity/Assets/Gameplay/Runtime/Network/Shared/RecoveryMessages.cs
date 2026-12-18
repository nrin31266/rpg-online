using FishNet.Broadcast;

namespace HuyenLo.Probes.Network
{
    public struct ReconnectTicket : IBroadcast
    {
        public string token;
        public long characterId, sessionGeneration;
    }

    public struct SessionPulse : IBroadcast { public int epoch; }
    public struct DiagnosticMarker : IBroadcast { public int epoch; public string id; }
    public struct LeaveSession : IBroadcast { public int epoch; }
    public struct DeathReviveIntent : IBroadcast { public int epoch; public long deathSeq; public bool scroll; }
    public struct DeathOptions : IBroadcast { public int epoch, scrolls; public long deathSeq; public string notice; }
    public struct CombatTimers : IBroadcast { public int epoch; public float[] cooldowns; }
}

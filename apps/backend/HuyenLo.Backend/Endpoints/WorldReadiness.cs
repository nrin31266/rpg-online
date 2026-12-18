namespace HuyenLo.Backend.Endpoints;

public sealed record WorldPulse(int Protocol, string ServerId);
public readonly record struct MotionSample(uint Tick, uint Ack, float X, float Y, float Vy, bool Grounded,
    int AirJumps, int Hunt);
public sealed record WorldIncident(string Id, long CharacterId, long Generation, string Map, uint ServerTick,
    uint Acknowledged, int Epoch = 0, MotionSample[]? Trace = null);

// One Dedicated instance per configured world. Never let a stale deployment
// advertise a different world or release at the public ticket address.
public sealed class WorldReadiness(IConfiguration config)
{
    public const int Protocol = 11;
    private readonly string? serverId = config["HuyenLo:WorldServerId"];
    private long expires;
    private readonly Queue<WorldIncident> recent = new();

    public void Record(WorldIncident incident)
    {
        if (!config.GetValue<bool>("HuyenLo:DemoEnabled")) return;
        lock (recent)
        {
            if (recent.Count >= 100) recent.Dequeue();
            recent.Enqueue(incident);
        }
    }

    public WorldIncident[] Recent(long? characterId, string? reportId = null)
    {
        lock (recent)
            return recent.Where(r => (characterId == null || r.CharacterId == characterId) &&
                    (reportId == null || r.Id.Equals(reportId, StringComparison.OrdinalIgnoreCase)))
                .Reverse().Select(r => reportId == null ? r with { Trace = null } : r).ToArray();
    }

    public bool Ready => Environment.TickCount64 < Interlocked.Read(ref expires);

    public bool Accept(WorldPulse pulse)
    {
        if (string.IsNullOrWhiteSpace(serverId) || serverId != pulse.ServerId || pulse.Protocol != Protocol)
            return false;
        Interlocked.Exchange(ref expires, Environment.TickCount64 + 12_000);
        return true;
    }
}

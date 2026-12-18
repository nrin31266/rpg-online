using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dapper;
using HuyenLo.Backend.Auth;
using Npgsql;

namespace HuyenLo.Backend.Endpoints;

// This module is mounted only on a separately provisioned demo database.
// The operator submits a bounded intent. Only Dedicated can turn it into a
// normal gameplay transaction, using the intent ID as its mutation receipt.
internal sealed class DemoOperations
{
    internal record Player(long CharacterId, string Name, long Generation, long Revision, int Epoch,
        string Map, int Level, int ClassId, long Gold, int Hp, int Mp, bool Busy, int Pending,
        float X, float Y, uint Acknowledged, uint Request, string Quest, int Step, float LeaseSeconds,
        bool Reconnecting, bool Dueling);
    internal record Pulse(string ServerId, uint Tick, Player[] Players);
    internal record Request(Guid Id, long CharacterId, long Generation, long Revision, int Epoch,
        string Map, string Action, string Reason);
    internal record Refusal(Guid Id, string Reason);
    private volatile Pulse? latest;
    private long received;
    private readonly string gm, observer, world;
    private readonly NpgsqlDataSource db;

    private DemoOperations(WebApplication app)
    {
        db = app.Services.GetRequiredService<NpgsqlDataSource>();
        world = app.Configuration["HuyenLo:WorldServerId"] ?? "";
        gm = app.Configuration["HuyenLo:DemoGm"] ?? "";
        observer = app.Configuration["HuyenLo:DemoObserver"] ?? "";
        if (world.Length == 0 || gm.Length < 48 || observer.Length < 48 || gm == observer ||
            app.Configuration["HuyenLo:InternalPort"] != "5080" ||
            new NpgsqlConnectionStringBuilder(db.ConnectionString).Database != "huyenlo_demo")
            throw new InvalidOperationException("Demo requires isolated credentials, listener and database.");
    }

    internal static async Task MapAsync(WebApplication app)
    {
        var ops = new DemoOperations(app);
        await using var conn = await ops.db.OpenConnectionAsync();
        await conn.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS demo_requests (
                id uuid PRIMARY KEY, character_id bigint NOT NULL REFERENCES characters(id),
                actor text NOT NULL, payload jsonb NOT NULL, before_state jsonb NOT NULL,
                created_at timestamptz NOT NULL DEFAULT NOW(), refusal text
            );
            CREATE INDEX IF NOT EXISTS demo_recent ON demo_requests (created_at);
            """);
        var server = app.MapGroup("/internal/v1/demo").AddEndpointFilter<InternalSecretFilter>();
        server.MapPost("/poll", ops.Poll);
        server.MapPost("/refuse", ops.Refuse);
        var panel = app.MapGroup("/ops").AddEndpointFilter(async (ctx, next) =>
        {
            var http = ctx.HttpContext;
            if (http.Connection.LocalPort != 8444 || !http.Request.IsHttps) return Results.NotFound();
            string key = http.Request.Headers["X-Operator"].ToString();
            bool write = Matches(key, ops.gm);
            if (!write && !Matches(key, ops.observer)) return Results.Unauthorized();
            if (!write && !HttpMethods.IsGet(http.Request.Method)) return Results.StatusCode(403);
            http.Response.Headers.CacheControl = "no-store";
            return await next(ctx);
        });
        panel.MapGet("/world", ops.Status);
        panel.MapGet("/reports/{id:guid}", (Guid id, WorldReadiness readiness) =>
            Results.Ok(new { world = ops.world, reports = readiness.Recent(null, id.ToString("N")) }));
        panel.MapPost("/support", ops.Queue);
    }

    private static bool Matches(string key, string expected) => key.Length == expected.Length &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(expected));

    private Pulse? Live => Environment.TickCount64 - Interlocked.Read(ref received) < 9000 ? latest : null;

    private async Task<IResult> Poll(Pulse pulse)
    {
        if (pulse.ServerId != world || pulse.Players == null) return Results.BadRequest();
        latest = pulse;
        Interlocked.Exchange(ref received, Environment.TickCount64);
        await using var conn = await db.OpenConnectionAsync();
        var items = await conn.QueryAsync<string>("""
            SELECT payload::text FROM demo_requests d WHERE d.refusal IS NULL
                AND payload->>'Action' = 'safe'
                AND created_at > NOW() - interval '15 seconds'
                AND NOT EXISTS (SELECT 1 FROM mutation_receipts WHERE command_id=d.id)
            ORDER BY created_at LIMIT 8
            """);
        return Results.Ok(new { commands = items.Select(s => JsonSerializer.Deserialize<Request>(s)) });
    }

    private async Task<IResult> Refuse(Refusal r)
    {
        if (r.Reason is not ("changed" or "busy" or "ineligible")) return Results.BadRequest();
        await using var conn = await db.OpenConnectionAsync();
        await conn.ExecuteAsync("UPDATE demo_requests SET refusal=@Reason WHERE id=@Id AND refusal IS NULL", r);
        return Results.Ok(new { ok = true });
    }

    private async Task<IResult> Queue(Request r)
    {
        if (r.Id == Guid.Empty || r.Action != "safe" || string.IsNullOrWhiteSpace(r.Reason) ||
            r.Reason.Length > 160 || r.Reason.Any(char.IsControl)) return Results.BadRequest();
        await using var conn = await db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await EconomyWrites.LockCommand(conn, tx, r.Id);
        string json = JsonSerializer.Serialize(r);
        bool? replay = await conn.QuerySingleOrDefaultAsync<bool?>(
            "SELECT payload=CAST(@json AS jsonb) FROM demo_requests WHERE id=@Id", new { r.Id, json }, tx);
        if (replay.HasValue) return replay.Value ? Results.Ok(new { r.Id, replay = true }) : Results.Conflict();
        var p = Live?.Players.FirstOrDefault(x => x.CharacterId == r.CharacterId);
        if (p == null || p.Busy || p.Map == "mock_vankhe" || p.Generation != r.Generation || p.Revision != r.Revision ||
            p.Epoch != r.Epoch || p.Map != r.Map) return Results.Conflict();
        var revision = await conn.QuerySingleOrDefaultAsync<long?>("""
            SELECT c.revision FROM characters c JOIN character_leases l ON l.character_id=c.id
            WHERE c.id=@CharacterId AND l.session_generation=@Generation AND l.expires_at>NOW()
                AND l.server_instance_id=@world FOR UPDATE OF c
            """, new { r.CharacterId, r.Generation, world }, tx);
        if (revision != r.Revision || await PvpEscrows.Pending(conn, tx, r.CharacterId)) return Results.Conflict();
        var inserted = await conn.ExecuteAsync("""
            INSERT INTO demo_requests(id,character_id,actor,payload,before_state)
            SELECT @Id,@CharacterId,'demo-gm',CAST(@json AS jsonb),CAST(@before AS jsonb)
            WHERE NOT EXISTS (SELECT 1 FROM demo_requests d WHERE d.character_id=@CharacterId
                AND d.refusal IS NULL AND d.created_at>NOW()-interval '15 seconds'
                AND NOT EXISTS (SELECT 1 FROM mutation_receipts WHERE command_id=d.id))
            AND NOT EXISTS (SELECT 1 FROM mutation_receipts WHERE command_id=@Id)
            """, new { r.Id, r.CharacterId, json, before = JsonSerializer.Serialize(p) }, tx);
        if (inserted != 1) return Results.Conflict();
        await tx.CommitAsync();
        return Results.Ok(new { r.Id, replay = false });
    }

    private async Task<IResult> Status(long? characterId, WorldReadiness readiness)
    {
        await using var conn = await db.OpenConnectionAsync();
        var requests = await conn.QueryAsync("""
            SELECT d.id,d.actor,d.created_at,d.payload,d.before_state,
                CASE WHEN m.command_id IS NOT NULL THEN 'committed' WHEN d.refusal IS NOT NULL THEN d.refusal
                    WHEN d.created_at < NOW()-interval '15 seconds' THEN 'expired' ELSE 'pending' END AS status,
                (m.result_json->'Character') - 'AccountId' AS after_state
            FROM demo_requests d LEFT JOIN mutation_receipts m ON m.command_id=d.id AND m.character_id=d.character_id
            WHERE CAST(@id AS bigint) IS NULL OR d.character_id=@id ORDER BY d.created_at DESC LIMIT 20
            """, new { id = characterId });
        var events = await conn.QueryAsync("""
            SELECT * FROM (
                SELECT created_at AS at,'transaction' AS kind,command_id AS id,character_id AS who,status_code::text AS result
                    FROM mutation_receipts WHERE character_id=@id
                UNION ALL SELECT claimed_at,'pickup',item_instance_id,claimed_by,map_id FROM world_loot WHERE claimed_by=@id
                UNION ALL SELECT created_at,'duel',invite_id,char_a_id,phase||' '||stake_each||' '||coalesce(outcome,'')
                    FROM pvp_escrows WHERE @id IN (char_a_id,char_b_id)
            ) AS history ORDER BY at DESC LIMIT 30
            """, new { id = characterId });
        return Results.Ok(new { world, live = Live, requests, events, reports = readiness.Recent(characterId) });
    }
}

using System.Text.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HuyenLo.Backend.Contracts;
using HuyenLo.Backend.Endpoints;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using Dapper;
using Npgsql;
using Microsoft.Extensions.DependencyInjection;
using HuyenLo.Backend.Workers;

namespace HuyenLo.Backend.Tests;

public sealed class OnlineBackendIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string InternalSecret = "dev-only-internal-server-secret";
    private readonly HttpClient client;
    private readonly IServiceProvider services;

    public OnlineBackendIntegrationTests(WebApplicationFactory<Program> factory)
    {
        client = factory.CreateClient();
        services = factory.Services;
    }

    private HttpRequestMessage InternalPost<T>(string path, T payload)
    {
        var msg = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(payload)
        };
        msg.Headers.Add("X-Server-Secret", InternalSecret);
        return msg;
    }

    private static string UniqueUser(string prefix) => $"{prefix}{Guid.NewGuid():N}"[..16];
    [Fact]
    public async Task RecoveryOrphanHonorsDeadlinesAndPreservesFencing()
    {
        var (a, ca) = await RegisterAndCreateCharacterAsync("oha");
        var (b, cb) = await RegisterAndCreateCharacterAsync("ohb");
        var x = await ClaimOnlineSessionAsync(a.AccessToken, ca.CharacterId);
        var y = await ClaimOnlineSessionAsync(b.AccessToken, cb.CharacterId);
        const string server = "srv-test-1";
        var hold = new PvpHoldRequest(Guid.NewGuid(), server, 1000,
            ca.CharacterId, x.SessionGeneration, new(ca.CharacterId, "mock_vankhe", 70, 30, 10, 5),
            cb.CharacterId, y.SessionGeneration, new(cb.CharacterId, "mock_vankhe", 75, 42, 11, 5),
            x.Character.Revision, y.Character.Revision);
        var worker = ActivatorUtilities.CreateInstance<OrphanReconcilerWorker>(services);
        await using var db = await services.GetRequiredService<NpgsqlDataSource>().OpenConnectionAsync();
        Task<long> Sum() => db.ExecuteScalarAsync<long>(
            "SELECT SUM(gold) FROM characters WHERE id IN (@CharAId,@CharBId)", hold);
        var rotation = new { commandId = Guid.NewGuid(), characterId = ca.CharacterId,
            sessionGeneration = x.SessionGeneration, serverInstanceId = server };
        (await Write("pvp/hold", hold)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Write("leases/resume", rotation)).StatusCode);
        await worker.ReconcileOnceAsync();
        Assert.Equal(28000, await Sum());
        await db.ExecuteAsync("UPDATE pvp_escrows SET created_at=NOW()-INTERVAL '61 seconds' WHERE invite_id=@InviteId", hold);
        await Task.WhenAll(worker.ReconcileOnceAsync(), worker.ReconcileOnceAsync());
        Assert.Equal(30000, await Sum());
        Assert.Equal(1, await db.ExecuteScalarAsync<int>("""
            SELECT COUNT(*) FROM pvp_escrows WHERE invite_id=@InviteId AND fee=0 AND outcome='SYSTEM_ABORT'
              AND receipt IS NOT NULL AND settled_at IS NOT NULL
            """, hold));
        await db.ExecuteAsync("UPDATE character_leases SET expires_at=NOW()-INTERVAL '1 second' WHERE character_id=@CharAId", hold);
        Assert.Equal(HttpStatusCode.Conflict, (await Write("leases/resume", rotation)).StatusCode);
        var next = await ClaimOnlineSessionAsync(a.AccessToken, ca.CharacterId);
        Assert.True(next.SessionGeneration > x.SessionGeneration);
        Assert.Equal(HttpStatusCode.Conflict, (await Write("leases/resume", rotation)).StatusCode);
        Assert.Equal(30000, await Sum());
    }

    [Fact]
    public async Task ResumeRotatesOnceAndRejectsOldWriter()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("rsm");
        var actor = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        long gen = actor.SessionGeneration;
        Task<HttpResponseMessage> Resume(Guid id, string server = "srv-test-1") =>
            client.SendAsync(InternalPost("/internal/v1/leases/resume", new {
                commandId = id, characterId = ch.CharacterId, sessionGeneration = gen, serverInstanceId = server }));
        Assert.Equal(HttpStatusCode.Conflict, (await Resume(Guid.NewGuid(), "other")).StatusCode);
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var attempts = await Task.WhenAll(Resume(ids[0]), Resume(ids[1]));
        Assert.Single(attempts.Where(a => a.IsSuccessStatusCode));
        int winner = attempts[0].IsSuccessStatusCode ? 0 : 1;
        Assert.Equal(HttpStatusCode.Conflict, attempts[1 - winner].StatusCode);
        var replay = await Resume(ids[winner]);
        replay.EnsureSuccessStatusCode();
        Assert.Equal(gen + 1, (await replay.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("sessionGeneration").GetInt64());
        var cp = new CheckpointWriteDto(ch.CharacterId, gen, 9, "mock_vankhe", 70, 40, 32, 6);
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(InternalPost("/internal/v1/checkpoints", cp))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(InternalPost("/internal/v1/leases/release",
            new ReleaseLeaseRequest(ch.CharacterId, gen, "srv-test-1", null)))).StatusCode);
        (await client.SendAsync(InternalPost("/internal/v1/checkpoints", cp with { SessionGeneration = gen + 1 }))).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task ReviveConsumesOneScrollDespiteReplayAndRejectsSecondChoice()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("rev");
        var actor = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        long gen = actor.SessionGeneration;
        var items = actor.Items.Append(new ItemInstanceDto(0, 0, 59, "util_hoi_sinh_phu", 0, 0, 2, 0)).ToArray();
        var setup = await client.SendAsync(InternalPost("/internal/v1/economy/commit", new {
            commandId = Guid.NewGuid(), characterId = ch.CharacterId, sessionGeneration = gen,
            expectedRevision = actor.Character.Revision, items }));
        setup.EnsureSuccessStatusCode();
        var data = (await setup.Content.ReadFromJsonAsync<CommitResultDto>())!;
        long scroll = data.Items!.Single(i => i.Slot == 59).Id;
        var dead = new CheckpointWriteDto(ch.CharacterId, gen, 10, "mock_suonghoa", 0, 7, 3, 4);
        var id = Guid.NewGuid();
        Task<HttpResponseMessage> Revive(Guid commandId, long scrollId) =>
            client.SendAsync(InternalPost("/internal/v1/revive", new {
                commandId, characterId = ch.CharacterId, sessionGeneration = gen, serverInstanceId = "srv-test-1",
                deathSeq = 10, expectedRevision = data.NewRevision, scrollId,
                checkpoint = dead with { CheckpointSeq = 11, Hp = 50, MapId = scrollId == 0 ? "mock_vankhe" : dead.MapId } }));
        Assert.Equal(HttpStatusCode.Conflict, (await Revive(id, scroll)).StatusCode);
        (await client.SendAsync(InternalPost("/internal/v1/checkpoints", dead))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Revive(Guid.NewGuid(), long.MaxValue)).StatusCode);
        Assert.All(await Task.WhenAll(Revive(id, scroll), Revive(id, scroll)), r => r.EnsureSuccessStatusCode());
        Assert.Equal(HttpStatusCode.Conflict, (await Revive(id, 0)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Revive(Guid.NewGuid(), 0)).StatusCode);
        (await client.SendAsync(InternalPost("/internal/v1/leases/release",
            new ReleaseLeaseRequest(ch.CharacterId, gen, "srv-test-1", null)))).EnsureSuccessStatusCode();
        var reloaded = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        Assert.Equal(data.NewRevision + 1, reloaded.Character.Revision);
        Assert.Equal(50, reloaded.Checkpoint.Hp);
        Assert.Equal(1, reloaded.Items.Single(i => i.Id == scroll).Quantity);
        Assert.Equal(actor.Character.Gold, reloaded.Character.Gold);
    }


    [Fact]
    public async Task ConcurrentReviveChoicesHaveOneReceiptAndOneCheckpoint()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("two");
        var actor = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        long gen = actor.SessionGeneration;
        var setup = await client.SendAsync(InternalPost("/internal/v1/economy/commit", new {
            commandId = Guid.NewGuid(), characterId = ch.CharacterId, sessionGeneration = gen,
            expectedRevision = actor.Character.Revision,
            items = actor.Items.Append(new ItemInstanceDto(0, 0, 59, "util_hoi_sinh_phu", 0, 0, 1, 0)).ToArray() }));
        setup.EnsureSuccessStatusCode();
        var data = (await setup.Content.ReadFromJsonAsync<CommitResultDto>())!;
        long scroll = data.Items!.Single(i => i.Slot == 59).Id;
        var dead = new CheckpointWriteDto(ch.CharacterId, gen, 10, "mock_suonghoa", 0, 7, 3, 4);
        (await client.SendAsync(InternalPost("/internal/v1/checkpoints", dead))).EnsureSuccessStatusCode();
        Task<HttpResponseMessage> Choose(long scrollId) =>
            client.SendAsync(InternalPost("/internal/v1/revive", new {
                commandId = Guid.NewGuid(), characterId = ch.CharacterId, sessionGeneration = gen,
                serverInstanceId = "srv-test-1", deathSeq = 10, expectedRevision = data.NewRevision, scrollId,
                checkpoint = dead with { CheckpointSeq = 11, Hp = scrollId == 0 ? 100 : 50,
                    MapId = scrollId == 0 ? "mock_vankhe" : dead.MapId } }));
        var results = await Task.WhenAll(Choose(scroll), Choose(0));
        Assert.Single(results.Where(r => r.IsSuccessStatusCode));
        Assert.Single(results.Where(r => r.StatusCode == HttpStatusCode.Conflict));
        bool paid = results[0].IsSuccessStatusCode;
        (await client.SendAsync(InternalPost("/internal/v1/leases/release",
            new ReleaseLeaseRequest(ch.CharacterId, gen, "srv-test-1", null)))).EnsureSuccessStatusCode();
        var saved = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        Assert.Equal(data.NewRevision + 1, saved.Character.Revision);
        Assert.Equal(paid ? dead.MapId : "mock_vankhe", saved.Checkpoint.MapId);
        Assert.Equal(paid ? 50 : 100, saved.Checkpoint.Hp);
        Assert.Equal(!paid, saved.Items.Any(i => i.Id == scroll));
        Assert.Equal(actor.Character.Gold, saved.Character.Gold);
    }

    [Fact]
    public async Task NewCharacterHasNoGoldOrInventoryUntilGameplayRewards()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("new", legacyFixture: false);
        Assert.Equal(0, ch.Gold);
        var state = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        Assert.Equal(0, state.Character.Gold);
        Assert.Equal(1, state.Character.Level);
        Assert.Empty(state.Items);
        Assert.Empty(state.Quests);
        Assert.Equal("mock_vankhe", state.Checkpoint.MapId);
    }

    private async Task<(AuthResponse Auth, CharacterSummaryDto Character)> RegisterAndCreateCharacterAsync(
        string prefix, int headIndex = 1, bool legacyFixture = true)
    {
        string user = UniqueUser(prefix);
        var regResp = await client.PostAsJsonAsync("/api/v1/auth/register", new AuthRequest(user, "pass1234"));
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var auth = await regResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);

        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/characters")
        {
            Content = JsonContent.Create(new CreateCharacterRequest($"NV_{user[..8]}", headIndex))
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        var charResp = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Created, charResp.StatusCode);
        var created = await charResp.Content.ReadFromJsonAsync<CharacterSummaryDto>();
        Assert.NotNull(created);
        Assert.Equal(0, created.Gold);
        if (!legacyFixture) return (auth, created);
        // Regressions exercise existing ONL-01..10 balances, gear, potions and escrow.
        // These rows live in the disposable test database only.
        await using var db = await services.GetRequiredService<NpgsqlDataSource>().OpenConnectionAsync();
        await db.ExecuteAsync("""
            UPDATE characters SET gold=15000 WHERE id=@CharacterId;
            INSERT INTO item_instances(character_id,location,slot,template_id,quantity,binding,rarity,enhancement)
            VALUES (@CharacterId,2,0,'wpn_khuyet_nhan_kiem',1,1,0,0),
                   (@CharacterId,0,0,'pot_hp_1',5,0,0,0),
                   (@CharacterId,0,1,'pot_mp_1',5,0,0,0),
                   (@CharacterId,0,2,'food_1_mach_huong_binh',5,0,0,0);
            """, new { created.CharacterId });
        return (auth, created with { Gold = 15000 });
    }

    private async Task<CharacterAggregateDto> ClaimOnlineSessionAsync(string accessToken, long charId, string serverId = "srv-test-1")
    {
        using var ticketReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/characters/{charId}/ticket");
        ticketReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var ticketResp = await client.SendAsync(ticketReq);
        Assert.Equal(HttpStatusCode.OK, ticketResp.StatusCode);
        var ticket = await ticketResp.Content.ReadFromJsonAsync<TicketResponse>();
        Assert.NotNull(ticket);

        using var claimMsg = InternalPost("/internal/v1/leases/claim", new ClaimLeaseRequest(ticket!.TicketId, charId, serverId));
        var claimResp = await client.SendAsync(claimMsg);
        Assert.Equal(HttpStatusCode.OK, claimResp.StatusCode);
        var agg = await claimResp.Content.ReadFromJsonAsync<CharacterAggregateDto>();
        Assert.NotNull(agg);
        return agg!;
    }

    [Fact]
    public async Task CombatDeathAtomicReplayAndStaleRecipient()
    {
        var (a, ca) = await RegisterAndCreateCharacterAsync("coa");
        var (b, cb) = await RegisterAndCreateCharacterAsync("cob");
        var x = await ClaimOnlineSessionAsync(a.AccessToken, ca.CharacterId);
        var y = await ClaimOnlineSessionAsync(b.AccessToken, cb.CharacterId);
        CombatGrant Grant(CharacterAggregateDto p) => new(p.Character.Id, p.SessionGeneration,
            p.Character.Revision, 1, 2, 4, 5, 0, 0, 0, 0, "", 0, 0);
        var until = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 8;
        var batch = new CombatDeath(Guid.NewGuid(), "srv-test-1", "mock_suonghoa", "test", false,
            [Grant(x), Grant(y)], [new CombatDrop(Guid.NewGuid(), ca.CharacterId, "{}", until, until + 52)], 0, 1);
        async Task<HttpStatusCode> Send(CombatDeath death)
        {
            using var msg = InternalPost("/internal/v1/combat/death-commit", death);
            using var resp = await client.SendAsync(msg);
            return resp.StatusCode;
        }
        Assert.Equal(HttpStatusCode.Conflict, await Send(batch with {
            Grants = [Grant(x), Grant(y) with { SessionGeneration = 999 }] }));
        Assert.Equal(HttpStatusCode.Conflict, await Send(batch with {
            Grants = [Grant(x), Grant(y) with { QuestId = "Q12", ActiveGroup = 2, QuestDamage = 3200 }] }));
        Assert.All(await Task.WhenAll(Send(batch), Send(batch)), c => Assert.Equal(HttpStatusCode.OK, c));
        Assert.Equal(HttpStatusCode.Conflict, await Send(batch with { MobId = "other" }));
        Assert.Equal(HttpStatusCode.Conflict, await Send(batch with { DeathId = Guid.NewGuid() }));
        foreach (var (state, auth) in new[] { (x, a), (y, b) })
        {
            using var rel = InternalPost("/internal/v1/leases/release", new ReleaseLeaseRequest(
                state.Character.Id, state.SessionGeneration, "srv-test-1", null));
            (await client.SendAsync(rel)).EnsureSuccessStatusCode();
            var after = await ClaimOnlineSessionAsync(auth.AccessToken, state.Character.Id);
            Assert.Equal(state.Character.Revision + 1, after.Character.Revision);
            Assert.Equal(state.Character.Gold + 4, after.Character.Gold);
            Assert.Equal(2, after.Character.Exp);
            Assert.Equal(5, after.Character.Journey);
        }
        Assert.Equal(HttpStatusCode.OK, await Send(batch));
    }

    [Fact]
    public async Task OrdinaryBackendDoesNotMountOperatorActions()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/ops/world")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/ops/reports/{Guid.NewGuid():N}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/ops/support", new { })).StatusCode);
        foreach (var route in new[] { "poll", "refuse" })
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.SendAsync(InternalPost("/internal/v1/demo/" + route, new { }))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/internal/v1/world/incident",
            new { id = Guid.NewGuid().ToString("N"), characterId = 1, map = "mock_vankhe" })).StatusCode);
    }

    [Fact]
    public async Task MotionReportsStayBoundedAndRequireExplicitDemoLookup()
    {
        string marker = Guid.NewGuid().ToString("N");
        var incident = new WorldIncident(marker, 1, 3, "mock_vankhe", 500, 478, 2, new MotionSample[100]);
        const string path = "/internal/v1/world/incident";
        using var oversized = InternalPost(path, incident with { Trace = new MotionSample[101] });
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(oversized)).StatusCode);
        using var valid = InternalPost(path, incident);
        (await client.SendAsync(valid)).EnsureSuccessStatusCode();
        Assert.Empty(services.GetRequiredService<WorldReadiness>().Recent(null, marker));

        var config = new ConfigurationManager { ["HuyenLo:DemoEnabled"] = "true" };
        var demo = new WorldReadiness(config);
        for (int i = 0; i < 99; i++) demo.Record(incident with { Id = Guid.NewGuid().ToString("N") });
        demo.Record(incident);
        demo.Record(incident with { CharacterId = 2 });
        Assert.Equal(100, demo.Recent(null).Length);
        Assert.All(demo.Recent(null), summary => Assert.Null(summary.Trace));
        Assert.Equal(new long[] { 2, 1 }, demo.Recent(null, marker).Select(r => r.CharacterId));
        Assert.Equal(100, Assert.Single(demo.Recent(1, marker.ToUpperInvariant())).Trace!.Length);
        Assert.Empty(demo.Recent(3, marker));
    }

    [Fact]
    public void ReadinessRequiresMatchingWorldAndDevMovementProtocol()
    {
        var config = new ConfigurationManager { ["HuyenLo:WorldServerId"] = "vankhe" };
        var world = new WorldReadiness(config);
        Assert.False(world.Accept(new WorldPulse(11, "vankhe")));
        Assert.False(world.Accept(new WorldPulse(12, "other")));
        Assert.False(world.Ready);
        Assert.True(world.Accept(new WorldPulse(12, "vankhe")));
        Assert.True(world.Ready);
    }

    [Fact]
    public async Task HealthAndDemoSeedLoginWork()
    {
        var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new AuthRequest("demo1", "1234"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.True(auth!.Characters.Count >= 1);

        var bad = await client.PostAsJsonAsync("/api/v1/auth/login", new AuthRequest("demo1", "wrong999"));
        Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);

        var dup = await client.PostAsJsonAsync("/api/v1/auth/register", new AuthRequest("demo1", "pass1234"));
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
    }

    [Fact]
    public async Task TicketClaimReplayActiveLeaseBlockAndReleaseWork()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("tck");
        Assert.Equal(1, ch.HeadIndex);

        using var tReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/characters/{ch.CharacterId}/ticket");
        tReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var tResp = await client.SendAsync(tReq);
        Assert.Equal(HttpStatusCode.OK, tResp.StatusCode);
        var ticket = await tResp.Content.ReadFromJsonAsync<TicketResponse>();

        // 1st claim succeeds.
        using var c1 = InternalPost("/internal/v1/leases/claim", new ClaimLeaseRequest(ticket!.TicketId, ch.CharacterId, "srv-a"));
        var r1 = await client.SendAsync(c1);
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
        var agg1 = await r1.Content.ReadFromJsonAsync<CharacterAggregateDto>();
        Assert.True(agg1!.SessionGeneration >= 1);

        // Replay of same ticket fails.
        using var cReplay = InternalPost("/internal/v1/leases/claim", new ClaimLeaseRequest(ticket.TicketId, ch.CharacterId, "srv-a"));
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(cReplay)).StatusCode);

        // Requesting another ticket while lease is active returns 409 LEASE_ACTIVE.
        using var tDupReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/characters/{ch.CharacterId}/ticket");
        tDupReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(tDupReq)).StatusCode);

        // Release lease -> can issue a new ticket & increment sessionGeneration.
        using var rel = InternalPost("/internal/v1/leases/release",
            new ReleaseLeaseRequest(ch.CharacterId, agg1.SessionGeneration, "srv-a", null));
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(rel)).StatusCode);

        // A delayed heartbeat must not revive a lease after the client has logged out.
        using var late = InternalPost("/internal/v1/leases/heartbeat",
            new HeartbeatLeasesRequest("srv-a", new[] { new LeaseRefDto(ch.CharacterId, agg1.SessionGeneration) }));
        using var heartbeat = await client.SendAsync(late);
        heartbeat.EnsureSuccessStatusCode();
        var counts = await heartbeat.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        Assert.Equal(0, counts!["renewed"]);

        var agg2 = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId, "srv-a");
        Assert.Equal(agg1.SessionGeneration + 1, agg2.SessionGeneration);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FoodExpirySurvivesLeaseAndRetryWithoutOfflineHealing(bool tutorial)
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("meal");
        var agg = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        Assert.Null(agg.Food);
        const string meal = "food_1_mach_huong_binh";
        var items = agg.Items.Select(i => i.TemplateId == meal ? i with { Quantity = i.Quantity - 1 } : i).ToArray();
        var route = tutorial ? "/internal/v1/quests/commit" : "/internal/v1/economy/commit";
        QuestCommitRequest Meal(IReadOnlyList<ItemInstanceDto> bag) => new(Guid.NewGuid(), ch.CharacterId,
            agg.SessionGeneration, agg.Character.Revision, null, null, null, null, null, null,
            null, null, null, null, null, bag, null,
            tutorial ? new[] { new QuestProgressDto("Q4", 2, 2, "{}") } : null, null, FoodTemplateId: meal);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(InternalPost(route, Meal(agg.Items)))).StatusCode);
        Assert.DoesNotContain("FoodTemplateId", JsonSerializer.Serialize(Meal(items) with { FoodTemplateId = null }));
        var request = Meal(items);
        var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        async Task<FoodEffectDto> Eat()
        {
            var response = await client.SendAsync(InternalPost(route, request));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return Assert.IsType<FoodEffectDto>((await response.Content.ReadFromJsonAsync<CommitResultDto>())!.Food);
        }
        var food = await Eat();
        Assert.Equal(meal, food.TemplateId);
        Assert.InRange(food.ExpiresAtMs - before, 1799000L, 1810000L);
        Assert.Equal(food, await Eat());
        async Task<CharacterAggregateDto> Relog(long generation)
        {
            using var release = InternalPost("/internal/v1/leases/release",
                new ReleaseLeaseRequest(ch.CharacterId, generation, "srv-test-1", null));
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(release)).StatusCode);
            return await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        }
        // Startup replays every migration, even if V006 has already been recorded.
        await services.GetRequiredService<HuyenLo.Backend.Data.DatabaseInitializer>().MigrateOnlyAsync();
        var back = await Relog(agg.SessionGeneration);
        Assert.Equal(food, back.Food);
        Assert.Equal(4, back.Items.Single(i => i.TemplateId == meal).Quantity);
        Assert.Equal(agg.Checkpoint.Hp, back.Checkpoint.Hp);
        if (tutorial) Assert.Contains(back.Quests, q => q.QuestId == "Q4" && q.ActiveGroup == 2);
        await using var db = await services.GetRequiredService<NpgsqlDataSource>().OpenConnectionAsync();
        await db.ExecuteAsync("UPDATE characters SET food_expires_at = now() - interval '1 second' WHERE id = @CharacterId",
            new { ch.CharacterId });
        Assert.Null((await Relog(back.SessionGeneration)).Food);
    }

    [Fact]
    public async Task EconomyCommitReceiptBeforeRevisionPreventsDoubleChargeAndStaleWrite()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("eco", headIndex: 2);
        var agg = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);

        Guid cmdId = Guid.NewGuid();
        var commitReq = new EconomyCommitRequest(
            cmdId, ch.CharacterId, agg.SessionGeneration, agg.Character.Revision,
            Gold: agg.Character.Gold - 1200,
            Exp: 450,
            Level: 5,
            Journey: 150,
            ClassId: 1,
            ClassChosenLevel: 5,
            ResetUsed: false,
            MpTutorialArmed: true,
            MpTutorialCompleted: false,
            OutfitId: 1,
            Attributes: new AttributesDto(10, 5, 0, 5, 0),
            Items: new[] { new ItemInstanceDto(0, 2, 0, "wpn_kiem_1_bach_hac", 1, 4, 1, 1) },
            SkillIds: new[] { 0, 1 },
            Quests: new[] { new QuestProgressDto("Q1", 2, 0, "{\"kills\":1}") },
            UnlockFlags: new[] { "unlock_suonghoa" });

        // First commit succeeds & advances revision.
        var r1 = await client.SendAsync(InternalPost("/internal/v1/economy/commit", commitReq));
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
        var res1 = await r1.Content.ReadFromJsonAsync<CommitResultDto>();
        Assert.Equal(agg.Character.Revision + 1, res1!.NewRevision);
        Assert.Equal(agg.Character.Gold - 1200, res1.Character.Gold);

        // Retry with EXACT same CommandId (even with old ExpectedRevision) returns cached receipt!
        var rReplay = await client.SendAsync(InternalPost("/internal/v1/economy/commit", commitReq));
        Assert.Equal(HttpStatusCode.OK, rReplay.StatusCode);
        var resReplay = await rReplay.Content.ReadFromJsonAsync<CommitResultDto>();
        Assert.Equal(res1.NewRevision, resReplay!.NewRevision);

        // Same CommandId with altered payload returns 409 IDEMPOTENCY_CONFLICT.
        var tampered = commitReq with { Gold = 999999 };
        var rTamper = await client.SendAsync(InternalPost("/internal/v1/economy/commit", tampered));
        Assert.Equal(HttpStatusCode.Conflict, rTamper.StatusCode);

        // New CommandId with stale ExpectedRevision returns 409 STALE_REVISION.
        var stale = commitReq with { CommandId = Guid.NewGuid(), ExpectedRevision = agg.Character.Revision };
        var rStale = await client.SendAsync(InternalPost("/internal/v1/economy/commit", stale));
        Assert.Equal(HttpStatusCode.Conflict, rStale.StatusCode);
    }

    [Fact]
    public async Task ConcurrentWorldLootClaimAllowsExactlyOneWinner()
    {
        var (authA, chA) = await RegisterAndCreateCharacterAsync("lta");
        var (authB, chB) = await RegisterAndCreateCharacterAsync("ltb");
        var aggA = await ClaimOnlineSessionAsync(authA.AccessToken, chA.CharacterId);
        var aggB = await ClaimOnlineSessionAsync(authB.AccessToken, chB.CharacterId);

        Guid dropId = Guid.NewGuid();
        var spawn = new LootSpawnBatchRequest(new[]
        {
            new WorldLootSpawnDto(
                dropId,
                Guid.NewGuid(),
                "mock_suonghoa",
                "{\"templateId\":\"wpn_kiem_2_tran_ma\",\"rarity\":2,\"quantity\":1,\"binding\":0}",
                OwnerCharacterId: null,
                ProtectUntilUtc: DateTimeOffset.UtcNow.AddSeconds(-5),
                ExpiresAtUtc: DateTimeOffset.UtcNow.AddMinutes(2))
        });
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/loot/spawn-batch", spawn))).StatusCode);

        var tA = client.SendAsync(InternalPost("/internal/v1/loot/claim",
            new LootClaimRequest(Guid.NewGuid(), dropId, chA.CharacterId, aggA.SessionGeneration, aggA.Character.Revision, 10, false, 1)));
        var tB = client.SendAsync(InternalPost("/internal/v1/loot/claim",
            new LootClaimRequest(Guid.NewGuid(), dropId, chB.CharacterId, aggB.SessionGeneration, aggB.Character.Revision, 10, false, 1)));

        var results = await Task.WhenAll(tA, tB);
        int okCount = results.Count(r => r.StatusCode == HttpStatusCode.OK);
        int conflictCount = results.Count(r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(1, okCount);
        Assert.Equal(1, conflictCount);
    }

    [Fact]
    public async Task PvpStakeLimitsQuotaRollbackAndOrphanRace()
    {
        var (a, ca) = await RegisterAndCreateCharacterAsync("pqa");
        var (b, cb) = await RegisterAndCreateCharacterAsync("pqb");
        var x = await ClaimOnlineSessionAsync(a.AccessToken, ca.CharacterId);
        var y = await ClaimOnlineSessionAsync(b.AccessToken, cb.CharacterId);
        const string server = "srv-test-1";
        var hold = new PvpHoldRequest(Guid.NewGuid(), server, 10000,
            ca.CharacterId, x.SessionGeneration, new(ca.CharacterId, "mock_vankhe", 70, 30, 10, 5),
            cb.CharacterId, y.SessionGeneration, new(cb.CharacterId, "mock_vankhe", 75, 42, 11, 5),
            x.Character.Revision, y.Character.Revision);
        await using var db = await services.GetRequiredService<NpgsqlDataSource>().OpenConnectionAsync();
        await db.ExecuteAsync("UPDATE characters SET level=7 WHERE id=@CharBId", hold);
        Assert.Equal(HttpStatusCode.Conflict, (await Write("pvp/hold", hold)).StatusCode);
        await db.ExecuteAsync("UPDATE characters SET level=6,gold=9999 WHERE id=@CharBId", hold);
        Assert.Equal(HttpStatusCode.Conflict, (await Write("pvp/hold", hold)).StatusCode);
        await db.ExecuteAsync("UPDATE characters SET gold=15000 WHERE id=@CharBId", hold);
        (await Write("pvp/hold", hold)).EnsureSuccessStatusCode();
        var match = new PvpActiveRequest(hold.InviteId, Guid.NewGuid(), server);
        (await Write("pvp/bind", match)).EnsureSuccessStatusCode();
        (await Write("pvp/active", match)).EnsureSuccessStatusCode();
        int seq = 0;
        foreach (var item in x.Items.Where(i => i.TemplateId is "pot_hp_1" or "pot_mp_1"))
        {
            for (int i = 1; i <= 4; i++)
            {
                var debit = new PotionDebit(Guid.NewGuid(), ca.CharacterId, server, x.SessionGeneration,
                    seq + 1, item.Id, item.TemplateId, x.Character.Revision + 1 + seq, false, match.MatchId.ToString());
                if (i == 4)
                {
                    Assert.Equal(HttpStatusCode.Conflict, (await Write("economy/potion", debit)).StatusCode);
                    break;
                }
                Assert.Equal(HttpStatusCode.Conflict, (await Write("economy/potion", debit with { ItemId = long.MaxValue })).StatusCode);
                (await Write("economy/potion", debit)).EnsureSuccessStatusCode();
                (await Write("economy/potion", debit)).EnsureSuccessStatusCode();
                seq++;
            }
        }
        Assert.Equal(6, seq);
        await db.ExecuteAsync("UPDATE pvp_escrows SET heartbeat_at=NOW()-INTERVAL '91 seconds' WHERE match_id=@MatchId", match);
        var worker = ActivatorUtilities.CreateInstance<OrphanReconcilerWorker>(services);
        var settle = new PvpSettleRequest(match.MatchId, "FORFEIT", ca.CharacterId, server);
        var pending = Write("pvp/settle", settle);
        await Task.WhenAll(pending, worker.ReconcileOnceAsync());
        await worker.ReconcileOnceAsync();
        var receipt = await (await Write("pvp/pulse", match)).Content.ReadFromJsonAsync<PvpEscrowResultDto>();
        Assert.Equal((await pending).IsSuccessStatusCode ? "FORFEIT" : "SYSTEM_ABORT", receipt!.Outcome);
        Assert.Equal(30000L, receipt.Players.Sum(p => p.Gold) + receipt.Fee);
        Assert.Equal(30000L - receipt.Fee, await db.ExecuteScalarAsync<long>(
            "SELECT SUM(gold) FROM characters WHERE id IN (@CharAId,@CharBId)", hold));
    }

    [Fact]
    public async Task PvpConcurrentHoldAndSettlementReplayNeverDuplicateGold()
    {
        var (a, ca) = await RegisterAndCreateCharacterAsync("dua");
        var (b, cb) = await RegisterAndCreateCharacterAsync("dub");
        var x = await ClaimOnlineSessionAsync(a.AccessToken, ca.CharacterId);
        var y = await ClaimOnlineSessionAsync(b.AccessToken, cb.CharacterId);
        const string server = "srv-test-1";
        var hold = new PvpHoldRequest(Guid.NewGuid(), server, 1000,
            ca.CharacterId, x.SessionGeneration, new(ca.CharacterId, "mock_vankhe", 71, 32, 10, 5),
            cb.CharacterId, y.SessionGeneration, new(cb.CharacterId, "mock_vankhe", 75, 42, 11, 5),
            x.Character.Revision, y.Character.Revision);
        Task<HttpResponseMessage> Send(string action, object payload) =>
            client.SendAsync(InternalPost("/internal/v1/pvp/" + action, payload));

        foreach (long stake in new[] { -1000, 0, 500, 1500, 11000 })
            Assert.Equal(HttpStatusCode.BadRequest, (await Send("hold", hold with { StakeEach = stake })).StatusCode);
        for (int i = 1; i <= 10; ++i) Assert.True(ValidationRules.IsValidPvpStake(i * 1000));
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("hold", hold with { PreArenaA = hold.PreArenaB })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send("hold", hold with { CharBGeneration = 999 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send("hold", hold with { ServerInstanceId = "other" })).StatusCode);

        var attempts = await Task.WhenAll(Send("hold", hold), Send("hold", hold));
        Assert.All(attempts, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(HttpStatusCode.Conflict, (await Send("hold", hold with { StakeEach = 2000 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send("hold", hold with {
            InviteId = Guid.NewGuid(), RevisionA = x.Character.Revision + 1, RevisionB = y.Character.Revision + 1 })).StatusCode);
        var match = new PvpActiveRequest(hold.InviteId, Guid.NewGuid(), server);
        Assert.Equal(HttpStatusCode.Conflict, (await Send("active", match)).StatusCode);
        foreach (string stage in new[] { "bind", "bind", "active", "active", "pulse" })
            (await Send(stage, match)).EnsureSuccessStatusCode();
        var result = new PvpSettleRequest(match.MatchId, "WIN", -1, server);
        Assert.Equal(HttpStatusCode.Conflict, (await Send("settle", result)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send("settle", result with { Outcome = "DRAW" })).StatusCode);
        result = result with { Outcome = "DRAW", WinnerCharacterId = null };
        var replies = await Task.WhenAll(Send("settle", result), Send("settle", result));
        foreach (var response in replies)
        {
            response.EnsureSuccessStatusCode();
            var receipt = await response.Content.ReadFromJsonAsync<PvpEscrowResultDto>();
            Assert.Equal(200, receipt!.Fee);
            Assert.Equal(2, receipt.Players.Length);
            Assert.All(receipt.Players, player =>
            {
                Assert.Equal(14900, player.Gold);
                Assert.Equal(0, player.Journey);
                Assert.Equal(3, player.Revision);
            });
        }
        Assert.Equal(HttpStatusCode.Conflict, (await Send("abort", new PvpAbortRequest(hold.InviteId, server))).StatusCode);
    }

    [Fact]
    public async Task PvpEscrowHoldActiveSettleAndAbortAreAtomicAndIdempotent()
    {
        var (authA, chA) = await RegisterAndCreateCharacterAsync("pva");
        var (authB, chB) = await RegisterAndCreateCharacterAsync("pvb");
        var aggA = await ClaimOnlineSessionAsync(authA.AccessToken, chA.CharacterId);
        var aggB = await ClaimOnlineSessionAsync(authB.AccessToken, chB.CharacterId);

        Guid inviteId = Guid.NewGuid();
        Guid matchId = Guid.NewGuid();
        long stake = 1000;

        var holdReq = new PvpHoldRequest(
            inviteId,
            "srv-test-1",
            stake,
            chA.CharacterId,
            aggA.SessionGeneration,
            new PvpPreArenaState(chA.CharacterId, "mock_vankhe", 120, 60, 16.5f, 2.3f),
            chB.CharacterId,
            aggB.SessionGeneration,
            new PvpPreArenaState(chB.CharacterId, "mock_vankhe", 120, 60, 18.0f, 2.3f), aggA.Character.Revision, aggB.Character.Revision);

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/pvp/hold", holdReq))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/pvp/bind",
            new PvpActiveRequest(inviteId, matchId, "srv-test-1")))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/pvp/active",
            new PvpActiveRequest(inviteId, matchId, "srv-test-1")))).StatusCode);

        var settleReq = new PvpSettleRequest(matchId, "WIN", chA.CharacterId, "srv-test-1");
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/pvp/settle", settleReq))).StatusCode);
        // Duplicate settle is idempotent (must not double-pay winner!).
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/pvp/settle", settleReq))).StatusCode);
        // Conflicting settle on an already settled match is rejected 409.
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(InternalPost("/internal/v1/pvp/settle", settleReq with { Outcome = "DRAW", WinnerCharacterId = null }))).StatusCode);

        // Verify balances via release + reclaim: Winner A started 15000 - 1000 + 1800 = 15800 & Journey 200; Loser B = 14000.
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/leases/release",
            new ReleaseLeaseRequest(chA.CharacterId, aggA.SessionGeneration, "srv-test-1", null)))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/leases/release",
            new ReleaseLeaseRequest(chB.CharacterId, aggB.SessionGeneration, "srv-test-1", null)))).StatusCode);

        var postA = await ClaimOnlineSessionAsync(authA.AccessToken, chA.CharacterId);
        var postB = await ClaimOnlineSessionAsync(authB.AccessToken, chB.CharacterId);
        Assert.Equal(15800, postA.Character.Gold);
        Assert.Equal(200, postA.Character.Journey);
        Assert.Equal(14000, postB.Character.Gold);
        Assert.Equal(0, postB.Character.Journey);
    }

    [Fact]
    public async Task CheckpointSeqAndSessionGenerationAreStrictlyMonotonic()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("chk");
        var agg = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/checkpoints",
            new CheckpointWriteDto(ch.CharacterId, agg.SessionGeneration, 10, "mock_suonghoa", 80, 40, 3f, 4.5f)))).StatusCode);

        // Older seq rejected.
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(InternalPost("/internal/v1/checkpoints",
            new CheckpointWriteDto(ch.CharacterId, agg.SessionGeneration, 9, "mock_vankhe", 120, 60, null, null)))).StatusCode);
    }

    [Fact]
    public async Task CommitEnforcesAttributePointsOneWayFlagsAndImmutableClassChosenLevel()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("inv");
        var agg = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);

        // Class admission without ClassChosenLevel rejected (400).
        var missingChosen = new EconomyCommitRequest(
            Guid.NewGuid(), ch.CharacterId, agg.SessionGeneration, agg.Character.Revision,
            Gold: null, Exp: 1000, Level: 5, Journey: null, ClassId: 1, ClassChosenLevel: null,
            ResetUsed: null, MpTutorialArmed: null, MpTutorialCompleted: null, OutfitId: null,
            Attributes: new AttributesDto(0, 0, 0, 0, 20), Items: null, SkillIds: null, Quests: null, UnlockFlags: null);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(InternalPost("/internal/v1/economy/commit", missingChosen))).StatusCode);

        // Invalid attribute sum rejected (400).
        var badAttrs = missingChosen with { CommandId = Guid.NewGuid(), ClassId = null, Level = 5, Attributes = new AttributesDto(10, 10, 10, 0, 0) };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(InternalPost("/internal/v1/economy/commit", badAttrs))).StatusCode);

        // Valid class admission at Lv 7 + one-way flags committed cleanly.
        var admit = missingChosen with
        {
            CommandId = Guid.NewGuid(),
            Level = 7,
            ClassId = 2,
            ClassChosenLevel = 7,
            ResetUsed = true,
            MpTutorialArmed = true,
            MpTutorialCompleted = true,
            Attributes = new AttributesDto(10, 10, 5, 5, 0)
        };
        var rAdmit = await client.SendAsync(InternalPost("/internal/v1/economy/commit", admit));
        Assert.Equal(HttpStatusCode.OK, rAdmit.StatusCode);
        var resAdmit = await rAdmit.Content.ReadFromJsonAsync<CommitResultDto>();
        Assert.NotNull(resAdmit);
        Assert.Equal(7, resAdmit!.Character.ClassChosenLevel);
        Assert.True(resAdmit.Character.ResetUsed);
        Assert.True(resAdmit.Character.MpTutorialCompleted);

        // Attempt to downgrade flags or overwrite ClassChosenLevel at Lv 8 preserves invariants.
        var level8 = admit with
        {
            CommandId = Guid.NewGuid(),
            ExpectedRevision = resAdmit.NewRevision,
            Level = 8,
            ClassChosenLevel = 5,
            ResetUsed = false,
            MpTutorialCompleted = false,
            Attributes = new AttributesDto(10, 10, 5, 5, 5)
        };
        var rLevel8 = await client.SendAsync(InternalPost("/internal/v1/economy/commit", level8));
        Assert.Equal(HttpStatusCode.OK, rLevel8.StatusCode);
        var resLevel8 = await rLevel8.Content.ReadFromJsonAsync<CommitResultDto>();
        Assert.NotNull(resLevel8);
        Assert.Equal(7, resLevel8!.Character.ClassChosenLevel);
        Assert.True(resLevel8.Character.ResetUsed);
        Assert.True(resLevel8.Character.MpTutorialCompleted);
    }

    [Fact]
    public async Task AuthRefreshLogoutAndCharacterLimitWork()
    {
        var (auth, _) = await RegisterAndCreateCharacterAsync("lim", headIndex: 0);

        // /auth/me succeeds with MapInboundClaims = false ("sub" claim resolved).
        using var meReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        meReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(meReq)).StatusCode);

        // Refresh rotates token cleanly; reusing old refresh token fails 401.
        var rRef = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshRequest(auth.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, rRef.StatusCode);
        var refAuth = await rRef.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(refAuth);

        var rOld = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshRequest(auth.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, rOld.StatusCode);

        // Invalid headIndex (> 2) rejected 400.
        using var badHeadReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/characters")
        {
            Content = JsonContent.Create(new CreateCharacterRequest($"Bad_{Guid.NewGuid():N}"[..10], 5))
        };
        badHeadReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refAuth!.AccessToken);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(badHeadReq)).StatusCode);

        // Creating up to 5 characters succeeds, 6th returns 409 CHARACTER_LIMIT_REACHED.
        for (int i = 2; i <= 5; i++)
        {
            using var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/characters")
            {
                Content = JsonContent.Create(new CreateCharacterRequest($"C{i}_{Guid.NewGuid():N}"[..11], i % 3))
            };
            createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refAuth.AccessToken);
            Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(createReq)).StatusCode);
        }

        using var sixthReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/characters")
        {
            Content = JsonContent.Create(new CreateCharacterRequest($"C6_{Guid.NewGuid():N}"[..11], 0))
        };
        sixthReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refAuth.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(sixthReq)).StatusCode);

        // Logout revokes the active refresh token.
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/v1/auth/logout", new LogoutRequest(refAuth.RefreshToken))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshRequest(refAuth.RefreshToken))).StatusCode);
    }

    [Fact]
    public async Task QuestDeathRollAndCheckpointReplayKeepOneResult()
    {
        var (a, ca) = await RegisterAndCreateCharacterAsync("qdc");
        var x = await ClaimOnlineSessionAsync(a.AccessToken, ca.CharacterId);
        var cp = new CheckpointWriteDto(ca.CharacterId,x.SessionGeneration,1,"mock_trucanhlam",100,35,null,null);
        async Task<HttpStatusCode> Send<T>(string route, T command)
        {
            using var response = await client.SendAsync(InternalPost("/internal/v1/" + route, command));
            return response.StatusCode;
        }
        Assert.Equal(HttpStatusCode.OK, await Send("checkpoints",cp));
        Assert.Equal(HttpStatusCode.OK, await Send("checkpoints",cp));
        Assert.Equal(HttpStatusCode.Conflict, await Send("checkpoints",cp with { Hp=99 }));
        var progress = new QuestProgressDto("Q8",2,0,"{}");
        var accept = new QuestCommitRequest(Guid.NewGuid(),ca.CharacterId,x.SessionGeneration,x.Character.Revision,
            null,null,null,null,null,null,null,null,null,null,null,null,null,[progress],null);
        Assert.Equal(HttpStatusCode.OK, await Send("quests/commit", accept));
        var death = Guid.NewGuid();
        var right = new QuestRight(Guid.NewGuid(),"Q8",death.ToString(),cp.MapId,"q_dau_troc_khi",8,4);
        var grant = new CombatGrant(ca.CharacterId,x.SessionGeneration,x.Character.Revision + 1,
            1,0,0,0,0,0,0,0,"Q8",0,50,progress,[right],"drop");
        var batch = new CombatDeath(death,"srv-test-1",cp.MapId,"arena-131",false,[grant],[],1,1);
        Assert.Equal(HttpStatusCode.OK, await Send("combat/death-commit",batch));
        Assert.Equal(HttpStatusCode.OK, await Send("combat/death-commit",batch));
        Assert.Equal(HttpStatusCode.Conflict, await Send("combat/death-commit",batch with {
            Grants = [grant with { Outcome = "miss", Rights = [] }] }));
        Assert.Equal(HttpStatusCode.OK, await Send("leases/release",new ReleaseLeaseRequest(ca.CharacterId,x.SessionGeneration,"srv-test-1",null)));
        var restored = await ClaimOnlineSessionAsync(a.AccessToken, ca.CharacterId);
        Assert.Equal(right, Assert.Single(restored.Rights));
        Assert.Equal(x.Character.Revision+2,restored.Character.Revision);
        Assert.Equal(100,restored.Checkpoint.Hp);
    }

    [Fact]
    public async Task QuestPrivateRightIsBoundAndClaimIsAtomicAcrossRestart()
    {
        var (a, ca) = await RegisterAndCreateCharacterAsync("qpa");
        var (b, cb) = await RegisterAndCreateCharacterAsync("qpb");
        var x = await ClaimOnlineSessionAsync(a.AccessToken, ca.CharacterId);
        var y = await ClaimOnlineSessionAsync(b.AccessToken, cb.CharacterId);
        var right = new QuestRight(Guid.NewGuid(), "Q2", "HV_Q2_SupplyRack", "mock_thanhtrucvien", "q_vai_boc_chuoi", 12, 8);
        QuestCommitRequest Change(CharacterAggregateDto actor, bool claim) => new(Guid.NewGuid(),
            actor.Character.Id, actor.SessionGeneration, actor.Character.Revision, null, null, null, null, null, null,
            null, null, null, null, null, claim ? [..actor.Items, new ItemInstanceDto(0,0,3,right.TemplateId,0,0,1,1)] : null,
            null, [new QuestProgressDto("Q2", claim ? 3 : 2, 1, "{}")], null,
            new CheckpointWriteDto(actor.Character.Id,actor.SessionGeneration,actor.Checkpoint.CheckpointSeq+1,right.MapId,110,32,12,8),
            claim ? [] : [right], claim ? right.Id.ToString() : null);
        async Task<HttpStatusCode> Send(QuestCommitRequest req)
        {
            using var response = await client.SendAsync(InternalPost("/internal/v1/quests/commit", req));
            return response.StatusCode;
        }
        async Task<CharacterAggregateDto> Reload(CharacterAggregateDto actor)
        {
            using var response = await client.SendAsync(InternalPost("/internal/v1/leases/release",
                new ReleaseLeaseRequest(actor.Character.Id, actor.SessionGeneration, "srv-test-1", null)));
            response.EnsureSuccessStatusCode();
            return await ClaimOnlineSessionAsync(a.AccessToken, ca.CharacterId);
        }
        Assert.Equal(HttpStatusCode.OK, await Send(Change(x, false)));
        Assert.Equal(HttpStatusCode.Conflict, await Send(Change(y, true)));
        x = await Reload(x);
        Assert.Equal(right.Id, Assert.Single(x.Rights).Id);
        var pick = Change(x,true);
        Assert.Equal(HttpStatusCode.Conflict, await Send(pick with { Items = x.Items }));
        var other = pick with { CommandId = Guid.NewGuid() };
        var results = await Task.WhenAll(Send(pick), Send(other));
        Assert.Single(results, status => status == HttpStatusCode.OK);
        var winner = results[0] == HttpStatusCode.OK ? pick : other;
        Assert.Equal(HttpStatusCode.OK, await Send(winner));
        Assert.Equal(HttpStatusCode.Conflict, await Send(winner with { Gold=0 }));
        x = await Reload(x);
        Assert.Empty(x.Rights);
        Assert.Equal(1, x.Items.Single(i => i.TemplateId==right.TemplateId).Quantity);
        Assert.Equal(2, x.Checkpoint.CheckpointSeq);
        Assert.Equal(HttpStatusCode.Conflict, await Send(Change(x,true)));
    }

    [Fact]
    public async Task QuestCommitAndActiveWorldLootRestoreWork()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("qst");
        var agg = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);

        // /quests/commit commits Q6 admission + unlock + idempotency.
        var qReq = new QuestCommitRequest(
            Guid.NewGuid(), ch.CharacterId, agg.SessionGeneration, agg.Character.Revision,
            Gold: agg.Character.Gold + 500, Exp: 1000, Level: 5, Journey: 100, ClassId: 1, ClassChosenLevel: 5,
            ResetUsed: true, MpTutorialArmed: true, MpTutorialCompleted: false, OutfitId: null,
            Attributes: new AttributesDto(10, 5, 0, 5, 0),
            Items: null,
            SkillIds: new[] { 0, 1 },
            Quests: new[] { new QuestProgressDto("Q6", 3, 1, "{\"mentor\":\"Phong Du\"}") },
            UnlockFlags: new[] { "unlock_trucanhlam" });

        var qResp = await client.SendAsync(InternalPost("/internal/v1/quests/commit", qReq));
        Assert.Equal(HttpStatusCode.OK, qResp.StatusCode);
        var qRes = await qResp.Content.ReadFromJsonAsync<CommitResultDto>();
        Assert.Equal(agg.Character.Revision + 1, qRes!.NewRevision);

        var qReplay = await client.SendAsync(InternalPost("/internal/v1/quests/commit", qReq));
        Assert.Equal(HttpStatusCode.OK, qReplay.StatusCode);
        Assert.Equal(qRes.NewRevision, (await qReplay.Content.ReadFromJsonAsync<CommitResultDto>())!.NewRevision);

        // /loot/active lists unclaimed drops for map and removes claimed ones; bad merge returns 400.
        Guid dropId = Guid.NewGuid();
        var spawn = new LootSpawnBatchRequest(new[]
        {
            new WorldLootSpawnDto(
                dropId, Guid.NewGuid(), "mock_trucanhlam",
                "{\"templateId\":\"pot_hp_2\",\"rarity\":1,\"quantity\":2,\"binding\":0}",
                ch.CharacterId, DateTimeOffset.UtcNow.AddSeconds(20), DateTimeOffset.UtcNow.AddMinutes(3))
        });
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/loot/spawn-batch", spawn))).StatusCode);

        using var activeReq = new HttpRequestMessage(HttpMethod.Get, "/internal/v1/loot/active?mapId=mock_trucanhlam");
        activeReq.Headers.Add("X-Server-Secret", InternalSecret);
        var activeResp = await client.SendAsync(activeReq);
        Assert.Equal(HttpStatusCode.OK, activeResp.StatusCode);
        var activeDrops = await activeResp.Content.ReadFromJsonAsync<WorldLootActiveDto[]>();
        Assert.Contains(activeDrops!, d => d.ItemInstanceId == dropId);

        // Missing merge slot returns 400 MERGE_SLOT_MISSING (not 500).
        var badMerge = new LootClaimRequest(Guid.NewGuid(), dropId, ch.CharacterId, agg.SessionGeneration, qRes.NewRevision, 55, true, 3);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(InternalPost("/internal/v1/loot/claim", badMerge))).StatusCode);

        // Existing occupied slot 0 returns 409 SLOT_OCCUPIED (starter pot_hp_1 is in slot 0).
        var occSlot = new LootClaimRequest(Guid.NewGuid(), dropId, ch.CharacterId, agg.SessionGeneration, qRes.NewRevision, 0, false, 1);
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(InternalPost("/internal/v1/loot/claim", occSlot))).StatusCode);
    }

    [Fact]
    public async Task PvpHoldWritesPreArenaCheckpointsEnforcesStakeAndAbortRefunds100Percent()
    {
        var (authA, chA) = await RegisterAndCreateCharacterAsync("pvh1");
        var (authB, chB) = await RegisterAndCreateCharacterAsync("pvh2");
        var aggA = await ClaimOnlineSessionAsync(authA.AccessToken, chA.CharacterId);
        var aggB = await ClaimOnlineSessionAsync(authB.AccessToken, chB.CharacterId);

        // Non-design stake (e.g. 500) rejected 400.
        var badStake = new PvpHoldRequest(
            Guid.NewGuid(), "srv-test-1", 500,
            chA.CharacterId, aggA.SessionGeneration, new PvpPreArenaState(chA.CharacterId, "mock_vankhe", 110, 50, 16f, 2.3f),
            chB.CharacterId, aggB.SessionGeneration, new PvpPreArenaState(chB.CharacterId, "mock_vankhe", 105, 40, 5f, 3.0f), aggA.Character.Revision, aggB.Character.Revision);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(InternalPost("/internal/v1/pvp/hold", badStake))).StatusCode);

        // Valid stake 2000 holds gold and persists pre-Arena checkpoints inside transaction.
        Guid inviteId = Guid.NewGuid();
        var hold = badStake with { InviteId = inviteId, StakeEach = 2000 };
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/pvp/hold", hold))).StatusCode);

        // Pre-ACTIVE abort refunds 100% idempotently and refuses subsequent /pvp/active.
        var abortReq = new PvpAbortRequest(inviteId, "srv-test-1", "PRE_ACTIVE_CANCEL");
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/pvp/abort", abortReq))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/pvp/abort", abortReq))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(InternalPost("/internal/v1/pvp/active",
            new PvpActiveRequest(inviteId, Guid.NewGuid(), "srv-test-1")))).StatusCode);

        // Release and reclaim to confirm 100% refund + persisted pre-Arena checkpoint for A (110/50 at 16f).
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/leases/release",
            new ReleaseLeaseRequest(chA.CharacterId, aggA.SessionGeneration, "srv-test-1", null)))).StatusCode);
        var postA = await ClaimOnlineSessionAsync(authA.AccessToken, chA.CharacterId);
        Assert.Equal(15000, postA.Character.Gold);
        Assert.Equal("mock_vankhe", postA.Checkpoint.MapId);
        Assert.Equal(110, postA.Checkpoint.Hp);
        Assert.Equal(50, postA.Checkpoint.Mp);
    }

    [Fact]
    public async Task MalformedJsonReturns400AndBatchHeartbeatAndMultiItemCommitWork()
    {
        // Malformed JSON returns structured 400 INVALID_REQUEST instead of 500.
        using var badContent = new StringContent("{not valid json", System.Text.Encoding.UTF8, "application/json");
        var badJsonResp = await client.PostAsync("/api/v1/auth/login", badContent);
        Assert.Equal(HttpStatusCode.BadRequest, badJsonResp.StatusCode);
        var errBody = await badJsonResp.Content.ReadFromJsonAsync<ApiError>();
        Assert.Equal("INVALID_REQUEST", errBody?.Code);

        // Batch /leases/heartbeat renews matching leases and ignores stale ones in one UNNEST statement.
        var (auth1, ch1) = await RegisterAndCreateCharacterAsync("hb1");
        var (auth2, ch2) = await RegisterAndCreateCharacterAsync("hb2");
        var agg1 = await ClaimOnlineSessionAsync(auth1.AccessToken, ch1.CharacterId, "srv-hb");
        var agg2 = await ClaimOnlineSessionAsync(auth2.AccessToken, ch2.CharacterId, "srv-hb");

        var hbReq = new HeartbeatLeasesRequest("srv-hb", new[]
        {
            new LeaseRefDto(ch1.CharacterId, agg1.SessionGeneration),
            new LeaseRefDto(ch2.CharacterId, agg2.SessionGeneration),
            new LeaseRefDto(ch1.CharacterId, agg1.SessionGeneration + 99) // stale ignored
        });
        var hbResp = await client.SendAsync(InternalPost("/internal/v1/leases/heartbeat", hbReq));
        Assert.Equal(HttpStatusCode.OK, hbResp.StatusCode);
        using var hbDoc = System.Text.Json.JsonDocument.Parse(await hbResp.Content.ReadAsStringAsync());
        Assert.Equal(2, hbDoc.RootElement.GetProperty("renewed").GetInt32());

        // Batch UNNEST items + skills + unlock flags commit & reload cleanly.
        var multiItems = new[]
        {
            new ItemInstanceDto(0, 2, 0, "wpn_kiem_2_tran_ma", 2, 8, 1, 1),
            new ItemInstanceDto(0, 0, 0, "pot_hp_2", 1, 0, 12, 0),
            new ItemInstanceDto(0, 0, 1, "pot_mp_2", 1, 0, 9, 0),
            new ItemInstanceDto(0, 1, 0, "arm_bach_hac", 1, 4, 1, 0)
        };
        var multiCommit = new EconomyCommitRequest(
            Guid.NewGuid(), ch1.CharacterId, agg1.SessionGeneration, agg1.Character.Revision,
            Gold: 9500, Exp: 1200, Level: 5, Journey: 25, ClassId: 1, ClassChosenLevel: 5,
            ResetUsed: true, MpTutorialArmed: true, MpTutorialCompleted: true, OutfitId: 2,
            Attributes: new AttributesDto(8, 7, 0, 5, 0),
            Items: multiItems,
            SkillIds: new[] { 0, 1, 2 },
            Quests: null,
            UnlockFlags: new[] { "unlock_trucanhlam", "unlock_bachvannhai" });
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/economy/commit", multiCommit))).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/leases/release",
            new ReleaseLeaseRequest(ch1.CharacterId, agg1.SessionGeneration, "srv-hb", null)))).StatusCode);
        var reloaded = await ClaimOnlineSessionAsync(auth1.AccessToken, ch1.CharacterId, "srv-hb");
        Assert.Equal(4, reloaded.Items.Count);
        Assert.Equal(new[] { 0, 1, 2 }, reloaded.SkillIds);
        Assert.Contains("unlock_trucanhlam", reloaded.UnlockFlags);
        Assert.Contains("unlock_bachvannhai", reloaded.UnlockFlags);
    }

    private async Task<HttpResponseMessage> Write<T>(string route, T value)
    {
        using var request = InternalPost("/internal/v1/" + route, value);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task EconomySwapSplitAndReplayPreserveIdentityAndRejectStaleRevision()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("swap");
        var actor = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        var hp = actor.Items.Single(i => i.TemplateId == "pot_hp_1");
        var mp = actor.Items.Single(i => i.TemplateId == "pot_mp_1");
        var rows = actor.Items.Select(i => i == hp ? hp with { Slot = mp.Slot, Quantity = 3 } :
            i == mp ? mp with { Slot = hp.Slot } : i).Append(hp with { Slot = 59, Id = 0, Quantity = 2 }).ToArray();
        var change = new EconomyCommitRequest(Guid.NewGuid(), ch.CharacterId, actor.SessionGeneration,
            actor.Character.Revision, 1500, null, null, null, null, null, null, null, null, null, null,
            rows, null, null, null);
        const string route = "economy/commit";
        foreach (var bad in new[] { hp with { Slot = 60 }, hp with { Slot = 55 },
                     hp with { Id = long.MaxValue, Slot = 55 }, hp with { Id = 0, Location = 1, Slot = 40 } })
        {
            var invalid = change with { Items = rows.Append(bad).ToArray() };
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(route, invalid)).StatusCode);
        }
        var pair = await Task.WhenAll(Write(route, change), Write(route, change));
        var first = await pair[0].EnsureSuccessStatusCode().Content.ReadFromJsonAsync<CommitResultDto>();
        var replay = await pair[1].EnsureSuccessStatusCode().Content.ReadFromJsonAsync<CommitResultDto>();
        Assert.Equal(first!.Items!.ToArray(), replay!.Items!.ToArray());
        Assert.Equal(hp.Id, first.Items!.Single(i => i.Location == 0 && i.Slot == mp.Slot).Id);
        Assert.Equal(5, first.Items!.Where(i => i.TemplateId == hp.TemplateId).Sum(i => i.Quantity));
        Assert.True(first.Items!.Single(i => i.Slot == 59).Id > 0);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(route, change with { Gold = 2000 })).StatusCode);
        var next = change with { CommandId = Guid.NewGuid(), ExpectedRevision = first.NewRevision, Items = actor.Items };
        var race = await Task.WhenAll(Write(route, next), Write(route, next with { CommandId = Guid.NewGuid(), Gold = 50 }));
        Assert.Single(race, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(race, r => r.StatusCode == HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task PotionRequiresOrderedDebitAndReplaysAfterLostResponse()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("pot");
        var actor = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        var hp = actor.Items.Single(i => i.TemplateId == "pot_hp_1");
        var debit = new PotionDebit(Guid.NewGuid(), ch.CharacterId, "srv-test-1", actor.SessionGeneration,
            1, hp.Id, hp.TemplateId, actor.Character.Revision, false);
        const string route = "economy/potion";
        foreach (var bad in new[] { debit with { Sequence = 2 }, debit with { ServerInstanceId = "wrong" },
            debit with { ItemId = long.MaxValue }, debit with { ExpectedRevision = 999 } })
            Assert.Equal(HttpStatusCode.Conflict, (await Write(route, bad)).StatusCode);
        var race = await Task.WhenAll(Write(route, debit), Write(route, debit));
        Assert.All(race, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var recovery = debit with { Recovery = true, ExpectedRevision = 0 };
        Assert.Equal(HttpStatusCode.OK, (await Write(route, recovery)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(route, recovery with { Sequence = 2 })).StatusCode);
        var release = new ReleaseLeaseRequest(ch.CharacterId, actor.SessionGeneration, "srv-test-1", null);
        (await Write("leases/release", release)).EnsureSuccessStatusCode();
        var next = recovery with { CommandId = Guid.NewGuid(), Sequence = 2 };
        Assert.Equal(HttpStatusCode.Conflict, (await Write(route, next)).StatusCode);
        var fresh = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(route, next)).StatusCode);
        Assert.Equal(actor.Character.Revision + 1, fresh.Character.Revision);
        Assert.Equal(hp.Quantity - 1, fresh.Items.Single(i => i.Id == hp.Id).Quantity);
    }

    [Fact]
    public async Task LootMergeValidatesDeltaZoneAndCapacityBeforeMarkingClaimed()
    {
        var (auth, ch) = await RegisterAndCreateCharacterAsync("merge");
        var actor = await ClaimOnlineSessionAsync(auth.AccessToken, ch.CharacterId);
        var hp = actor.Items.Single(i => i.TemplateId == "pot_hp_1");
        var now = DateTimeOffset.UtcNow;
        var drop = new WorldLootSpawnDto(Guid.NewGuid(), Guid.NewGuid(), "mock_vankhe",
            """{"templateId":"pot_hp_1","quantity":2}""", ch.CharacterId, now, now.AddMinutes(5));
        (await Write("loot/spawn-batch", new LootSpawnBatchRequest(new[] { drop }))).EnsureSuccessStatusCode();
        var claim = new LootClaimRequest(Guid.NewGuid(), drop.ItemInstanceId, ch.CharacterId,
            actor.SessionGeneration, actor.Character.Revision, hp.Slot, true, hp.Quantity + 2, drop.MapId);
        const string route = "loot/claim";
        foreach (var invalid in new[] { claim with { MergeQuantity = 99 }, claim with { MapId = "different" },
                     claim with { TargetSlot = 1 }, claim with { TargetSlot = 60, MergeExisting = false } })
            Assert.False((await Write(route, invalid)).IsSuccessStatusCode);
        var claims = await Task.WhenAll(Write(route, claim), Write(route, claim));
        foreach (var response in claims)
        {
            var result = await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<LootClaimResponse>();
            Assert.Equal(hp with { Quantity = hp.Quantity + 2 }, result!.ClaimedItem);
        }
    }

    [Fact]
    public async Task LootWindowsUsePreRewardLevelAndBossException()
    {
        var (_, owner) = await RegisterAndCreateCharacterAsync("owner");
        var (auth, other) = await RegisterAndCreateCharacterAsync("other");
        var actor = await ClaimOnlineSessionAsync(auth.AccessToken, other.CharacterId);
        var now = DateTimeOffset.UtcNow;
        var later = now.AddMinutes(2);
        var past = now.AddSeconds(-1);
        WorldLootSpawnDto Make(bool locked, bool restricted, bool contributor, bool boss, int atDeath, bool expired = false)
        {
            string data = System.Text.Json.JsonSerializer.Serialize(new
            {
                templateId = "pot_hp_1", quantity = 1, boss, mobLevel = 8,
                actors = new[] { other.CharacterId }, levels = new[] { atDeath },
                contributors = contributor ? new[] { other.CharacterId } : Array.Empty<long>(),
                contributorUntil = (restricted ? later : past).ToUnixTimeSeconds()
            });
            return new WorldLootSpawnDto(Guid.NewGuid(), Guid.NewGuid(), "mock_vankhe", data,
                owner.CharacterId, locked ? later : past.AddSeconds(-10), expired ? past : later.AddSeconds(30));
        }
        var drops = new[] {
            Make(true, true, true, false, 8), Make(false, true, false, false, 8),
            Make(false, false, true, false, 4), Make(false, false, true, false, 8, true),
            Make(false, true, true, false, 5), Make(false, false, false, true, 1)
        };
        (await Write("loot/spawn-batch", new LootSpawnBatchRequest(drops))).EnsureSuccessStatusCode();
        long revision = actor.Character.Revision;
        for (int i = 0; i < drops.Length; i++)
        {
            var claim = new LootClaimRequest(Guid.NewGuid(), drops[i].ItemInstanceId, other.CharacterId,
                actor.SessionGeneration, revision, 10 + i, false, 0, drops[i].MapId);
            var result = await Write("loot/claim", claim);
            if (i < 4) Assert.False(result.IsSuccessStatusCode);
            else
            {
                result.EnsureSuccessStatusCode();
                revision++;
            }
        }
    }
}

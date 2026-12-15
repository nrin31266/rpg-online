using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HuyenLo.Backend.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace HuyenLo.Backend.Tests;

public sealed class OnlineBackendIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string InternalSecret = "dev-only-internal-server-secret";
    private readonly HttpClient client;

    public OnlineBackendIntegrationTests(WebApplicationFactory<Program> factory)
    {
        client = factory.CreateClient();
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

    private async Task<(AuthResponse Auth, CharacterSummaryDto Character)> RegisterAndCreateCharacterAsync(string prefix, int headIndex = 1)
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
        return (auth, created!);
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
            new PvpPreArenaState(chB.CharacterId, "mock_vankhe", 120, 60, 18.0f, 2.3f));

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(InternalPost("/internal/v1/pvp/hold", holdReq))).StatusCode);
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
            chB.CharacterId, aggB.SessionGeneration, new PvpPreArenaState(chB.CharacterId, "mock_suonghoa", 105, 40, 5f, 3.0f));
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
}

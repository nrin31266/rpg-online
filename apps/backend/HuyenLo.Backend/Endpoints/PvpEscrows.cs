using System.Text.Json;
using Dapper;
using HuyenLo.Backend.Contracts;
using Npgsql;

namespace HuyenLo.Backend.Endpoints;

internal static class PvpEscrows
{
    // Escrow is the durable match identity. The terminal receipt is immutable, even after later trades.
    private sealed class Row
    {
        public Guid InviteId { get; init; }
        public Guid? MatchId { get; set; }
        public long CharAId { get; init; }
        public long CharBId { get; init; }
        public long StakeEach { get; init; }
        public string ServerInstanceId { get; init; } = "";
        public string Phase { get; set; } = "";
        public string? Outcome { get; set; }
        public long? WinnerCharacterId { get; set; }
        public string? HoldHash { get; init; }
        public string? Receipt { get; init; }
        public long Fee { get; set; }
        public long[] Ids => [CharAId, CharBId];
    }

    internal static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/pvp/hold", Hold);
        group.MapPost("/pvp/bind", (PvpActiveRequest req, NpgsqlDataSource db) => Advance(req, db, "bind"));
        group.MapPost("/pvp/active", (PvpActiveRequest req, NpgsqlDataSource db) => Advance(req, db, "active"));
        group.MapPost("/pvp/pulse", (PvpActiveRequest req, NpgsqlDataSource db) => Advance(req, db, "pulse"));
        group.MapPost("/pvp/settle", (PvpSettleRequest req, NpgsqlDataSource db) =>
            Finish(db, null, req.MatchId, req.ServerInstanceId, req.Outcome, req.WinnerCharacterId));
        group.MapPost("/pvp/abort", (PvpAbortRequest req, NpgsqlDataSource db) =>
            Finish(db, req.InviteId, null, req.ServerInstanceId, "SYSTEM_ABORT", null));
    }

    static IResult Conflict() => Results.Conflict(new ApiError("PVP_STATE_CONFLICT", "Duel state changed."));

    internal static Task<bool> Pending(NpgsqlConnection conn, NpgsqlTransaction tx, long id) =>
        conn.ExecuteScalarAsync<bool>("""
            SELECT EXISTS(SELECT 1 FROM pvp_escrows WHERE settled_at IS NULL AND @id IN (char_a_id,char_b_id))
            """, new { id }, tx);

    static async Task<PvpEscrowResultDto> Snapshot(NpgsqlConnection conn, NpgsqlTransaction tx, Row row)
    {
        if (row.Receipt != null) return JsonSerializer.Deserialize<PvpEscrowResultDto>(row.Receipt)!;
        var players = await conn.QueryAsync<DuelBalance>("""
            SELECT c.id,c.gold,c.journey,c.revision,p.checkpoint_seq AS "CheckpointSeq",
              EXISTS(SELECT 1 FROM quest_progress q WHERE q.character_id=c.id AND q.quest_id='Q9' AND q.state=3) AS "Q9Ready"
            FROM characters c JOIN recovery_checkpoints p ON p.character_id=c.id WHERE c.id=ANY(@Ids) ORDER BY c.id
            """, new { row.Ids }, tx);
        return new(true, row.InviteId, row.MatchId, row.Phase, row.Outcome, row.WinnerCharacterId, row.Fee, players.ToArray());
    }

    static bool Valid(PvpPreArenaState? cp, long id) => cp != null && cp.CharacterId == id &&
        cp.MapId == "mock_vankhe" && cp.Hp > 0 && cp.Mp >= 0 &&
        cp.SafeX is float x && float.IsFinite(x) && cp.SafeY is float y && float.IsFinite(y);

    static async Task<IResult> Hold(PvpHoldRequest req, NpgsqlDataSource db)
    {
        if (req.InviteId == Guid.Empty || string.IsNullOrWhiteSpace(req.ServerInstanceId) ||
            req.CharAId == req.CharBId || !ValidationRules.IsValidPvpStake(req.StakeEach) ||
            !Valid(req.PreArenaA, req.CharAId) || !Valid(req.PreArenaB, req.CharBId))
            return Results.BadRequest(new ApiError("VALIDATION_FAILED", "Invalid duel."));

        await using var conn = await db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        string hash = ValidationRules.ComputePayloadHash(req);
        await EconomyWrites.LockCommand(conn, tx, req.InviteId);
        var prior = await conn.QuerySingleOrDefaultAsync<Row>(
            "SELECT * FROM pvp_escrows WHERE invite_id=@InviteId FOR UPDATE", new { req.InviteId }, tx);
        if (prior != null)
            return prior.HoldHash == hash ? Results.Ok(await Snapshot(conn, tx, prior)) : Conflict();

        long[] ids = [req.CharAId, req.CharBId];
        var pair = (await conn.QueryAsync<(long Id, long Gold, int Level, long Revision)>("""
            SELECT id,gold,level,revision FROM characters WHERE id=ANY(@ids) ORDER BY id FOR UPDATE
            """, new { ids }, tx)).ToArray();
        if (pair.Length != 2 || pair.Any(c => c.Gold < req.StakeEach ||
            c.Revision != (c.Id == req.CharAId ? req.RevisionA : req.RevisionB)) ||
            Math.Abs(pair[0].Level - pair[1].Level) > 5) return Conflict();

        // Any two competing pairs sharing a character serialize before checking either column.
        foreach (var c in pair)
        {
            if (await Pending(conn, tx, c.Id)) return Conflict();
            var generation = c.Id == req.CharAId ? req.CharAGeneration : req.CharBGeneration;
            var cp = c.Id == req.CharAId ? req.PreArenaA : req.PreArenaB;
            var lease = await conn.QuerySingleOrDefaultAsync<long?>("""
                SELECT session_generation FROM character_leases WHERE character_id=@Id
                AND server_instance_id=@ServerInstanceId AND expires_at>clock_timestamp() FOR UPDATE
                """, new { c.Id, req.ServerInstanceId }, tx);
            if (lease != generation) return Conflict();
            long seq = await conn.ExecuteScalarAsync<long>("""
                SELECT checkpoint_seq FROM recovery_checkpoints WHERE character_id=@Id FOR UPDATE
                """, new { c.Id }, tx);
            if (!await InternalLeaseAndCheckpointEndpoints.WriteCheckpointIfMonotonicAsync(conn, tx,
                new(c.Id, generation, seq + 1, cp.MapId, cp.Hp, cp.Mp, cp.SafeX, cp.SafeY))) return Conflict();
        }

        await conn.ExecuteAsync("UPDATE characters SET gold=gold-@StakeEach,revision=revision+1 WHERE id=ANY(@ids)",
            new { ids, req.StakeEach }, tx);
        var row = await conn.QuerySingleAsync<Row>("""
            INSERT INTO pvp_escrows(invite_id,char_a_id,char_b_id,stake_each,phase,pre_arena_json,server_instance_id,hold_hash)
            VALUES(@InviteId,@lo,@hi,@StakeEach,'HELD',CAST(@pre AS jsonb),@ServerInstanceId,@hash) RETURNING *
            """, new { req.InviteId, lo = pair[0].Id, hi = pair[1].Id, req.StakeEach, req.ServerInstanceId, hash,
                pre = JsonSerializer.Serialize(new[] { req.PreArenaA, req.PreArenaB }) }, tx);
        var result = await Snapshot(conn, tx, row);
        await tx.CommitAsync();
        return Results.Ok(result);
    }

    static async Task<bool> OwnsBoth(NpgsqlConnection conn, NpgsqlTransaction tx, Row row, string server) =>
        (await conn.QueryAsync<long>("""
            SELECT character_id FROM character_leases WHERE character_id=ANY(@Ids)
              AND server_instance_id=@server AND expires_at>clock_timestamp()
            ORDER BY character_id FOR SHARE
            """, new { row.Ids, server }, tx)).Count() == 2;

    static async Task<IResult> Advance(PvpActiveRequest req, NpgsqlDataSource db, string op)
    {
        if (req.MatchId == Guid.Empty) return Conflict();
        await using var conn = await db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        var row = await conn.QuerySingleOrDefaultAsync<Row>(
            "SELECT * FROM pvp_escrows WHERE invite_id=@InviteId AND server_instance_id=@ServerInstanceId FOR UPDATE", req, tx);
        if (row == null || (row.MatchId != req.MatchId && !(op == "bind" && row.MatchId == null))) return Conflict();
        if (row.Outcome != null)
            return op == "pulse" ? Results.Ok(await Snapshot(conn, tx, row)) : Conflict();
        if (!await OwnsBoth(conn, tx, row, req.ServerInstanceId)) return Conflict();
        if (op == "bind" && row.MatchId == null)
        {
            await EconomyWrites.LockCommand(conn, tx, req.MatchId);
            if (await conn.ExecuteScalarAsync<bool>("SELECT EXISTS(SELECT 1 FROM pvp_escrows WHERE match_id=@MatchId)", req, tx))
                return Conflict();
        }
        if (op == "active") row.Phase = "ACTIVE";
        row.MatchId = req.MatchId;
        await conn.ExecuteAsync("""
            UPDATE pvp_escrows SET match_id=@MatchId,phase=@Phase,heartbeat_at=NOW(),
                active_at=CASE WHEN @Phase='ACTIVE' THEN COALESCE(active_at,NOW()) ELSE NULL END
            WHERE invite_id=@InviteId
            """, new { row.InviteId, row.MatchId, row.Phase }, tx);
        await tx.CommitAsync();
        return Results.Ok(new { ok = true, row.Phase, row.MatchId, row.InviteId });
    }

    static async Task<IResult> Finish(NpgsqlDataSource db, Guid? invite, Guid? match, string server,
        string outcome, long? winner)
    {
        if (outcome is not ("WIN" or "FORFEIT" or "DRAW" or "SYSTEM_ABORT") ||
            (outcome is "WIN" or "FORFEIT") != winner.HasValue) return Conflict();
        await using var conn = await db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        var row = await conn.QuerySingleOrDefaultAsync<Row>("""
            SELECT * FROM pvp_escrows WHERE server_instance_id=@server AND (invite_id=@invite OR match_id=@match) FOR UPDATE
            """, new { invite, match, server }, tx);
        if (row == null || winner.HasValue && !row.Ids.Contains(winner.Value)) return Conflict();
        if (row.Outcome != null)
            return row.Outcome == outcome && row.WinnerCharacterId == winner
                ? Results.Ok(await Snapshot(conn, tx, row)) : Conflict();
        if (outcome != "SYSTEM_ABORT" && (row.Phase != "ACTIVE" || !await OwnsBoth(conn, tx, row, server))) return Conflict();
        var result = await Pay(conn, tx, row, outcome, winner);
        await tx.CommitAsync();
        return Results.Ok(result);
    }

    static async Task<PvpEscrowResultDto> Pay(NpgsqlConnection conn, NpgsqlTransaction tx, Row row,
        string outcome, long? winner)
    {
        await conn.ExecuteAsync("SELECT id FROM characters WHERE id=ANY(@Ids) ORDER BY id FOR UPDATE", new { row.Ids }, tx);
        bool refund = outcome == "SYSTEM_ABORT";
        row.Outcome = outcome;
        row.Phase = refund ? "ABORTED" : "SETTLED";
        row.WinnerCharacterId = winner;
        row.Fee = refund ? 0 : row.StakeEach / 5;
        long payout = winner.HasValue ? 2 * row.StakeEach - row.Fee : row.StakeEach - row.Fee / 2;
        await conn.ExecuteAsync("""
            UPDATE characters SET gold=gold+CASE WHEN CAST(@winner AS bigint) IS NULL OR id=@winner THEN @payout ELSE 0 END,
                journey=journey+CASE WHEN id=@winner THEN 200 ELSE 0 END,revision=revision+1
            WHERE id=ANY(@Ids)
            """, new { winner, payout, row.Ids }, tx);
        if (outcome is "WIN" or "DRAW")
            await conn.ExecuteAsync("""
                UPDATE quest_progress SET state=3,updated_at=NOW()
                WHERE character_id=ANY(@Ids) AND quest_id='Q9' AND state=2 AND active_group=0
                """, new { row.Ids }, tx);
        var result = await Snapshot(conn, tx, row);
        await conn.ExecuteAsync("""
            UPDATE pvp_escrows SET phase=@Phase,outcome=@Outcome,winner_character_id=@WinnerCharacterId,
              fee=@Fee,settled_at=NOW(),receipt=CAST(@json AS jsonb) WHERE invite_id=@InviteId
            """, new { row.Phase, row.Outcome, row.WinnerCharacterId, row.Fee, row.InviteId,
                json = JsonSerializer.Serialize(result) }, tx);
        return result;
    }

    internal static async Task RefundAbandoned(NpgsqlConnection conn, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await using var tx = await conn.BeginTransactionAsync(ct);
            var row = await conn.QuerySingleOrDefaultAsync<Row>("""
                SELECT * FROM pvp_escrows WHERE settled_at IS NULL AND
                 ((match_id IS NULL AND created_at < NOW()-INTERVAL '60 seconds') OR
                  (match_id IS NOT NULL AND COALESCE(heartbeat_at,active_at,created_at)<NOW()-INTERVAL '90 seconds'))
                ORDER BY created_at LIMIT 1 FOR UPDATE SKIP LOCKED
                """, transaction: tx);
            if (row == null) return;
            await Pay(conn, tx, row, "SYSTEM_ABORT", null);
            await tx.CommitAsync(ct);
        }
    }
}

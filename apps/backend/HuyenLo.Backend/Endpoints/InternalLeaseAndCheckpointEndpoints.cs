using Dapper;
using HuyenLo.Backend.Auth;
using HuyenLo.Backend.Contracts;
using HuyenLo.Backend.Data;
using Npgsql;

namespace HuyenLo.Backend.Endpoints;

public static class InternalLeaseAndCheckpointEndpoints
{
    public static void MapInternalLeaseAndCheckpoints(this WebApplication app)
    {
        var grp = app.MapGroup("/internal/v1").AddEndpointFilter<InternalSecretFilter>();
        grp.MapPost("/world/heartbeat", (WorldPulse pulse, WorldReadiness world) =>
            world.Accept(pulse) ? Results.Ok(new { ok = true }) : Results.Conflict());
        grp.MapPost("/world/incident", (WorldIncident data, WorldReadiness world, ILogger<WorldReadiness> log) =>
        {
            if (!Guid.TryParseExact(data.Id, "N", out var reportId) || reportId == Guid.Empty || data.CharacterId <= 0 || string.IsNullOrWhiteSpace(data.Map) ||
                data.Map.Length > 64 || data.Map.Any(char.IsControl) || data.Trace is { Length: > 100 })
                return Results.BadRequest();
            world.Record(data);
            log.LogInformation("REPORT id={ReportId:N} actor={Actor} generation={Generation} map={Map} tick={Tick} ack={Ack}",
                reportId, data.CharacterId, data.Generation, data.Map, data.ServerTick, data.Acknowledged);
            return Results.Ok(new { ok = true });
        });

        grp.MapPost("/leases/resume", SessionRecovery.Resume);
        grp.MapPost("/revive", SessionRecovery.Revive);

        grp.MapPost("/leases/claim", async (ClaimLeaseRequest req, NpgsqlDataSource db) =>
        {
            if (string.IsNullOrWhiteSpace(req.ServerInstanceId))
                return Results.BadRequest(new ApiError("VALIDATION_FAILED", "ServerInstanceId required."));

            await using var conn = await db.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            var ticket = await conn.QuerySingleOrDefaultAsync<(long CharacterId, DateTime ExpiresAt, DateTime? ConsumedAt)>(
                """
                SELECT character_id, expires_at, consumed_at
                FROM game_tickets
                WHERE ticket_id = @TicketId
                FOR UPDATE;
                """,
                new { req.TicketId }, tx);

            if (ticket.CharacterId == 0 ||
                ticket.CharacterId != req.CharacterId ||
                ticket.ConsumedAt != null ||
                ticket.ExpiresAt <= DateTime.UtcNow)
            {
                return Results.Conflict(new ApiError("TICKET_INVALID", "Game ticket invalid, expired, or already used."));
            }

            // Lock character row first to serialize competing claims cleanly.
            await conn.ExecuteAsync(
                "SELECT id FROM characters WHERE id = @CharacterId FOR UPDATE;",
                new { req.CharacterId }, tx);

            var existingLease = await conn.QuerySingleOrDefaultAsync<(string ServerInstanceId, long SessionGeneration, DateTime ExpiresAt)>(
                """
                SELECT server_instance_id, session_generation, expires_at
                FROM character_leases
                WHERE character_id = @CharacterId
                FOR UPDATE;
                """,
                new { req.CharacterId }, tx);

            if (!string.IsNullOrEmpty(existingLease.ServerInstanceId) && existingLease.ExpiresAt > DateTime.UtcNow)
                return Results.Conflict(new ApiError("LEASE_ACTIVE", "Character already holds an active lease."));

            if (await PvpEscrows.Pending(conn, tx, req.CharacterId))
                return Results.Conflict(new ApiError("PVP_BUSY", "Waiting for duel settlement."));

            long nextGeneration = Math.Max(1L, existingLease.SessionGeneration + 1L);

            await conn.ExecuteAsync(
                "UPDATE game_tickets SET consumed_at = NOW(), server_id = @ServerInstanceId WHERE ticket_id = @TicketId;",
                new { req.ServerInstanceId, req.TicketId }, tx);

            await conn.ExecuteAsync(
                """
                INSERT INTO character_leases(character_id, server_instance_id, session_generation, expires_at)
                VALUES(@CharacterId, @ServerInstanceId, @nextGeneration, NOW() + INTERVAL '90 seconds')
                ON CONFLICT (character_id) DO UPDATE
                SET server_instance_id = EXCLUDED.server_instance_id, potion_seq = 0,
                    session_generation = EXCLUDED.session_generation,
                    expires_at = EXCLUDED.expires_at;
                """,
                new { req.CharacterId, req.ServerInstanceId, nextGeneration }, tx);

            var aggregate = await CharacterRepository.LoadAggregateAsync(conn, tx, req.CharacterId, nextGeneration);
            if (aggregate == null)
                return Results.NotFound(new ApiError("CHARACTER_NOT_FOUND", "Character not found."));

            await tx.CommitAsync();
            return Results.Ok(aggregate);
        });

        grp.MapPost("/leases/heartbeat", async (HeartbeatLeasesRequest req, NpgsqlDataSource db) =>
        {
            if (req.Leases == null || req.Leases.Count == 0 || string.IsNullOrWhiteSpace(req.ServerInstanceId))
                return Results.Ok(new { renewed = 0 });

            long[] charIds = req.Leases.Select(l => l.CharacterId).ToArray();
            long[] generations = req.Leases.Select(l => l.SessionGeneration).ToArray();

            await using var conn = await db.OpenConnectionAsync();
            int renewed = await conn.ExecuteAsync(
                """
                UPDATE character_leases cl
                SET expires_at = NOW() + INTERVAL '90 seconds'
                FROM UNNEST(@charIds::bigint[], @generations::bigint[]) AS req(cid, gen)
                WHERE cl.character_id = req.cid
                  AND cl.session_generation = req.gen
                  AND cl.server_instance_id = @ServerInstanceId
                  AND cl.expires_at > NOW();
                """,
                new { charIds, generations, req.ServerInstanceId });
            return Results.Ok(new { renewed });
        });

        grp.MapPost("/leases/release", async (ReleaseLeaseRequest req, NpgsqlDataSource db) =>
        {
            await using var conn = await db.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            var lease = await conn.QuerySingleOrDefaultAsync<(string ServerInstanceId, long SessionGeneration)>(
                "SELECT server_instance_id, session_generation FROM character_leases WHERE character_id = @CharacterId AND expires_at > NOW() FOR UPDATE;",
                new { req.CharacterId }, tx);

            if (string.IsNullOrEmpty(lease.ServerInstanceId) ||
                lease.ServerInstanceId != req.ServerInstanceId ||
                lease.SessionGeneration != req.SessionGeneration)
            {
                return Results.Conflict(new ApiError("STALE_LEASE", "Release rejected due to stale generation or wrong server."));
            }

            if (req.FinalCheckpoint != null && !await PvpEscrows.Pending(conn, tx, req.CharacterId))
            {
                await WriteCheckpointIfMonotonicAsync(conn, tx, req.FinalCheckpoint with
                {
                    CharacterId = req.CharacterId,
                    SessionGeneration = req.SessionGeneration
                });
            }

            await conn.ExecuteAsync(
                "UPDATE character_leases SET expires_at = '1970-01-01T00:00:00Z'::timestamptz WHERE character_id = @CharacterId;",
                new { req.CharacterId }, tx);
            await tx.CommitAsync();
            return Results.Ok(new { ok = true });
        });

        grp.MapPost("/checkpoints", async (CheckpointWriteDto req, NpgsqlDataSource db) =>
        {
            await using var conn = await db.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            var lease = await conn.QuerySingleOrDefaultAsync<(long SessionGeneration, DateTime ExpiresAt)>(
                "SELECT session_generation, expires_at FROM character_leases WHERE character_id = @CharacterId FOR SHARE;",
                new { req.CharacterId }, tx);

            if (lease.SessionGeneration != req.SessionGeneration || lease.ExpiresAt <= DateTime.UtcNow)
                return Results.Conflict(new ApiError("STALE_LEASE", "Active matching lease required for checkpoint write."));

            if (await PvpEscrows.Pending(conn, tx, req.CharacterId))
                return Results.Conflict(new ApiError("PVP_BUSY", "Pre-arena checkpoint protected."));
            bool written = await WriteCheckpointIfMonotonicAsync(conn, tx, req);
            // A lost ACK may repeat the identical checkpoint, never a changed payload.
            if (!written) written = await conn.ExecuteScalarAsync<bool>("""
                SELECT EXISTS(SELECT 1 FROM recovery_checkpoints
                    WHERE character_id=@CharacterId AND session_generation=@SessionGeneration
                    AND checkpoint_seq=@CheckpointSeq AND map_id=@MapId AND hp=@Hp AND mp=@Mp
                    AND safe_x IS NOT DISTINCT FROM @SafeX AND safe_y IS NOT DISTINCT FROM @SafeY)
                """, req, tx);
            await tx.CommitAsync();
            return written
                ? Results.Ok(new { ok = true, req.CheckpointSeq })
                : Results.Conflict(new ApiError("STALE_CHECKPOINT", "Checkpoint sequence is older than persisted state."));
        });
    }

    internal static async Task<bool> WriteCheckpointIfMonotonicAsync(NpgsqlConnection conn, NpgsqlTransaction tx, CheckpointWriteDto cp)
    {
        var existing = await conn.QuerySingleOrDefaultAsync<(long SessionGeneration, long CheckpointSeq)>(
            "SELECT session_generation, checkpoint_seq FROM recovery_checkpoints WHERE character_id = @CharacterId FOR UPDATE;",
            new { cp.CharacterId }, tx);

        if (cp.SessionGeneration < existing.SessionGeneration ||
            (cp.SessionGeneration == existing.SessionGeneration && cp.CheckpointSeq <= existing.CheckpointSeq))
        {
            return false;
        }

        await conn.ExecuteAsync(
            """
            INSERT INTO recovery_checkpoints(character_id, map_id, hp, mp, safe_x, safe_y, checkpoint_seq, session_generation, updated_at)
            VALUES(@CharacterId, @MapId, @Hp, @Mp, @SafeX, @SafeY, @CheckpointSeq, @SessionGeneration, NOW())
            ON CONFLICT (character_id) DO UPDATE
            SET map_id = EXCLUDED.map_id,
                hp = EXCLUDED.hp,
                mp = EXCLUDED.mp,
                safe_x = EXCLUDED.safe_x,
                safe_y = EXCLUDED.safe_y,
                checkpoint_seq = EXCLUDED.checkpoint_seq,
                session_generation = EXCLUDED.session_generation,
                updated_at = NOW();
            """,
            cp, tx);
        return true;
    }
}

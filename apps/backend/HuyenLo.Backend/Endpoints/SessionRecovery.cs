using System.Text.Json;
using Dapper;
using HuyenLo.Backend.Contracts;
using Npgsql;

namespace HuyenLo.Backend.Endpoints;

// Internal commands only. The game server authenticates the connection and owns simulation.
internal static class SessionRecovery
{
    public sealed record Rotation(Guid CommandId, long CharacterId, long SessionGeneration, string ServerInstanceId);
    public sealed record Revival(Guid CommandId, long CharacterId, long SessionGeneration, string ServerInstanceId,
        long ExpectedRevision, long DeathSeq, long ScrollId, CheckpointWriteDto Checkpoint);

    internal static Task<IResult> Resume(Rotation req, NpgsqlDataSource db) =>
        Execute(req.CommandId, req.CharacterId, ValidationRules.ComputePayloadHash(req), db, async (conn, tx) =>
        {
            // Keep potion_seq and the existing inventory revision. The command receipt
            // makes a lost HTTP response safe without authorizing a second rotation.
            int changed = await conn.ExecuteAsync("""
                UPDATE character_leases SET session_generation=session_generation+1,
                    expires_at=clock_timestamp()+INTERVAL '90 seconds'
                WHERE character_id=@CharacterId AND server_instance_id=@ServerInstanceId
                  AND session_generation=@SessionGeneration AND expires_at>clock_timestamp()
                """, req, tx);
            return changed == 1 ? new { ok = true, sessionGeneration = req.SessionGeneration + 1 } : null;
        });

    internal static Task<IResult> Revive(Revival req, NpgsqlDataSource db)
    {
        var cp = req.Checkpoint;
        if (cp == null || cp.CharacterId != req.CharacterId || cp.SessionGeneration != req.SessionGeneration ||
            cp.CheckpointSeq <= req.DeathSeq || cp.Hp <= 0 || cp.Mp < 0 || req.ScrollId < 0 ||
            string.IsNullOrWhiteSpace(cp.MapId) || cp.MapId == "mock_luanvodai" ||
            req.ScrollId == 0 && cp.MapId != "mock_vankhe")
            return Task.FromResult<IResult>(Results.BadRequest(new ApiError("INVALID_REVIVE", "Invalid destination.")));

        return Execute(req.CommandId, req.CharacterId, ValidationRules.ComputePayloadHash(req), db, async (conn, tx) =>
        {
            if (!await conn.ExecuteScalarAsync<bool>("""
                SELECT true FROM character_leases WHERE character_id=@CharacterId AND
                    session_generation=@SessionGeneration AND server_instance_id=@ServerInstanceId
                    AND expires_at>clock_timestamp() FOR UPDATE
                """, req, tx)) return null;

            long? revision = await conn.QuerySingleOrDefaultAsync<long?>("""
                UPDATE characters SET revision=revision+1 WHERE id=@CharacterId AND revision=@ExpectedRevision
                RETURNING revision
                """, req, tx);
            if (revision == null || !await conn.ExecuteScalarAsync<bool>("""
                SELECT true FROM recovery_checkpoints WHERE character_id=@CharacterId AND hp=0
                  AND checkpoint_seq=@DeathSeq AND (@ScrollId=0 OR map_id=@map) FOR UPDATE
                """, new { req.CharacterId, req.DeathSeq, req.ScrollId, map = cp.MapId }, tx)) return null;

            if (req.ScrollId != 0)
            {
                int consumed = await conn.ExecuteAsync("""
                    DELETE FROM item_instances WHERE id=@ScrollId AND character_id=@CharacterId AND location=0
                        AND template_id='util_hoi_sinh_phu' AND quantity=1
                    """, req, tx);
                if (consumed == 0)
                    consumed = await conn.ExecuteAsync("""
                        UPDATE item_instances SET quantity=quantity-1 WHERE id=@ScrollId AND character_id=@CharacterId
                            AND location=0 AND template_id='util_hoi_sinh_phu' AND quantity>1
                        """, req, tx);
                if (consumed != 1) return null;
            }
            if (!await InternalLeaseAndCheckpointEndpoints.WriteCheckpointIfMonotonicAsync(conn, tx, cp)) return null;
            return new { ok = true, newRevision = revision };
        });
    }

    private static async Task<IResult> Execute(Guid id, long characterId, string hash, NpgsqlDataSource db,
        Func<NpgsqlConnection, NpgsqlTransaction, Task<object?>> apply)
    {
        if (id == Guid.Empty) return Results.BadRequest(new ApiError("INVALID_COMMAND", "Missing command ID."));
        await using var conn = await db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await EconomyWrites.LockCommand(conn, tx, id);
        var prior = await conn.QuerySingleOrDefaultAsync<(string Hash, string Json)>(
            "SELECT payload_hash,result_json::text FROM mutation_receipts WHERE command_id=@id", new { id }, tx);
        if (prior.Hash != null)
            return prior.Hash == hash ? Results.Content(prior.Json, "application/json")
                : Results.Conflict(new ApiError("IDEMPOTENCY_CONFLICT", "Different recovery command."));
        if (await PvpEscrows.Pending(conn, tx, characterId) || await apply(conn, tx) is not { } result)
            return Results.Conflict(new ApiError("STALE_RECOVERY", "Session or character state changed."));
        await conn.ExecuteAsync("""
            INSERT INTO mutation_receipts(command_id,character_id,payload_hash,status_code,result_json)
            VALUES(@id,@characterId,@hash,200,CAST(@json AS jsonb))
            """, new { id, characterId, hash, json = JsonSerializer.Serialize(result) }, tx);
        await tx.CommitAsync();
        return Results.Ok(result);
    }
}

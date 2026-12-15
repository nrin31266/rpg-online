using Dapper;
using HuyenLo.Backend.Contracts;
using Npgsql;

namespace HuyenLo.Backend.Endpoints;

internal static class CombatDeaths
{
    internal static async Task<IResult> Commit(CombatDeath req, NpgsqlDataSource db)
    {
        if (req.DeathId == Guid.Empty || req.Slot < 0 || req.Life < 1 || string.IsNullOrWhiteSpace(req.MapId) ||
            string.IsNullOrWhiteSpace(req.MobId) || string.IsNullOrWhiteSpace(req.ServerInstanceId) ||
            req.Grants is null || req.Drops is null || req.Grants.Length + req.Drops.Length == 0 ||
            req.Grants.Any(g => g is null || g.CharacterId <= 0 || g.Level is < 1 or > 20 ||
                g.Exp < 0 || g.GoldGain < 0 || g.JourneyGain < 0 || g.StrGain < 0 || g.VitGain < 0 ||
                g.IntelGain < 0 || g.UnspentGain < 0 || g.QuestDamage < 0 ||
                (g.QuestDamage > 0) != !string.IsNullOrEmpty(g.QuestId)) ||
            req.Grants.Select(g => g.CharacterId).Distinct().Count() != req.Grants.Length ||
            req.Drops.Any(d => d is null || d.ItemInstanceId == Guid.Empty || d.ExpiresAt <= d.ProtectUntil ||
                d.ProtectUntil < 0 || d.ExpiresAt > 253402300799 || string.IsNullOrWhiteSpace(d.Payload) ||
                d.Owner <= 0) ||
            req.Drops.Select(d => d.ItemInstanceId).Distinct().Count() != req.Drops.Length)
            return Results.BadRequest(new ApiError("INVALID_DEATH", "Invalid combat death batch."));

        var hash = ValidationRules.ComputePayloadHash(req);
        await using var conn = await db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        // The unique insert waits for concurrent delivery. The whole receipt rolls back on any rejection.
        int inserted = await conn.ExecuteAsync("""
            INSERT INTO combat_deaths(death_id,map_id,mob_id,payload_hash,slot,life,linh_bien)
            VALUES (@DeathId,@MapId,@MobId,@hash,@Slot,@Life,@LinhBien) ON CONFLICT DO NOTHING
            """, new { req.DeathId, req.MapId, req.MobId, hash, req.Slot, req.Life, req.LinhBien }, tx);
        var ack = Results.Ok(new { ok = true, req.DeathId });
        if (inserted == 0)
        {
            var prior = await conn.QuerySingleAsync<string>(
                "SELECT payload_hash FROM combat_deaths WHERE death_id=@DeathId", new { req.DeathId }, tx);
            return prior == hash ? ack : Results.Conflict(new ApiError("DEATH_MISMATCH", "Death payload changed."));
        }

        foreach (var g in req.Grants.OrderBy(g => g.CharacterId))
        {
            var current = await conn.QuerySingleOrDefaultAsync<long?>("""
                SELECT session_generation FROM character_leases
                WHERE character_id=@CharacterId AND server_instance_id=@ServerInstanceId
                  AND expires_at>clock_timestamp() FOR UPDATE
                """, new { g.CharacterId, req.ServerInstanceId }, tx);
            if (current != g.SessionGeneration)
                return Results.Conflict(new ApiError("STALE_LEASE", "Combat writer expired."));
            int updated = await conn.ExecuteAsync("""
                UPDATE characters SET level=@Level, exp=@Exp, gold=gold+@GoldGain,
                    journey=journey+@JourneyGain, revision=revision+1
                WHERE id=@CharacterId AND revision=@ExpectedRevision AND
                    (level<@Level OR (level=@Level AND exp<=@Exp))
                """, g, tx);
            if (updated != 1)
                return Results.Conflict(new ApiError("STALE_REVISION", "Character snapshot changed."));
            if (await conn.ExecuteAsync("""
                UPDATE character_attributes SET str=str+@StrGain, vit=vit+@VitGain,
                    intl=intl+@IntelGain, unspent=unspent+@UnspentGain WHERE character_id=@CharacterId
                """, g, tx) != 1)
                return Results.Conflict(new ApiError("NO_ATTRIBUTES", "Missing attributes."));
            if (g.QuestDamage > 0)
            {
                int credits = await conn.ExecuteAsync("""
                    INSERT INTO combat_credits(death_id,character_id,quest_id,active_group,linh_bien,actual_hp_lost,outcome)
                    SELECT @DeathId,character_id,quest_id,active_group,@LinhBien,@QuestDamage,@Outcome
                    FROM quest_progress WHERE character_id=@CharacterId AND quest_id=@QuestId
                        AND active_group=@ActiveGroup AND state=2
                    """, new { req.DeathId, req.LinhBien, g.Outcome, g.CharacterId, g.QuestId, g.ActiveGroup, g.QuestDamage }, tx);
                if (credits != 1 || !await QuestWrites.Death(conn, tx, req, g)) return Results.Conflict(new ApiError("STALE_OBJECTIVE", "Objective changed."));
            }
        }
        foreach (var d in req.Drops)
        {
            int created = await conn.ExecuteAsync("""
                INSERT INTO world_loot(item_instance_id,death_id,map_id,payload_json,owner_character_id,protect_until,expires_at)
                VALUES(@ItemInstanceId,@DeathId,@MapId,CAST(@Payload AS jsonb),NULLIF(@Owner,0),
                    to_timestamp(@ProtectUntil),to_timestamp(@ExpiresAt)) ON CONFLICT DO NOTHING
                """, new { d.ItemInstanceId, req.DeathId, req.MapId, d.Payload, d.Owner, d.ProtectUntil, d.ExpiresAt }, tx);
            if (created != 1) return Results.Conflict(new ApiError("LOOT_CONFLICT", "Drop already exists."));
        }
        await tx.CommitAsync();
        return ack;
    }
}

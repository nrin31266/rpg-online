using System.Text.Json;
using Dapper;
using HuyenLo.Backend.Contracts;
using Npgsql;

namespace HuyenLo.Backend.Endpoints;

internal static class EconomyWrites
{
    // Serialize identical in-flight commands too. A repeat must read the first
    // receipt, even if the first transaction hadn't committed when it arrived.
    internal static Task LockCommand(NpgsqlConnection conn, NpgsqlTransaction tx, Guid commandId) =>
        conn.ExecuteAsync("SELECT pg_advisory_xact_lock(hashtextextended(@id,0))",
            new { id = commandId.ToString() }, tx);

    internal static async Task<IReadOnlyList<ItemInstanceDto>?> ApplyItems(
        NpgsqlConnection conn, NpgsqlTransaction tx, long characterId, IReadOnlyList<ItemInstanceDto> items, IReadOnlyList<QuestProgressDto>? quests = null)
    {
        const string projection = """
            SELECT id,location::int,slot,template_id,rarity::int,enhancement::int,quantity,binding::int
            FROM item_instances WHERE character_id=@characterId ORDER BY location,slot
            """;
        var previous = (await conn.QueryAsync<ItemInstanceDto>(projection + " FOR UPDATE", new { characterId }, tx))
            .ToDictionary(i => i.Id);
        var occupied = new HashSet<(int, int)>();
        var edits = new List<ItemInstanceDto>();
        foreach (var item in items)
        {
            int capacity = item.Location switch { 0 => 60, 1 => 40, 2 => 6, _ => 0 };
            if (item.Slot < 0 || item.Slot >= capacity || !occupied.Add((item.Location, item.Slot)) ||
                item.Quantity < 1 || item.Location == 2 && item.Quantity != 1 ||
                item.Rarity is < 0 or > 3 || item.Enhancement is < 0 or > 8 || item.Binding is < 0 or > 2 ||
                string.IsNullOrWhiteSpace(item.TemplateId)) return null;
            if (item.Id == 0) continue;
            if (!previous.Remove(item.Id, out var old) || old.TemplateId != item.TemplateId ||
                old.Rarity != item.Rarity) return null;
            if (old.Binding != item.Binding)
            {
                bool equippedTutorial = old.Binding == 2 && item.Binding == 0 && item.Location == 2 &&
                    quests?.Any(q => (item.TemplateId == "arm_1_hac_giap" && q.QuestId == "Q4" && q.ActiveGroup == 4) ||
                        (item.TemplateId == "ring_1_thanh_phong" && q.QuestId == "Q7" && q.State == 3 && item.Enhancement >= 1)) == true;
                if (!equippedTutorial) return null;
            }
            if (old != item) edits.Add(item);
        }

        await conn.ExecuteAsync("SET CONSTRAINTS item_slot DEFERRED", transaction: tx);
        if (previous.Count != 0)
            await conn.ExecuteAsync("DELETE FROM item_instances WHERE character_id=@characterId AND id=ANY(@ids)",
                new { characterId, ids = previous.Keys.ToArray() }, tx);
        if (edits.Count != 0)
            await conn.ExecuteAsync("""
                UPDATE item_instances SET location=@Location,slot=@Slot,enhancement=@Enhancement,quantity=@Quantity,binding=@Binding
                WHERE id=@Id AND character_id=@characterId
                """, edits.Select(i => new { characterId, i.Id, i.Location, i.Slot, i.Enhancement, i.Quantity, i.Binding }), tx);
        var added = items.Where(i => i.Id == 0).ToArray();
        if (added.Length != 0)
            await conn.ExecuteAsync("""
                INSERT INTO item_instances(character_id, location, slot, template_id, rarity, enhancement, quantity, binding)
                VALUES (@characterId,@Location,@Slot,@TemplateId,@Rarity,@Enhancement,@Quantity,@Binding)
                """, added.Select(i => new { characterId, i.Location, i.Slot, i.TemplateId, i.Rarity, i.Enhancement, i.Quantity, i.Binding }), tx);
        return (await conn.QueryAsync<ItemInstanceDto>(projection, new { characterId }, tx)).AsList();
    }

    internal static async Task<IResult> ConsumePotion(PotionDebit req, NpgsqlDataSource db)
    {
        if (req.CommandId == Guid.Empty || req.Sequence < 1 || req.ItemId < 1 ||
            req.TemplateId is not ("pot_hp_1" or "pot_hp_2" or "pot_hp_3" or "pot_mp_1" or "pot_mp_2" or "pot_mp_3"))
            return Results.BadRequest(new ApiError("INVALID_POTION", "Invalid potion."));
        // Recovery resolves a queued debit whose predecessor may have committed
        // just before a crash. Revision is a transport precondition, not its identity.
        // Unity serializes unset string fields as "". Preserve pre-V005 replay hashes.
        if (req.MatchId == "") req = req with { MatchId = null };
        var hash = ValidationRules.ComputePayloadHash(req with { Recovery = false, ExpectedRevision = 0 });
        await using var conn = await db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await LockCommand(conn, tx, req.CommandId);
        var cached = await conn.QuerySingleOrDefaultAsync<(string Hash, string Result)>(
            "SELECT payload_hash,result_json::text FROM mutation_receipts WHERE command_id=@CommandId", req, tx);
        if (cached.Hash != null)
            return cached.Hash == hash ? Results.Content(cached.Result, "application/json")
                : Results.Conflict(new ApiError("IDEMPOTENCY_CONFLICT", "Different debit."));
        if (!string.IsNullOrEmpty(req.MatchId))
        {
            if (!Guid.TryParse(req.MatchId, out var match) || !await conn.ExecuteScalarAsync<bool>("""
                SELECT true FROM pvp_escrows WHERE match_id=@match AND server_instance_id=@ServerInstanceId
                    AND @CharacterId IN (char_a_id,char_b_id) AND (phase='ACTIVE' OR @Recovery) FOR UPDATE
                """, new { match, req.ServerInstanceId, req.CharacterId, req.Recovery }, tx))
                return Results.Conflict(new ApiError("PVP_STATE_CONFLICT", "Invalid match."));
            int changed = await conn.ExecuteAsync("""
                INSERT INTO pvp_potion_usage(match_id,character_id,kind,used) VALUES (@match,@CharacterId,@kind,1)
                ON CONFLICT (match_id,character_id,kind) DO UPDATE SET used=pvp_potion_usage.used+1
                WHERE pvp_potion_usage.used<3
                """, new { match, req.CharacterId, kind = req.TemplateId.StartsWith("pot_hp_") ? "hp" : "mp" }, tx);
            if (changed != 1) return Results.Conflict(new ApiError("PVP_QUOTA", "No doses left."));
        }
        else if (await PvpEscrows.Pending(conn, tx, req.CharacterId))
            return Results.Conflict(new ApiError("PVP_BUSY", "Match required."));
        // An expired lease is recoverable only by the original writer, before
        // another generation acquires the row. A released lease is never valid.
        int ordered = await conn.ExecuteAsync("""
            UPDATE character_leases SET potion_seq=@Sequence
            WHERE character_id=@CharacterId AND session_generation=@SessionGeneration
              AND server_instance_id=@ServerInstanceId AND potion_seq=@Sequence-1
              AND (expires_at > clock_timestamp() OR (@Recovery AND expires_at > to_timestamp(0)))
            """, req, tx);
        if (ordered != 1) return Results.Conflict(new ApiError("STALE_LEASE", "Potion sequence or lease mismatch."));
        var revision = await conn.QuerySingleOrDefaultAsync<long?>("""
            UPDATE characters SET revision=revision+1, mp_tutorial_completed=mp_tutorial_completed OR
                (mp_tutorial_armed AND @TemplateId LIKE 'pot\_mp\_%')
            WHERE id=@CharacterId AND (@Recovery OR revision=@ExpectedRevision) RETURNING revision
            """, req, tx);
        if (revision == null) return Results.Conflict(new ApiError("STALE_REVISION", "Stale potion state."));
        int consumed = await conn.ExecuteAsync("""
            DELETE FROM item_instances WHERE id=@ItemId AND character_id=@CharacterId AND location=0
              AND template_id=@TemplateId AND quantity=1
            """, req, tx);
        if (consumed == 0)
            consumed = await conn.ExecuteAsync("""
                UPDATE item_instances SET quantity=quantity-1 WHERE id=@ItemId AND character_id=@CharacterId
                  AND location=0 AND template_id=@TemplateId AND quantity>1
                """, req, tx);
        if (consumed != 1) return Results.Conflict(new ApiError("NO_POTION", "Missing potion stack."));
        var result = new { ok = true, newRevision = revision, sequence = req.Sequence };
        await conn.ExecuteAsync("""
            INSERT INTO mutation_receipts(command_id,character_id,payload_hash,status_code,result_json)
            VALUES(@CommandId,@CharacterId,@hash,200,CAST(@json AS jsonb))
            """, new { req.CommandId, req.CharacterId, hash, json = JsonSerializer.Serialize(result) }, tx);
        await tx.CommitAsync();
        return Results.Ok(result);
    }
}

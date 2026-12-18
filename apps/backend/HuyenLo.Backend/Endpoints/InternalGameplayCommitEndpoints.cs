using System.Text.Json;
using Dapper;
using HuyenLo.Backend.Auth;
using HuyenLo.Backend.Contracts;
using Npgsql;

namespace HuyenLo.Backend.Endpoints;

public static class InternalGameplayCommitEndpoints
{
    public static void MapInternalGameplayCommits(this WebApplication app)
    {
        var grp = app.MapGroup("/internal/v1").AddEndpointFilter<InternalSecretFilter>();
        grp.MapPost("/combat/death-commit", CombatDeaths.Commit);

        grp.MapPost("/economy/commit", async (EconomyCommitRequest req, NpgsqlDataSource db) =>
            await CommitCharacterMutationAsync(req, ValidationRules.ComputePayloadHash(req), db));

        grp.MapPost("/economy/potion", EconomyWrites.ConsumePotion);

        grp.MapPost("/quests/commit", async (QuestCommitRequest req, NpgsqlDataSource db) =>
        {
            var unified = new EconomyCommitRequest(
                req.CommandId, req.CharacterId, req.SessionGeneration, req.ExpectedRevision,
                req.Gold, req.Exp, req.Level, req.Journey, req.ClassId, req.ClassChosenLevel,
                req.ResetUsed, req.MpTutorialArmed, req.MpTutorialCompleted, req.OutfitId,
                req.Attributes, req.Items, req.SkillIds, req.Quests, req.UnlockFlags, req.FoodTemplateId);
            return await CommitCharacterMutationAsync(unified, ValidationRules.ComputePayloadHash(req), db, req);
        });

        grp.MapGet("/loot/active", async (string? mapId, Guid? after, NpgsqlDataSource db) =>
        {
            await using var conn = await db.OpenConnectionAsync();
            var rows = (await conn.QueryAsync<(Guid ItemInstanceId, Guid DeathId, string MapId, string PayloadJson, long? OwnerCharacterId, DateTime ProtectUntil, DateTime ExpiresAt)>(
                """
                SELECT item_instance_id, death_id, map_id, payload_json::text, owner_character_id, protect_until, expires_at
                FROM world_loot
                WHERE claimed_by IS NULL
                  AND expires_at > NOW()
                  AND (CAST(@mapId AS text) IS NULL OR map_id = @mapId)
                  AND (CAST(@after AS uuid) IS NULL OR item_instance_id > @after)
                ORDER BY item_instance_id
                LIMIT 500;
                """,
                new { after, mapId = string.IsNullOrWhiteSpace(mapId) ? null : mapId })).AsList();

            var dtos = rows.Select(r => new WorldLootActiveDto(
                r.ItemInstanceId,
                r.DeathId,
                r.MapId,
                r.PayloadJson,
                r.OwnerCharacterId,
                new DateTimeOffset(DateTime.SpecifyKind(r.ProtectUntil, DateTimeKind.Utc)),
                new DateTimeOffset(DateTime.SpecifyKind(r.ExpiresAt, DateTimeKind.Utc)))).ToArray();
            return Results.Ok(dtos);
        });

        grp.MapPost("/loot/spawn-batch", async (LootSpawnBatchRequest req, NpgsqlDataSource db) =>
        {
            if (req.Drops == null || req.Drops.Count == 0)
                return Results.Ok(new { inserted = 0 });

            await using var conn = await db.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();
            int inserted = 0;
            foreach (var d in req.Drops)
            {
                string payload = string.IsNullOrWhiteSpace(d.PayloadJson) ? "{}" : d.PayloadJson;
                inserted += await conn.ExecuteAsync(
                    """
                    INSERT INTO world_loot(item_instance_id, death_id, map_id, payload_json, owner_character_id, protect_until, expires_at)
                    VALUES(@ItemInstanceId, @DeathId, @MapId, CAST(@payload AS jsonb), @OwnerCharacterId, @ProtectUntilUtc, @ExpiresAtUtc)
                    ON CONFLICT (item_instance_id) DO NOTHING;
                    """,
                    new { d.ItemInstanceId, d.DeathId, d.MapId, payload, d.OwnerCharacterId, d.ProtectUntilUtc, d.ExpiresAtUtc }, tx);
            }
            await tx.CommitAsync();
            return Results.Ok(new { inserted });
        });

        grp.MapPost("/loot/claim", async (LootClaimRequest req, NpgsqlDataSource db) =>
        {
            string payloadHash = ValidationRules.ComputePayloadHash(req);
            await using var conn = await db.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            await EconomyWrites.LockCommand(conn, tx, req.CommandId);
            var existingReceipt = await conn.QuerySingleOrDefaultAsync<(string PayloadHash, short StatusCode, string ResultJson)>(
                "SELECT payload_hash, status_code, result_json::text FROM mutation_receipts WHERE command_id = @CommandId;",
                new { req.CommandId }, tx);

            if (!string.IsNullOrEmpty(existingReceipt.PayloadHash))
            {
                if (!string.Equals(existingReceipt.PayloadHash, payloadHash, StringComparison.Ordinal))
                    return Results.Conflict(new ApiError("IDEMPOTENCY_CONFLICT", "Loot claim CommandId conflict."));

                var cached = JsonSerializer.Deserialize<LootClaimResponse>(existingReceipt.ResultJson);
                return Results.Json(cached, statusCode: existingReceipt.StatusCode);
            }

            var lease = await conn.QuerySingleOrDefaultAsync<(long SessionGeneration, DateTime ExpiresAt)>(
                "SELECT session_generation, expires_at FROM character_leases WHERE character_id = @CharacterId FOR SHARE;",
                new { req.CharacterId }, tx);

            if (lease.SessionGeneration != req.SessionGeneration || lease.ExpiresAt <= DateTime.UtcNow)
                return Results.Conflict(new ApiError("STALE_LEASE", "Lease invalid."));

            long? currentRevision = await conn.QuerySingleOrDefaultAsync<long?>(
                "SELECT revision FROM characters WHERE id = @CharacterId FOR UPDATE;",
                new { req.CharacterId }, tx);

            if (currentRevision == null)
                return Results.NotFound(new ApiError("CHARACTER_NOT_FOUND", "Character not found."));
            if (currentRevision.Value != req.ExpectedRevision)
                return Results.Conflict(new ApiError("STALE_REVISION", "Stale character revision."));

            var loot = await conn.QuerySingleOrDefaultAsync<(string PayloadJson, long? OwnerCharacterId, DateTime ProtectUntil, DateTime ExpiresAt, long? ClaimedBy, string MapId)>(
                """
                SELECT payload_json::text, owner_character_id, protect_until, expires_at, claimed_by, map_id
                FROM world_loot
                WHERE item_instance_id = @ItemInstanceId
                FOR UPDATE;
                """,
                new { req.ItemInstanceId }, tx);

            if (string.IsNullOrEmpty(loot.PayloadJson))
                return Results.NotFound(new ApiError("LOOT_NOT_FOUND", "Vật phẩm không tồn tại."));
            if (req.MapId != null && req.MapId != loot.MapId)
                return Results.Conflict(new ApiError("WRONG_ZONE", "Vật phẩm ở khu vực khác."));
            if (loot.ClaimedBy != null)
                return Results.Conflict(new ApiError("ALREADY_CLAIMED", "Đã có người nhặt vật phẩm này."));
            if (loot.ExpiresAt <= DateTime.UtcNow)
                return Results.Json(new ApiError("LOOT_EXPIRED", "Vật phẩm đã biến mất."), statusCode: 410);
            if (loot.OwnerCharacterId != null && loot.OwnerCharacterId != req.CharacterId && loot.ProtectUntil > DateTime.UtcNow)
                return Results.Json(new ApiError("LOOT_PROTECTED", "Vật phẩm đang thuộc quyền bảo vệ của người khác."), statusCode: 403);

            using var doc = JsonDocument.Parse(loot.PayloadJson);
            var root = doc.RootElement;
            // Combat drops keep the pre-reward levels for all three pickup windows.
            if (root.TryGetProperty("contributorUntil", out var until))
            {
                if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() < until.GetInt64() &&
                    DateTime.UtcNow >= loot.ProtectUntil &&
                    !root.GetProperty("contributors").EnumerateArray().Any(a => a.GetInt64() == req.CharacterId))
                    return Results.Json(new ApiError("LOOT_CONTRIBUTORS", "Chưa đến lượt nhặt."), statusCode: 403);
                if (!root.GetProperty("boss").GetBoolean())
                {
                    var actors = root.GetProperty("actors").EnumerateArray().Select(a => a.GetInt64()).ToArray();
                    int index = Array.IndexOf(actors, req.CharacterId);
                    int level = index >= 0 ? root.GetProperty("levels")[index].GetInt32() :
                        await conn.QuerySingleAsync<int>("SELECT level FROM characters WHERE id=@CharacterId", new { req.CharacterId }, tx);
                    if (Math.Abs(level - root.GetProperty("mobLevel").GetInt32()) > 3)
                        return Results.Json(new ApiError("LOOT_LEVEL", "Chênh lệch cấp độ."), statusCode: 403);
                }
            }
            if (!root.TryGetProperty("templateId", out var tp) || string.IsNullOrWhiteSpace(tp.GetString()) ||
                !root.TryGetProperty("quantity", out var qp) || !qp.TryGetInt32(out int qty) || qty <= 0)
                return Results.BadRequest(new ApiError("BAD_LOOT", "Dữ liệu đồ rơi không hợp lệ."));
            string templateId = tp.GetString()!;
            int rarity = root.TryGetProperty("rarity", out var rp) ? rp.GetInt32() : 0;
            int binding = root.TryGetProperty("binding", out var bp) ? bp.GetInt32() : 0;

            await conn.ExecuteAsync(
                "UPDATE world_loot SET claimed_by = @CharacterId, claimed_at = NOW() WHERE item_instance_id = @ItemInstanceId;",
                new { req.CharacterId, req.ItemInstanceId }, tx);

            ItemInstanceDto claimedDto;
            if (req.MergeExisting)
            {
                if (req.MergeQuantity <= 0)
                    return Results.BadRequest(new ApiError("VALIDATION_FAILED", "Số lượng gộp phải lớn hơn 0."));

                long? updatedId = await conn.QuerySingleOrDefaultAsync<long?>(
                    """
                    UPDATE item_instances
                    SET quantity = quantity + @qty
                    WHERE character_id = @CharacterId AND location = 0 AND slot = @TargetSlot
                      AND template_id=@templateId AND binding=@binding AND rarity=@rarity AND enhancement=0
                      AND quantity::bigint + @qty = @MergeQuantity
                    RETURNING id;
                    """,
                    new { req.MergeQuantity, req.CharacterId, req.TargetSlot, qty, templateId, binding, rarity }, tx);
                if (updatedId == null)
                    return Results.BadRequest(new ApiError("MERGE_SLOT_MISSING", "Ô hành trang mục tiêu không tồn tại để gộp."));

                claimedDto = new ItemInstanceDto(updatedId.Value, 0, req.TargetSlot, templateId, rarity, 0, req.MergeQuantity, binding);
            }
            else
            {
                if (req.TargetSlot < 0 || req.TargetSlot >= 60)
                    return Results.BadRequest(new ApiError("BAG_FULL", "Hành trang đã đầy (tối đa 60 ô)."));

                try
                {
                    long insertedId = await conn.QuerySingleAsync<long>(
                        """
                        INSERT INTO item_instances(character_id, location, slot, template_id, rarity, enhancement, quantity, binding)
                        VALUES(@CharacterId, 0, @TargetSlot, @templateId, @rarity, 0, @qty, @binding)
                        RETURNING id;
                        """,
                        new { req.CharacterId, req.TargetSlot, templateId, rarity, qty, binding }, tx);
                    claimedDto = new ItemInstanceDto(insertedId, 0, req.TargetSlot, templateId, rarity, 0, qty, binding);
                }
                catch (PostgresException pg) when (pg.SqlState == PostgresErrorCodes.UniqueViolation)
                {
                    await tx.RollbackAsync();
                    return Results.Conflict(new ApiError("SLOT_OCCUPIED", "Ô hành trang mục tiêu đã có vật phẩm."));
                }
            }

            long nextRevision = currentRevision.Value + 1;
            await conn.ExecuteAsync("UPDATE characters SET revision = @nextRevision WHERE id = @CharacterId;",
                new { nextRevision, req.CharacterId }, tx);

            var resp = new LootClaimResponse(true, nextRevision, claimedDto, "OK");
            await conn.ExecuteAsync(
                """
                INSERT INTO mutation_receipts(command_id, character_id, payload_hash, status_code, result_json)
                VALUES(@CommandId, @CharacterId, @payloadHash, 200, CAST(@json AS jsonb));
                """,
                new { req.CommandId, req.CharacterId, payloadHash, json = JsonSerializer.Serialize(resp) }, tx);

            await tx.CommitAsync();
            return Results.Ok(resp);
        });

        PvpEscrows.Map(grp);
    }

    private static async Task<IResult> CommitCharacterMutationAsync(
        EconomyCommitRequest req,
        string payloadHash,
        NpgsqlDataSource db, QuestCommitRequest? quest = null)
    {
        await using var conn = await db.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await EconomyWrites.LockCommand(conn, tx, req.CommandId);
        // 1. Receipt-before-Revision check
        var existingReceipt = await conn.QuerySingleOrDefaultAsync<(string PayloadHash, short StatusCode, string ResultJson)>(
            "SELECT payload_hash, status_code, result_json::text FROM mutation_receipts WHERE command_id = @CommandId;",
            new { req.CommandId }, tx);

        if (!string.IsNullOrEmpty(existingReceipt.PayloadHash))
        {
            if (!string.Equals(existingReceipt.PayloadHash, payloadHash, StringComparison.Ordinal))
                return Results.Conflict(new ApiError("IDEMPOTENCY_CONFLICT", "CommandId already committed with a different payload."));

            var cached = JsonSerializer.Deserialize<CommitResultDto>(existingReceipt.ResultJson);
            return Results.Json(cached, statusCode: existingReceipt.StatusCode);
        }

        // 2. Lease & Revision checks under row lock
        var lease = await conn.QuerySingleOrDefaultAsync<(long SessionGeneration, DateTime ExpiresAt)>(
            "SELECT session_generation, expires_at FROM character_leases WHERE character_id = @CharacterId FOR SHARE;",
            new { req.CharacterId }, tx);

        if (lease.SessionGeneration != req.SessionGeneration || lease.ExpiresAt <= DateTime.UtcNow)
            return Results.Conflict(new ApiError("STALE_LEASE", "Character lease is missing, expired, or superseded."));

        var current = await conn.QuerySingleOrDefaultAsync<CharacterCoreDto>(
            """
            SELECT id, account_id, name, level, exp, class_id::int, class_chosen_level::int,
                   head_index::int, outfit_id, gold, journey, reset_used,
                   mp_tutorial_armed, mp_tutorial_completed, revision
            FROM characters WHERE id = @CharacterId FOR UPDATE;
            """,
            new { req.CharacterId }, tx);

        if (current == null)
            return Results.NotFound(new ApiError("CHARACTER_NOT_FOUND", "Character not found."));

        if (await PvpEscrows.Pending(conn, tx, req.CharacterId))
            return Results.Conflict(new ApiError("PVP_BUSY", "Character is in a duel."));

        if (current.Revision != req.ExpectedRevision)
            return Results.Conflict(new ApiError("STALE_REVISION", $"Expected revision {current.Revision}, got {req.ExpectedRevision}."));

        if (quest != null && !await QuestWrites.ValidateAndReserve(conn, tx, quest, current))
            return Results.Conflict(new ApiError("STALE_QUEST", "Quest, right or checkpoint changed."));

        long nextGold = req.Gold ?? current.Gold;
        long nextExp = req.Exp ?? current.Exp;
        int nextLevel = req.Level ?? current.Level;
        int nextJourney = req.Journey ?? current.Journey;
        int nextClassId = req.ClassId ?? current.ClassId;
        int? nextClassChosenLevel = nextClassId == 0 ? null : current.ClassChosenLevel ?? req.ClassChosenLevel;
        bool nextResetUsed = current.ResetUsed || (req.ResetUsed ?? false);
        bool nextMpArmed = current.MpTutorialArmed || (req.MpTutorialArmed ?? false);
        bool nextMpCompleted = current.MpTutorialCompleted || (req.MpTutorialCompleted ?? false);
        int nextOutfitId = req.OutfitId ?? current.OutfitId;

        if (nextGold < 0 || nextExp < 0 || nextLevel < 1 || nextLevel > 20 || nextJourney < 0 || nextClassId < 0 || nextClassId > 2)
            return Results.BadRequest(new ApiError("VALIDATION_FAILED", "Invalid character bounds in commit request."));

        if (current.ClassId == 0 && nextClassId != 0 &&
            (nextClassChosenLevel == null || nextClassChosenLevel < 1 || nextClassChosenLevel > nextLevel))
        {
            return Results.BadRequest(new ApiError("VALIDATION_FAILED", "Class admission requires a valid ClassChosenLevel within 1..level."));
        }

        if (req.Attributes != null)
        {
            if (req.Attributes.Str < 0 || req.Attributes.Vit < 0 || req.Attributes.Intl < 0 ||
                req.Attributes.Agi < 0 || req.Attributes.Unspent < 0 ||
                req.Attributes.Str + req.Attributes.Vit + req.Attributes.Intl + req.Attributes.Agi + req.Attributes.Unspent != 5 * (nextLevel - 1))
            {
                return Results.BadRequest(new ApiError("VALIDATION_FAILED", "Attribute points must equal 5 * (level - 1) and be non-negative."));
            }
        }

        if (req.Items != null)
        {
            int bagCount = req.Items.Count(i => i.Location == 0);
            int storageCount = req.Items.Count(i => i.Location == 1);
            if (bagCount > 60 || storageCount > 40)
                return Results.BadRequest(new ApiError("CAPACITY_EXCEEDED", "Bag or Storage slot limit exceeded."));
        }

        // Only the internal food-use intent starts a timer. Selling or moving a stack must not start one.
        // This transaction also owns the inventory debit, Q4 progress and the idempotent receipt.
        FoodEffectDto? food = null;
        if (!string.IsNullOrEmpty(req.FoodTemplateId))
        {
            if (req.Items == null || req.FoodTemplateId is not
                ("food_1_mach_huong_binh" or "food_2_ngu_huong_nhuc" or "food_3_linh_thao_phan"))
                return Results.BadRequest(new ApiError("INVALID_FOOD", "Unknown food."));
            var before = await conn.ExecuteScalarAsync<long>("""
                SELECT coalesce(sum(quantity), 0) FROM item_instances
                WHERE character_id = @CharacterId AND location = 0 AND template_id = @FoodTemplateId
                """, new { req.CharacterId, req.FoodTemplateId }, tx);
            long after = req.Items.Where(i => i.Location == 0 && i.TemplateId == req.FoodTemplateId).Sum(i => (long)i.Quantity);
            if (before != after + 1)
                return Results.BadRequest(new ApiError("INVALID_FOOD", "Expected a single serving."));
            food = await conn.QuerySingleAsync<FoodEffectDto>("""
                UPDATE characters SET food_template_id = @FoodTemplateId, food_expires_at = now() + interval '30 minutes'
                WHERE id = @CharacterId
                RETURNING food_template_id AS template_id, (extract(epoch FROM food_expires_at) * 1000)::bigint AS expires_at_ms
                """, new { req.CharacterId, req.FoodTemplateId }, tx);
        }

        long nextRevision = current.Revision + 1;

        await conn.ExecuteAsync(
            """
            UPDATE characters
            SET gold = @nextGold,
                exp = @nextExp,
                level = @nextLevel,
                journey = @nextJourney,
                class_id = @nextClassId,
                class_chosen_level = @nextClassChosenLevel,
                reset_used = @nextResetUsed,
                mp_tutorial_armed = @nextMpArmed,
                mp_tutorial_completed = @nextMpCompleted,
                outfit_id = @nextOutfitId,
                revision = @nextRevision
            WHERE id = @CharacterId;
            """,
            new
            {
                req.CharacterId,
                nextGold,
                nextExp,
                nextLevel,
                nextJourney,
                nextClassId,
                nextClassChosenLevel,
                nextResetUsed,
                nextMpArmed,
                nextMpCompleted,
                nextOutfitId,
                nextRevision
            }, tx);

        if (req.Attributes != null)
        {
            await conn.ExecuteAsync(
                """
                UPDATE character_attributes
                SET str = @Str, vit = @Vit, intl = @Intl, agi = @Agi, unspent = @Unspent
                WHERE character_id = @CharacterId;
                """,
                new { req.CharacterId, req.Attributes.Str, req.Attributes.Vit, req.Attributes.Intl, req.Attributes.Agi, req.Attributes.Unspent }, tx);
        }

        IReadOnlyList<ItemInstanceDto>? committedItems = null;
        if (req.Items != null)
        {
            committedItems = await EconomyWrites.ApplyItems(conn, tx, req.CharacterId, req.Items, quest?.Quests);
            if (committedItems == null)
                return Results.BadRequest(new ApiError("INVALID_INVENTORY", "Invalid item identity, slot or quantity."));
        }

        if (req.SkillIds != null)
        {
            await conn.ExecuteAsync("DELETE FROM character_skills WHERE character_id = @CharacterId;", new { req.CharacterId }, tx);
            int[] distinctSkills = req.SkillIds.Distinct().ToArray();
            if (distinctSkills.Length > 0)
            {
                await conn.ExecuteAsync(
                    """
                    INSERT INTO character_skills(character_id, skill_id)
                    SELECT @CharacterId, sid FROM UNNEST(@distinctSkills::int[]) AS t(sid);
                    """,
                    new { req.CharacterId, distinctSkills }, tx);
            }
        }

        if (req.Quests != null)
        {
            foreach (var q in req.Quests)
            {
                string jsonBody = string.IsNullOrWhiteSpace(q.StateJson) ? "{}" : q.StateJson;
                await conn.ExecuteAsync(
                    """
                    INSERT INTO quest_progress(character_id, quest_id, state, active_group, state_json, updated_at)
                    VALUES(@CharacterId, @QuestId, @State, @ActiveGroup, CAST(@jsonBody AS jsonb), NOW())
                    ON CONFLICT (character_id, quest_id) DO UPDATE
                    SET state = EXCLUDED.state,
                        active_group = EXCLUDED.active_group,
                        state_json = EXCLUDED.state_json,
                        updated_at = NOW();
                    """,
                    new { req.CharacterId, q.QuestId, q.State, q.ActiveGroup, jsonBody }, tx);
            }
        }

        if (req.UnlockFlags != null)
        {
            string[] distinctFlags = req.UnlockFlags.Where(f => !string.IsNullOrWhiteSpace(f)).Distinct().ToArray();
            if (distinctFlags.Length > 0)
            {
                await conn.ExecuteAsync(
                    """
                    INSERT INTO character_unlocks(character_id, unlock_flag)
                    SELECT @CharacterId, flg FROM UNNEST(@distinctFlags::text[]) AS t(flg)
                    ON CONFLICT DO NOTHING;
                    """,
                    new { req.CharacterId, distinctFlags }, tx);
            }
        }

        var updated = current with
        {
            Gold = nextGold,
            Exp = nextExp,
            Level = nextLevel,
            Journey = nextJourney,
            ClassId = nextClassId,
            ClassChosenLevel = nextClassChosenLevel,
            ResetUsed = nextResetUsed,
            MpTutorialArmed = nextMpArmed,
            MpTutorialCompleted = nextMpCompleted,
            OutfitId = nextOutfitId,
            Revision = nextRevision
        };

        var result = new CommitResultDto(true, nextRevision, updated, "OK", committedItems, food);
        await conn.ExecuteAsync(
            """
            INSERT INTO mutation_receipts(command_id, character_id, payload_hash, status_code, result_json)
            VALUES(@CommandId, @CharacterId, @payloadHash, 200, CAST(@resultJson AS jsonb));
            """,
            new { req.CommandId, req.CharacterId, payloadHash, resultJson = JsonSerializer.Serialize(result) }, tx);

        await tx.CommitAsync();
        return Results.Ok(result);
    }
}

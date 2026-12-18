using Dapper;
using HuyenLo.Backend.Contracts;
using Npgsql;

namespace HuyenLo.Backend.Data;

public static class CharacterRepository
{
    public static async Task<CharacterSummaryDto> CreateStarterCharacterInternalAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        long accountId,
        string name,
        int headIndex)
    {
        long characterId = await conn.QuerySingleAsync<long>(
            """
            INSERT INTO characters(account_id, name, level, exp, class_id, head_index, outfit_id, gold, journey, revision)
            VALUES(@accountId, @name, 1, 0, 0, @headIndex, 0, 0, 0, 1)
            RETURNING id;
            """,
            new { accountId, name, headIndex }, tx);

        await conn.ExecuteAsync(
            "INSERT INTO character_attributes(character_id, str, vit, intl, agi, unspent) VALUES(@characterId, 0, 0, 0, 0, 0);",
            new { characterId }, tx);

        await conn.ExecuteAsync(
            "INSERT INTO character_skills(character_id, skill_id) VALUES(@characterId, 0);",
            new { characterId }, tx);

        await conn.ExecuteAsync(
            """
            INSERT INTO recovery_checkpoints(character_id, map_id, hp, mp, safe_x, safe_y, checkpoint_seq, session_generation)
            VALUES(@characterId, 'mock_vankhe', 120, 60, 16.5, 2.3, 0, 0);
            """,
            new { characterId }, tx);

        // Progression starts empty. Q1/Q2 grant the first gold and Q3 supplies the sword.
        return new CharacterSummaryDto(characterId, name, 1, 0, headIndex, 0, 0, "mock_vankhe");
    }

    public static async Task<IReadOnlyList<CharacterSummaryDto>> ListSummariesByAccountAsync(
        NpgsqlConnection conn, long accountId)
    {
        var rows = await conn.QueryAsync<CharacterSummaryDto>(
            """
            SELECT c.id AS CharacterId,
                   c.name AS Name,
                   c.level AS Level,
                   c.class_id::int AS ClassId,
                   c.head_index::int AS HeadIndex,
                   c.outfit_id AS OutfitId,
                   c.gold AS Gold,
                   COALESCE(rc.map_id, 'mock_vankhe') AS LastMapId
            FROM characters c
            LEFT JOIN recovery_checkpoints rc ON rc.character_id = c.id
            WHERE c.account_id = @accountId
            ORDER BY c.id ASC;
            """,
            new { accountId });
        return rows.AsList();
    }

    public static async Task<CharacterAggregateDto?> LoadAggregateAsync(
        NpgsqlConnection conn, NpgsqlTransaction? tx, long characterId, long sessionGeneration)
    {
        var core = await conn.QuerySingleOrDefaultAsync<CharacterCoreDto>(
            """
            SELECT id, account_id, name, level, exp, class_id::int, class_chosen_level::int,
                   head_index::int, outfit_id, gold, journey, reset_used,
                   mp_tutorial_armed, mp_tutorial_completed, revision
            FROM characters WHERE id = @characterId;
            """,
            new { characterId }, tx);
        if (core == null) return null;

        var attrs = await conn.QuerySingleOrDefaultAsync<AttributesDto>(
            "SELECT str, vit, intl, agi, unspent FROM character_attributes WHERE character_id = @characterId;",
            new { characterId }, tx) ?? new AttributesDto(0, 0, 0, 0, 0);

        var items = (await conn.QueryAsync<ItemInstanceDto>(
            "SELECT id, location::int, slot, template_id, rarity::int, enhancement::int, quantity, binding::int FROM item_instances WHERE character_id = @characterId ORDER BY location, slot;",
            new { characterId }, tx)).AsList();

        var skills = (await conn.QueryAsync<int>(
            "SELECT skill_id FROM character_skills WHERE character_id = @characterId ORDER BY skill_id;",
            new { characterId }, tx)).AsList();

        var quests = (await conn.QueryAsync<QuestProgressDto>(
            "SELECT quest_id, state::int, active_group, state_json::text AS StateJson FROM quest_progress WHERE character_id = @characterId;",
            new { characterId }, tx)).AsList();

        var unlocks = (await conn.QueryAsync<string>(
            "SELECT unlock_flag FROM character_unlocks WHERE character_id = @characterId ORDER BY unlock_flag;",
            new { characterId }, tx)).AsList();

        var cp = await conn.QuerySingleOrDefaultAsync<CheckpointDto>(
            """
            SELECT map_id, hp, mp, safe_x, safe_y, checkpoint_seq, session_generation
            FROM recovery_checkpoints WHERE character_id = @characterId;
            """,
            new { characterId }, tx) ?? new CheckpointDto("mock_vankhe", 120, 60, 16.5f, 2.3f, 0, sessionGeneration);

        var rights = (await conn.QueryAsync<QuestRight>("""
            SELECT id,quest_id,source,map_id,template_id,x,y FROM quest_rights
            WHERE character_id=@characterId AND claimed_by_command IS NULL ORDER BY id
            """, new { characterId }, tx)).AsList();
        var food = await conn.QuerySingleOrDefaultAsync<FoodEffectDto>("""
            SELECT food_template_id AS template_id, (extract(epoch FROM food_expires_at) * 1000)::bigint AS expires_at_ms
            FROM characters WHERE id = @characterId AND food_expires_at > now()
            """, new { characterId }, tx);
        return new CharacterAggregateDto(core, attrs, items, skills, quests, unlocks, cp, sessionGeneration, rights, food);
    }
}

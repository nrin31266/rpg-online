using Dapper;
using HuyenLo.Backend.Contracts;
using Npgsql;

namespace HuyenLo.Backend.Endpoints;

// Called after the writer and character revision have been locked. Simulation,
// objective eligibility and random rolls remain on the Dedicated server.
internal static class QuestWrites
{
    static async Task<bool> Grant(NpgsqlConnection db, NpgsqlTransaction tx, long owner, QuestRight right)
    {
        if (right.Id == Guid.Empty || string.IsNullOrWhiteSpace(right.MapId) ||
            string.IsNullOrWhiteSpace(right.TemplateId) || !float.IsFinite(right.X) || !float.IsFinite(right.Y))
            return false;
        return await db.ExecuteAsync("""
            INSERT INTO quest_rights(id,character_id,quest_id,source,map_id,template_id,x,y)
            VALUES(@Id,@owner,@QuestId,@Source,@MapId,@TemplateId,@X,@Y)
            ON CONFLICT DO NOTHING
            """, new { right.Id, owner, right.QuestId, right.Source, right.MapId, right.TemplateId, right.X, right.Y }, tx) == 1;
    }

    internal static async Task<bool> Death(NpgsqlConnection db, NpgsqlTransaction tx, CombatDeath batch, CombatGrant g)
    {
        if (g.Progress is not { } q) return g.Rights is not { Length: > 0 };
        if (q.QuestId != g.QuestId || q.ActiveGroup < g.ActiveGroup || q.State is not (2 or 3)) return false;
        foreach (var r in g.Rights ?? [])
            if (r.QuestId != q.QuestId || r.MapId != batch.MapId || r.Source != batch.DeathId.ToString() ||
                !await Grant(db, tx, g.CharacterId, r)) return false;

        return await db.ExecuteAsync("""
            UPDATE quest_progress SET state=@State,active_group=@ActiveGroup,state_json=CAST(@StateJson AS jsonb),updated_at=NOW()
            WHERE character_id=@CharacterId AND quest_id=@QuestId AND state=2 AND active_group=@prior
            """, new { g.CharacterId, q.QuestId, q.State, q.ActiveGroup, q.StateJson, prior = g.ActiveGroup }, tx) == 1;
    }

    internal static async Task<bool> ValidateAndReserve(NpgsqlConnection db, NpgsqlTransaction tx,
        QuestCommitRequest req, CharacterCoreDto current)
    {
        if (current.ClassId != 0 && req.ClassId is int cls && cls != current.ClassId) return false;
        if (req.Checkpoint is { } cp && (cp.CharacterId != req.CharacterId || cp.SessionGeneration != req.SessionGeneration ||
            !await InternalLeaseAndCheckpointEndpoints.WriteCheckpointIfMonotonicAsync(db, tx, cp))) return false;
        if (req.Quests is null || req.Quests.Select(q => q.QuestId).Distinct().Count() != req.Quests.Count) return false;
        foreach (var q in req.Quests)
        {
            if (q.State is < 2 or > 4 || q.ActiveGroup < 0 || await db.ExecuteScalarAsync<bool>("""
                SELECT EXISTS(SELECT 1 FROM quest_progress WHERE character_id=@CharacterId AND quest_id=@QuestId
                    AND (state=4 OR state>@State OR active_group>@ActiveGroup))
                """, new { req.CharacterId, q.QuestId, q.State, q.ActiveGroup }, tx)) return false;
            if (q.State == 4 && await db.ExecuteScalarAsync<bool>("""
                SELECT EXISTS(SELECT 1 FROM quest_rights WHERE character_id=@CharacterId AND quest_id=@QuestId
                    AND claimed_by_command IS NULL)
                """, new { req.CharacterId, q.QuestId }, tx)) return false;
        }
        foreach (var right in req.Rights ?? [])
            if (right.Source != "HV_Q2_SupplyRack" || right.QuestId != "Q2" ||
                right.TemplateId != "q_vai_boc_chuoi" || req.Checkpoint?.MapId != right.MapId ||
                !req.Quests.Any(q => q.QuestId == right.QuestId && q.State == 2) ||
                !await Grant(db, tx, req.CharacterId, right)) return false;

        if (string.IsNullOrEmpty(req.ClaimRight)) return true;
        if (!Guid.TryParse(req.ClaimRight, out var id) || req.Items == null || req.Checkpoint == null) return false;
        var claimed = await db.QuerySingleOrDefaultAsync<QuestRight>("""
            UPDATE quest_rights SET claimed_by_command=@CommandId
            WHERE id=@id AND character_id=@CharacterId AND map_id=@MapId AND claimed_by_command IS NULL
            RETURNING id,quest_id,source,map_id,template_id,x,y
            """, new { id, req.CommandId, req.CharacterId, req.Checkpoint.MapId }, tx);
        if (claimed == null || !req.Quests.Any(q => q.QuestId == claimed.QuestId)) return false;
        long before = await db.ExecuteScalarAsync<long>("""
            SELECT COALESCE(sum(quantity),0) FROM item_instances
            WHERE character_id=@CharacterId AND location=0 AND template_id=@TemplateId
            """, new { req.CharacterId, claimed.TemplateId }, tx);
        return req.Items.Where(i => i.Location == 0 && i.TemplateId == claimed.TemplateId)
            .Sum(i => (long)i.Quantity) == before + 1;
    }
}

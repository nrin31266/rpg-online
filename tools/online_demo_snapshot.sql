-- psql -XAtq -v ON_ERROR_STOP=1. Compare only idle, disposable worlds.
-- Emit counts and digests, never account credentials, session tokens or item contents.
BEGIN TRANSACTION ISOLATION LEVEL REPEATABLE READ READ ONLY;
DO $$
BEGIN
    IF EXISTS (SELECT FROM character_leases WHERE expires_at > now())
       OR EXISTS (SELECT FROM pvp_escrows WHERE phase IN ('HELD', 'ACTIVE')) THEN
        RAISE EXCEPTION 'Wait until all demo sessions and duels are closed';
    END IF;
END $$;

-- Include settled/claimed outcomes. Unclaimed piles may naturally expire between runs.
WITH records(kind, data) AS (
    SELECT 'characters', to_jsonb(c) FROM characters c
    UNION ALL SELECT 'attributes', to_jsonb(a) FROM character_attributes a
    UNION ALL SELECT 'skills', to_jsonb(s) FROM character_skills s
    UNION ALL SELECT 'unlocks', to_jsonb(u) FROM character_unlocks u
    UNION ALL SELECT 'quests', to_jsonb(q) FROM quest_progress q
    UNION ALL SELECT 'items', to_jsonb(i) FROM item_instances i
    UNION ALL SELECT 'receipts', to_jsonb(r) FROM mutation_receipts r
    UNION ALL SELECT 'duels', to_jsonb(d) FROM pvp_escrows d
    UNION ALL SELECT 'claimed', to_jsonb(l) FROM world_loot l WHERE claimed_by IS NOT NULL
)
SELECT kind, count(*), encode(sha256(convert_to(string_agg(data::text, E'\n' ORDER BY data::text COLLATE "C"), 'UTF8')), 'hex')
FROM records GROUP BY kind ORDER BY kind;
COMMIT;

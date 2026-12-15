-- Only unclaimed rights are loaded on admission. Keep the source key after
-- claim so an old interaction cannot mint another copy under a new command.
CREATE TABLE IF NOT EXISTS quest_rights (
    id uuid PRIMARY KEY,
    character_id bigint NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    quest_id text NOT NULL,
    source text NOT NULL,
    map_id text NOT NULL,
    template_id text NOT NULL,
    x real NOT NULL,
    y real NOT NULL,
    claimed_by_command uuid UNIQUE,
    UNIQUE(character_id, quest_id, source, template_id)
);

ALTER TABLE combat_credits ADD COLUMN IF NOT EXISTS outcome text;

CREATE TABLE IF NOT EXISTS combat_deaths (
    death_id UUID PRIMARY KEY,
    map_id TEXT NOT NULL,
    mob_id TEXT NOT NULL,
    payload_hash TEXT NOT NULL,
    committed_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

ALTER TABLE combat_deaths
    ADD COLUMN IF NOT EXISTS slot INT,
    ADD COLUMN IF NOT EXISTS life INT,
    ADD COLUMN IF NOT EXISTS linh_bien BOOLEAN;

-- ONL-07 consumes only credits for the quest stage active during this life.
CREATE TABLE IF NOT EXISTS combat_credits (
    death_id UUID NOT NULL REFERENCES combat_deaths(death_id),
    character_id BIGINT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    quest_id TEXT NOT NULL,
    active_group INT NOT NULL,
    linh_bien BOOLEAN NOT NULL,
    actual_hp_lost INT NOT NULL CHECK(actual_hp_lost > 0),
    PRIMARY KEY (character_id, quest_id, active_group, death_id)
);

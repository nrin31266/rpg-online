-- Huyen Lo Online MVP — Initial PostgreSQL 16 Schema (V001)

CREATE TABLE IF NOT EXISTS schema_migrations (
    version TEXT PRIMARY KEY,
    applied_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS accounts (
    id BIGSERIAL PRIMARY KEY,
    username TEXT NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    enabled BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS refresh_tokens (
    token_hash TEXT PRIMARY KEY,
    account_id BIGINT NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,
    expires_at TIMESTAMPTZ NOT NULL,
    revoked_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS idx_refresh_tokens_account ON refresh_tokens(account_id);

CREATE TABLE IF NOT EXISTS characters (
    id BIGSERIAL PRIMARY KEY,
    account_id BIGINT NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,
    name TEXT NOT NULL UNIQUE,
    level INT NOT NULL DEFAULT 1 CHECK (level BETWEEN 1 AND 20),
    exp BIGINT NOT NULL DEFAULT 0 CHECK (exp >= 0),
    class_id SMALLINT NOT NULL DEFAULT 0 CHECK (class_id BETWEEN 0 AND 2),
    class_chosen_level SMALLINT NULL,
    head_index SMALLINT NOT NULL DEFAULT 0 CHECK (head_index >= 0),
    outfit_id INT NOT NULL DEFAULT 0,
    gold BIGINT NOT NULL DEFAULT 15000 CHECK (gold >= 0),
    journey INT NOT NULL DEFAULT 0 CHECK (journey >= 0),
    reset_used BOOLEAN NOT NULL DEFAULT FALSE,
    mp_tutorial_armed BOOLEAN NOT NULL DEFAULT FALSE,
    mp_tutorial_completed BOOLEAN NOT NULL DEFAULT FALSE,
    revision BIGINT NOT NULL DEFAULT 1 CHECK (revision >= 1),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS idx_characters_account ON characters(account_id);

CREATE TABLE IF NOT EXISTS character_attributes (
    character_id BIGINT PRIMARY KEY REFERENCES characters(id) ON DELETE CASCADE,
    str INT NOT NULL DEFAULT 0 CHECK (str >= 0),
    vit INT NOT NULL DEFAULT 0 CHECK (vit >= 0),
    intl INT NOT NULL DEFAULT 0 CHECK (intl >= 0),
    agi INT NOT NULL DEFAULT 0 CHECK (agi >= 0),
    unspent INT NOT NULL DEFAULT 0 CHECK (unspent >= 0)
);

CREATE TABLE IF NOT EXISTS item_instances (
    id BIGSERIAL PRIMARY KEY,
    character_id BIGINT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    location SMALLINT NOT NULL CHECK (location BETWEEN 0 AND 2), -- 0 Bag, 1 Storage, 2 Equipped
    slot INT NOT NULL CHECK (slot >= 0),
    template_id TEXT NOT NULL,
    rarity SMALLINT NOT NULL DEFAULT 0,
    enhancement SMALLINT NOT NULL DEFAULT 0 CHECK (enhancement BETWEEN 0 AND 16),
    quantity INT NOT NULL DEFAULT 1 CHECK (quantity > 0),
    binding SMALLINT NOT NULL DEFAULT 0,
    UNIQUE (character_id, location, slot)
);
CREATE INDEX IF NOT EXISTS idx_item_instances_char ON item_instances(character_id);

CREATE TABLE IF NOT EXISTS character_skills (
    character_id BIGINT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    skill_id INT NOT NULL,
    unlocked_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (character_id, skill_id)
);

CREATE TABLE IF NOT EXISTS quest_progress (
    character_id BIGINT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    quest_id TEXT NOT NULL,
    state SMALLINT NOT NULL DEFAULT 0,
    active_group INT NOT NULL DEFAULT 0,
    state_json JSONB NOT NULL DEFAULT '{}'::jsonb,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (character_id, quest_id)
);

CREATE TABLE IF NOT EXISTS character_unlocks (
    character_id BIGINT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    unlock_flag TEXT NOT NULL,
    unlocked_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (character_id, unlock_flag)
);

CREATE TABLE IF NOT EXISTS recovery_checkpoints (
    character_id BIGINT PRIMARY KEY REFERENCES characters(id) ON DELETE CASCADE,
    map_id TEXT NOT NULL DEFAULT 'mock_vankhe',
    hp INT NOT NULL DEFAULT 120 CHECK (hp >= 0),
    mp INT NOT NULL DEFAULT 60 CHECK (mp >= 0),
    safe_x REAL NULL,
    safe_y REAL NULL,
    checkpoint_seq BIGINT NOT NULL DEFAULT 0,
    session_generation BIGINT NOT NULL DEFAULT 0,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS mutation_receipts (
    command_id UUID PRIMARY KEY,
    character_id BIGINT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    payload_hash TEXT NOT NULL,
    status_code SMALLINT NOT NULL,
    result_json JSONB NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS idx_mutation_receipts_created ON mutation_receipts(created_at);

CREATE TABLE IF NOT EXISTS world_loot (
    item_instance_id UUID PRIMARY KEY,
    death_id UUID NOT NULL,
    map_id TEXT NOT NULL,
    payload_json JSONB NOT NULL,
    owner_character_id BIGINT NULL REFERENCES characters(id) ON DELETE SET NULL,
    protect_until TIMESTAMPTZ NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    claimed_by BIGINT NULL REFERENCES characters(id) ON DELETE SET NULL,
    claimed_at TIMESTAMPTZ NULL
);
CREATE INDEX IF NOT EXISTS idx_world_loot_map_unclaimed ON world_loot(map_id) WHERE claimed_by IS NULL;
CREATE INDEX IF NOT EXISTS idx_world_loot_expires_unclaimed ON world_loot(expires_at) WHERE claimed_by IS NULL;

CREATE TABLE IF NOT EXISTS game_tickets (
    ticket_id UUID PRIMARY KEY,
    account_id BIGINT NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,
    character_id BIGINT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    server_id TEXT NULL,
    nonce TEXT NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    consumed_at TIMESTAMPTZ NULL
);
CREATE INDEX IF NOT EXISTS idx_game_tickets_expires ON game_tickets(expires_at);

CREATE TABLE IF NOT EXISTS character_leases (
    character_id BIGINT PRIMARY KEY REFERENCES characters(id) ON DELETE CASCADE,
    server_instance_id TEXT NOT NULL,
    session_generation BIGINT NOT NULL DEFAULT 1,
    expires_at TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_character_leases_expires ON character_leases(expires_at);

CREATE TABLE IF NOT EXISTS pvp_escrows (
    invite_id UUID PRIMARY KEY,
    char_a_id BIGINT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    char_b_id BIGINT NOT NULL REFERENCES characters(id) ON DELETE CASCADE,
    stake_each BIGINT NOT NULL CHECK (stake_each >= 0),
    match_id UUID UNIQUE NULL,
    phase TEXT NOT NULL CHECK (phase IN ('HELD', 'ACTIVE', 'SETTLED', 'ABORTED')),
    pre_arena_json JSONB NOT NULL,
    server_instance_id TEXT NOT NULL,
    active_at TIMESTAMPTZ NULL,
    outcome TEXT NULL,
    winner_character_id BIGINT NULL REFERENCES characters(id) ON DELETE SET NULL,
    settled_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (char_a_id < char_b_id)
);
ALTER TABLE pvp_escrows ADD COLUMN IF NOT EXISTS winner_character_id BIGINT NULL REFERENCES characters(id) ON DELETE SET NULL;
CREATE INDEX IF NOT EXISTS idx_pvp_escrows_open ON pvp_escrows(phase) WHERE settled_at IS NULL;

-- Existing HELD/ACTIVE rows remain refundable by the original reconciliation path.
ALTER TABLE pvp_escrows
    ADD COLUMN IF NOT EXISTS hold_hash text,
    ADD COLUMN IF NOT EXISTS heartbeat_at timestamptz,
    ADD COLUMN IF NOT EXISTS fee bigint NOT NULL DEFAULT 0 CHECK (fee >= 0),
    ADD COLUMN IF NOT EXISTS receipt jsonb;

CREATE TABLE IF NOT EXISTS pvp_potion_usage (
    match_id uuid NOT NULL REFERENCES pvp_escrows(match_id),
    character_id bigint NOT NULL REFERENCES characters(id),
    kind text NOT NULL CHECK (kind IN ('hp','mp')),
    used int NOT NULL CHECK (used BETWEEN 1 AND 3),
    PRIMARY KEY (match_id, character_id, kind)
);

-- The initializer runs every script at startup. Never reset an existing deadline.
ALTER TABLE characters
    ADD COLUMN IF NOT EXISTS food_template_id text,
    ADD COLUMN IF NOT EXISTS food_expires_at timestamptz
        CONSTRAINT food_expiry_pair CHECK ((food_template_id IS NULL) = (food_expires_at IS NULL));

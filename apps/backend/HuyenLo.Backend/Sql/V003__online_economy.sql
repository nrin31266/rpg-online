-- A sort or swap can transiently occupy the same slot. Check uniqueness on commit
-- only for transactions explicitly deferring this constraint.
DO $$
BEGIN
    IF EXISTS (SELECT FROM pg_constraint WHERE conrelid='item_instances'::regclass
               AND conname='item_instances_character_id_location_slot_key') THEN
        ALTER TABLE item_instances DROP CONSTRAINT item_instances_character_id_location_slot_key,
            ADD CONSTRAINT item_slot UNIQUE (character_id, location, slot) DEFERRABLE INITIALLY IMMEDIATE;
    END IF;
END $$;

ALTER TABLE character_leases ADD COLUMN IF NOT EXISTS potion_seq bigint NOT NULL DEFAULT 0;
UPDATE item_instances SET template_id='food_1_mach_huong_binh' WHERE template_id='food_1_com_nam';

-- Convert skill (single VARCHAR) to skills (JSONB array of {name, level} objects)
ALTER TABLE users ADD COLUMN skills JSONB NOT NULL DEFAULT '[]';

-- Migrate existing data: if skill was set, convert to a single-element array
UPDATE users
SET skills = CASE
    WHEN skill IS NOT NULL AND skill != ''
        THEN jsonb_build_array(jsonb_build_object('name', skill, 'level', 'basic'))
    ELSE '[]'
END;

ALTER TABLE users DROP COLUMN skill;

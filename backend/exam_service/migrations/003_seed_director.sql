-- Enable pgcrypto for bcrypt hashing
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Remove existing director if previously inserted with bad hash
DELETE FROM credentials WHERE user_id IN (
    SELECT id FROM users WHERE email = 'direktor@ntp.com'
);
DELETE FROM users WHERE email = 'direktor@ntp.com';

-- Seed director user
INSERT INTO users (id, email, first_name, last_name, role, gender, birthday)
VALUES (
    'a0000000-0000-0000-0000-000000000001',
    'direktor@ntp.com',
    'Admin',
    'Direktor',
    'director',
    'male',
    '1980-01-01'
);

INSERT INTO credentials (user_id, password_hash)
VALUES (
    'a0000000-0000-0000-0000-000000000001',
    crypt('direktor123', gen_salt('bf'))
);

-- Remove existing professor if previously inserted
DELETE FROM credentials WHERE user_id IN (
    SELECT id FROM users WHERE email = 'profesor@ntp.com'
);
DELETE FROM users WHERE email = 'profesor@ntp.com';

-- Seed professor user
INSERT INTO users (id, email, first_name, last_name, role, gender, birthday, skill)
VALUES (
    'a0000000-0000-0000-0000-000000000002',
    'profesor@ntp.com',
    'Marko',
    'Markovic',
    'professor',
    'male',
    '1985-05-15',
    'programming'
);

INSERT INTO credentials (user_id, password_hash)
VALUES (
    'a0000000-0000-0000-0000-000000000002',
    crypt('profesor123', gen_salt('bf'))
);

CREATE TYPE user_role AS ENUM ('student', 'professor', 'director');
CREATE TYPE gender AS ENUM ('male', 'female');

CREATE TABLE IF NOT EXISTS users (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    email VARCHAR(255) NOT NULL UNIQUE,
    first_name VARCHAR(100) NOT NULL,
    last_name VARCHAR(100) NOT NULL,
    role user_role NOT NULL DEFAULT 'student',
    gender gender NOT NULL,
    birthday DATE NOT NULL,
    phone VARCHAR(20),
    skill VARCHAR(255)
);

CREATE INDEX idx_users_role ON users(role);
CREATE INDEX idx_users_email ON users(email);

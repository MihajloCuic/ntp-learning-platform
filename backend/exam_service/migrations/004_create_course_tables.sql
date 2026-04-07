-- ──────────────────── Enums ────────────────────
CREATE TYPE course_level AS ENUM ('basic', 'intermediate', 'advanced');
CREATE TYPE course_status AS ENUM ('draft', 'enrollment_open', 'enrollment_closed', 'in_progress', 'review_period', 'completed');
CREATE TYPE enrollment_status AS ENUM ('pending', 'accepted', 'rejected');

-- ──────────────────── Course Types ────────────────────
CREATE TABLE IF NOT EXISTS course_types (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(100) NOT NULL UNIQUE
);

-- Seed default course types
INSERT INTO course_types (name) VALUES
    ('programming'),
    ('languages'),
    ('natural_sciences'),
    ('social_sciences'),
    ('sport'),
    ('medicine'),
    ('other');

-- ──────────────────── Courses ────────────────────
CREATE TABLE IF NOT EXISTS courses (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(255) NOT NULL,
    description TEXT,
    course_type_id UUID NOT NULL REFERENCES course_types(id),
    level course_level NOT NULL,
    professor_id UUID NOT NULL REFERENCES users(id),
    max_students INTEGER NOT NULL CHECK (max_students > 0),
    duration_weeks INTEGER NOT NULL CHECK (duration_weeks > 0),
    start_date DATE NOT NULL,
    status course_status NOT NULL DEFAULT 'draft',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_courses_professor ON courses(professor_id);
CREATE INDEX idx_courses_course_type ON courses(course_type_id);
CREATE INDEX idx_courses_status ON courses(status);
CREATE INDEX idx_courses_start_date ON courses(start_date);

-- ──────────────────── Lessons ────────────────────
CREATE TABLE IF NOT EXISTS lessons (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    course_id UUID NOT NULL REFERENCES courses(id) ON DELETE CASCADE,
    title VARCHAR(255) NOT NULL,
    description TEXT,
    order_index INTEGER NOT NULL,
    deadline DATE NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_lessons_course ON lessons(course_id);

-- ──────────────────── Course Enrollments ────────────────────
CREATE TABLE IF NOT EXISTS course_enrollments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    course_id UUID NOT NULL REFERENCES courses(id) ON DELETE CASCADE,
    student_id UUID NOT NULL REFERENCES users(id),
    status enrollment_status NOT NULL DEFAULT 'pending',
    rejection_reason TEXT,
    enrolled_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(course_id, student_id)
);

CREATE INDEX idx_enrollments_course ON course_enrollments(course_id);
CREATE INDEX idx_enrollments_student ON course_enrollments(student_id);
CREATE INDEX idx_enrollments_status ON course_enrollments(status);

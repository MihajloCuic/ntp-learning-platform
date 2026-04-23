-- ═══════════════════════════════════════════════════════════════════
-- Demo seed data: additional users, courses, lessons, quizzes, exams
-- Password za sve nove korisnike: test123
-- ═══════════════════════════════════════════════════════════════════

-- ──────────────────── Users ────────────────────
-- Professor 2: Ana Petrovic
INSERT INTO users (id, email, first_name, last_name, role, gender, birthday, phone, skills, grade)
VALUES (
    'a0000000-0000-0000-0000-000000000003',
    'profesor2@ntp.com', 'Ana', 'Petrovic', 'professor', 'female', '1988-03-22', '0601111222',
    '[{"name":"mathematics","level":"advanced"},{"name":"natural_sciences","level":"intermediate"}]'::jsonb,
    9
) ON CONFLICT (email) DO NOTHING;

INSERT INTO credentials (user_id, password_hash)
VALUES ('a0000000-0000-0000-0000-000000000003', crypt('test123', gen_salt('bf')))
ON CONFLICT (user_id) DO NOTHING;

-- Students
INSERT INTO users (id, email, first_name, last_name, role, gender, birthday, phone, skills)
VALUES
    ('b0000000-0000-0000-0000-000000000001', 'student1@ntp.com', 'Petar', 'Petrovic',  'student', 'male',   '2002-06-10', '0641111111', '[]'::jsonb),
    ('b0000000-0000-0000-0000-000000000002', 'student2@ntp.com', 'Jovana', 'Jovanovic', 'student', 'female', '2003-09-05', '0642222222', '[]'::jsonb),
    ('b0000000-0000-0000-0000-000000000003', 'student3@ntp.com', 'Nikola', 'Nikolic',   'student', 'male',   '2001-12-20', '0643333333', '[]'::jsonb)
ON CONFLICT (email) DO NOTHING;

INSERT INTO credentials (user_id, password_hash) VALUES
    ('b0000000-0000-0000-0000-000000000001', crypt('test123', gen_salt('bf'))),
    ('b0000000-0000-0000-0000-000000000002', crypt('test123', gen_salt('bf'))),
    ('b0000000-0000-0000-0000-000000000003', crypt('test123', gen_salt('bf')))
ON CONFLICT (user_id) DO NOTHING;

-- Dodaj skills postojecem profesoru ako nema
UPDATE users
SET skills = '[{"name":"programming","level":"advanced"},{"name":"languages","level":"intermediate"}]'::jsonb,
    grade = 8
WHERE id = 'a0000000-0000-0000-0000-000000000002' AND (skills = '[]'::jsonb OR skills IS NULL);

-- ──────────────────── Courses ────────────────────
-- C1: Rust Programiranje (in_progress, prof1)
INSERT INTO courses (id, name, description, course_type_id, level, professor_id, max_students, duration_weeks, start_date, status)
SELECT
    'd0000000-0000-0000-0000-000000000001',
    'Rust Programiranje',
    'Napredni kurs iz Rust programskog jezika - ownership, lifetimes, async.',
    ct.id, 'advanced', 'a0000000-0000-0000-0000-000000000002',
    20, 8, CURRENT_DATE - INTERVAL '14 days', 'in_progress'
FROM course_types ct WHERE ct.name = 'programming'
ON CONFLICT (id) DO NOTHING;

-- C2: Engleski B2 (enrollment_open, prof1)
INSERT INTO courses (id, name, description, course_type_id, level, professor_id, max_students, duration_weeks, start_date, status)
SELECT
    'd0000000-0000-0000-0000-000000000002',
    'Engleski jezik B2',
    'Kurs engleskog jezika na B2 nivou - konverzacija, gramatika, pisanje.',
    ct.id, 'intermediate', 'a0000000-0000-0000-0000-000000000002',
    15, 12, CURRENT_DATE + INTERVAL '10 days', 'enrollment_open'
FROM course_types ct WHERE ct.name = 'languages'
ON CONFLICT (id) DO NOTHING;

-- C3: Matematika (completed, prof2)
INSERT INTO courses (id, name, description, course_type_id, level, professor_id, max_students, duration_weeks, start_date, status, completed_at)
SELECT
    'd0000000-0000-0000-0000-000000000003',
    'Osnove Matematike',
    'Osnovni kurs matematike - algebra, geometrija, analiza.',
    ct.id, 'basic', 'a0000000-0000-0000-0000-000000000003',
    30, 6, CURRENT_DATE - INTERVAL '60 days', 'completed', NOW() - INTERVAL '2 days'
FROM course_types ct WHERE ct.name = 'natural_sciences'
ON CONFLICT (id) DO NOTHING;

-- C4: Draft kurs (prof1)
INSERT INTO courses (id, name, description, course_type_id, level, professor_id, max_students, duration_weeks, start_date, status)
SELECT
    'd0000000-0000-0000-0000-000000000004',
    'Web Development Basics',
    'HTML, CSS, JavaScript osnove.',
    ct.id, 'basic', 'a0000000-0000-0000-0000-000000000002',
    25, 10, CURRENT_DATE + INTERVAL '30 days', 'draft'
FROM course_types ct WHERE ct.name = 'programming'
ON CONFLICT (id) DO NOTHING;

-- ──────────────────── Lessons (C1: Rust) ────────────────────
INSERT INTO lessons (id, course_id, title, description, order_index, deadline) VALUES
    ('e0000000-0000-0000-0000-000000000001', 'd0000000-0000-0000-0000-000000000001', 'Uvod u Rust', 'Setup, cargo, hello world, osnovni tipovi.', 1, CURRENT_DATE + INTERVAL '7 days'),
    ('e0000000-0000-0000-0000-000000000002', 'd0000000-0000-0000-0000-000000000001', 'Ownership i Borrowing', 'Memory safety bez garbage collectora.',        2, CURRENT_DATE + INTERVAL '14 days'),
    ('e0000000-0000-0000-0000-000000000003', 'd0000000-0000-0000-0000-000000000001', 'Structs i Enums',       'Custom tipovi i pattern matching.',            3, CURRENT_DATE + INTERVAL '21 days')
ON CONFLICT (id) DO NOTHING;

-- Lessons (C3: Matematika)
INSERT INTO lessons (id, course_id, title, description, order_index, deadline) VALUES
    ('e0000000-0000-0000-0000-000000000010', 'd0000000-0000-0000-0000-000000000003', 'Algebra',   'Jednacine, nejednacine, polinomi.', 1, CURRENT_DATE - INTERVAL '45 days'),
    ('e0000000-0000-0000-0000-000000000011', 'd0000000-0000-0000-0000-000000000003', 'Geometrija','Planimetrija i stereometrija.',     2, CURRENT_DATE - INTERVAL '30 days')
ON CONFLICT (id) DO NOTHING;

-- ──────────────────── Materials ────────────────────
INSERT INTO materials (id, lesson_id, title, material_type, url) VALUES
    ('f0000000-0000-0000-0000-000000000001', 'e0000000-0000-0000-0000-000000000001', 'Rust Book - Getting Started',  'youtube_video', 'https://www.youtube.com/watch?v=zF34dRivLOw'),
    ('f0000000-0000-0000-0000-000000000002', 'e0000000-0000-0000-0000-000000000002', 'Ownership u Rust-u (video)',   'youtube_video', 'https://www.youtube.com/watch?v=VFIOSWy93H0'),
    ('f0000000-0000-0000-0000-000000000003', 'e0000000-0000-0000-0000-000000000010', 'Algebra Khan Academy',         'youtube_video', 'https://www.youtube.com/watch?v=NybHckSEQBI')
ON CONFLICT (id) DO NOTHING;

-- ──────────────────── Course Enrollments ────────────────────
-- C1 (Rust): student1, student2 accepted; student3 pending
INSERT INTO course_enrollments (id, course_id, student_id, status) VALUES
    ('30000000-0000-0000-0000-000000000001', 'd0000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000001', 'accepted'),
    ('30000000-0000-0000-0000-000000000002', 'd0000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000002', 'accepted'),
    ('30000000-0000-0000-0000-000000000003', 'd0000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000003', 'pending')
ON CONFLICT (course_id, student_id) DO NOTHING;

-- C2 (Engleski): student1 pending
INSERT INTO course_enrollments (id, course_id, student_id, status) VALUES
    ('30000000-0000-0000-0000-000000000010', 'd0000000-0000-0000-0000-000000000002', 'b0000000-0000-0000-0000-000000000001', 'pending')
ON CONFLICT (course_id, student_id) DO NOTHING;

-- C3 (Matematika - completed): student1, student2 sa ocenom
INSERT INTO course_enrollments (id, course_id, student_id, status, course_grade) VALUES
    ('30000000-0000-0000-0000-000000000020', 'd0000000-0000-0000-0000-000000000003', 'b0000000-0000-0000-0000-000000000001', 'accepted', 8.50),
    ('30000000-0000-0000-0000-000000000021', 'd0000000-0000-0000-0000-000000000003', 'b0000000-0000-0000-0000-000000000002', 'accepted', 9.25)
ON CONFLICT (course_id, student_id) DO NOTHING;

-- ──────────────────── Quiz za lekciju "Uvod u Rust" ────────────────────
INSERT INTO quizzes (id, lesson_id) VALUES
    ('10000000-0000-0000-0000-000000000001', 'e0000000-0000-0000-0000-000000000001')
ON CONFLICT (lesson_id) DO NOTHING;

INSERT INTO quiz_questions (id, quiz_id, text, order_index) VALUES
    ('11000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', 'Koja komanda kreira novi Rust projekat?', 1),
    ('11000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001', 'Koji tip se koristi za vlasnistvo nad stringom?', 2)
ON CONFLICT (id) DO NOTHING;

-- Q1 answers
INSERT INTO quiz_answers (id, question_id, text, is_correct) VALUES
    ('12000000-0000-0000-0000-000000000001', '11000000-0000-0000-0000-000000000001', 'cargo new project_name', TRUE),
    ('12000000-0000-0000-0000-000000000002', '11000000-0000-0000-0000-000000000001', 'rustc new project_name', FALSE),
    ('12000000-0000-0000-0000-000000000003', '11000000-0000-0000-0000-000000000001', 'rust init project_name', FALSE),
    ('12000000-0000-0000-0000-000000000004', '11000000-0000-0000-0000-000000000001', 'cargo init --new project_name', FALSE),
-- Q2 answers
    ('12000000-0000-0000-0000-000000000005', '11000000-0000-0000-0000-000000000002', 'String', TRUE),
    ('12000000-0000-0000-0000-000000000006', '11000000-0000-0000-0000-000000000002', '&str', FALSE),
    ('12000000-0000-0000-0000-000000000007', '11000000-0000-0000-0000-000000000002', 'char[]', FALSE),
    ('12000000-0000-0000-0000-000000000008', '11000000-0000-0000-0000-000000000002', 'str', FALSE)
ON CONFLICT (id) DO NOTHING;

-- ──────────────────── Professor Rating (C3 completed) ────────────────────
INSERT INTO professor_ratings (id, course_id, student_id, rating) VALUES
    ('40000000-0000-0000-0000-000000000001', 'd0000000-0000-0000-0000-000000000003', 'b0000000-0000-0000-0000-000000000001', 5),
    ('40000000-0000-0000-0000-000000000002', 'd0000000-0000-0000-0000-000000000003', 'b0000000-0000-0000-0000-000000000002', 4)
ON CONFLICT (course_id, student_id) DO NOTHING;

-- ──────────────────── Exam ────────────────────
INSERT INTO exams (id, name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students, status)
SELECT
    '20000000-0000-0000-0000-000000000001',
    'Rust ispit - Osnove',
    ct.id, 'advanced', 'a0000000-0000-0000-0000-000000000002',
    NOW() + INTERVAL '7 days', 60, 30, 'published'
FROM course_types ct WHERE ct.name = 'programming'
ON CONFLICT (id) DO NOTHING;

INSERT INTO exam_questions (id, exam_id, text, order_index) VALUES
    ('21000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001', 'Sta rade reference (&T) u Rust-u?', 1),
    ('21000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000001', 'Koji makro se koristi za print sa newline?', 2)
ON CONFLICT (id) DO NOTHING;

INSERT INTO exam_answers (id, question_id, text, is_correct) VALUES
    ('22000000-0000-0000-0000-000000000001', '21000000-0000-0000-0000-000000000001', 'Pozajmljuju vrednost bez preuzimanja vlasnistva', TRUE),
    ('22000000-0000-0000-0000-000000000002', '21000000-0000-0000-0000-000000000001', 'Prave kopiju objekta',                                  FALSE),
    ('22000000-0000-0000-0000-000000000003', '21000000-0000-0000-0000-000000000001', 'Brisu objekat iz memorije',                             FALSE),
    ('22000000-0000-0000-0000-000000000004', '21000000-0000-0000-0000-000000000001', 'Premestaju vlasnistvo',                                 FALSE),
    ('22000000-0000-0000-0000-000000000005', '21000000-0000-0000-0000-000000000002', 'println!',                                              TRUE),
    ('22000000-0000-0000-0000-000000000006', '21000000-0000-0000-0000-000000000002', 'print!',                                                FALSE),
    ('22000000-0000-0000-0000-000000000007', '21000000-0000-0000-0000-000000000002', 'echo!',                                                 FALSE),
    ('22000000-0000-0000-0000-000000000008', '21000000-0000-0000-0000-000000000002', 'write!',                                                FALSE)
ON CONFLICT (id) DO NOTHING;

-- Student1 registrovan za ispit
INSERT INTO exam_enrollments (id, exam_id, student_id, status) VALUES
    ('23000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000001', 'registered')
ON CONFLICT (exam_id, student_id) DO NOTHING;

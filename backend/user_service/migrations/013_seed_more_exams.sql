-- ═══════════════════════════════════════════════════════════════════
-- Dodatni ispiti za demo:
--   * 3 ispita dostupna za prijavu (published, budući datumi, nema upisanih)
--   * 1 ispit koji čeka ocenjivanje (grading_pending, student1 submitted)
--   * 4 ispita danas u 17:15 / 17:30 / 17:45 / 18:00 (45min svaki, student1 prijavljen)
-- ═══════════════════════════════════════════════════════════════════

-- ──────────────────── 3 dostupna za prijavu ────────────────────
INSERT INTO exams (id, name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students, status)
SELECT '24000000-0000-0000-0000-000000000001', 'Matematika - osnovni test',
       ct.id, 'basic', 'a0000000-0000-0000-0000-000000000003',
       NOW() + INTERVAL '14 days', 60, 40, 'published'
FROM course_types ct WHERE ct.name = 'natural_sciences'
ON CONFLICT (id) DO NOTHING;

INSERT INTO exams (id, name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students, status)
SELECT '24000000-0000-0000-0000-000000000002', 'Engleski B2 - pismeni',
       ct.id, 'intermediate', 'a0000000-0000-0000-0000-000000000002',
       NOW() + INTERVAL '10 days', 90, 25, 'published'
FROM course_types ct WHERE ct.name = 'languages'
ON CONFLICT (id) DO NOTHING;

INSERT INTO exams (id, name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students, status)
SELECT '24000000-0000-0000-0000-000000000003', 'Web Development - osnove',
       ct.id, 'basic', 'a0000000-0000-0000-0000-000000000002',
       NOW() + INTERVAL '20 days', 45, 30, 'published'
FROM course_types ct WHERE ct.name = 'programming'
ON CONFLICT (id) DO NOTHING;

-- Pitanja za dostupne ispite (po 1 pitanje da se može stvarno prijaviti i polagati)
INSERT INTO exam_questions (id, exam_id, text, order_index) VALUES
    ('25000000-0000-0000-0000-000000000001', '24000000-0000-0000-0000-000000000001', 'Koliko je 12 * 8?', 1),
    ('25000000-0000-0000-0000-000000000002', '24000000-0000-0000-0000-000000000002', 'Which is correct: "I ___ to school every day."', 1),
    ('25000000-0000-0000-0000-000000000003', '24000000-0000-0000-0000-000000000003', 'Koji tag se koristi za naslov u HTML?', 1)
ON CONFLICT (id) DO NOTHING;

INSERT INTO exam_answers (id, question_id, text, is_correct) VALUES
    ('26000000-0000-0000-0000-000000000001', '25000000-0000-0000-0000-000000000001', '96',  TRUE),
    ('26000000-0000-0000-0000-000000000002', '25000000-0000-0000-0000-000000000001', '86',  FALSE),
    ('26000000-0000-0000-0000-000000000003', '25000000-0000-0000-0000-000000000001', '108', FALSE),
    ('26000000-0000-0000-0000-000000000004', '25000000-0000-0000-0000-000000000001', '88',  FALSE),

    ('26000000-0000-0000-0000-000000000005', '25000000-0000-0000-0000-000000000002', 'go',    TRUE),
    ('26000000-0000-0000-0000-000000000006', '25000000-0000-0000-0000-000000000002', 'goes',  FALSE),
    ('26000000-0000-0000-0000-000000000007', '25000000-0000-0000-0000-000000000002', 'going', FALSE),
    ('26000000-0000-0000-0000-000000000008', '25000000-0000-0000-0000-000000000002', 'went',  FALSE),

    ('26000000-0000-0000-0000-000000000009', '25000000-0000-0000-0000-000000000003', '<h1>',     TRUE),
    ('26000000-0000-0000-0000-00000000000a', '25000000-0000-0000-0000-000000000003', '<title>',  FALSE),
    ('26000000-0000-0000-0000-00000000000b', '25000000-0000-0000-0000-000000000003', '<head>',   FALSE),
    ('26000000-0000-0000-0000-00000000000c', '25000000-0000-0000-0000-000000000003', '<header>', FALSE)
ON CONFLICT (id) DO NOTHING;

-- ──────────────────── 1 ispit koji čeka ocenjivanje ────────────────────
INSERT INTO exams (id, name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students, status)
SELECT '24000000-0000-0000-0000-000000000010', 'Rust napredni - za ocenjivanje',
       ct.id, 'advanced', 'a0000000-0000-0000-0000-000000000002',
       NOW() - INTERVAL '2 days', 60, 20, 'grading_pending'
FROM course_types ct WHERE ct.name = 'programming'
ON CONFLICT (id) DO NOTHING;

INSERT INTO exam_questions (id, exam_id, text, order_index) VALUES
    ('25000000-0000-0000-0000-000000000010', '24000000-0000-0000-0000-000000000010', 'Šta je Box<T> u Rust-u?', 1),
    ('25000000-0000-0000-0000-000000000011', '24000000-0000-0000-0000-000000000010', 'Koji trait omogućava iteraciju?', 2)
ON CONFLICT (id) DO NOTHING;

INSERT INTO exam_answers (id, question_id, text, is_correct) VALUES
    ('26000000-0000-0000-0000-000000000010', '25000000-0000-0000-0000-000000000010', 'Heap-alocirani pokazivač', TRUE),
    ('26000000-0000-0000-0000-000000000011', '25000000-0000-0000-0000-000000000010', 'Stack struktura',          FALSE),
    ('26000000-0000-0000-0000-000000000012', '25000000-0000-0000-0000-000000000010', 'Makro za kutiju',          FALSE),
    ('26000000-0000-0000-0000-000000000013', '25000000-0000-0000-0000-000000000010', 'Tip za brojeve',           FALSE),

    ('26000000-0000-0000-0000-000000000014', '25000000-0000-0000-0000-000000000011', 'Iterator', TRUE),
    ('26000000-0000-0000-0000-000000000015', '25000000-0000-0000-0000-000000000011', 'Loop',     FALSE),
    ('26000000-0000-0000-0000-000000000016', '25000000-0000-0000-0000-000000000011', 'Display',  FALSE),
    ('26000000-0000-0000-0000-000000000017', '25000000-0000-0000-0000-000000000011', 'Copy',     FALSE)
ON CONFLICT (id) DO NOTHING;

-- Student1 je predao ispit, čeka ocenjivanje
INSERT INTO exam_enrollments (id, exam_id, student_id, status, started_at, submitted_at)
VALUES (
    '27000000-0000-0000-0000-000000000010',
    '24000000-0000-0000-0000-000000000010',
    'b0000000-0000-0000-0000-000000000001',
    'submitted',
    NOW() - INTERVAL '2 days 1 hour',
    NOW() - INTERVAL '2 days'
) ON CONFLICT (exam_id, student_id) DO NOTHING;

-- Odgovori koje je student dao (jedan tačan, jedan netačan)
INSERT INTO exam_student_answers (id, enrollment_id, question_id, answer_id) VALUES
    ('28000000-0000-0000-0000-000000000010', '27000000-0000-0000-0000-000000000010',
     '25000000-0000-0000-0000-000000000010', '26000000-0000-0000-0000-000000000010'),
    ('28000000-0000-0000-0000-000000000011', '27000000-0000-0000-0000-000000000010',
     '25000000-0000-0000-0000-000000000011', '26000000-0000-0000-0000-000000000015')
ON CONFLICT (enrollment_id, question_id) DO NOTHING;

-- ──────────────────── 4 ispita danas u 17:15 / 17:30 / 17:45 / 18:00 ────────────────────
-- Svaki traje 45 minuta, student1 prijavljen (registered)

INSERT INTO exams (id, name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students, status)
SELECT '24000000-0000-0000-0000-000000000020', 'Brzi kviz 1 - 17:15',
       ct.id, 'basic', 'a0000000-0000-0000-0000-000000000002',
       DATE_TRUNC('day', NOW()) + INTERVAL '17 hours 15 minutes', 45, 50, 'published'
FROM course_types ct WHERE ct.name = 'programming'
ON CONFLICT (id) DO NOTHING;

INSERT INTO exams (id, name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students, status)
SELECT '24000000-0000-0000-0000-000000000021', 'Brzi kviz 2 - 17:30',
       ct.id, 'basic', 'a0000000-0000-0000-0000-000000000002',
       DATE_TRUNC('day', NOW()) + INTERVAL '17 hours 30 minutes', 45, 50, 'published'
FROM course_types ct WHERE ct.name = 'programming'
ON CONFLICT (id) DO NOTHING;

INSERT INTO exams (id, name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students, status)
SELECT '24000000-0000-0000-0000-000000000022', 'Brzi kviz 3 - 17:45',
       ct.id, 'intermediate', 'a0000000-0000-0000-0000-000000000002',
       DATE_TRUNC('day', NOW()) + INTERVAL '17 hours 45 minutes', 45, 50, 'published'
FROM course_types ct WHERE ct.name = 'languages'
ON CONFLICT (id) DO NOTHING;

INSERT INTO exams (id, name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students, status)
SELECT '24000000-0000-0000-0000-000000000023', 'Brzi kviz 4 - 18:00',
       ct.id, 'basic', 'a0000000-0000-0000-0000-000000000003',
       DATE_TRUNC('day', NOW()) + INTERVAL '18 hours', 45, 50, 'published'
FROM course_types ct WHERE ct.name = 'natural_sciences'
ON CONFLICT (id) DO NOTHING;

-- Po 1 pitanje na svaki od 4 brza kviza
INSERT INTO exam_questions (id, exam_id, text, order_index) VALUES
    ('25000000-0000-0000-0000-000000000020', '24000000-0000-0000-0000-000000000020', 'Šta radi ključna reč "let" u Rust-u?',     1),
    ('25000000-0000-0000-0000-000000000021', '24000000-0000-0000-0000-000000000021', 'Koji simbol označava referencu?',           1),
    ('25000000-0000-0000-0000-000000000022', '24000000-0000-0000-0000-000000000022', 'What is the past tense of "go"?',           1),
    ('25000000-0000-0000-0000-000000000023', '24000000-0000-0000-0000-000000000023', 'Koliko je 7 * 9?',                          1)
ON CONFLICT (id) DO NOTHING;

INSERT INTO exam_answers (id, question_id, text, is_correct) VALUES
    -- Kviz 1
    ('26000000-0000-0000-0000-000000000020', '25000000-0000-0000-0000-000000000020', 'Deklariše promenljivu', TRUE),
    ('26000000-0000-0000-0000-000000000021', '25000000-0000-0000-0000-000000000020', 'Briše promenljivu',     FALSE),
    ('26000000-0000-0000-0000-000000000022', '25000000-0000-0000-0000-000000000020', 'Poziva funkciju',       FALSE),
    ('26000000-0000-0000-0000-000000000023', '25000000-0000-0000-0000-000000000020', 'Uvozi modul',           FALSE),
    -- Kviz 2
    ('26000000-0000-0000-0000-000000000024', '25000000-0000-0000-0000-000000000021', '&',  TRUE),
    ('26000000-0000-0000-0000-000000000025', '25000000-0000-0000-0000-000000000021', '*',  FALSE),
    ('26000000-0000-0000-0000-000000000026', '25000000-0000-0000-0000-000000000021', '$',  FALSE),
    ('26000000-0000-0000-0000-000000000027', '25000000-0000-0000-0000-000000000021', '@',  FALSE),
    -- Kviz 3
    ('26000000-0000-0000-0000-000000000028', '25000000-0000-0000-0000-000000000022', 'went',  TRUE),
    ('26000000-0000-0000-0000-000000000029', '25000000-0000-0000-0000-000000000022', 'goed',  FALSE),
    ('26000000-0000-0000-0000-00000000002a', '25000000-0000-0000-0000-000000000022', 'gone',  FALSE),
    ('26000000-0000-0000-0000-00000000002b', '25000000-0000-0000-0000-000000000022', 'going', FALSE),
    -- Kviz 4
    ('26000000-0000-0000-0000-00000000002c', '25000000-0000-0000-0000-000000000023', '63', TRUE),
    ('26000000-0000-0000-0000-00000000002d', '25000000-0000-0000-0000-000000000023', '56', FALSE),
    ('26000000-0000-0000-0000-00000000002e', '25000000-0000-0000-0000-000000000023', '72', FALSE),
    ('26000000-0000-0000-0000-00000000002f', '25000000-0000-0000-0000-000000000023', '64', FALSE)
ON CONFLICT (id) DO NOTHING;

-- student1 prijavljen na sva 4 brza kviza
INSERT INTO exam_enrollments (id, exam_id, student_id, status) VALUES
    ('27000000-0000-0000-0000-000000000020', '24000000-0000-0000-0000-000000000020', 'b0000000-0000-0000-0000-000000000001', 'registered'),
    ('27000000-0000-0000-0000-000000000021', '24000000-0000-0000-0000-000000000021', 'b0000000-0000-0000-0000-000000000001', 'registered'),
    ('27000000-0000-0000-0000-000000000022', '24000000-0000-0000-0000-000000000022', 'b0000000-0000-0000-0000-000000000001', 'registered'),
    ('27000000-0000-0000-0000-000000000023', '24000000-0000-0000-0000-000000000023', 'b0000000-0000-0000-0000-000000000001', 'registered')
ON CONFLICT (exam_id, student_id) DO NOTHING;

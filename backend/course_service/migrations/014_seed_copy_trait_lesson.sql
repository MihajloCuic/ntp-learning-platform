-- ═══════════════════════════════════════════════════════════════════
-- Lekcija: Zasto je i32 Copy, a String nije
-- Dodaje se u Rust Programiranje kurs (d0000000-0000-0000-0000-000000000001)
-- ═══════════════════════════════════════════════════════════════════

-- ──────────────────── Nova lekcija ────────────────────
INSERT INTO lessons (id, course_id, title, description, order_index, deadline)
VALUES (
    'e0000000-0000-0000-0000-000000000004',
    'd0000000-0000-0000-0000-000000000001',
    'Copy Trait: Zasto je i32 Copy, a String nije',
    'Razlika izmedju tipova na steku i hipu. Copy vs Move semantika. Koje tipove mozes kopirati implicitno, a koje moras klonirati.',
    4,
    CURRENT_DATE + INTERVAL '28 days'
) ON CONFLICT (id) DO NOTHING;

-- ──────────────────── Materijal (YouTube video) ────────────────────
INSERT INTO materials (id, lesson_id, title, material_type, url)
VALUES (
    'f0000000-0000-0000-0000-000000000004',
    'e0000000-0000-0000-0000-000000000004',
    'Rust Copy i Clone Trait (video)',
    'youtube_video',
    'https://www.youtube.com/watch?v=Vwya7NPuTpM'
) ON CONFLICT (id) DO NOTHING;

-- ──────────────────── Kviz ────────────────────
INSERT INTO quizzes (id, lesson_id)
VALUES (
    '10000000-0000-0000-0000-000000000003',
    'e0000000-0000-0000-0000-000000000004'
) ON CONFLICT (lesson_id) DO NOTHING;

-- Pitanja
INSERT INTO quiz_questions (id, quiz_id, text, order_index)
VALUES
    ('11000000-0000-0000-0000-000000000005', '10000000-0000-0000-0000-000000000003',
     'Zasto i32 implementira Copy trait, a String ne?', 1),
    ('11000000-0000-0000-0000-000000000006', '10000000-0000-0000-0000-000000000003',
     'Sta se desava kada dodelite i32 vrednost novoj promenljivoj?', 2),
    ('11000000-0000-0000-0000-000000000007', '10000000-0000-0000-0000-000000000003',
     'Koji od navedenih tipova implementira Copy trait?', 3)
ON CONFLICT (id) DO NOTHING;

-- Odgovori za pitanje 1 (Zasto i32 Copy, a String nije)
INSERT INTO quiz_answers (id, question_id, text, is_correct)
VALUES
    ('12000000-0000-0000-0000-000000000009',  '11000000-0000-0000-0000-000000000005',
     'i32 ima poznatu fiksnu velicinu i cuva se na steku, String je dinamican i cuva se na hipu', TRUE),
    ('12000000-0000-0000-0000-000000000010', '11000000-0000-0000-0000-000000000005',
     'i32 je primitivni tip, a String je objekat', FALSE),
    ('12000000-0000-0000-0000-000000000011', '11000000-0000-0000-0000-000000000005',
     'String je previse spor za kopiranje', FALSE),
    ('12000000-0000-0000-0000-000000000012', '11000000-0000-0000-0000-000000000005',
     'i32 implementira Display trait, a String ne', FALSE)
ON CONFLICT (id) DO NOTHING;

-- Odgovori za pitanje 2 (sta se desava sa i32 dodelom)
INSERT INTO quiz_answers (id, question_id, text, is_correct)
VALUES
    ('12000000-0000-0000-0000-000000000013', '11000000-0000-0000-0000-000000000006',
     'Vrednost se kopira i obe promenljive su validne', TRUE),
    ('12000000-0000-0000-0000-000000000014', '11000000-0000-0000-0000-000000000006',
     'Vlasnistvo se premesta i originalna promenljiva postaje nevalidna', FALSE),
    ('12000000-0000-0000-0000-000000000015', '11000000-0000-0000-0000-000000000006',
     'Kompajler prijavljuje gresku', FALSE),
    ('12000000-0000-0000-0000-000000000016', '11000000-0000-0000-0000-000000000006',
     'Originalna promenljiva se brise iz memorije', FALSE)
ON CONFLICT (id) DO NOTHING;

-- Odgovori za pitanje 3 (koji tip je Copy)
INSERT INTO quiz_answers (id, question_id, text, is_correct)
VALUES
    ('12000000-0000-0000-0000-000000000017', '11000000-0000-0000-0000-000000000007',
     'f64', TRUE),
    ('12000000-0000-0000-0000-000000000018', '11000000-0000-0000-0000-000000000007',
     'String', FALSE),
    ('12000000-0000-0000-0000-000000000019', '11000000-0000-0000-0000-000000000007',
     'Vec<i32>', FALSE),
    ('12000000-0000-0000-0000-000000000020', '11000000-0000-0000-0000-000000000007',
     'HashMap<String, i32>', FALSE)
ON CONFLICT (id) DO NOTHING;

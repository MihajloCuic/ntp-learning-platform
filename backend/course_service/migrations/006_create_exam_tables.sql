-- ──────────────────── Enums ────────────────────
CREATE TYPE exam_status AS ENUM ('draft', 'published', 'in_progress', 'grading_pending', 'completed');
CREATE TYPE exam_enrollment_status AS ENUM ('registered', 'started', 'submitted', 'expired', 'cancelled');

-- ──────────────────── Quizzes (mini tests per lesson) ────────────────────
CREATE TABLE IF NOT EXISTS quizzes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    lesson_id UUID NOT NULL UNIQUE REFERENCES lessons(id) ON DELETE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS quiz_questions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    quiz_id UUID NOT NULL REFERENCES quizzes(id) ON DELETE CASCADE,
    text TEXT NOT NULL,
    order_index INTEGER NOT NULL,
    UNIQUE(quiz_id, order_index)
);

CREATE INDEX idx_quiz_questions_quiz ON quiz_questions(quiz_id);

CREATE TABLE IF NOT EXISTS quiz_answers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    question_id UUID NOT NULL REFERENCES quiz_questions(id) ON DELETE CASCADE,
    text TEXT NOT NULL,
    is_correct BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE INDEX idx_quiz_answers_question ON quiz_answers(question_id);

CREATE TABLE IF NOT EXISTS quiz_submissions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    quiz_id UUID NOT NULL REFERENCES quizzes(id) ON DELETE CASCADE,
    student_id UUID NOT NULL REFERENCES users(id),
    score INTEGER NOT NULL,
    max_score INTEGER NOT NULL,
    submitted_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(quiz_id, student_id)
);

CREATE INDEX idx_quiz_submissions_quiz ON quiz_submissions(quiz_id);
CREATE INDEX idx_quiz_submissions_student ON quiz_submissions(student_id);

-- ──────────────────── Exams (standalone) ────────────────────
CREATE TABLE IF NOT EXISTS exams (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(255) NOT NULL,
    course_type_id UUID NOT NULL REFERENCES course_types(id),
    level course_level NOT NULL,
    professor_id UUID NOT NULL REFERENCES users(id),
    scheduled_at TIMESTAMPTZ NOT NULL,
    duration_minutes INTEGER NOT NULL CHECK (duration_minutes > 0),
    max_students INTEGER NOT NULL CHECK (max_students > 0),
    status exam_status NOT NULL DEFAULT 'draft',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_exams_professor ON exams(professor_id);
CREATE INDEX idx_exams_course_type ON exams(course_type_id);
CREATE INDEX idx_exams_status ON exams(status);
CREATE INDEX idx_exams_scheduled_at ON exams(scheduled_at);

CREATE TABLE IF NOT EXISTS exam_questions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_id UUID NOT NULL REFERENCES exams(id) ON DELETE CASCADE,
    text TEXT NOT NULL,
    order_index INTEGER NOT NULL,
    UNIQUE(exam_id, order_index)
);

CREATE INDEX idx_exam_questions_exam ON exam_questions(exam_id);

CREATE TABLE IF NOT EXISTS exam_answers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    question_id UUID NOT NULL REFERENCES exam_questions(id) ON DELETE CASCADE,
    text TEXT NOT NULL,
    is_correct BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE INDEX idx_exam_answers_question ON exam_answers(question_id);

CREATE TABLE IF NOT EXISTS exam_enrollments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_id UUID NOT NULL REFERENCES exams(id) ON DELETE CASCADE,
    student_id UUID NOT NULL REFERENCES users(id),
    status exam_enrollment_status NOT NULL DEFAULT 'registered',
    started_at TIMESTAMPTZ,
    submitted_at TIMESTAMPTZ,
    score INTEGER,
    max_score INTEGER,
    enrolled_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(exam_id, student_id)
);

CREATE INDEX idx_exam_enrollments_exam ON exam_enrollments(exam_id);
CREATE INDEX idx_exam_enrollments_student ON exam_enrollments(student_id);
CREATE INDEX idx_exam_enrollments_status ON exam_enrollments(status);

-- ──────────────────── Student exam answer tracking ────────────────────
CREATE TABLE IF NOT EXISTS exam_student_answers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    enrollment_id UUID NOT NULL REFERENCES exam_enrollments(id) ON DELETE CASCADE,
    question_id UUID NOT NULL REFERENCES exam_questions(id) ON DELETE CASCADE,
    answer_id UUID NOT NULL REFERENCES exam_answers(id) ON DELETE CASCADE,
    UNIQUE(enrollment_id, question_id)
);

CREATE INDEX idx_exam_student_answers_enrollment ON exam_student_answers(enrollment_id);

CREATE TABLE IF NOT EXISTS quiz_student_answers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    submission_id UUID NOT NULL REFERENCES quiz_submissions(id) ON DELETE CASCADE,
    question_id UUID NOT NULL REFERENCES quiz_questions(id) ON DELETE CASCADE,
    answer_id UUID NOT NULL REFERENCES quiz_answers(id) ON DELETE CASCADE,
    UNIQUE(submission_id, question_id)
);

CREATE INDEX idx_quiz_student_answers_submission ON quiz_student_answers(submission_id);

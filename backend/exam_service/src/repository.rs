use shared::models::{
    CourseTypeCount, CourseTypeStudentCount, Exam, ExamAnswer, ExamEnrollment,
    ExamEnrollmentWithStudent, ExamFilter, ExamQuestion, ExamStatus, ExamWithDetails,
    ProfessorExamPassRate, Quiz, QuizAnswer, QuizQuestion, QuizSubmission, StudentCompletedCourse,
    User,
};
use sqlx::PgPool;
use uuid::Uuid;

// ═══════════════════════════════════════════════════════════════
//  Quiz
// ═══════════════════════════════════════════════════════════════

pub async fn find_quiz_by_lesson(pool: &PgPool, lesson_id: Uuid) -> Result<Option<Quiz>, sqlx::Error> {
    sqlx::query_as::<_, Quiz>("SELECT * FROM quizzes WHERE lesson_id = $1")
        .bind(lesson_id)
        .fetch_optional(pool)
        .await
}

pub async fn create_quiz(pool: &PgPool, lesson_id: Uuid) -> Result<Quiz, sqlx::Error> {
    sqlx::query_as::<_, Quiz>(
        "INSERT INTO quizzes (lesson_id) VALUES ($1) RETURNING *",
    )
    .bind(lesson_id)
    .fetch_one(pool)
    .await
}

pub async fn delete_quiz(pool: &PgPool, quiz_id: Uuid) -> Result<bool, sqlx::Error> {
    let result = sqlx::query("DELETE FROM quizzes WHERE id = $1")
        .bind(quiz_id)
        .execute(pool)
        .await?;
    Ok(result.rows_affected() > 0)
}

// ═══════════════════════════════════════════════════════════════
//  Quiz Questions & Answers
// ═══════════════════════════════════════════════════════════════

pub async fn find_quiz_questions(pool: &PgPool, quiz_id: Uuid) -> Result<Vec<QuizQuestion>, sqlx::Error> {
    sqlx::query_as::<_, QuizQuestion>(
        "SELECT * FROM quiz_questions WHERE quiz_id = $1 ORDER BY order_index",
    )
    .bind(quiz_id)
    .fetch_all(pool)
    .await
}

pub async fn find_quiz_answers(pool: &PgPool, question_id: Uuid) -> Result<Vec<QuizAnswer>, sqlx::Error> {
    sqlx::query_as::<_, QuizAnswer>(
        "SELECT * FROM quiz_answers WHERE question_id = $1",
    )
    .bind(question_id)
    .fetch_all(pool)
    .await
}

pub async fn find_quiz_answers_for_quiz(pool: &PgPool, quiz_id: Uuid) -> Result<Vec<QuizAnswer>, sqlx::Error> {
    sqlx::query_as::<_, QuizAnswer>(
        "SELECT qa.* FROM quiz_answers qa
         JOIN quiz_questions qq ON qa.question_id = qq.id
         WHERE qq.quiz_id = $1",
    )
    .bind(quiz_id)
    .fetch_all(pool)
    .await
}

pub async fn create_quiz_question(
    pool: &PgPool,
    quiz_id: Uuid,
    text: &str,
    order_index: i32,
) -> Result<QuizQuestion, sqlx::Error> {
    sqlx::query_as::<_, QuizQuestion>(
        "INSERT INTO quiz_questions (quiz_id, text, order_index) VALUES ($1, $2, $3) RETURNING *",
    )
    .bind(quiz_id)
    .bind(text)
    .bind(order_index)
    .fetch_one(pool)
    .await
}

pub async fn create_quiz_answer(
    pool: &PgPool,
    question_id: Uuid,
    text: &str,
    is_correct: bool,
) -> Result<QuizAnswer, sqlx::Error> {
    sqlx::query_as::<_, QuizAnswer>(
        "INSERT INTO quiz_answers (question_id, text, is_correct) VALUES ($1, $2, $3) RETURNING *",
    )
    .bind(question_id)
    .bind(text)
    .bind(is_correct)
    .fetch_one(pool)
    .await
}

pub async fn delete_quiz_question(pool: &PgPool, question_id: Uuid) -> Result<bool, sqlx::Error> {
    let result = sqlx::query("DELETE FROM quiz_questions WHERE id = $1")
        .bind(question_id)
        .execute(pool)
        .await?;
    Ok(result.rows_affected() > 0)
}

pub async fn count_quiz_questions(pool: &PgPool, quiz_id: Uuid) -> Result<i64, sqlx::Error> {
    let row: (i64,) = sqlx::query_as("SELECT COUNT(*) FROM quiz_questions WHERE quiz_id = $1")
        .bind(quiz_id)
        .fetch_one(pool)
        .await?;
    Ok(row.0)
}

// ═══════════════════════════════════════════════════════════════
//  Quiz Submissions
// ═══════════════════════════════════════════════════════════════

pub async fn find_quiz_submission(
    pool: &PgPool,
    quiz_id: Uuid,
    student_id: Uuid,
) -> Result<Option<QuizSubmission>, sqlx::Error> {
    sqlx::query_as::<_, QuizSubmission>(
        "SELECT * FROM quiz_submissions WHERE quiz_id = $1 AND student_id = $2",
    )
    .bind(quiz_id)
    .bind(student_id)
    .fetch_optional(pool)
    .await
}

pub async fn create_quiz_submission(
    pool: &PgPool,
    quiz_id: Uuid,
    student_id: Uuid,
    score: i32,
    max_score: i32,
) -> Result<QuizSubmission, sqlx::Error> {
    sqlx::query_as::<_, QuizSubmission>(
        "INSERT INTO quiz_submissions (quiz_id, student_id, score, max_score)
         VALUES ($1, $2, $3, $4) RETURNING *",
    )
    .bind(quiz_id)
    .bind(student_id)
    .bind(score)
    .bind(max_score)
    .fetch_one(pool)
    .await
}

pub async fn save_quiz_student_answer(
    pool: &PgPool,
    submission_id: Uuid,
    question_id: Uuid,
    answer_id: Uuid,
) -> Result<(), sqlx::Error> {
    sqlx::query(
        "INSERT INTO quiz_student_answers (submission_id, question_id, answer_id)
         VALUES ($1, $2, $3)",
    )
    .bind(submission_id)
    .bind(question_id)
    .bind(answer_id)
    .execute(pool)
    .await?;
    Ok(())
}

// ═══════════════════════════════════════════════════════════════
//  Exams
// ═══════════════════════════════════════════════════════════════

const EXAM_WITH_DETAILS_QUERY: &str = r#"
    SELECT
        e.id, e.name, e.course_type_id, e.level, e.professor_id,
        e.scheduled_at, e.duration_minutes, e.max_students, e.status,
        e.created_at, e.updated_at,
        ct.name AS course_type_name,
        u.first_name AS professor_first_name,
        u.last_name AS professor_last_name,
        (SELECT COUNT(*) FROM exam_enrollments ee
         WHERE ee.exam_id = e.id AND ee.status != 'cancelled') AS enrolled_count
    FROM exams e
    JOIN course_types ct ON e.course_type_id = ct.id
    JOIN users u ON e.professor_id = u.id
"#;

pub async fn find_exams(pool: &PgPool, filter: &ExamFilter) -> Result<Vec<ExamWithDetails>, sqlx::Error> {
    let query = format!(
        r#"{}
        WHERE ($1::uuid IS NULL OR e.course_type_id = $1)
          AND ($2::course_level IS NULL OR e.level = $2)
          AND ($3::exam_status IS NULL OR e.status = $3)
          AND ($4::text IS NULL OR e.name ILIKE '%' || $4 || '%')
        ORDER BY e.scheduled_at DESC"#,
        EXAM_WITH_DETAILS_QUERY
    );

    sqlx::query_as::<_, ExamWithDetails>(&query)
        .bind(&filter.course_type_id)
        .bind(&filter.level)
        .bind(&filter.status)
        .bind(&filter.search)
        .fetch_all(pool)
        .await
}

pub async fn find_exam_by_id(pool: &PgPool, id: Uuid) -> Result<Option<ExamWithDetails>, sqlx::Error> {
    let query = format!("{} WHERE e.id = $1", EXAM_WITH_DETAILS_QUERY);
    sqlx::query_as::<_, ExamWithDetails>(&query)
        .bind(id)
        .fetch_optional(pool)
        .await
}

pub async fn find_exam_raw(pool: &PgPool, id: Uuid) -> Result<Option<Exam>, sqlx::Error> {
    sqlx::query_as::<_, Exam>("SELECT * FROM exams WHERE id = $1")
        .bind(id)
        .fetch_optional(pool)
        .await
}

pub async fn find_exams_by_professor(pool: &PgPool, professor_id: Uuid) -> Result<Vec<ExamWithDetails>, sqlx::Error> {
    let query = format!("{} WHERE e.professor_id = $1 ORDER BY e.scheduled_at DESC", EXAM_WITH_DETAILS_QUERY);
    sqlx::query_as::<_, ExamWithDetails>(&query)
        .bind(professor_id)
        .fetch_all(pool)
        .await
}

pub async fn create_exam(
    pool: &PgPool,
    dto: &shared::models::CreateExamDto,
    professor_id: Uuid,
) -> Result<Exam, sqlx::Error> {
    sqlx::query_as::<_, Exam>(
        "INSERT INTO exams (name, course_type_id, level, professor_id, scheduled_at, duration_minutes, max_students)
         VALUES ($1, $2, $3, $4, $5, $6, $7)
         RETURNING *",
    )
    .bind(&dto.name)
    .bind(&dto.course_type_id)
    .bind(&dto.level)
    .bind(professor_id)
    .bind(&dto.scheduled_at)
    .bind(dto.duration_minutes)
    .bind(dto.max_students)
    .fetch_one(pool)
    .await
}

pub async fn update_exam(
    pool: &PgPool,
    id: Uuid,
    dto: &shared::models::UpdateExamDto,
) -> Result<Option<Exam>, sqlx::Error> {
    sqlx::query_as::<_, Exam>(
        "UPDATE exams SET
            name = COALESCE($2, name),
            course_type_id = COALESCE($3, course_type_id),
            level = COALESCE($4, level),
            scheduled_at = COALESCE($5, scheduled_at),
            duration_minutes = COALESCE($6, duration_minutes),
            max_students = COALESCE($7, max_students),
            updated_at = NOW()
         WHERE id = $1
         RETURNING *",
    )
    .bind(id)
    .bind(&dto.name)
    .bind(&dto.course_type_id)
    .bind(&dto.level)
    .bind(&dto.scheduled_at)
    .bind(dto.duration_minutes)
    .bind(dto.max_students)
    .fetch_optional(pool)
    .await
}

pub async fn update_exam_status(
    pool: &PgPool,
    id: Uuid,
    status: &ExamStatus,
) -> Result<Option<Exam>, sqlx::Error> {
    sqlx::query_as::<_, Exam>(
        "UPDATE exams SET status = $2, updated_at = NOW() WHERE id = $1 RETURNING *",
    )
    .bind(id)
    .bind(status)
    .fetch_optional(pool)
    .await
}

pub async fn delete_exam(pool: &PgPool, id: Uuid) -> Result<bool, sqlx::Error> {
    let result = sqlx::query("DELETE FROM exams WHERE id = $1")
        .bind(id)
        .execute(pool)
        .await?;
    Ok(result.rows_affected() > 0)
}

// ═══════════════════════════════════════════════════════════════
//  Exam Questions & Answers
// ═══════════════════════════════════════════════════════════════

pub async fn find_exam_questions(pool: &PgPool, exam_id: Uuid) -> Result<Vec<ExamQuestion>, sqlx::Error> {
    sqlx::query_as::<_, ExamQuestion>(
        "SELECT * FROM exam_questions WHERE exam_id = $1 ORDER BY order_index",
    )
    .bind(exam_id)
    .fetch_all(pool)
    .await
}

pub async fn find_exam_answers(pool: &PgPool, question_id: Uuid) -> Result<Vec<ExamAnswer>, sqlx::Error> {
    sqlx::query_as::<_, ExamAnswer>(
        "SELECT * FROM exam_answers WHERE question_id = $1",
    )
    .bind(question_id)
    .fetch_all(pool)
    .await
}

pub async fn find_exam_answers_for_exam(pool: &PgPool, exam_id: Uuid) -> Result<Vec<ExamAnswer>, sqlx::Error> {
    sqlx::query_as::<_, ExamAnswer>(
        "SELECT ea.* FROM exam_answers ea
         JOIN exam_questions eq ON ea.question_id = eq.id
         WHERE eq.exam_id = $1",
    )
    .bind(exam_id)
    .fetch_all(pool)
    .await
}

pub async fn create_exam_question(
    pool: &PgPool,
    exam_id: Uuid,
    text: &str,
    order_index: i32,
) -> Result<ExamQuestion, sqlx::Error> {
    sqlx::query_as::<_, ExamQuestion>(
        "INSERT INTO exam_questions (exam_id, text, order_index) VALUES ($1, $2, $3) RETURNING *",
    )
    .bind(exam_id)
    .bind(text)
    .bind(order_index)
    .fetch_one(pool)
    .await
}

pub async fn create_exam_answer(
    pool: &PgPool,
    question_id: Uuid,
    text: &str,
    is_correct: bool,
) -> Result<ExamAnswer, sqlx::Error> {
    sqlx::query_as::<_, ExamAnswer>(
        "INSERT INTO exam_answers (question_id, text, is_correct) VALUES ($1, $2, $3) RETURNING *",
    )
    .bind(question_id)
    .bind(text)
    .bind(is_correct)
    .fetch_one(pool)
    .await
}

pub async fn delete_exam_question(pool: &PgPool, question_id: Uuid) -> Result<bool, sqlx::Error> {
    let result = sqlx::query("DELETE FROM exam_questions WHERE id = $1")
        .bind(question_id)
        .execute(pool)
        .await?;
    Ok(result.rows_affected() > 0)
}

pub async fn count_exam_questions(pool: &PgPool, exam_id: Uuid) -> Result<i64, sqlx::Error> {
    let row: (i64,) = sqlx::query_as("SELECT COUNT(*) FROM exam_questions WHERE exam_id = $1")
        .bind(exam_id)
        .fetch_one(pool)
        .await?;
    Ok(row.0)
}

// ═══════════════════════════════════════════════════════════════
//  Exam Enrollments
// ═══════════════════════════════════════════════════════════════

pub async fn find_exam_enrollment(
    pool: &PgPool,
    exam_id: Uuid,
    student_id: Uuid,
) -> Result<Option<ExamEnrollment>, sqlx::Error> {
    sqlx::query_as::<_, ExamEnrollment>(
        "SELECT * FROM exam_enrollments WHERE exam_id = $1 AND student_id = $2 AND status != 'cancelled'",
    )
    .bind(exam_id)
    .bind(student_id)
    .fetch_optional(pool)
    .await
}

pub async fn find_exam_enrollments_by_exam(
    pool: &PgPool,
    exam_id: Uuid,
) -> Result<Vec<ExamEnrollmentWithStudent>, sqlx::Error> {
    sqlx::query_as::<_, ExamEnrollmentWithStudent>(
        "SELECT ee.id, ee.exam_id, ee.student_id, ee.status, ee.started_at, ee.submitted_at,
                ee.score, ee.max_score, ee.enrolled_at,
                u.email AS student_email,
                u.first_name AS student_first_name,
                u.last_name AS student_last_name
         FROM exam_enrollments ee
         JOIN users u ON ee.student_id = u.id
         WHERE ee.exam_id = $1
         ORDER BY ee.enrolled_at",
    )
    .bind(exam_id)
    .fetch_all(pool)
    .await
}

pub async fn find_exam_enrollments_by_student(
    pool: &PgPool,
    student_id: Uuid,
) -> Result<Vec<ExamEnrollment>, sqlx::Error> {
    sqlx::query_as::<_, ExamEnrollment>(
        "SELECT * FROM exam_enrollments WHERE student_id = $1 ORDER BY enrolled_at DESC",
    )
    .bind(student_id)
    .fetch_all(pool)
    .await
}

pub async fn create_exam_enrollment(
    pool: &PgPool,
    exam_id: Uuid,
    student_id: Uuid,
) -> Result<ExamEnrollment, sqlx::Error> {
    sqlx::query_as::<_, ExamEnrollment>(
        "INSERT INTO exam_enrollments (exam_id, student_id)
         VALUES ($1, $2)
         ON CONFLICT (exam_id, student_id) DO UPDATE
             SET status      = 'registered',
                 enrolled_at = NOW(),
                 started_at  = NULL,
                 submitted_at = NULL,
                 score       = NULL,
                 max_score   = NULL
         RETURNING *",
    )
    .bind(exam_id)
    .bind(student_id)
    .fetch_one(pool)
    .await
}

pub async fn start_exam_enrollment(
    pool: &PgPool,
    enrollment_id: Uuid,
) -> Result<Option<ExamEnrollment>, sqlx::Error> {
    sqlx::query_as::<_, ExamEnrollment>(
        "UPDATE exam_enrollments SET status = 'started', started_at = NOW()
         WHERE id = $1 RETURNING *",
    )
    .bind(enrollment_id)
    .fetch_optional(pool)
    .await
}

pub async fn submit_exam_enrollment(
    pool: &PgPool,
    enrollment_id: Uuid,
    score: i32,
    max_score: i32,
) -> Result<Option<ExamEnrollment>, sqlx::Error> {
    sqlx::query_as::<_, ExamEnrollment>(
        "UPDATE exam_enrollments SET status = 'submitted', submitted_at = NOW(), score = $2, max_score = $3
         WHERE id = $1 RETURNING *",
    )
    .bind(enrollment_id)
    .bind(score)
    .bind(max_score)
    .fetch_optional(pool)
    .await
}

pub async fn cancel_exam_enrollment(
    pool: &PgPool,
    exam_id: Uuid,
    student_id: Uuid,
) -> Result<bool, sqlx::Error> {
    let result = sqlx::query(
        "UPDATE exam_enrollments SET status = 'cancelled'
         WHERE exam_id = $1 AND student_id = $2 AND status = 'registered'",
    )
    .bind(exam_id)
    .bind(student_id)
    .execute(pool)
    .await?;
    Ok(result.rows_affected() > 0)
}

pub async fn count_active_exam_enrollments(pool: &PgPool, exam_id: Uuid) -> Result<i64, sqlx::Error> {
    let row: (i64,) = sqlx::query_as(
        "SELECT COUNT(*) FROM exam_enrollments WHERE exam_id = $1 AND status != 'cancelled'",
    )
    .bind(exam_id)
    .fetch_one(pool)
    .await?;
    Ok(row.0)
}

pub async fn save_exam_student_answer(
    pool: &PgPool,
    enrollment_id: Uuid,
    question_id: Uuid,
    answer_id: Uuid,
) -> Result<(), sqlx::Error> {
    sqlx::query(
        "INSERT INTO exam_student_answers (enrollment_id, question_id, answer_id)
         VALUES ($1, $2, $3)",
    )
    .bind(enrollment_id)
    .bind(question_id)
    .bind(answer_id)
    .execute(pool)
    .await?;
    Ok(())
}

// ═══════════════════════════════════════════════════════════════
//  Eligibility: student completed courses
// ═══════════════════════════════════════════════════════════════

pub async fn find_student_completed_courses(
    pool: &PgPool,
    student_id: Uuid,
) -> Result<Vec<StudentCompletedCourse>, sqlx::Error> {
    sqlx::query_as::<_, StudentCompletedCourse>(
        "SELECT c.id AS course_id, c.name AS course_name, c.course_type_id, c.level
         FROM courses c
         JOIN course_enrollments ce ON ce.course_id = c.id
         WHERE ce.student_id = $1
           AND ce.status = 'accepted'
           AND c.status = 'completed'",
    )
    .bind(student_id)
    .fetch_all(pool)
    .await
}

// ═══════════════════════════════════════════════════════════════
//  Background task: find exams to close
// ═══════════════════════════════════════════════════════════════

pub async fn find_exams_to_close(pool: &PgPool) -> Result<Vec<Exam>, sqlx::Error> {
    // Exams whose scheduled_at + 10min start window + duration have passed
    sqlx::query_as::<_, Exam>(
        "SELECT * FROM exams
         WHERE status IN ('published', 'in_progress')
           AND (scheduled_at + (duration_minutes + 10) * INTERVAL '1 minute') < NOW()",
    )
    .fetch_all(pool)
    .await
}

pub async fn find_active_enrollments_for_exam(
    pool: &PgPool,
    exam_id: Uuid,
) -> Result<Vec<ExamEnrollment>, sqlx::Error> {
    sqlx::query_as::<_, ExamEnrollment>(
        "SELECT * FROM exam_enrollments WHERE exam_id = $1 AND status IN ('registered', 'started')",
    )
    .bind(exam_id)
    .fetch_all(pool)
    .await
}

pub async fn expire_enrollment(
    pool: &PgPool,
    enrollment_id: Uuid,
    score: i32,
    max_score: i32,
) -> Result<(), sqlx::Error> {
    sqlx::query(
        "UPDATE exam_enrollments SET status = 'expired', score = $2, max_score = $3, submitted_at = NOW()
         WHERE id = $1",
    )
    .bind(enrollment_id)
    .bind(score)
    .bind(max_score)
    .execute(pool)
    .await?;
    Ok(())
}

/// Get sorted results for director review
pub async fn find_exam_results_sorted(
    pool: &PgPool,
    exam_id: Uuid,
) -> Result<Vec<ExamEnrollmentWithStudent>, sqlx::Error> {
    sqlx::query_as::<_, ExamEnrollmentWithStudent>(
        "SELECT ee.id, ee.exam_id, ee.student_id, ee.status, ee.started_at, ee.submitted_at,
                ee.score, ee.max_score, ee.enrolled_at,
                u.email AS student_email,
                u.first_name AS student_first_name,
                u.last_name AS student_last_name
         FROM exam_enrollments ee
         JOIN users u ON ee.student_id = u.id
         WHERE ee.exam_id = $1 AND ee.status IN ('submitted', 'expired')
         ORDER BY ee.score DESC NULLS LAST",
    )
    .bind(exam_id)
    .fetch_all(pool)
    .await
}

// ═══════════════════════════════════════════════════════════════
//  Lesson lookup (needed for quiz ownership checks)
// ═══════════════════════════════════════════════════════════════

#[derive(Debug, sqlx::FromRow)]
pub struct LessonProfessor {
    pub professor_id: Uuid,
}

pub async fn find_lesson_with_professor(
    pool: &PgPool,
    lesson_id: Uuid,
) -> Result<Option<LessonProfessor>, sqlx::Error> {
    sqlx::query_as::<_, LessonProfessor>(
        "SELECT c.professor_id
         FROM lessons l
         JOIN courses c ON l.course_id = c.id
         WHERE l.id = $1",
    )
    .bind(lesson_id)
    .fetch_optional(pool)
    .await
}

#[derive(Debug, sqlx::FromRow)]
pub struct LessonDeadline {
    pub deadline: chrono::NaiveDate,
}

pub async fn find_lesson_deadline(pool: &PgPool, lesson_id: Uuid) -> Result<Option<LessonDeadline>, sqlx::Error> {
    sqlx::query_as::<_, LessonDeadline>(
        "SELECT deadline FROM lessons WHERE id = $1",
    )
    .bind(lesson_id)
    .fetch_optional(pool)
    .await
}

pub async fn find_director_ids(pool: &PgPool) -> Result<Vec<Uuid>, sqlx::Error> {
    let rows: Vec<(Uuid,)> = sqlx::query_as(
        "SELECT id FROM users WHERE role = 'director'",
    )
    .fetch_all(pool)
    .await?;
    Ok(rows.into_iter().map(|r| r.0).collect())
}

pub async fn find_professors(pool: &PgPool) -> Result<Vec<User>, sqlx::Error> {
    sqlx::query_as::<_, User>(
        "SELECT * FROM users WHERE role = 'professor'"
    )
    .fetch_all(pool)
    .await
}

pub async fn find_course_type_name(pool: &PgPool, id: Uuid) -> Result<Option<String>, sqlx::Error> {
    let row: Option<(String,)> = sqlx::query_as(
        "SELECT name FROM course_types WHERE id = $1"
    )
    .bind(id)
    .fetch_optional(pool)
    .await?;
    Ok(row.map(|(name,)| name))
}

pub async fn count_professor_active_exams(pool: &PgPool, professor_id: Uuid) -> Result<i64, sqlx::Error> {
    let row: (i64,) = sqlx::query_as(
        "SELECT COUNT(*) FROM exams WHERE professor_id = $1 AND status NOT IN ('completed', 'grading_pending')"
    )
    .bind(professor_id)
    .fetch_one(pool)
    .await?;
    Ok(row.0)
}

/// Check if student is enrolled (accepted) in the course that owns this lesson
pub async fn is_student_enrolled_in_lesson_course(
    pool: &PgPool,
    lesson_id: Uuid,
    student_id: Uuid,
) -> Result<bool, sqlx::Error> {
    let row: (bool,) = sqlx::query_as(
        "SELECT EXISTS(
            SELECT 1 FROM course_enrollments ce
            JOIN lessons l ON l.course_id = ce.course_id
            WHERE l.id = $1 AND ce.student_id = $2 AND ce.status = 'accepted'
        )",
    )
    .bind(lesson_id)
    .bind(student_id)
    .fetch_one(pool)
    .await?;
    Ok(row.0)
}

// ═══════════════════════════════════════════════════════════════
//  Reports
// ═══════════════════════════════════════════════════════════════

pub async fn report_exam_course_type_counts(
    pool: &PgPool,
) -> Result<Vec<CourseTypeCount>, sqlx::Error> {
    sqlx::query_as::<_, CourseTypeCount>(
        r#"
        SELECT ct.id AS course_type_id, ct.name,
               COUNT(e.id)::bigint AS count
        FROM course_types ct
        LEFT JOIN exams e ON e.course_type_id = ct.id
        GROUP BY ct.id, ct.name
        ORDER BY ct.name
        "#,
    )
    .fetch_all(pool)
    .await
}

pub async fn report_exam_course_type_passes(
    pool: &PgPool,
) -> Result<Vec<CourseTypeStudentCount>, sqlx::Error> {
    sqlx::query_as::<_, CourseTypeStudentCount>(
        r#"
        SELECT ct.id AS course_type_id, ct.name,
               COUNT(DISTINCT ee.student_id)::bigint AS student_count
        FROM course_types ct
        LEFT JOIN exams e ON e.course_type_id = ct.id
        LEFT JOIN exam_enrollments ee
               ON ee.exam_id = e.id
              AND ee.status = 'submitted'
              AND ee.max_score IS NOT NULL
              AND ee.max_score > 0
              AND ee.score IS NOT NULL
              AND (ee.score::float8 / ee.max_score::float8) >= 0.6
        GROUP BY ct.id, ct.name
        ORDER BY ct.name
        "#,
    )
    .fetch_all(pool)
    .await
}

pub async fn report_professor_exam_pass_rates(
    pool: &PgPool,
) -> Result<Vec<ProfessorExamPassRate>, sqlx::Error> {
    sqlx::query_as::<_, ProfessorExamPassRate>(
        r#"
        SELECT u.id AS professor_id,
               AVG(
                   CASE WHEN ee.status = 'submitted'
                             AND ee.max_score IS NOT NULL
                             AND ee.max_score > 0
                             AND ee.score IS NOT NULL
                             AND (ee.score::float8 / ee.max_score::float8) >= 0.6
                        THEN 1.0
                        WHEN ee.id IS NOT NULL THEN 0.0
                        ELSE NULL
                   END
               )::float8 AS avg_pass_rate,
               COUNT(DISTINCT e.id)::bigint AS exam_count
        FROM users u
        LEFT JOIN exams e ON e.professor_id = u.id
        LEFT JOIN exam_enrollments ee ON ee.exam_id = e.id
        WHERE u.role = 'professor'
        GROUP BY u.id
        ORDER BY u.last_name, u.first_name
        "#,
    )
    .fetch_all(pool)
    .await
}

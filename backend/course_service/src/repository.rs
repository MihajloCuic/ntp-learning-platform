use shared::models::{
    Course, CourseEnrollment, CourseFilter, CourseType, CourseTypeCount, CourseTypeStudentCount,
    CourseWithDetails, CreateCourseDto, CreateLessonDto, DropoutByLevel, EnrollmentStatus,
    EnrollmentWithStudent, Lesson, Material, MaterialType, ProfessorCourseGrade, UpdateCourseDto,
    UpdateLessonDto,
};
use sqlx::PgPool;
use uuid::Uuid;

// ═══════════════════════════════════════════════════════════════
//  Course Types
// ═══════════════════════════════════════════════════════════════

pub async fn find_all_course_types(pool: &PgPool) -> Result<Vec<CourseType>, sqlx::Error> {
    sqlx::query_as::<_, CourseType>("SELECT * FROM course_types ORDER BY name")
        .fetch_all(pool)
        .await
}

pub async fn create_course_type(pool: &PgPool, name: &str) -> Result<CourseType, sqlx::Error> {
    sqlx::query_as::<_, CourseType>(
        "INSERT INTO course_types (name) VALUES ($1) RETURNING *",
    )
    .bind(name)
    .fetch_one(pool)
    .await
}

pub async fn delete_course_type(pool: &PgPool, id: Uuid) -> Result<bool, sqlx::Error> {
    let result = sqlx::query("DELETE FROM course_types WHERE id = $1")
        .bind(id)
        .execute(pool)
        .await?;
    Ok(result.rows_affected() > 0)
}

// ═══════════════════════════════════════════════════════════════
//  Courses
// ═══════════════════════════════════════════════════════════════

const COURSE_WITH_DETAILS_QUERY: &str = r#"
    SELECT
        c.id, c.name, c.description, c.course_type_id, c.level, c.professor_id,
        c.max_students, c.duration_weeks, c.start_date, c.status,
        c.created_at, c.updated_at, c.completed_at,
        ct.name AS course_type_name,
        u.first_name AS professor_first_name,
        u.last_name AS professor_last_name,
        (SELECT COUNT(*) FROM course_enrollments ce
         WHERE ce.course_id = c.id AND ce.status = 'accepted') AS enrolled_count
    FROM courses c
    JOIN course_types ct ON c.course_type_id = ct.id
    JOIN users u ON c.professor_id = u.id
"#;

pub async fn find_courses(
    pool: &PgPool,
    filter: &CourseFilter,
) -> Result<Vec<CourseWithDetails>, sqlx::Error> {
    let query = format!(
        r#"{}
        WHERE ($1::uuid IS NULL OR c.course_type_id = $1)
          AND ($2::course_status IS NULL OR c.status = $2)
          AND ($3::uuid IS NULL OR c.professor_id = $3)
          AND ($4::course_level IS NULL OR c.level = $4)
          AND ($5::text IS NULL OR c.name ILIKE '%' || $5 || '%')
        ORDER BY c.created_at DESC"#,
        COURSE_WITH_DETAILS_QUERY
    );

    sqlx::query_as::<_, CourseWithDetails>(&query)
        .bind(&filter.course_type_id)
        .bind(&filter.status)
        .bind(&filter.professor_id)
        .bind(&filter.level)
        .bind(&filter.search)
        .fetch_all(pool)
        .await
}

pub async fn find_course_by_id(
    pool: &PgPool,
    id: Uuid,
) -> Result<Option<CourseWithDetails>, sqlx::Error> {
    let query = format!("{} WHERE c.id = $1", COURSE_WITH_DETAILS_QUERY);

    sqlx::query_as::<_, CourseWithDetails>(&query)
        .bind(id)
        .fetch_optional(pool)
        .await
}

/// Returns the raw Course (without JOINs) for internal checks
pub async fn find_course_raw(pool: &PgPool, id: Uuid) -> Result<Option<Course>, sqlx::Error> {
    sqlx::query_as::<_, Course>("SELECT * FROM courses WHERE id = $1")
        .bind(id)
        .fetch_optional(pool)
        .await
}

pub async fn find_courses_by_professor(
    pool: &PgPool,
    professor_id: Uuid,
    status_filter: Option<&str>,
) -> Result<Vec<CourseWithDetails>, sqlx::Error> {
    let query = match status_filter {
        Some("active") => format!(
            "{} WHERE c.professor_id = $1 AND c.status IN ('enrollment_open', 'enrollment_closed', 'in_progress') ORDER BY c.start_date",
            COURSE_WITH_DETAILS_QUERY
        ),
        Some("completed") => format!(
            "{} WHERE c.professor_id = $1 AND c.status = 'completed' ORDER BY c.start_date DESC",
            COURSE_WITH_DETAILS_QUERY
        ),
        _ => format!(
            "{} WHERE c.professor_id = $1 ORDER BY c.created_at DESC",
            COURSE_WITH_DETAILS_QUERY
        ),
    };

    sqlx::query_as::<_, CourseWithDetails>(&query)
        .bind(professor_id)
        .fetch_all(pool)
        .await
}

pub async fn create_course(
    pool: &PgPool,
    dto: &CreateCourseDto,
    professor_id: Uuid,
) -> Result<Course, sqlx::Error> {
    sqlx::query_as::<_, Course>(
        "INSERT INTO courses (name, description, course_type_id, level, professor_id, max_students, duration_weeks, start_date)
         VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
         RETURNING *",
    )
    .bind(&dto.name)
    .bind(&dto.description)
    .bind(&dto.course_type_id)
    .bind(&dto.level)
    .bind(professor_id)
    .bind(dto.max_students)
    .bind(dto.duration_weeks)
    .bind(dto.start_date)
    .fetch_one(pool)
    .await
}

pub async fn update_course(
    pool: &PgPool,
    id: Uuid,
    dto: &UpdateCourseDto,
) -> Result<Option<Course>, sqlx::Error> {
    sqlx::query_as::<_, Course>(
        "UPDATE courses SET
            name = COALESCE($2, name),
            description = COALESCE($3, description),
            course_type_id = COALESCE($4, course_type_id),
            level = COALESCE($5, level),
            max_students = COALESCE($6, max_students),
            duration_weeks = COALESCE($7, duration_weeks),
            start_date = COALESCE($8, start_date),
            updated_at = NOW()
         WHERE id = $1
         RETURNING *",
    )
    .bind(id)
    .bind(&dto.name)
    .bind(&dto.description)
    .bind(&dto.course_type_id)
    .bind(&dto.level)
    .bind(dto.max_students)
    .bind(dto.duration_weeks)
    .bind(dto.start_date)
    .fetch_optional(pool)
    .await
}

pub async fn update_course_status(
    pool: &PgPool,
    id: Uuid,
    status: &shared::models::CourseStatus,
) -> Result<Option<Course>, sqlx::Error> {
    sqlx::query_as::<_, Course>(
        "UPDATE courses SET status = $2, updated_at = NOW(), \
         completed_at = CASE WHEN $2 = 'completed'::course_status THEN NOW() ELSE completed_at END \
         WHERE id = $1 RETURNING *",
    )
    .bind(id)
    .bind(status)
    .fetch_optional(pool)
    .await
}

pub async fn delete_course(pool: &PgPool, id: Uuid) -> Result<bool, sqlx::Error> {
    let result = sqlx::query("DELETE FROM courses WHERE id = $1")
        .bind(id)
        .execute(pool)
        .await?;
    Ok(result.rows_affected() > 0)
}

pub async fn count_active_courses_for_professor(
    pool: &PgPool,
    professor_id: Uuid,
) -> Result<i64, sqlx::Error> {
    let row: (i64,) = sqlx::query_as(
        "SELECT COUNT(*) FROM courses WHERE professor_id = $1 AND status NOT IN ('completed', 'draft')",
    )
    .bind(professor_id)
    .fetch_one(pool)
    .await?;
    Ok(row.0)
}

// ═══════════════════════════════════════════════════════════════
//  Lessons
// ═══════════════════════════════════════════════════════════════

pub async fn find_lessons_by_course(
    pool: &PgPool,
    course_id: Uuid,
) -> Result<Vec<Lesson>, sqlx::Error> {
    sqlx::query_as::<_, Lesson>(
        "SELECT * FROM lessons WHERE course_id = $1 ORDER BY order_index",
    )
    .bind(course_id)
    .fetch_all(pool)
    .await
}

pub async fn find_lesson_by_id(
    pool: &PgPool,
    lesson_id: Uuid,
) -> Result<Option<Lesson>, sqlx::Error> {
    sqlx::query_as::<_, Lesson>("SELECT * FROM lessons WHERE id = $1")
        .bind(lesson_id)
        .fetch_optional(pool)
        .await
}

pub async fn create_lesson(
    pool: &PgPool,
    course_id: Uuid,
    dto: &CreateLessonDto,
) -> Result<Lesson, sqlx::Error> {
    sqlx::query_as::<_, Lesson>(
        "INSERT INTO lessons (course_id, title, description, order_index, deadline)
         VALUES ($1, $2, $3, $4, $5)
         RETURNING *",
    )
    .bind(course_id)
    .bind(&dto.title)
    .bind(&dto.description)
    .bind(dto.order_index)
    .bind(dto.deadline)
    .fetch_one(pool)
    .await
}

pub async fn update_lesson(
    pool: &PgPool,
    lesson_id: Uuid,
    dto: &UpdateLessonDto,
) -> Result<Option<Lesson>, sqlx::Error> {
    sqlx::query_as::<_, Lesson>(
        "UPDATE lessons SET
            title = COALESCE($2, title),
            description = COALESCE($3, description),
            order_index = COALESCE($4, order_index),
            deadline = COALESCE($5, deadline)
         WHERE id = $1
         RETURNING *",
    )
    .bind(lesson_id)
    .bind(&dto.title)
    .bind(&dto.description)
    .bind(dto.order_index)
    .bind(dto.deadline)
    .fetch_optional(pool)
    .await
}

pub async fn delete_lesson(pool: &PgPool, lesson_id: Uuid) -> Result<bool, sqlx::Error> {
    let result = sqlx::query("DELETE FROM lessons WHERE id = $1")
        .bind(lesson_id)
        .execute(pool)
        .await?;
    Ok(result.rows_affected() > 0)
}

// ═══════════════════════════════════════════════════════════════
//  Enrollments
// ═══════════════════════════════════════════════════════════════

pub async fn find_enrollment(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
) -> Result<Option<CourseEnrollment>, sqlx::Error> {
    sqlx::query_as::<_, CourseEnrollment>(
        "SELECT * FROM course_enrollments WHERE course_id = $1 AND student_id = $2",
    )
    .bind(course_id)
    .bind(student_id)
    .fetch_optional(pool)
    .await
}

pub async fn find_enrollment_by_id(
    pool: &PgPool,
    enrollment_id: Uuid,
) -> Result<Option<CourseEnrollment>, sqlx::Error> {
    sqlx::query_as::<_, CourseEnrollment>(
        "SELECT * FROM course_enrollments WHERE id = $1",
    )
    .bind(enrollment_id)
    .fetch_optional(pool)
    .await
}

pub async fn find_enrollments_by_course(
    pool: &PgPool,
    course_id: Uuid,
) -> Result<Vec<EnrollmentWithStudent>, sqlx::Error> {
    sqlx::query_as::<_, EnrollmentWithStudent>(
        "SELECT ce.id, ce.course_id, ce.student_id, ce.status, ce.rejection_reason, ce.enrolled_at,
                u.email AS student_email,
                u.first_name AS student_first_name,
                u.last_name AS student_last_name
         FROM course_enrollments ce
         JOIN users u ON ce.student_id = u.id
         WHERE ce.course_id = $1
         ORDER BY ce.enrolled_at",
    )
    .bind(course_id)
    .fetch_all(pool)
    .await
}

pub async fn find_enrollments_for_student(
    pool: &PgPool,
    student_id: Uuid,
) -> Result<Vec<CourseEnrollment>, sqlx::Error> {
    sqlx::query_as::<_, CourseEnrollment>(
        "SELECT * FROM course_enrollments WHERE student_id = $1 ORDER BY enrolled_at DESC",
    )
    .bind(student_id)
    .fetch_all(pool)
    .await
}

pub async fn find_enrolled_courses_for_student(
    pool: &PgPool,
    student_id: Uuid,
) -> Result<Vec<CourseWithDetails>, sqlx::Error> {
    let query = format!(
        r#"{}
        WHERE c.id IN (
            SELECT course_id FROM course_enrollments
            WHERE student_id = $1 AND status = 'accepted'
        )
        ORDER BY c.start_date"#,
        COURSE_WITH_DETAILS_QUERY
    );

    sqlx::query_as::<_, CourseWithDetails>(&query)
        .bind(student_id)
        .fetch_all(pool)
        .await
}

pub async fn create_enrollment(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
) -> Result<CourseEnrollment, sqlx::Error> {
    sqlx::query_as::<_, CourseEnrollment>(
        "INSERT INTO course_enrollments (course_id, student_id)
         VALUES ($1, $2)
         RETURNING *",
    )
    .bind(course_id)
    .bind(student_id)
    .fetch_one(pool)
    .await
}

pub async fn delete_enrollment(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
) -> Result<bool, sqlx::Error> {
    let result = sqlx::query(
        "DELETE FROM course_enrollments WHERE course_id = $1 AND student_id = $2",
    )
    .bind(course_id)
    .bind(student_id)
    .execute(pool)
    .await?;
    Ok(result.rows_affected() > 0)
}

pub async fn update_enrollment_status(
    pool: &PgPool,
    enrollment_id: Uuid,
    status: EnrollmentStatus,
    rejection_reason: Option<&str>,
) -> Result<Option<CourseEnrollment>, sqlx::Error> {
    sqlx::query_as::<_, CourseEnrollment>(
        "UPDATE course_enrollments SET status = $2, rejection_reason = $3
         WHERE id = $1
         RETURNING *",
    )
    .bind(enrollment_id)
    .bind(status)
    .bind(rejection_reason)
    .fetch_optional(pool)
    .await
}

pub async fn count_accepted_enrollments(
    pool: &PgPool,
    course_id: Uuid,
) -> Result<i64, sqlx::Error> {
    let row: (i64,) = sqlx::query_as(
        "SELECT COUNT(*) FROM course_enrollments WHERE course_id = $1 AND status = 'accepted'",
    )
    .bind(course_id)
    .fetch_one(pool)
    .await?;
    Ok(row.0)
}

/// Get student IDs enrolled in a course (pending + accepted)
pub async fn find_enrolled_student_ids(
    pool: &PgPool,
    course_id: Uuid,
) -> Result<Vec<Uuid>, sqlx::Error> {
    let rows: Vec<(Uuid,)> = sqlx::query_as(
        "SELECT student_id FROM course_enrollments WHERE course_id = $1 AND status IN ('pending', 'accepted')",
    )
    .bind(course_id)
    .fetch_all(pool)
    .await?;
    Ok(rows.into_iter().map(|r| r.0).collect())
}

pub async fn find_accepted_student_ids(
    pool: &PgPool,
    course_id: Uuid,
) -> Result<Vec<Uuid>, sqlx::Error> {
    let rows: Vec<(Uuid,)> = sqlx::query_as(
        "SELECT student_id FROM course_enrollments WHERE course_id = $1 AND status = 'accepted'",
    )
    .bind(course_id)
    .fetch_all(pool)
    .await?;
    Ok(rows.into_iter().map(|r| r.0).collect())
}

pub async fn calculate_student_course_grade(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
) -> Result<f64, sqlx::Error> {
    let row: (f64,) = sqlx::query_as(
        r#"
        SELECT
            CASE
                WHEN COUNT(q.id) = 0 THEN 100.0
                ELSE COALESCE(SUM(qs.score::float / NULLIF(qs.max_score, 0) * 100.0), 0.0)
                     / COUNT(q.id)
            END
        FROM lessons l
        LEFT JOIN quizzes q ON q.lesson_id = l.id
        LEFT JOIN quiz_submissions qs ON qs.quiz_id = q.id AND qs.student_id = $2
        WHERE l.course_id = $1
        "#,
    )
    .bind(course_id)
    .bind(student_id)
    .fetch_one(pool)
    .await?;
    Ok(row.0)
}

pub async fn update_enrollment_grade(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
    grade: f64,
) -> Result<(), sqlx::Error> {
    sqlx::query(
        "UPDATE course_enrollments SET course_grade = $3 WHERE course_id = $1 AND student_id = $2",
    )
    .bind(course_id)
    .bind(student_id)
    .bind(grade)
    .execute(pool)
    .await?;
    Ok(())
}

pub async fn get_enrollment_grade(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
) -> Result<Option<f64>, sqlx::Error> {
    let row: Option<(Option<f64>,)> = sqlx::query_as(
        "SELECT course_grade FROM course_enrollments WHERE course_id = $1 AND student_id = $2",
    )
    .bind(course_id)
    .bind(student_id)
    .fetch_optional(pool)
    .await?;
    Ok(row.and_then(|(g,)| g))
}

pub async fn update_professor_average_grade(
    pool: &PgPool,
    professor_id: Uuid,
) -> Result<(), sqlx::Error> {
    sqlx::query(
        r#"
        UPDATE users
        SET grade = (
            SELECT ROUND(COALESCE(AVG(pr.rating) * 2.0, 0))::integer
            FROM professor_ratings pr
            JOIN courses c ON c.id = pr.course_id
            WHERE c.professor_id = $1
        )
        WHERE id = $1
        "#,
    )
    .bind(professor_id)
    .execute(pool)
    .await?;
    Ok(())
}

// ═══════════════════════════════════════════════════════════════
//  Materials
// ═══════════════════════════════════════════════════════════════

pub async fn find_materials_by_lesson(
    pool: &PgPool,
    lesson_id: Uuid,
) -> Result<Vec<Material>, sqlx::Error> {
    sqlx::query_as::<_, Material>(
        "SELECT * FROM materials WHERE lesson_id = $1 ORDER BY created_at",
    )
    .bind(lesson_id)
    .fetch_all(pool)
    .await
}

pub async fn find_material_by_id(
    pool: &PgPool,
    material_id: Uuid,
) -> Result<Option<Material>, sqlx::Error> {
    sqlx::query_as::<_, Material>("SELECT * FROM materials WHERE id = $1")
        .bind(material_id)
        .fetch_optional(pool)
        .await
}

pub async fn create_material(
    pool: &PgPool,
    lesson_id: Uuid,
    title: &str,
    material_type: MaterialType,
    file_path: Option<&str>,
    url: Option<&str>,
) -> Result<Material, sqlx::Error> {
    sqlx::query_as::<_, Material>(
        "INSERT INTO materials (lesson_id, title, material_type, file_path, url)
         VALUES ($1, $2, $3, $4, $5)
         RETURNING *",
    )
    .bind(lesson_id)
    .bind(title)
    .bind(material_type)
    .bind(file_path)
    .bind(url)
    .fetch_one(pool)
    .await
}

pub async fn delete_material(pool: &PgPool, material_id: Uuid) -> Result<bool, sqlx::Error> {
    let result = sqlx::query("DELETE FROM materials WHERE id = $1")
        .bind(material_id)
        .execute(pool)
        .await?;
    Ok(result.rows_affected() > 0)
}

// ═══════════════════════════════════════════════════════════════
//  Professor Ratings
// ═══════════════════════════════════════════════════════════════

pub async fn get_my_rating(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
) -> Result<Option<i16>, sqlx::Error> {
    let row: Option<(i16,)> = sqlx::query_as(
        "SELECT rating FROM professor_ratings WHERE course_id = $1 AND student_id = $2",
    )
    .bind(course_id)
    .bind(student_id)
    .fetch_optional(pool)
    .await?;
    Ok(row.map(|(r,)| r))
}

pub async fn save_professor_rating(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
    rating: i16,
) -> Result<(), sqlx::Error> {
    sqlx::query(
        "INSERT INTO professor_ratings (course_id, student_id, rating) VALUES ($1, $2, $3)",
    )
    .bind(course_id)
    .bind(student_id)
    .bind(rating)
    .execute(pool)
    .await?;
    Ok(())
}

// ═══════════════════════════════════════════════════════════════
//  Reports
// ═══════════════════════════════════════════════════════════════

pub async fn report_course_type_counts(
    pool: &PgPool,
) -> Result<Vec<CourseTypeCount>, sqlx::Error> {
    sqlx::query_as::<_, CourseTypeCount>(
        r#"
        SELECT ct.id AS course_type_id, ct.name,
               COUNT(c.id)::bigint AS count
        FROM course_types ct
        LEFT JOIN courses c ON c.course_type_id = ct.id
        GROUP BY ct.id, ct.name
        ORDER BY ct.name
        "#,
    )
    .fetch_all(pool)
    .await
}

pub async fn report_course_type_completions(
    pool: &PgPool,
) -> Result<Vec<CourseTypeStudentCount>, sqlx::Error> {
    sqlx::query_as::<_, CourseTypeStudentCount>(
        r#"
        SELECT ct.id AS course_type_id, ct.name,
               COUNT(DISTINCT ce.student_id)::bigint AS student_count
        FROM course_types ct
        LEFT JOIN courses c ON c.course_type_id = ct.id AND c.status = 'completed'
        LEFT JOIN course_enrollments ce ON ce.course_id = c.id AND ce.status = 'accepted'
        GROUP BY ct.id, ct.name
        ORDER BY ct.name
        "#,
    )
    .fetch_all(pool)
    .await
}

pub async fn report_professor_avg_grades(
    pool: &PgPool,
) -> Result<Vec<ProfessorCourseGrade>, sqlx::Error> {
    sqlx::query_as::<_, ProfessorCourseGrade>(
        r#"
        SELECT u.id AS professor_id,
               u.first_name,
               u.last_name,
               AVG(ce.course_grade)::float8 AS avg_grade,
               COUNT(DISTINCT c.id)::bigint AS course_count
        FROM users u
        LEFT JOIN courses c ON c.professor_id = u.id
        LEFT JOIN course_enrollments ce
               ON ce.course_id = c.id
              AND ce.status = 'accepted'
              AND ce.course_grade IS NOT NULL
        WHERE u.role = 'professor'
        GROUP BY u.id, u.first_name, u.last_name
        ORDER BY u.last_name, u.first_name
        "#,
    )
    .fetch_all(pool)
    .await
}

pub async fn report_dropout_by_level(
    pool: &PgPool,
) -> Result<Vec<DropoutByLevel>, sqlx::Error> {
    sqlx::query_as::<_, DropoutByLevel>(
        r#"
        SELECT c.level,
               COUNT(ce.id)::bigint AS total,
               COUNT(ce.id) FILTER (WHERE ce.status = 'dropped_out')::bigint AS dropouts,
               CASE WHEN COUNT(ce.id) = 0 THEN 0::float8
                    ELSE (COUNT(ce.id) FILTER (WHERE ce.status = 'dropped_out')::float8
                          / COUNT(ce.id)::float8)
               END AS dropout_rate
        FROM courses c
        LEFT JOIN course_enrollments ce ON ce.course_id = c.id
        GROUP BY c.level
        ORDER BY c.level
        "#,
    )
    .fetch_all(pool)
    .await
}

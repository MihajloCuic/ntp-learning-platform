use shared::models::{
    Course, CourseEnrollment, CourseFilter, CourseType, CourseWithDetails, CreateCourseDto,
    CreateLessonDto, EnrollmentStatus, EnrollmentWithStudent, Lesson, Material, MaterialType,
    UpdateCourseDto, UpdateLessonDto,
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
        c.created_at, c.updated_at,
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
        "UPDATE courses SET status = $2, updated_at = NOW() WHERE id = $1 RETURNING *",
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

pub async fn find_enrolled_courses_for_student(
    pool: &PgPool,
    student_id: Uuid,
) -> Result<Vec<CourseWithDetails>, sqlx::Error> {
    let query = format!(
        r#"{}
        WHERE c.id IN (
            SELECT course_id FROM course_enrollments
            WHERE student_id = $1 AND status IN ('pending', 'accepted')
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

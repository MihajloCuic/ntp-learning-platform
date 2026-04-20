use chrono::Utc;
use shared::errors::AppError;
use shared::models::{
    AddYoutubeMaterialDto, Course, CourseEnrollment, CourseFilter, CourseStatus, CourseType,
    CourseTypeCount, CourseTypeStudentCount, CourseWithDetails, CreateCourseDto,
    CreateCourseTypeDto, CreateLessonDto, DropoutByLevel, EnrollmentStatus, EnrollmentWithStudent,
    Lesson, Material, MaterialResponse, MaterialType, MyRatingDto, ProfessorCourseGrade,
    RejectEnrollmentDto, UpdateCourseDto, UpdateLessonDto, UserRole,
};
use shared::NotificationClient;
use sqlx::PgPool;
use uuid::Uuid;

use crate::repository;

/// Maximum active courses a professor can have at once
const MAX_ACTIVE_COURSES_PER_PROFESSOR: i64 = 5;

// ═══════════════════════════════════════════════════════════════
//  Course Types
// ═══════════════════════════════════════════════════════════════

pub async fn list_course_types(pool: &PgPool) -> Result<Vec<CourseType>, AppError> {
    repository::find_all_course_types(pool)
        .await
        .map_err(AppError::from)
}

pub async fn create_course_type(
    pool: &PgPool,
    dto: CreateCourseTypeDto,
) -> Result<CourseType, AppError> {
    if dto.name.trim().is_empty() {
        return Err(AppError::BadRequest(
            "Course type name is required".to_string(),
        ));
    }

    repository::create_course_type(pool, dto.name.trim())
        .await
        .map_err(|err| {
            let app_err = AppError::from(err);
            if let AppError::Conflict(_) = &app_err {
                return AppError::Conflict("Course type already exists".to_string());
            }
            app_err
        })
}

pub async fn delete_course_type(pool: &PgPool, id: Uuid) -> Result<(), AppError> {
    let deleted = repository::delete_course_type(pool, id).await?;
    if !deleted {
        return Err(AppError::NotFound(
            format!("Course type with id {id} not found"),
        ));
    }
    Ok(())
}

// ═══════════════════════════════════════════════════════════════
//  Courses
// ═══════════════════════════════════════════════════════════════

pub async fn list_courses(
    pool: &PgPool,
    filter: CourseFilter,
) -> Result<Vec<CourseWithDetails>, AppError> {
    repository::find_courses(pool, &filter)
        .await
        .map_err(AppError::from)
}

pub async fn get_course(
    pool: &PgPool,
    id: Uuid,
) -> Result<CourseWithDetails, AppError> {
    repository::find_course_by_id(pool, id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {id} not found")))
}

pub async fn my_courses(
    pool: &PgPool,
    professor_id: Uuid,
    status_filter: Option<String>,
) -> Result<Vec<CourseWithDetails>, AppError> {
    repository::find_courses_by_professor(pool, professor_id, status_filter.as_deref())
        .await
        .map_err(AppError::from)
}

pub async fn create_course(
    pool: &PgPool,
    dto: CreateCourseDto,
    caller_id: Uuid,
    caller_role: &UserRole,
    notifier: &NotificationClient,
) -> Result<Course, AppError> {
    // Validate fields
    if dto.name.trim().is_empty() {
        return Err(AppError::BadRequest("Course name is required".to_string()));
    }
    if dto.max_students <= 0 {
        return Err(AppError::BadRequest(
            "Max students must be greater than 0".to_string(),
        ));
    }
    if dto.duration_weeks <= 0 {
        return Err(AppError::BadRequest(
            "Duration must be greater than 0 weeks".to_string(),
        ));
    }

    let today = Utc::now().date_naive();
    if dto.start_date <= today {
        return Err(AppError::BadRequest(
            "Start date must be in the future".to_string(),
        ));
    }

    // Determine professor
    let professor_id = match caller_role {
        UserRole::Professor => caller_id,
        UserRole::Director => {
            dto.professor_id.ok_or_else(|| {
                AppError::BadRequest(
                    "Director must specify professor_id for the course".to_string(),
                )
            })?
        }
        _ => {
            return Err(AppError::Forbidden(
                "Only professors and directors can create courses".to_string(),
            ));
        }
    };

    // Check professor's active course limit
    let active_count =
        repository::count_active_courses_for_professor(pool, professor_id).await?;
    if active_count >= MAX_ACTIVE_COURSES_PER_PROFESSOR {
        return Err(AppError::BadRequest(format!(
            "Professor already has {active_count} active courses (max {MAX_ACTIVE_COURSES_PER_PROFESSOR})"
        )));
    }

    let course = repository::create_course(pool, &dto, professor_id)
        .await
        .map_err(AppError::from)?;

    // Notify professor if director assigned the course
    if *caller_role == UserRole::Director {
        let n = notifier.clone();
        let name = course.name.clone();
        let course_id = course.id;
        tokio::spawn(async move {
            n.notify(
                &professor_id,
                "course_assigned",
                "Dodeljen vam je novi kurs",
                &format!("Direktor vam je dodelio kurs '{name}'."),
                Some(serde_json::json!({"entity_type": "course", "entity_id": course_id.to_string()})),
            ).await;
        });
    }

    Ok(course)
}

pub async fn update_course(
    pool: &PgPool,
    course_id: Uuid,
    dto: UpdateCourseDto,
    caller_id: Uuid,
    caller_role: &UserRole,
    notifier: &NotificationClient,
) -> Result<Course, AppError> {
    let course = get_course_raw_checked(pool, course_id, caller_id, caller_role).await?;
    check_can_modify(&course)?;

    let updated = repository::update_course(pool, course_id, &dto)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    // Notify enrolled students
    let student_ids = repository::find_enrolled_student_ids(pool, course_id).await.unwrap_or_default();
    if !student_ids.is_empty() {
        let n = notifier.clone();
        let name = updated.name.clone();
        tokio::spawn(async move {
            n.notify_bulk(
                &student_ids,
                "course_modified",
                "Kurs je izmenjen",
                &format!("Kurs '{name}' na koji ste prijavljeni je izmenjen."),
                Some(serde_json::json!({"entity_type": "course", "entity_id": course_id.to_string()})),
            ).await;
        });
    }

    // Notify professor if director modified it
    if *caller_role == UserRole::Director && course.professor_id != caller_id {
        let n = notifier.clone();
        let name = updated.name.clone();
        let prof_id = course.professor_id;
        tokio::spawn(async move {
            n.notify(
                &prof_id,
                "course_modified_by_director",
                "Direktor je izmenio vaš kurs",
                &format!("Direktor je izmenio kurs '{name}'."),
                Some(serde_json::json!({"entity_type": "course", "entity_id": course_id.to_string()})),
            ).await;
        });
    }

    Ok(updated)
}

pub async fn delete_course(
    pool: &PgPool,
    course_id: Uuid,
    caller_id: Uuid,
    caller_role: &UserRole,
    notifier: &NotificationClient,
) -> Result<(), AppError> {
    let course = get_course_raw_checked(pool, course_id, caller_id, caller_role).await?;
    check_can_modify(&course)?;

    // Collect enrolled students BEFORE deleting (cascade will remove enrollments)
    let student_ids = repository::find_enrolled_student_ids(pool, course_id).await.unwrap_or_default();
    let course_name = course.name.clone();

    let deleted = repository::delete_course(pool, course_id).await?;
    if !deleted {
        return Err(AppError::NotFound(
            format!("Course with id {course_id} not found"),
        ));
    }

    // Notify enrolled students
    if !student_ids.is_empty() {
        let n = notifier.clone();
        let name = course_name.clone();
        tokio::spawn(async move {
            n.notify_bulk(
                &student_ids,
                "course_deleted",
                "Kurs je obrisan",
                &format!("Kurs '{name}' na koji ste bili prijavljeni je obrisan."),
                None,
            ).await;
        });
    }

    // Notify professor if director deleted it
    if *caller_role == UserRole::Director && course.professor_id != caller_id {
        let n = notifier.clone();
        let name = course_name;
        let prof_id = course.professor_id;
        tokio::spawn(async move {
            n.notify(
                &prof_id,
                "course_deleted_by_director",
                "Direktor je obrisao vaš kurs",
                &format!("Direktor je obrisao kurs '{name}'."),
                None,
            ).await;
        });
    }

    Ok(())
}

pub async fn publish_course(
    pool: &PgPool,
    course_id: Uuid,
    caller_id: Uuid,
    caller_role: &UserRole,
) -> Result<Course, AppError> {
    let course = get_course_raw_checked(pool, course_id, caller_id, caller_role).await?;

    if course.status != CourseStatus::Draft {
        return Err(AppError::BadRequest(
            "Only draft courses can be published".to_string(),
        ));
    }

    repository::update_course_status(pool, course_id, &CourseStatus::EnrollmentOpen)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))
}

pub async fn complete_course(
    pool: &PgPool,
    course_id: Uuid,
    caller_id: Uuid,
    caller_role: &UserRole,
    notifier: &NotificationClient,
) -> Result<Course, AppError> {
    let course = get_course_raw_checked(pool, course_id, caller_id, caller_role).await?;

    if course.status == CourseStatus::Draft {
        return Err(AppError::BadRequest("Cannot complete a draft course".to_string()));
    }
    if course.status == CourseStatus::Completed {
        return Err(AppError::BadRequest("Course is already completed".to_string()));
    }

    let completed = repository::update_course_status(pool, course_id, &CourseStatus::Completed)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    let student_ids = repository::find_accepted_student_ids(pool, course_id).await.unwrap_or_default();
    let is_director = *caller_role == UserRole::Director;
    let course_name = completed.name.clone();

    for student_id in student_ids {
        let grade = repository::calculate_student_course_grade(pool, course_id, student_id)
            .await
            .unwrap_or(0.0);
        let _ = repository::update_enrollment_grade(pool, course_id, student_id, grade).await;

        let n = notifier.clone();
        let name = course_name.clone();
        let notif_type = if is_director { "course_completed_director" } else { "course_completed" };
        let grade_str = format!("{:.1}", grade);
        tokio::spawn(async move {
            n.notify(
                &student_id,
                notif_type,
                &format!("Kurs '{}' je završen", name),
                &format!("Kurs '{}' je završen. Vaša ocjena: {}%.", name, grade_str),
                Some(serde_json::json!({"entity_type": "course", "entity_id": course_id.to_string()})),
            ).await;
        });
    }

    if is_director {
        let prof_id = course.professor_id;
        let n = notifier.clone();
        let name = course_name.clone();
        tokio::spawn(async move {
            n.notify(
                &prof_id,
                "course_completed_professor",
                "Kurs je završen",
                &format!("Direktor je označio vaš kurs '{}' kao završen.", name),
                Some(serde_json::json!({"entity_type": "course", "entity_id": course_id.to_string()})),
            ).await;
        });
    }

    Ok(completed)
}

// ═══════════════════════════════════════════════════════════════
//  Lessons
// ═══════════════════════════════════════════════════════════════

pub async fn list_lessons(pool: &PgPool, course_id: Uuid) -> Result<Vec<Lesson>, AppError> {
    // Verify course exists
    repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    repository::find_lessons_by_course(pool, course_id)
        .await
        .map_err(AppError::from)
}

pub async fn get_lesson(pool: &PgPool, lesson_id: Uuid) -> Result<Lesson, AppError> {
    repository::find_lesson_by_id(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))
}

pub async fn create_lesson(
    pool: &PgPool,
    course_id: Uuid,
    dto: CreateLessonDto,
    caller_id: Uuid,
) -> Result<Lesson, AppError> {
    // Only the professor who owns the course can add lessons
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    if course.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can add lessons".to_string(),
        ));
    }

    if dto.title.trim().is_empty() {
        return Err(AppError::BadRequest(
            "Lesson title is required".to_string(),
        ));
    }

    repository::create_lesson(pool, course_id, &dto)
        .await
        .map_err(AppError::from)
}

pub async fn update_lesson(
    pool: &PgPool,
    course_id: Uuid,
    lesson_id: Uuid,
    dto: UpdateLessonDto,
    caller_id: Uuid,
) -> Result<Lesson, AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    if course.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can update lessons".to_string(),
        ));
    }

    let lesson = repository::find_lesson_by_id(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    if lesson.course_id != course_id {
        return Err(AppError::NotFound(
            "Lesson does not belong to this course".to_string(),
        ));
    }

    repository::update_lesson(pool, lesson_id, &dto)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))
}

pub async fn delete_lesson(
    pool: &PgPool,
    course_id: Uuid,
    lesson_id: Uuid,
    caller_id: Uuid,
) -> Result<(), AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    if course.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can delete lessons".to_string(),
        ));
    }

    let lesson = repository::find_lesson_by_id(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    if lesson.course_id != course_id {
        return Err(AppError::NotFound(
            "Lesson does not belong to this course".to_string(),
        ));
    }

    repository::delete_lesson(pool, lesson_id).await?;
    Ok(())
}

// ═══════════════════════════════════════════════════════════════
//  Enrollments
// ═══════════════════════════════════════════════════════════════

pub async fn enroll(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
    notifier: &NotificationClient,
) -> Result<CourseEnrollment, AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    // Must be enrollment_open
    if course.status != CourseStatus::EnrollmentOpen {
        return Err(AppError::BadRequest(
            "Course is not open for enrollment".to_string(),
        ));
    }

    // Check 7-day cutoff
    let today = Utc::now().date_naive();
    let cutoff = course.start_date - chrono::Duration::days(7);
    if today >= cutoff {
        return Err(AppError::BadRequest(
            "Enrollment closes 7 days before the course starts".to_string(),
        ));
    }

    // Check if already enrolled
    if let Some(existing) = repository::find_enrollment(pool, course_id, student_id).await? {
        return Err(AppError::Conflict(format!(
            "Already enrolled with status: {:?}",
            existing.status
        )));
    }

    // Check max capacity (pending + accepted)
    let current_count = repository::count_accepted_enrollments(pool, course_id).await?;
    if current_count >= course.max_students as i64 {
        return Err(AppError::BadRequest("Course is full".to_string()));
    }

    let enrollment = repository::create_enrollment(pool, course_id, student_id)
        .await
        .map_err(AppError::from)?;

    // Notify professor about new enrollment request
    let n = notifier.clone();
    let name = course.name.clone();
    let prof_id = course.professor_id;
    tokio::spawn(async move {
        n.notify(
            &prof_id,
            "new_enrollment_request",
            "Nov zahtev za upis",
            &format!("Student se prijavio za kurs '{name}'. Pregledajte prijave."),
            Some(serde_json::json!({"entity_type": "course", "entity_id": course_id.to_string()})),
        ).await;
    });

    Ok(enrollment)
}

pub async fn unenroll(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
) -> Result<(), AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    // Check 7-day cutoff
    let today = Utc::now().date_naive();
    let cutoff = course.start_date - chrono::Duration::days(7);
    if today >= cutoff {
        return Err(AppError::BadRequest(
            "Cannot unenroll within 7 days of course start".to_string(),
        ));
    }

    let enrollment = repository::find_enrollment(pool, course_id, student_id)
        .await?
        .ok_or_else(|| AppError::NotFound("You are not enrolled in this course".to_string()))?;

    match enrollment.status {
        // Cancel pending enrollment — remove the record entirely so the student can re-apply
        EnrollmentStatus::Pending => {
            repository::delete_enrollment(pool, course_id, student_id).await?;
        }
        // Dropout from accepted enrollment — keep the record as dropped_out so course stays hidden
        EnrollmentStatus::Accepted => {
            repository::update_enrollment_status(
                pool,
                enrollment.id,
                EnrollmentStatus::DroppedOut,
                None,
            )
            .await?;
        }
        _ => {
            return Err(AppError::BadRequest(
                "Cannot unenroll from this enrollment".to_string(),
            ));
        }
    }

    Ok(())
}

pub async fn list_enrollments(
    pool: &PgPool,
    course_id: Uuid,
    caller_id: Uuid,
    caller_role: &UserRole,
) -> Result<Vec<EnrollmentWithStudent>, AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    // Only the professor who owns the course or a director can see enrollments
    if *caller_role == UserRole::Director || course.professor_id == caller_id {
        repository::find_enrollments_by_course(pool, course_id)
            .await
            .map_err(AppError::from)
    } else {
        Err(AppError::Forbidden(
            "Only the course professor or a director can view enrollments".to_string(),
        ))
    }
}

pub async fn accept_enrollment(
    pool: &PgPool,
    course_id: Uuid,
    enrollment_id: Uuid,
    caller_id: Uuid,
    notifier: &NotificationClient,
) -> Result<CourseEnrollment, AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    if course.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can accept enrollments".to_string(),
        ));
    }

    let enrollment = repository::find_enrollment_by_id(pool, enrollment_id)
        .await?
        .ok_or_else(|| AppError::NotFound("Enrollment not found".to_string()))?;

    if enrollment.course_id != course_id {
        return Err(AppError::NotFound(
            "Enrollment does not belong to this course".to_string(),
        ));
    }

    if enrollment.status != EnrollmentStatus::Pending {
        return Err(AppError::BadRequest(format!(
            "Enrollment is already {:?}",
            enrollment.status
        )));
    }

    // Check capacity before accepting
    let current_accepted = repository::count_accepted_enrollments(pool, course_id).await?;
    if current_accepted >= course.max_students as i64 {
        return Err(AppError::BadRequest(
            "Course has reached maximum capacity".to_string(),
        ));
    }

    let updated = repository::update_enrollment_status(pool, enrollment_id, EnrollmentStatus::Accepted, None)
        .await?
        .ok_or_else(|| AppError::NotFound("Enrollment not found".to_string()))?;

    // Notify student
    let n = notifier.clone();
    let name = course.name.clone();
    let sid = enrollment.student_id;
    tokio::spawn(async move {
        n.notify(
            &sid,
            "enrollment_accepted",
            "Primljeni ste na kurs",
            &format!("Vaša prijava za kurs '{name}' je prihvaćena."),
            Some(serde_json::json!({"entity_type": "course", "entity_id": course_id.to_string()})),
        ).await;
    });

    Ok(updated)
}

pub async fn reject_enrollment(
    pool: &PgPool,
    course_id: Uuid,
    enrollment_id: Uuid,
    dto: RejectEnrollmentDto,
    caller_id: Uuid,
    notifier: &NotificationClient,
) -> Result<CourseEnrollment, AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    if course.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can reject enrollments".to_string(),
        ));
    }

    if dto.reason.trim().is_empty() {
        return Err(AppError::BadRequest(
            "Rejection reason is required".to_string(),
        ));
    }

    let enrollment = repository::find_enrollment_by_id(pool, enrollment_id)
        .await?
        .ok_or_else(|| AppError::NotFound("Enrollment not found".to_string()))?;

    if enrollment.course_id != course_id {
        return Err(AppError::NotFound(
            "Enrollment does not belong to this course".to_string(),
        ));
    }

    if enrollment.status != EnrollmentStatus::Pending {
        return Err(AppError::BadRequest(format!(
            "Enrollment is already {:?}",
            enrollment.status
        )));
    }

    let updated = repository::update_enrollment_status(
        pool,
        enrollment_id,
        EnrollmentStatus::Rejected,
        Some(&dto.reason),
    )
    .await?
    .ok_or_else(|| AppError::NotFound("Enrollment not found".to_string()))?;

    // Notify student
    let n = notifier.clone();
    let name = course.name.clone();
    let reason = dto.reason.clone();
    let sid = enrollment.student_id;
    tokio::spawn(async move {
        n.notify(
            &sid,
            "enrollment_rejected",
            "Prijava odbijena",
            &format!("Vaša prijava za kurs '{name}' je odbijena. Razlog: {reason}"),
            Some(serde_json::json!({"entity_type": "course", "entity_id": course_id.to_string()})),
        ).await;
    });

    Ok(updated)
}

pub async fn enrolled_courses(
    pool: &PgPool,
    student_id: Uuid,
) -> Result<Vec<CourseWithDetails>, AppError> {
    repository::find_enrolled_courses_for_student(pool, student_id)
        .await
        .map_err(AppError::from)
}

pub async fn my_enrollments(
    pool: &PgPool,
    student_id: Uuid,
) -> Result<Vec<CourseEnrollment>, AppError> {
    repository::find_enrollments_for_student(pool, student_id)
        .await
        .map_err(AppError::from)
}

// ═══════════════════════════════════════════════════════════════
//  Materials
// ═══════════════════════════════════════════════════════════════

pub async fn list_materials(
    pool: &PgPool,
    course_id: Uuid,
    lesson_id: Uuid,
) -> Result<Vec<MaterialResponse>, AppError> {
    repository::find_lesson_by_id(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    let materials = repository::find_materials_by_lesson(pool, lesson_id)
        .await
        .map_err(AppError::from)?;

    Ok(materials.iter().map(|m| m.to_response(&course_id)).collect())
}

pub async fn upload_pdf(
    pool: &PgPool,
    course_id: Uuid,
    lesson_id: Uuid,
    caller_id: Uuid,
    title: String,
    file_bytes: &[u8],
    upload_dir: &str,
) -> Result<MaterialResponse, AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    if course.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can upload materials".to_string(),
        ));
    }

    let lesson = repository::find_lesson_by_id(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    if lesson.course_id != course_id {
        return Err(AppError::NotFound(
            "Lesson does not belong to this course".to_string(),
        ));
    }

    if title.trim().is_empty() {
        return Err(AppError::BadRequest(
            "Material title is required".to_string(),
        ));
    }

    // Create directory: uploads/courses/{course_id}/lessons/{lesson_id}/
    let dir = format!(
        "{}/courses/{}/lessons/{}",
        upload_dir, course_id, lesson_id
    );
    tokio::fs::create_dir_all(&dir).await.map_err(|e| {
        log::error!("Failed to create upload directory: {e}");
        AppError::InternalError("Failed to save file".to_string())
    })?;

    // Save file with unique name
    let file_id = uuid::Uuid::new_v4();
    let file_name = format!("{}.pdf", file_id);
    let file_path = format!("{}/{}", dir, file_name);

    tokio::fs::write(&file_path, file_bytes).await.map_err(|e| {
        log::error!("Failed to write file: {e}");
        AppError::InternalError("Failed to save file".to_string())
    })?;

    // Store relative path in DB
    let relative_path = format!(
        "courses/{}/lessons/{}/{}",
        course_id, lesson_id, file_name
    );

    let material = repository::create_material(
        pool,
        lesson_id,
        title.trim(),
        MaterialType::Pdf,
        Some(&relative_path),
        None,
    )
    .await
    .map_err(AppError::from)?;

    Ok(material.to_response(&course_id))
}

pub async fn add_youtube_material(
    pool: &PgPool,
    course_id: Uuid,
    lesson_id: Uuid,
    caller_id: Uuid,
    dto: AddYoutubeMaterialDto,
) -> Result<MaterialResponse, AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    if course.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can add materials".to_string(),
        ));
    }

    let lesson = repository::find_lesson_by_id(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    if lesson.course_id != course_id {
        return Err(AppError::NotFound(
            "Lesson does not belong to this course".to_string(),
        ));
    }

    if dto.title.trim().is_empty() {
        return Err(AppError::BadRequest(
            "Material title is required".to_string(),
        ));
    }
    if dto.url.trim().is_empty() {
        return Err(AppError::BadRequest(
            "YouTube URL is required".to_string(),
        ));
    }

    let material = repository::create_material(
        pool,
        lesson_id,
        dto.title.trim(),
        MaterialType::YoutubeVideo,
        None,
        Some(dto.url.trim()),
    )
    .await
    .map_err(AppError::from)?;

    Ok(material.to_response(&course_id))
}

pub async fn delete_material(
    pool: &PgPool,
    course_id: Uuid,
    material_id: Uuid,
    caller_id: Uuid,
    upload_dir: &str,
) -> Result<(), AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    if course.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can delete materials".to_string(),
        ));
    }

    let material = repository::find_material_by_id(pool, material_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Material with id {material_id} not found")))?;

    // Delete file from disk if PDF
    if material.material_type == MaterialType::Pdf {
        if let Some(ref path) = material.file_path {
            let full_path = format!("{}/{}", upload_dir, path);
            let _ = tokio::fs::remove_file(&full_path).await;
        }
    }

    let deleted = repository::delete_material(pool, material_id).await?;
    if !deleted {
        return Err(AppError::NotFound(
            format!("Material with id {material_id} not found"),
        ));
    }
    Ok(())
}

pub async fn get_material_for_download(
    pool: &PgPool,
    material_id: Uuid,
) -> Result<Material, AppError> {
    let material = repository::find_material_by_id(pool, material_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Material with id {material_id} not found")))?;

    if material.material_type != MaterialType::Pdf {
        return Err(AppError::BadRequest(
            "Only PDF materials can be downloaded".to_string(),
        ));
    }

    Ok(material)
}

// ═══════════════════════════════════════════════════════════════
//  Helpers
// ═══════════════════════════════════════════════════════════════

/// Get raw course and check ownership
async fn get_course_raw_checked(
    pool: &PgPool,
    course_id: Uuid,
    caller_id: Uuid,
    caller_role: &UserRole,
) -> Result<Course, AppError> {
    let course = repository::find_course_raw(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course with id {course_id} not found")))?;

    match caller_role {
        UserRole::Director => Ok(course),
        UserRole::Professor if course.professor_id == caller_id => Ok(course),
        _ => Err(AppError::Forbidden(
            "You don't have permission to modify this course".to_string(),
        )),
    }
}

/// Check 7-day modification rule
fn check_can_modify(course: &Course) -> Result<(), AppError> {
    let today = Utc::now().date_naive();
    let cutoff = course.start_date - chrono::Duration::days(7);

    if today >= cutoff && course.status != CourseStatus::Draft {
        return Err(AppError::BadRequest(
            "Cannot modify course within 7 days of start date".to_string(),
        ));
    }

    if course.status == CourseStatus::InProgress
        || course.status == CourseStatus::ReviewPeriod
        || course.status == CourseStatus::Completed
    {
        return Err(AppError::BadRequest(
            "Cannot modify a course that has already started or finished".to_string(),
        ));
    }

    Ok(())
}

pub async fn rate_professor(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
    rating: i16,
) -> Result<(), AppError> {
    if !(1..=5).contains(&rating) {
        return Err(AppError::BadRequest(
            "Rating must be between 1 and 5".to_string(),
        ));
    }

    let course = repository::find_course_by_id(pool, course_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Course {course_id} not found")))?;

    if course.status != CourseStatus::Completed {
        return Err(AppError::BadRequest(
            "Course is not completed yet".to_string(),
        ));
    }

    if let Some(completed_at) = course.completed_at {
        if (Utc::now() - completed_at).num_days() > 7 {
            return Err(AppError::BadRequest(
                "Rating period has expired (7 days after course completion)".to_string(),
            ));
        }
    }

    let enrollment = repository::find_enrollment(pool, course_id, student_id).await?;
    match enrollment {
        None => {
            return Err(AppError::Forbidden(
                "You are not enrolled in this course".to_string(),
            ))
        }
        Some(e) if e.status == EnrollmentStatus::Rejected => {
            return Err(AppError::Forbidden(
                "Your enrollment was rejected".to_string(),
            ))
        }
        _ => {}
    }

    repository::save_professor_rating(pool, course_id, student_id, rating).await?;

    // Recalculate professor's overall grade (1-5 avg × 2 → 2-10 scale)
    let _ = repository::update_professor_average_grade(pool, course.professor_id).await;

    Ok(())
}

pub async fn get_my_rating(
    pool: &PgPool,
    course_id: Uuid,
    student_id: Uuid,
) -> Result<MyRatingDto, AppError> {
    let enrollment = repository::find_enrollment(pool, course_id, student_id).await?;
    if enrollment.is_none() {
        return Err(AppError::Forbidden(
            "You are not enrolled in this course".to_string(),
        ));
    }
    let rating = repository::get_my_rating(pool, course_id, student_id).await?;
    let course_grade = match repository::get_enrollment_grade(pool, course_id, student_id).await.ok().flatten() {
        Some(g) => Some(g),
        None => repository::calculate_student_course_grade(pool, course_id, student_id).await.ok(),
    };
    Ok(MyRatingDto {
        has_rated: rating.is_some(),
        rating,
        course_grade,
    })
}

// ═══════════════════════════════════════════════════════════════
//  Reports
// ═══════════════════════════════════════════════════════════════

pub async fn report_course_type_counts(pool: &PgPool) -> Result<Vec<CourseTypeCount>, AppError> {
    repository::report_course_type_counts(pool)
        .await
        .map_err(AppError::from)
}

pub async fn report_course_type_completions(
    pool: &PgPool,
) -> Result<Vec<CourseTypeStudentCount>, AppError> {
    repository::report_course_type_completions(pool)
        .await
        .map_err(AppError::from)
}

pub async fn report_professor_avg_grades(
    pool: &PgPool,
) -> Result<Vec<ProfessorCourseGrade>, AppError> {
    repository::report_professor_avg_grades(pool)
        .await
        .map_err(AppError::from)
}

pub async fn report_dropout_by_level(pool: &PgPool) -> Result<Vec<DropoutByLevel>, AppError> {
    repository::report_dropout_by_level(pool)
        .await
        .map_err(AppError::from)
}

use actix_multipart::Multipart;
use actix_web::{web, HttpResponse};
use futures_util::StreamExt;
use serde::Deserialize;
use shared::errors::AppError;
use shared::models::{
    AddYoutubeMaterialDto, CourseFilter, CreateCourseDto, CreateCourseTypeDto, CreateLessonDto,
    RateProfessorDto, RejectEnrollmentDto, UpdateCourseDto, UpdateLessonDto, UserRole,
};
use shared::{ApiResponse, AuthenticatedUser, NotificationClient};
use sqlx::PgPool;
use uuid::Uuid;

use crate::services;

// ═══════════════════════════════════════════════════════════════
//  Helpers
// ═══════════════════════════════════════════════════════════════

fn require_director(auth: &AuthenticatedUser) -> Result<(), AppError> {
    if auth.claims().role != UserRole::Director {
        return Err(AppError::Forbidden(
            "Only directors can perform this action".to_string(),
        ));
    }
    Ok(())
}

fn require_professor(auth: &AuthenticatedUser) -> Result<(), AppError> {
    if auth.claims().role != UserRole::Professor {
        return Err(AppError::Forbidden(
            "Only professors can perform this action".to_string(),
        ));
    }
    Ok(())
}

fn require_student(auth: &AuthenticatedUser) -> Result<(), AppError> {
    if auth.claims().role != UserRole::Student {
        return Err(AppError::Forbidden(
            "Only students can perform this action".to_string(),
        ));
    }
    Ok(())
}

fn require_professor_or_director(auth: &AuthenticatedUser) -> Result<(), AppError> {
    match auth.claims().role {
        UserRole::Professor | UserRole::Director => Ok(()),
        _ => Err(AppError::Forbidden(
            "Only professors and directors can perform this action".to_string(),
        )),
    }
}

// ═══════════════════════════════════════════════════════════════
//  Course Types
// ═══════════════════════════════════════════════════════════════

pub async fn list_course_types(
    pool: web::Data<PgPool>,
    _auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    let types = services::list_course_types(pool.get_ref()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(types)))
}

pub async fn create_course_type(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    body: web::Json<CreateCourseTypeDto>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let course_type = services::create_course_type(pool.get_ref(), body.into_inner()).await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(course_type)))
}

pub async fn delete_course_type(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    services::delete_course_type(pool.get_ref(), path.into_inner()).await?;
    Ok(HttpResponse::NoContent().finish())
}

// ═══════════════════════════════════════════════════════════════
//  Courses
// ═══════════════════════════════════════════════════════════════

pub async fn list_courses(
    pool: web::Data<PgPool>,
    _auth: AuthenticatedUser,
    query: web::Query<CourseFilter>,
) -> Result<HttpResponse, AppError> {
    let courses = services::list_courses(pool.get_ref(), query.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(courses)))
}

pub async fn get_course(
    pool: web::Data<PgPool>,
    _auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    let course = services::get_course(pool.get_ref(), path.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(course)))
}

#[derive(Deserialize)]
pub struct MyCourseQuery {
    pub status: Option<String>,
}

pub async fn my_courses(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    query: web::Query<MyCourseQuery>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let courses =
        services::my_courses(pool.get_ref(), auth.user_id(), query.into_inner().status).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(courses)))
}

pub async fn enrolled_courses(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let courses = services::enrolled_courses(pool.get_ref(), auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(courses)))
}

pub async fn create_course(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    body: web::Json<CreateCourseDto>,
    notifier: web::Data<NotificationClient>,
) -> Result<HttpResponse, AppError> {
    require_professor_or_director(&auth)?;
    let course = services::create_course(
        pool.get_ref(),
        body.into_inner(),
        auth.user_id(),
        &auth.claims().role,
        notifier.get_ref(),
    )
    .await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(course)))
}

pub async fn update_course(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<UpdateCourseDto>,
    notifier: web::Data<NotificationClient>,
) -> Result<HttpResponse, AppError> {
    require_professor_or_director(&auth)?;
    let course = services::update_course(
        pool.get_ref(),
        path.into_inner(),
        body.into_inner(),
        auth.user_id(),
        &auth.claims().role,
        notifier.get_ref(),
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(course)))
}

pub async fn delete_course(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    notifier: web::Data<NotificationClient>,
) -> Result<HttpResponse, AppError> {
    require_professor_or_director(&auth)?;
    services::delete_course(
        pool.get_ref(),
        path.into_inner(),
        auth.user_id(),
        &auth.claims().role,
        notifier.get_ref(),
    )
    .await?;
    Ok(HttpResponse::NoContent().finish())
}

pub async fn publish_course(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_professor_or_director(&auth)?;
    let course = services::publish_course(
        pool.get_ref(),
        path.into_inner(),
        auth.user_id(),
        &auth.claims().role,
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::with_message(course, "Course published successfully")))
}

pub async fn complete_course(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    notifier: web::Data<NotificationClient>,
) -> Result<HttpResponse, AppError> {
    require_professor_or_director(&auth)?;
    let course = services::complete_course(
        pool.get_ref(),
        path.into_inner(),
        auth.user_id(),
        &auth.claims().role,
        notifier.get_ref(),
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::with_message(course, "Course completed successfully")))
}

// ═══════════════════════════════════════════════════════════════
//  Lessons
// ═══════════════════════════════════════════════════════════════

pub async fn list_lessons(
    pool: web::Data<PgPool>,
    _auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    let lessons = services::list_lessons(pool.get_ref(), path.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(lessons)))
}

pub async fn create_lesson(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<CreateLessonDto>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let lesson = services::create_lesson(
        pool.get_ref(),
        path.into_inner(),
        body.into_inner(),
        auth.user_id(),
    )
    .await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(lesson)))
}

pub async fn get_lesson(
    pool: web::Data<PgPool>,
    _auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
) -> Result<HttpResponse, AppError> {
    let (_course_id, lesson_id) = path.into_inner();
    let lesson = services::get_lesson(pool.get_ref(), lesson_id).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(lesson)))
}

pub async fn update_lesson(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
    body: web::Json<UpdateLessonDto>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let (course_id, lesson_id) = path.into_inner();
    let lesson = services::update_lesson(
        pool.get_ref(),
        course_id,
        lesson_id,
        body.into_inner(),
        auth.user_id(),
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(lesson)))
}

pub async fn delete_lesson(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let (course_id, lesson_id) = path.into_inner();
    services::delete_lesson(pool.get_ref(), course_id, lesson_id, auth.user_id()).await?;
    Ok(HttpResponse::NoContent().finish())
}

// ═══════════════════════════════════════════════════════════════
//  Enrollments
// ═══════════════════════════════════════════════════════════════

pub async fn my_enrollments(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let enrollments = services::my_enrollments(pool.get_ref(), auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(enrollments)))
}

pub async fn enroll(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    notifier: web::Data<NotificationClient>,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let enrollment =
        services::enroll(pool.get_ref(), path.into_inner(), auth.user_id(), notifier.get_ref()).await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(enrollment)))
}

pub async fn unenroll(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    services::unenroll(pool.get_ref(), path.into_inner(), auth.user_id()).await?;
    Ok(HttpResponse::NoContent().finish())
}

pub async fn list_enrollments(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    let enrollments = services::list_enrollments(
        pool.get_ref(),
        path.into_inner(),
        auth.user_id(),
        &auth.claims().role,
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(enrollments)))
}

pub async fn accept_enrollment(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
    notifier: web::Data<NotificationClient>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let (course_id, enrollment_id) = path.into_inner();
    let enrollment = services::accept_enrollment(
        pool.get_ref(),
        course_id,
        enrollment_id,
        auth.user_id(),
        notifier.get_ref(),
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(enrollment)))
}

pub async fn reject_enrollment(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
    body: web::Json<RejectEnrollmentDto>,
    notifier: web::Data<NotificationClient>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let (course_id, enrollment_id) = path.into_inner();
    let enrollment = services::reject_enrollment(
        pool.get_ref(),
        course_id,
        enrollment_id,
        body.into_inner(),
        auth.user_id(),
        notifier.get_ref(),
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(enrollment)))
}

// ═══════════════════════════════════════════════════════════════
//  Materials
// ═══════════════════════════════════════════════════════════════

pub async fn list_materials(
    pool: web::Data<PgPool>,
    _auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
) -> Result<HttpResponse, AppError> {
    let (course_id, lesson_id) = path.into_inner();
    let materials = services::list_materials(pool.get_ref(), course_id, lesson_id).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(materials)))
}

pub async fn upload_pdf(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
    upload_dir: web::Data<String>,
    mut payload: Multipart,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let (course_id, lesson_id) = path.into_inner();

    let mut title: Option<String> = None;
    let mut file_bytes: Option<Vec<u8>> = None;

    while let Some(Ok(mut field)) = payload.next().await {
        let field_name = field
            .content_disposition()
            .and_then(|cd| cd.get_name().map(|s| s.to_string()))
            .unwrap_or_default();

        match field_name.as_str() {
            "title" => {
                let mut data = Vec::new();
                while let Some(Ok(chunk)) = field.next().await {
                    data.extend_from_slice(&chunk);
                }
                title = Some(String::from_utf8_lossy(&data).to_string());
            }
            "file" => {
                // Validate content type
                let content_type = field.content_type().map(|ct| ct.to_string());
                if content_type.as_deref() != Some("application/pdf") {
                    return Err(AppError::BadRequest(
                        "Only PDF files are allowed".to_string(),
                    ));
                }

                let mut data = Vec::new();
                while let Some(Ok(chunk)) = field.next().await {
                    data.extend_from_slice(&chunk);
                }

                // Max 50MB
                if data.len() > 50 * 1024 * 1024 {
                    return Err(AppError::BadRequest(
                        "File size must be less than 50MB".to_string(),
                    ));
                }

                file_bytes = Some(data);
            }
            _ => {}
        }
    }

    let title = title.ok_or_else(|| {
        AppError::BadRequest("Missing 'title' field in form data".to_string())
    })?;
    let file_bytes = file_bytes.ok_or_else(|| {
        AppError::BadRequest("Missing 'file' field in form data".to_string())
    })?;

    let material = services::upload_pdf(
        pool.get_ref(),
        course_id,
        lesson_id,
        auth.user_id(),
        title,
        &file_bytes,
        &upload_dir,
    )
    .await?;

    Ok(HttpResponse::Created().json(ApiResponse::success(material)))
}

pub async fn add_youtube_material(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
    body: web::Json<AddYoutubeMaterialDto>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let (course_id, lesson_id) = path.into_inner();
    let material = services::add_youtube_material(
        pool.get_ref(),
        course_id,
        lesson_id,
        auth.user_id(),
        body.into_inner(),
    )
    .await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(material)))
}

pub async fn download_material(
    pool: web::Data<PgPool>,
    _auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid, Uuid)>,
    upload_dir: web::Data<String>,
) -> Result<HttpResponse, AppError> {
    let (_course_id, _lesson_id, material_id) = path.into_inner();
    let material = services::get_material_for_download(pool.get_ref(), material_id).await?;

    let relative_path = material.file_path.ok_or_else(|| {
        AppError::InternalError("File path not found for this material".to_string())
    })?;

    let full_path = format!("{}/{}", upload_dir.get_ref(), relative_path);
    let file_bytes = tokio::fs::read(&full_path).await.map_err(|e| {
        log::error!("Failed to read file {}: {e}", full_path);
        AppError::NotFound("File not found on disk".to_string())
    })?;

    Ok(HttpResponse::Ok()
        .content_type("application/pdf")
        .insert_header((
            "Content-Disposition",
            format!("attachment; filename=\"{}.pdf\"", material.title),
        ))
        .body(file_bytes))
}

pub async fn delete_material(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid, Uuid)>,
    upload_dir: web::Data<String>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let (course_id, _lesson_id, material_id) = path.into_inner();
    services::delete_material(
        pool.get_ref(),
        course_id,
        material_id,
        auth.user_id(),
        &upload_dir,
    )
    .await?;
    Ok(HttpResponse::NoContent().finish())
}

// ═══════════════════════════════════════════════════════════════
//  Professor Ratings
// ═══════════════════════════════════════════════════════════════

pub async fn rate_professor(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<RateProfessorDto>,
) -> Result<HttpResponse, AppError> {
    if auth.claims().role != UserRole::Student {
        return Err(AppError::Forbidden(
            "Only students can rate professors".to_string(),
        ));
    }
    services::rate_professor(pool.get_ref(), path.into_inner(), auth.user_id(), body.rating).await?;
    Ok(HttpResponse::Ok().json(serde_json::json!({"success": true, "message": "Rating submitted successfully"})))
}

pub async fn get_my_rating(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    let dto = services::get_my_rating(pool.get_ref(), path.into_inner(), auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(dto)))
}

// ═══════════════════════════════════════════════════════════════
//  Reports (director only)
// ═══════════════════════════════════════════════════════════════

pub async fn report_course_type_counts(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let data = services::report_course_type_counts(pool.get_ref()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(data)))
}

pub async fn report_course_type_completions(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let data = services::report_course_type_completions(pool.get_ref()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(data)))
}

pub async fn report_professor_avg_grades(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let data = services::report_professor_avg_grades(pool.get_ref()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(data)))
}

pub async fn report_dropout_by_level(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let data = services::report_dropout_by_level(pool.get_ref()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(data)))
}

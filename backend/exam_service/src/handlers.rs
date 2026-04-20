use actix_web::{web, HttpResponse};
use shared::errors::AppError;
use shared::models::{
    CreateExamBulkQuestionsDto, CreateExamDto, CreateExamQuestionDto, CreateQuizBulkDto,
    CreateQuizQuestionDto, ExamFilter, SubmitExamDto, SubmitQuizDto, UpdateExamDto, UserRole,
};
use shared::{ApiResponse, AuthenticatedUser, NotificationClient};
use sqlx::PgPool;
use uuid::Uuid;

use crate::services;

// ═══════════════════════════════════════════════════════════════
//  Helpers
// ═══════════════════════════════════════════════════════════════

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

fn require_director(auth: &AuthenticatedUser) -> Result<(), AppError> {
    if auth.claims().role != UserRole::Director {
        return Err(AppError::Forbidden(
            "Only the director can perform this action".to_string(),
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
//  Quiz — Professor endpoints
// ═══════════════════════════════════════════════════════════════

pub async fn get_quiz_professor(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let lesson_id = path.into_inner();
    let quiz = services::get_quiz_for_professor(pool.get_ref(), lesson_id, auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(quiz)))
}

pub async fn add_quiz_question(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<CreateQuizQuestionDto>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let lesson_id = path.into_inner();
    let question = services::add_quiz_question(
        pool.get_ref(),
        lesson_id,
        body.into_inner(),
        auth.user_id(),
    )
    .await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(question)))
}

pub async fn delete_quiz_question(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let (lesson_id, question_id) = path.into_inner();
    services::delete_quiz_question(pool.get_ref(), lesson_id, question_id, auth.user_id()).await?;
    Ok(HttpResponse::NoContent().finish())
}

pub async fn delete_quiz(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let lesson_id = path.into_inner();
    services::delete_quiz(pool.get_ref(), lesson_id, auth.user_id()).await?;
    Ok(HttpResponse::NoContent().finish())
}

pub async fn add_quiz_questions_bulk(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<CreateQuizBulkDto>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let lesson_id = path.into_inner();
    let quiz = services::add_quiz_questions_bulk(
        pool.get_ref(),
        lesson_id,
        body.into_inner(),
        auth.user_id(),
    )
    .await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(quiz)))
}

// ═══════════════════════════════════════════════════════════════
//  Quiz — Student endpoints
// ═══════════════════════════════════════════════════════════════

pub async fn get_quiz_student(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let lesson_id = path.into_inner();
    let quiz = services::get_quiz_for_student(pool.get_ref(), lesson_id, auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(quiz)))
}

pub async fn submit_quiz(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<SubmitQuizDto>,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let lesson_id = path.into_inner();
    let result = services::submit_quiz(
        pool.get_ref(),
        lesson_id,
        auth.user_id(),
        body.into_inner(),
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(result)))
}

// ═══════════════════════════════════════════════════════════════
//  Exam — CRUD (Professor)
// ═══════════════════════════════════════════════════════════════

pub async fn create_exam(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    body: web::Json<CreateExamDto>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let exam = services::create_exam(pool.get_ref(), body.into_inner(), auth.user_id()).await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(exam)))
}

pub async fn create_exam_director(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    body: web::Json<CreateExamDto>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let exam = services::create_exam_director(pool.get_ref(), body.into_inner()).await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(exam)))
}

pub async fn update_exam(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<UpdateExamDto>,
) -> Result<HttpResponse, AppError> {
    require_professor_or_director(&auth)?;
    let exam = services::update_exam(
        pool.get_ref(),
        path.into_inner(),
        body.into_inner(),
        auth.user_id(),
        &auth.claims().role,
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(exam)))
}

pub async fn delete_exam(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_professor_or_director(&auth)?;
    services::delete_exam(pool.get_ref(), path.into_inner(), auth.user_id(), &auth.claims().role).await?;
    Ok(HttpResponse::NoContent().finish())
}

pub async fn publish_exam(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let exam = services::publish_exam(pool.get_ref(), path.into_inner(), auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::with_message(exam, "Exam published successfully")))
}

pub async fn list_my_exams(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let exams = services::list_my_exams(pool.get_ref(), auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(exams)))
}

// ═══════════════════════════════════════════════════════════════
//  Exam — Questions (Professor)
// ═══════════════════════════════════════════════════════════════

pub async fn add_exam_question(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<CreateExamQuestionDto>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let exam_id = path.into_inner();
    let question = services::add_exam_question(
        pool.get_ref(),
        exam_id,
        body.into_inner(),
        auth.user_id(),
    )
    .await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(question)))
}

pub async fn delete_exam_question(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<(Uuid, Uuid)>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let (exam_id, question_id) = path.into_inner();
    services::delete_exam_question(pool.get_ref(), exam_id, question_id, auth.user_id()).await?;
    Ok(HttpResponse::NoContent().finish())
}

pub async fn get_exam_questions_professor(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let exam_id = path.into_inner();
    let questions =
        services::get_exam_questions_professor(pool.get_ref(), exam_id, auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(questions)))
}

pub async fn add_exam_questions_bulk(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<CreateExamBulkQuestionsDto>,
) -> Result<HttpResponse, AppError> {
    require_professor(&auth)?;
    let exam_id = path.into_inner();
    let questions = services::add_exam_questions_bulk(
        pool.get_ref(),
        exam_id,
        body.into_inner(),
        auth.user_id(),
    )
    .await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(questions)))
}

// ═══════════════════════════════════════════════════════════════
//  Exam — Listing / Details (any authenticated)
// ═══════════════════════════════════════════════════════════════

pub async fn list_exams(
    pool: web::Data<PgPool>,
    _auth: AuthenticatedUser,
    query: web::Query<ExamFilter>,
) -> Result<HttpResponse, AppError> {
    let exams = services::list_exams(pool.get_ref(), query.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(exams)))
}

pub async fn get_exam(
    pool: web::Data<PgPool>,
    _auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    let exam = services::get_exam(pool.get_ref(), path.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(exam)))
}

// ═══════════════════════════════════════════════════════════════
//  Exam — Student enrollment & taking
// ═══════════════════════════════════════════════════════════════

pub async fn list_available_exams(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    query: web::Query<ExamFilter>,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let exams = services::list_available_exams(
        pool.get_ref(),
        auth.user_id(),
        query.into_inner(),
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(exams)))
}

pub async fn enroll_in_exam(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let enrollment =
        services::enroll_in_exam(pool.get_ref(), path.into_inner(), auth.user_id()).await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(enrollment)))
}

pub async fn cancel_exam_enrollment(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    services::cancel_exam_enrollment(pool.get_ref(), path.into_inner(), auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::<()>::with_message((), "Enrollment cancelled")))
}

pub async fn my_exam_enrollments(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let enrollments = services::my_exam_enrollments(pool.get_ref(), auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(enrollments)))
}

pub async fn start_exam(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let questions =
        services::start_exam(pool.get_ref(), path.into_inner(), auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(questions)))
}

pub async fn submit_exam(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<SubmitExamDto>,
) -> Result<HttpResponse, AppError> {
    require_student(&auth)?;
    let result = services::submit_exam(
        pool.get_ref(),
        path.into_inner(),
        auth.user_id(),
        body.into_inner(),
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(result)))
}

// ═══════════════════════════════════════════════════════════════
//  Exam — Director / Results
// ═══════════════════════════════════════════════════════════════

pub async fn get_exam_results(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let results = services::get_exam_results(pool.get_ref(), path.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(results)))
}

pub async fn complete_exam(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    notifier: web::Data<NotificationClient>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let exam = services::complete_exam(pool.get_ref(), path.into_inner(), notifier.get_ref()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::with_message(
        exam,
        "Exam completed. Results can now be sent to students.",
    )))
}

pub async fn get_exam_enrollments(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_professor_or_director(&auth)?;
    let enrollments = services::get_exam_enrollments(
        pool.get_ref(),
        path.into_inner(),
        auth.user_id(),
        &auth.claims().role,
    )
    .await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(enrollments)))
}

// ═══════════════════════════════════════════════════════════════
//  Reports (director only)
// ═══════════════════════════════════════════════════════════════

pub async fn report_exam_course_type_counts(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let data = services::report_exam_course_type_counts(pool.get_ref()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(data)))
}

pub async fn report_exam_course_type_passes(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let data = services::report_exam_course_type_passes(pool.get_ref()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(data)))
}

pub async fn report_professor_exam_pass_rates(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let data = services::report_professor_exam_pass_rates(pool.get_ref()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(data)))
}

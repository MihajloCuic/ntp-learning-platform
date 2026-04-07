use actix_web::{web, HttpResponse};
use shared::errors::AppError;
use shared::{ApiResponse, AuthenticatedUser};

use crate::models::{CreateBulkNotificationDto, CreateNotificationDto, NotificationFilter};
use crate::services;

// ═══════════════════════════════════════════════════════════════
//  Internal API (called by other services, no JWT auth)
// ═══════════════════════════════════════════════════════════════

pub async fn create_notification_internal(
    db: web::Data<mongodb::Database>,
    body: web::Json<CreateNotificationDto>,
) -> Result<HttpResponse, AppError> {
    let notification = services::create_notification(db.get_ref(), body.into_inner()).await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(notification)))
}

pub async fn create_bulk_notifications_internal(
    db: web::Data<mongodb::Database>,
    body: web::Json<CreateBulkNotificationDto>,
) -> Result<HttpResponse, AppError> {
    let count = services::create_bulk_notifications(db.get_ref(), body.into_inner()).await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(
        serde_json::json!({ "created": count }),
    )))
}

// ═══════════════════════════════════════════════════════════════
//  User-facing API (JWT required)
// ═══════════════════════════════════════════════════════════════

pub async fn get_my_notifications(
    db: web::Data<mongodb::Database>,
    auth: AuthenticatedUser,
    query: web::Query<NotificationFilter>,
) -> Result<HttpResponse, AppError> {
    let user_id = auth.user_id().to_string();
    let notifications =
        services::get_notifications(db.get_ref(), &user_id, query.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(notifications)))
}

pub async fn get_unread_count(
    db: web::Data<mongodb::Database>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    let user_id = auth.user_id().to_string();
    let count = services::get_unread_count(db.get_ref(), &user_id).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(count)))
}

pub async fn mark_as_read(
    db: web::Data<mongodb::Database>,
    auth: AuthenticatedUser,
    path: web::Path<String>,
) -> Result<HttpResponse, AppError> {
    let user_id = auth.user_id().to_string();
    let notification_id = path.into_inner();
    services::mark_as_read(db.get_ref(), &notification_id, &user_id).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::<()>::with_message((), "Marked as read")))
}

pub async fn mark_all_as_read(
    db: web::Data<mongodb::Database>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    let user_id = auth.user_id().to_string();
    let count = services::mark_all_as_read(db.get_ref(), &user_id).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(
        serde_json::json!({ "updated": count }),
    )))
}

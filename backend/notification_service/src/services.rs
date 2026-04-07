use mongodb::bson::oid::ObjectId;
use shared::errors::AppError;

use crate::models::{
    CreateBulkNotificationDto, CreateNotificationDto, NotificationFilter, NotificationResponse,
    UnreadCount,
};
use crate::repository;

pub async fn create_notification(
    db: &mongodb::Database,
    dto: CreateNotificationDto,
) -> Result<NotificationResponse, AppError> {
    if dto.title.trim().is_empty() {
        return Err(AppError::BadRequest("Title is required".to_string()));
    }
    if dto.message.trim().is_empty() {
        return Err(AppError::BadRequest("Message is required".to_string()));
    }
    if dto.user_id.trim().is_empty() {
        return Err(AppError::BadRequest("User ID is required".to_string()));
    }

    let notification = repository::insert(db, &dto).await.map_err(|e| {
        log::error!("Failed to create notification: {e}");
        AppError::InternalError("Failed to create notification".to_string())
    })?;

    Ok(notification.into())
}

pub async fn create_bulk_notifications(
    db: &mongodb::Database,
    dto: CreateBulkNotificationDto,
) -> Result<u64, AppError> {
    if dto.user_ids.is_empty() {
        return Err(AppError::BadRequest("At least one user ID is required".to_string()));
    }
    if dto.title.trim().is_empty() {
        return Err(AppError::BadRequest("Title is required".to_string()));
    }
    if dto.message.trim().is_empty() {
        return Err(AppError::BadRequest("Message is required".to_string()));
    }

    let count = repository::insert_bulk(
        db,
        &dto.user_ids,
        &dto.notification_type,
        &dto.title,
        &dto.message,
        &dto.metadata,
    )
    .await
    .map_err(|e| {
        log::error!("Failed to create bulk notifications: {e}");
        AppError::InternalError("Failed to create notifications".to_string())
    })?;

    Ok(count)
}

pub async fn get_notifications(
    db: &mongodb::Database,
    user_id: &str,
    filter: NotificationFilter,
) -> Result<Vec<NotificationResponse>, AppError> {
    let notifications = repository::find_by_user(db, user_id, &filter)
        .await
        .map_err(|e| {
            log::error!("Failed to fetch notifications: {e}");
            AppError::InternalError("Failed to fetch notifications".to_string())
        })?;

    Ok(notifications.into_iter().map(|n| n.into()).collect())
}

pub async fn get_unread_count(
    db: &mongodb::Database,
    user_id: &str,
) -> Result<UnreadCount, AppError> {
    let count = repository::count_unread(db, user_id).await.map_err(|e| {
        log::error!("Failed to count unread: {e}");
        AppError::InternalError("Failed to count unread notifications".to_string())
    })?;

    Ok(UnreadCount { count })
}

pub async fn mark_as_read(
    db: &mongodb::Database,
    notification_id: &str,
    user_id: &str,
) -> Result<(), AppError> {
    let oid = ObjectId::parse_str(notification_id).map_err(|_| {
        AppError::BadRequest("Invalid notification ID format".to_string())
    })?;

    let modified = repository::mark_as_read(db, &oid, user_id).await.map_err(|e| {
        log::error!("Failed to mark as read: {e}");
        AppError::InternalError("Failed to update notification".to_string())
    })?;

    if !modified {
        return Err(AppError::NotFound("Notification not found".to_string()));
    }
    Ok(())
}

pub async fn mark_all_as_read(
    db: &mongodb::Database,
    user_id: &str,
) -> Result<u64, AppError> {
    repository::mark_all_as_read(db, user_id).await.map_err(|e| {
        log::error!("Failed to mark all as read: {e}");
        AppError::InternalError("Failed to update notifications".to_string())
    })
}

/// Background task: cleanup expired notifications
pub async fn cleanup_expired_notifications(db: &mongodb::Database) {
    match repository::cleanup_expired(db).await {
        Ok(count) => {
            if count > 0 {
                log::info!("Cleaned up {count} expired notifications");
            }
        }
        Err(e) => {
            log::error!("Failed to cleanup notifications: {e}");
        }
    }
}

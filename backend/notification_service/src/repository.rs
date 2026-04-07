use chrono::Utc;
use mongodb::bson::{doc, oid::ObjectId};
use mongodb::options::FindOptions;
use mongodb::Collection;

use crate::models::{CreateNotificationDto, Notification, NotificationFilter, NotificationType};

fn chrono_to_bson(dt: chrono::DateTime<Utc>) -> mongodb::bson::DateTime {
    mongodb::bson::DateTime::from_millis(dt.timestamp_millis())
}

const COLLECTION_NAME: &str = "notifications";

pub fn get_collection(db: &mongodb::Database) -> Collection<Notification> {
    db.collection::<Notification>(COLLECTION_NAME)
}

pub async fn insert(
    db: &mongodb::Database,
    dto: &CreateNotificationDto,
) -> Result<Notification, mongodb::error::Error> {
    let col = get_collection(db);

    let notification = Notification {
        id: None,
        user_id: dto.user_id.clone(),
        notification_type: dto.notification_type.clone(),
        title: dto.title.clone(),
        message: dto.message.clone(),
        is_read: false,
        read_at: None,
        created_at: Utc::now(),
        metadata: dto.metadata.clone(),
    };

    let result = col.insert_one(&notification).await?;
    let inserted_id = result.inserted_id.as_object_id();

    Ok(Notification {
        id: inserted_id,
        ..notification
    })
}

pub async fn insert_bulk(
    db: &mongodb::Database,
    user_ids: &[String],
    notification_type: &NotificationType,
    title: &str,
    message: &str,
    metadata: &Option<serde_json::Value>,
) -> Result<u64, mongodb::error::Error> {
    let col = get_collection(db);
    let now = Utc::now();

    let docs: Vec<Notification> = user_ids
        .iter()
        .map(|uid| Notification {
            id: None,
            user_id: uid.clone(),
            notification_type: notification_type.clone(),
            title: title.to_string(),
            message: message.to_string(),
            is_read: false,
            read_at: None,
            created_at: now,
            metadata: metadata.clone(),
        })
        .collect();

    let result = col.insert_many(&docs).await?;
    Ok(result.inserted_ids.len() as u64)
}

pub async fn find_by_user(
    db: &mongodb::Database,
    user_id: &str,
    filter: &NotificationFilter,
) -> Result<Vec<Notification>, mongodb::error::Error> {
    let col = get_collection(db);

    let mut query = doc! { "user_id": user_id };

    if let Some(is_read) = filter.is_read {
        query.insert("is_read", is_read);
    }

    if let Some(ref ntype) = filter.notification_type {
        let type_str = serde_json::to_value(ntype)
            .ok()
            .and_then(|v| v.as_str().map(|s| s.to_string()));
        if let Some(ts) = type_str {
            query.insert("notification_type", ts);
        }
    }

    let limit = filter.limit.unwrap_or(50);
    let skip = filter.offset.unwrap_or(0);

    let options = FindOptions::builder()
        .sort(doc! { "created_at": -1 })
        .limit(limit)
        .skip(skip)
        .build();

    let mut cursor = col.find(query).with_options(options).await?;

    let mut notifications = Vec::new();
    use futures_util::StreamExt;
    while let Some(result) = cursor.next().await {
        if let Ok(notification) = result {
            notifications.push(notification);
        }
    }

    Ok(notifications)
}

pub async fn count_unread(
    db: &mongodb::Database,
    user_id: &str,
) -> Result<u64, mongodb::error::Error> {
    let col = get_collection(db);
    col.count_documents(doc! { "user_id": user_id, "is_read": false })
        .await
}

pub async fn mark_as_read(
    db: &mongodb::Database,
    notification_id: &ObjectId,
    user_id: &str,
) -> Result<bool, mongodb::error::Error> {
    let col = get_collection(db);
    let now = chrono_to_bson(Utc::now());
    let result = col
        .update_one(
            doc! { "_id": notification_id, "user_id": user_id },
            doc! { "$set": { "is_read": true, "read_at": now } },
        )
        .await?;
    Ok(result.modified_count > 0)
}

pub async fn mark_all_as_read(
    db: &mongodb::Database,
    user_id: &str,
) -> Result<u64, mongodb::error::Error> {
    let col = get_collection(db);
    let now = chrono_to_bson(Utc::now());
    let result = col
        .update_many(
            doc! { "user_id": user_id, "is_read": false },
            doc! { "$set": { "is_read": true, "read_at": now } },
        )
        .await?;
    Ok(result.modified_count)
}

/// Delete read notifications older than 1 day, unread older than 30 days
pub async fn cleanup_expired(db: &mongodb::Database) -> Result<u64, mongodb::error::Error> {
    let col = get_collection(db);

    let one_day_ago = chrono_to_bson(Utc::now() - chrono::Duration::days(1));
    let thirty_days_ago = chrono_to_bson(Utc::now() - chrono::Duration::days(30));

    // Read notifications: read_at older than 1 day
    let read_result = col
        .delete_many(doc! {
            "is_read": true,
            "read_at": { "$lt": one_day_ago }
        })
        .await?;

    // Unread notifications: created_at older than 30 days
    let unread_result = col
        .delete_many(doc! {
            "is_read": false,
            "created_at": { "$lt": thirty_days_ago }
        })
        .await?;

    Ok(read_result.deleted_count + unread_result.deleted_count)
}

pub async fn create_indexes(db: &mongodb::Database) -> Result<(), mongodb::error::Error> {
    use mongodb::IndexModel;

    let col = get_collection(db);

    let indexes = vec![
        IndexModel::builder()
            .keys(doc! { "user_id": 1, "created_at": -1 })
            .build(),
        IndexModel::builder()
            .keys(doc! { "user_id": 1, "is_read": 1 })
            .build(),
        // For cleanup queries
        IndexModel::builder()
            .keys(doc! { "is_read": 1, "read_at": 1 })
            .build(),
        IndexModel::builder()
            .keys(doc! { "is_read": 1, "created_at": 1 })
            .build(),
    ];

    col.create_indexes(indexes).await?;
    Ok(())
}

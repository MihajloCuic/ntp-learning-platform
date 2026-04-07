use serde::Serialize;
use serde_json::Value;

#[derive(Clone)]
pub struct NotificationClient {
    base_url: String,
    client: reqwest::Client,
}

#[derive(Serialize)]
struct CreateNotificationBody {
    user_id: String,
    notification_type: String,
    title: String,
    message: String,
    #[serde(skip_serializing_if = "Option::is_none")]
    metadata: Option<Value>,
}

#[derive(Serialize)]
struct CreateBulkNotificationBody {
    user_ids: Vec<String>,
    notification_type: String,
    title: String,
    message: String,
    #[serde(skip_serializing_if = "Option::is_none")]
    metadata: Option<Value>,
}

impl NotificationClient {
    pub fn new(base_url: String) -> Self {
        Self {
            base_url,
            client: reqwest::Client::new(),
        }
    }

    /// Send a notification to a single user. Fire-and-forget — logs errors but doesn't fail.
    pub async fn notify(
        &self,
        user_id: &uuid::Uuid,
        notification_type: &str,
        title: &str,
        message: &str,
        metadata: Option<Value>,
    ) {
        let body = CreateNotificationBody {
            user_id: user_id.to_string(),
            notification_type: notification_type.to_string(),
            title: title.to_string(),
            message: message.to_string(),
            metadata,
        };

        let url = format!("{}/api/internal/notifications", self.base_url);
        match self.client.post(&url).json(&body).send().await {
            Ok(resp) if resp.status().is_success() => {
                log::debug!("Notification sent: {} -> {}", notification_type, user_id);
            }
            Ok(resp) => {
                log::warn!(
                    "Notification service returned {}: {}",
                    resp.status(),
                    resp.text().await.unwrap_or_default()
                );
            }
            Err(e) => {
                log::warn!("Failed to send notification: {e}");
            }
        }
    }

    /// Send the same notification to multiple users. Fire-and-forget.
    pub async fn notify_bulk(
        &self,
        user_ids: &[uuid::Uuid],
        notification_type: &str,
        title: &str,
        message: &str,
        metadata: Option<Value>,
    ) {
        if user_ids.is_empty() {
            return;
        }

        let body = CreateBulkNotificationBody {
            user_ids: user_ids.iter().map(|id| id.to_string()).collect(),
            notification_type: notification_type.to_string(),
            title: title.to_string(),
            message: message.to_string(),
            metadata,
        };

        let url = format!("{}/api/internal/notifications/bulk", self.base_url);
        match self.client.post(&url).json(&body).send().await {
            Ok(resp) if resp.status().is_success() => {
                log::debug!(
                    "Bulk notification sent: {} -> {} users",
                    notification_type,
                    user_ids.len()
                );
            }
            Ok(resp) => {
                log::warn!(
                    "Notification service returned {}: {}",
                    resp.status(),
                    resp.text().await.unwrap_or_default()
                );
            }
            Err(e) => {
                log::warn!("Failed to send bulk notification: {e}");
            }
        }
    }
}

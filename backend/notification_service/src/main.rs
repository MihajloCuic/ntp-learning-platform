mod handlers;
mod models;
mod repository;
mod services;

use actix_web::{middleware, web, App, HttpServer};
use mongodb::Client;
use std::time::Duration;

#[actix_web::main]
async fn main() -> std::io::Result<()> {
    env_logger::init();

    let mongo_url =
        std::env::var("MONGO_URL").expect("MONGO_URL must be set");
    let service_port: u16 = std::env::var("SERVICE_PORT")
        .unwrap_or_else(|_| "8080".to_string())
        .parse()
        .expect("SERVICE_PORT must be a valid port number");

    log::info!("Connecting to MongoDB...");
    let client = Client::with_uri_str(&mongo_url)
        .await
        .expect("Failed to connect to MongoDB");

    let db = client.database("ntp-learning-platform-notifications");

    // Create indexes for efficient queries
    log::info!("Creating indexes...");
    repository::create_indexes(&db)
        .await
        .expect("Failed to create indexes");

    // Background task: cleanup expired notifications every 1 hour
    // Read notifications: deleted 1 day after being read
    // Unread notifications: deleted after 30 days
    let bg_db = db.clone();
    tokio::spawn(async move {
        let mut interval = tokio::time::interval(Duration::from_secs(3600));
        loop {
            interval.tick().await;
            services::cleanup_expired_notifications(&bg_db).await;
        }
    });

    log::info!("Starting notification_service on port {service_port}...");

    HttpServer::new(move || {
        App::new()
            .app_data(web::Data::new(db.clone()))
            .wrap(middleware::Logger::default())
            // ── Internal API (called by other services) ──
            .service(
                web::scope("/api/internal/notifications")
                    .route("", web::post().to(handlers::create_notification_internal))
                    .route(
                        "/bulk",
                        web::post().to(handlers::create_bulk_notifications_internal),
                    ),
            )
            // ── User-facing API (JWT required) ──
            .service(
                web::scope("/api/notifications")
                    .route("", web::get().to(handlers::get_my_notifications))
                    .route("/unread-count", web::get().to(handlers::get_unread_count))
                    .route("/read-all", web::put().to(handlers::mark_all_as_read))
                    .route("/{id}/read", web::put().to(handlers::mark_as_read)),
            )
    })
    .bind(format!("0.0.0.0:{service_port}"))?
    .run()
    .await
}

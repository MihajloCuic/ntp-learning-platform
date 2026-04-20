mod handlers;
mod repository;
mod services;

use actix_web::{middleware, web, App, HttpServer};
use shared::{AppConfig, NotificationClient};
use sqlx::postgres::PgPoolOptions;

#[actix_web::main]
async fn main() -> std::io::Result<()> {
    env_logger::init();

    let config = AppConfig::from_env();

    log::info!("Connecting to database...");
    let pool = PgPoolOptions::new()
        .max_connections(5)
        .connect(&config.database_url)
        .await
        .expect("Failed to connect to database");

    log::info!("Running migrations...");
    sqlx::migrate!("./migrations")
        .run(&pool)
        .await
        .expect("Failed to run migrations");

    // Notification client
    let notification_url = std::env::var("NOTIFICATION_SERVICE_URL")
        .unwrap_or_else(|_| "http://localhost:8085".to_string());
    let notifier = NotificationClient::new(notification_url);

    // Ensure uploads directory exists
    let upload_dir =
        std::env::var("UPLOAD_DIR").unwrap_or_else(|_| "/app/uploads".to_string());
    tokio::fs::create_dir_all(&upload_dir)
        .await
        .expect("Failed to create uploads directory");

    log::info!(
        "Starting course_service on port {}...",
        config.service_port
    );

    let upload_dir_data = upload_dir.clone();
    HttpServer::new(move || {
        App::new()
            .app_data(web::Data::new(pool.clone()))
            .app_data(web::Data::new(notifier.clone()))
            .app_data(web::Data::new(upload_dir_data.clone()))
            .wrap(middleware::Logger::default())
            // ── Course Types ──
            .service(
                web::scope("/api/course-types")
                    .route("", web::get().to(handlers::list_course_types))
                    .route("", web::post().to(handlers::create_course_type))
                    .route("/{id}", web::delete().to(handlers::delete_course_type)),
            )
            // ── Materials (MUST be before /api/courses to avoid prefix conflict) ──
            .service(
                web::scope("/api/courses/{course_id}/lessons/{lesson_id}/materials")
                    .route("", web::get().to(handlers::list_materials))
                    .route("/upload", web::post().to(handlers::upload_pdf))
                    .route("/youtube", web::post().to(handlers::add_youtube_material))
                    .route(
                        "/download/{material_id}",
                        web::get().to(handlers::download_material),
                    )
                    .route(
                        "/delete/{material_id}",
                        web::delete().to(handlers::delete_material),
                    ),
            )
            // ── Reports (director only) — MUST be before /api/courses to avoid /{id} conflict ──
            .service(
                web::scope("/api/courses/reports")
                    .route(
                        "/course-type-counts",
                        web::get().to(handlers::report_course_type_counts),
                    )
                    .route(
                        "/course-type-completions",
                        web::get().to(handlers::report_course_type_completions),
                    )
                    .route(
                        "/professor-avg-grades",
                        web::get().to(handlers::report_professor_avg_grades),
                    )
                    .route(
                        "/dropout-by-level",
                        web::get().to(handlers::report_dropout_by_level),
                    ),
            )
            // ── Courses ──
            .service(
                web::scope("/api/courses")
                    // Static routes FIRST (before /{id})
                    .route("/my", web::get().to(handlers::my_courses))
                    .route("/enrolled", web::get().to(handlers::enrolled_courses))
                    .route("/my-enrollments", web::get().to(handlers::my_enrollments))
                    // Collection routes
                    .route("", web::get().to(handlers::list_courses))
                    .route("", web::post().to(handlers::create_course))
                    // Single course routes
                    .route("/{id}", web::get().to(handlers::get_course))
                    .route("/{id}", web::put().to(handlers::update_course))
                    .route("/{id}", web::delete().to(handlers::delete_course))
                    .route("/{id}/publish", web::put().to(handlers::publish_course))
                    .route("/{id}/complete", web::put().to(handlers::complete_course))
                    .route("/{id}/rate", web::post().to(handlers::rate_professor))
                    .route("/{id}/my-rating", web::get().to(handlers::get_my_rating))
                    // Lessons
                    .route("/{id}/lessons", web::get().to(handlers::list_lessons))
                    .route("/{id}/lessons", web::post().to(handlers::create_lesson))
                    .route(
                        "/{course_id}/lessons/{lesson_id}",
                        web::get().to(handlers::get_lesson),
                    )
                    .route(
                        "/{course_id}/lessons/{lesson_id}",
                        web::put().to(handlers::update_lesson),
                    )
                    .route(
                        "/{course_id}/lessons/{lesson_id}",
                        web::delete().to(handlers::delete_lesson),
                    )
                    // Enrollments
                    .route("/{id}/enroll", web::post().to(handlers::enroll))
                    .route("/{id}/enroll", web::delete().to(handlers::unenroll))
                    .route(
                        "/{id}/enrollments",
                        web::get().to(handlers::list_enrollments),
                    )
                    .route(
                        "/{course_id}/enrollments/{enrollment_id}/accept",
                        web::put().to(handlers::accept_enrollment),
                    )
                    .route(
                        "/{course_id}/enrollments/{enrollment_id}/reject",
                        web::put().to(handlers::reject_enrollment),
                    ),
            )
    })
    .bind(format!("0.0.0.0:{}", config.service_port))?
    .run()
    .await
}

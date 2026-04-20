mod handlers;
mod repository;
mod services;

use actix_web::{middleware, web, App, HttpServer};
use shared::{AppConfig, NotificationClient};
use sqlx::postgres::PgPoolOptions;
use std::time::Duration;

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

    let notification_url = std::env::var("NOTIFICATION_SERVICE_URL")
        .unwrap_or_else(|_| "http://localhost:8085".to_string());
    let notifier = NotificationClient::new(notification_url);

    // Background task: close expired exams every 60 seconds
    let bg_pool = pool.clone();
    let bg_notifier = notifier.clone();
    tokio::spawn(async move {
        let mut interval = tokio::time::interval(Duration::from_secs(60));
        loop {
            interval.tick().await;
            services::close_expired_exams(&bg_pool, &bg_notifier).await;
        }
    });

    log::info!(
        "Starting exam_service on port {}...",
        config.service_port
    );

    HttpServer::new(move || {
        App::new()
            .app_data(web::Data::new(pool.clone()))
            .app_data(web::Data::new(notifier.clone()))
            .wrap(middleware::Logger::default())
            // ── Quiz — Professor management ──
            .service(
                web::scope("/api/quizzes/lessons/{lesson_id}")
                    .route("", web::get().to(handlers::get_quiz_professor))
                    .route("/questions", web::post().to(handlers::add_quiz_question))
                    .route("/questions/bulk", web::post().to(handlers::add_quiz_questions_bulk))
                    .route(
                        "/questions/{question_id}",
                        web::delete().to(handlers::delete_quiz_question),
                    )
                    .route("", web::delete().to(handlers::delete_quiz)),
            )
            // ── Quiz — Student ──
            .service(
                web::scope("/api/quizzes/student/lessons/{lesson_id}")
                    .route("", web::get().to(handlers::get_quiz_student))
                    .route("/submit", web::post().to(handlers::submit_quiz)),
            )
            // ── Exam — Student specific ──
            .service(
                web::scope("/api/exams/available")
                    .route("", web::get().to(handlers::list_available_exams)),
            )
            .service(
                web::scope("/api/exams/my-enrollments")
                    .route("", web::get().to(handlers::my_exam_enrollments)),
            )
            .service(
                web::scope("/api/exams/my")
                    .route("", web::get().to(handlers::list_my_exams)),
            )
            // ── Exam — Director smart create ──
            .service(
                web::scope("/api/exams/smart")
                    .route("", web::post().to(handlers::create_exam_director)),
            )
            // ── Reports (director only) — MUST be before /api/exams to avoid /{id} conflict ──
            .service(
                web::scope("/api/exams/reports")
                    .route(
                        "/course-type-counts",
                        web::get().to(handlers::report_exam_course_type_counts),
                    )
                    .route(
                        "/course-type-passes",
                        web::get().to(handlers::report_exam_course_type_passes),
                    )
                    .route(
                        "/professor-pass-rates",
                        web::get().to(handlers::report_professor_exam_pass_rates),
                    ),
            )
            // ── Exam — CRUD & actions (MUST be after static paths) ──
            .service(
                web::scope("/api/exams")
                    .route("", web::get().to(handlers::list_exams))
                    .route("", web::post().to(handlers::create_exam))
                    .route("/{id}", web::get().to(handlers::get_exam))
                    .route("/{id}", web::put().to(handlers::update_exam))
                    .route("/{id}", web::delete().to(handlers::delete_exam))
                    .route("/{id}/publish", web::put().to(handlers::publish_exam))
                    // Questions
                    .route(
                        "/{id}/questions",
                        web::get().to(handlers::get_exam_questions_professor),
                    )
                    .route(
                        "/{id}/questions",
                        web::post().to(handlers::add_exam_question),
                    )
                    .route(
                        "/{id}/questions/bulk",
                        web::post().to(handlers::add_exam_questions_bulk),
                    )
                    .route(
                        "/{exam_id}/questions/{question_id}",
                        web::delete().to(handlers::delete_exam_question),
                    )
                    // Enrollments
                    .route("/{id}/enroll", web::post().to(handlers::enroll_in_exam))
                    .route(
                        "/{id}/enroll",
                        web::delete().to(handlers::cancel_exam_enrollment),
                    )
                    .route(
                        "/{id}/enrollments",
                        web::get().to(handlers::get_exam_enrollments),
                    )
                    // Taking exam
                    .route("/{id}/start", web::post().to(handlers::start_exam))
                    .route("/{id}/submit", web::post().to(handlers::submit_exam))
                    // Director
                    .route("/{id}/results", web::get().to(handlers::get_exam_results))
                    .route(
                        "/{id}/complete",
                        web::put().to(handlers::complete_exam),
                    ),
            )
    })
    .bind(format!("0.0.0.0:{}", config.service_port))?
    .run()
    .await
}

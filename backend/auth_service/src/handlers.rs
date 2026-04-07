use actix_web::{web, HttpResponse};
use shared::errors::AppError;
use shared::models::{LoginDto, RegisterDto};
use shared::ApiResponse;
use sqlx::PgPool;

use crate::services;

pub async fn register(
    pool: web::Data<PgPool>,
    body: web::Json<RegisterDto>,
) -> Result<HttpResponse, AppError> {
    let auth_response = services::register(pool.get_ref(), body.into_inner()).await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(auth_response)))
}

pub async fn login(
    pool: web::Data<PgPool>,
    body: web::Json<LoginDto>,
) -> Result<HttpResponse, AppError> {
    let auth_response = services::login(pool.get_ref(), body.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(auth_response)))
}

pub async fn logout() -> Result<HttpResponse, AppError> {
    Ok(HttpResponse::Ok().json(ApiResponse::with_message((), "Logged out successfully")))
}

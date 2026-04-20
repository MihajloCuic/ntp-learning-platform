use actix_web::{web, HttpResponse};
use shared::errors::AppError;
use shared::models::{CreateUserDto, UpdateUserDto, UserFilter, UserRole};
use shared::{ApiResponse, AuthenticatedUser};
use sqlx::PgPool;
use uuid::Uuid;

use crate::services;


fn require_director(auth: &AuthenticatedUser) -> Result<(), AppError> {
    if auth.claims().role != UserRole::Director {
        return Err(AppError::Forbidden(
            "Only directors can perform this action".to_string(),
        ));
    }
    Ok(())
}

// ---- /me endpoints (any authenticated user) ----

pub async fn get_me(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
) -> Result<HttpResponse, AppError> {
    let user = services::get_user(pool.get_ref(), auth.user_id()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(user)))
}

pub async fn update_me(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    body: web::Json<UpdateUserDto>,
) -> Result<HttpResponse, AppError> {
    let user = services::update_user(pool.get_ref(), auth.user_id(), body.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(user)))
}

// ---- Director-only endpoints ----

pub async fn get_users(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    query: web::Query<UserFilter>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let filter = query.into_inner();
    let users = services::get_all_users(pool.get_ref(), &filter).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(users)))
}

pub async fn get_user_by_id(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let user = services::get_user(pool.get_ref(), path.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(user)))
}

pub async fn create_user(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    body: web::Json<CreateUserDto>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let user = services::create_user(pool.get_ref(), body.into_inner()).await?;
    Ok(HttpResponse::Created().json(ApiResponse::success(user)))
}

pub async fn update_user(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
    body: web::Json<UpdateUserDto>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    let user = services::update_user(pool.get_ref(), path.into_inner(), body.into_inner()).await?;
    Ok(HttpResponse::Ok().json(ApiResponse::success(user)))
}

pub async fn delete_user(
    pool: web::Data<PgPool>,
    auth: AuthenticatedUser,
    path: web::Path<Uuid>,
) -> Result<HttpResponse, AppError> {
    require_director(&auth)?;
    services::delete_user(pool.get_ref(), path.into_inner()).await?;
    Ok(HttpResponse::NoContent().finish())
}

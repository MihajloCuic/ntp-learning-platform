use shared::errors::AppError;
use shared::models::{CreateUserDto, UpdateUserDto, User, UserFilter, UserRole};
use sqlx::PgPool;
use uuid::Uuid;

use crate::repository;

const MIN_PASSWORD_LENGTH: usize = 6;

pub async fn get_all_users(
    pool: &PgPool,
    filter: &UserFilter,
) -> Result<Vec<User>, AppError> {
    repository::find_all(pool, filter)
        .await
        .map_err(AppError::from)
}

pub async fn get_user(pool: &PgPool, id: Uuid) -> Result<User, AppError> {
    repository::find_by_id(pool, id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("User with id {id} not found")))
}

pub async fn create_user(pool: &PgPool, dto: CreateUserDto) -> Result<User, AppError> {
    if dto.email.is_empty() || !dto.email.contains('@') {
        return Err(AppError::BadRequest("Invalid email address".to_string()));
    }
    if dto.first_name.is_empty() || dto.last_name.is_empty() {
        return Err(AppError::BadRequest(
            "First name and last name are required".to_string(),
        ));
    }
    if dto.password.len() < MIN_PASSWORD_LENGTH {
        return Err(AppError::BadRequest(
            format!("Password must be at least {MIN_PASSWORD_LENGTH} characters"),
        ));
    }
    if dto.role == UserRole::Professor
        && dto.skills.as_ref().map_or(true, |s| s.is_empty())
    {
        return Err(AppError::BadRequest(
            "At least one skill is required for professors".to_string(),
        ));
    }

    let password_hash = bcrypt::hash(&dto.password, bcrypt::DEFAULT_COST).map_err(|e| {
        log::error!("Failed to hash password: {e}");
        AppError::InternalError("Failed to process password".to_string())
    })?;

    repository::create(pool, dto, &password_hash).await.map_err(|err| {
        let app_err = AppError::from(err);
        if let AppError::Conflict(_) = &app_err {
            return AppError::Conflict("Email already exists".to_string());
        }
        app_err
    })
}

pub async fn update_user(
    pool: &PgPool,
    id: Uuid,
    dto: UpdateUserDto,
) -> Result<User, AppError> {
    if let Some(ref email) = dto.email {
        if email.is_empty() || !email.contains('@') {
            return Err(AppError::BadRequest("Invalid email address".to_string()));
        }
    }

    repository::update(pool, id, dto)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("User with id {id} not found")))
}

pub async fn delete_user(pool: &PgPool, id: Uuid) -> Result<(), AppError> {
    let deleted = repository::delete(pool, id).await?;
    if !deleted {
        return Err(AppError::NotFound(format!("User with id {id} not found")));
    }
    Ok(())
}

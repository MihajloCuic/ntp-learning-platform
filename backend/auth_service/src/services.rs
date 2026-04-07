use jsonwebtoken::{encode, EncodingKey, Header};
use shared::errors::AppError;
use shared::middleware::JWT_SECRET;
use shared::models::{AuthResponse, Claims, LoginDto, RegisterDto, UserRole};
use sqlx::PgPool;

use crate::repository;

const JWT_EXPIRATION_HOURS: i64 = 24;

pub async fn register(pool: &PgPool, dto: RegisterDto) -> Result<AuthResponse, AppError> {
    if dto.email.is_empty() || !dto.email.contains('@') {
        return Err(AppError::BadRequest("Invalid email address".to_string()));
    }
    if dto.password.len() < 6 {
        return Err(AppError::BadRequest(
            "Password must be at least 6 characters".to_string(),
        ));
    }
    if dto.first_name.is_empty() || dto.last_name.is_empty() {
        return Err(AppError::BadRequest(
            "First name and last name are required".to_string(),
        ));
    }

    let password_hash =
        bcrypt::hash(&dto.password, bcrypt::DEFAULT_COST).map_err(|e| {
            log::error!("Failed to hash password: {e}");
            AppError::InternalError("Failed to process password".to_string())
        })?;

    let user = repository::register_user(pool, &dto, &password_hash)
        .await
        .map_err(|err| {
            let app_err = AppError::from(err);
            if let AppError::Conflict(_) = &app_err {
                return AppError::Conflict("Email already exists".to_string());
            }
            app_err
        })?;

    let token = generate_jwt(&user.id.to_string(), &user.email, &user.role)?;

    Ok(AuthResponse { token, user })
}

pub async fn login(pool: &PgPool, dto: LoginDto) -> Result<AuthResponse, AppError> {
    if dto.email.is_empty() || dto.password.is_empty() {
        return Err(AppError::BadRequest(
            "Email and password are required".to_string(),
        ));
    }

    let user_with_password = repository::find_by_email_with_password(pool, &dto.email)
        .await?
        .ok_or_else(|| AppError::BadRequest("Invalid email or password".to_string()))?;

    let password_valid = bcrypt::verify(&dto.password, &user_with_password.password_hash)
        .map_err(|e| {
            log::error!("Failed to verify password: {e}");
            AppError::InternalError("Failed to verify password".to_string())
        })?;

    if !password_valid {
        return Err(AppError::BadRequest(
            "Invalid email or password".to_string(),
        ));
    }

    let user = user_with_password.user;
    let token = generate_jwt(&user.id.to_string(), &user.email, &user.role)?;

    Ok(AuthResponse { token, user })
}

fn generate_jwt(user_id: &str, email: &str, role: &UserRole) -> Result<String, AppError> {
    let expiration = chrono::Utc::now()
        .checked_add_signed(chrono::Duration::hours(JWT_EXPIRATION_HOURS))
        .expect("valid timestamp")
        .timestamp() as usize;

    let claims = Claims {
        sub: user_id.to_string(),
        email: email.to_string(),
        role: role.clone(),
        exp: expiration,
    };

    encode(
        &Header::default(),
        &claims,
        &EncodingKey::from_secret(JWT_SECRET.as_bytes()),
    )
    .map_err(|e| {
        log::error!("Failed to generate JWT: {e}");
        AppError::InternalError("Failed to generate token".to_string())
    })
}

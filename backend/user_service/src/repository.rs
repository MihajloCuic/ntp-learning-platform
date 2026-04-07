use shared::models::{CreateUserDto, UpdateUserDto, User, UserRole};
use sqlx::PgPool;
use uuid::Uuid;

pub async fn find_all(pool: &PgPool, role: Option<UserRole>) -> Result<Vec<User>, sqlx::Error> {
    match role {
        Some(role) => {
            sqlx::query_as::<_, User>("SELECT * FROM users WHERE role = $1 ORDER BY last_name")
                .bind(role)
                .fetch_all(pool)
                .await
        }
        None => {
            sqlx::query_as::<_, User>("SELECT * FROM users ORDER BY last_name")
                .fetch_all(pool)
                .await
        }
    }
}

pub async fn find_by_id(pool: &PgPool, id: Uuid) -> Result<Option<User>, sqlx::Error> {
    sqlx::query_as::<_, User>("SELECT * FROM users WHERE id = $1")
        .bind(id)
        .fetch_optional(pool)
        .await
}

pub async fn create(
    pool: &PgPool,
    dto: CreateUserDto,
    password_hash: &str,
) -> Result<User, sqlx::Error> {
    let mut tx = pool.begin().await?;

    let user = sqlx::query_as::<_, User>(
        "INSERT INTO users (email, first_name, last_name, role, gender, birthday, phone, skill)
         VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
         RETURNING *",
    )
    .bind(&dto.email)
    .bind(&dto.first_name)
    .bind(&dto.last_name)
    .bind(&dto.role)
    .bind(&dto.gender)
    .bind(&dto.birthday)
    .bind(&dto.phone)
    .bind(&dto.skill)
    .fetch_one(&mut *tx)
    .await?;

    sqlx::query("INSERT INTO credentials (user_id, password_hash) VALUES ($1, $2)")
        .bind(user.id)
        .bind(password_hash)
        .execute(&mut *tx)
        .await?;

    tx.commit().await?;
    Ok(user)
}

pub async fn update(
    pool: &PgPool,
    id: Uuid,
    dto: UpdateUserDto,
) -> Result<Option<User>, sqlx::Error> {
    sqlx::query_as::<_, User>(
        "UPDATE users SET
            email = COALESCE($2, email),
            first_name = COALESCE($3, first_name),
            last_name = COALESCE($4, last_name),
            role = COALESCE($5, role),
            gender = COALESCE($6, gender),
            birthday = COALESCE($7, birthday),
            phone = COALESCE($8, phone),
            skill = COALESCE($9, skill)
         WHERE id = $1
         RETURNING *",
    )
    .bind(id)
    .bind(&dto.email)
    .bind(&dto.first_name)
    .bind(&dto.last_name)
    .bind(&dto.role)
    .bind(&dto.gender)
    .bind(&dto.birthday)
    .bind(&dto.phone)
    .bind(&dto.skill)
    .fetch_optional(pool)
    .await
}

pub async fn delete(pool: &PgPool, id: Uuid) -> Result<bool, sqlx::Error> {
    let result = sqlx::query("DELETE FROM users WHERE id = $1")
        .bind(id)
        .execute(pool)
        .await?;
    Ok(result.rows_affected() > 0)
}

use shared::models::{RegisterDto, Skill, User, UserRole};
use sqlx::PgPool;
use sqlx::types::Json;

pub async fn register_user(
    pool: &PgPool,
    dto: &RegisterDto,
    password_hash: &str,
) -> Result<User, sqlx::Error> {
    let mut tx = pool.begin().await?;

    let user = sqlx::query_as::<_, User>(
        "INSERT INTO users (email, first_name, last_name, role, gender, birthday, phone)
         VALUES ($1, $2, $3, $4, $5, $6, $7)
         RETURNING *",
    )
    .bind(&dto.email)
    .bind(&dto.first_name)
    .bind(&dto.last_name)
    .bind(UserRole::Student)
    .bind(&dto.gender)
    .bind(&dto.birthday)
    .bind(&dto.phone)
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

pub struct UserWithPassword {
    pub user: User,
    pub password_hash: String,
}

pub async fn find_by_email_with_password(
    pool: &PgPool,
    email: &str,
) -> Result<Option<UserWithPassword>, sqlx::Error> {
    let row = sqlx::query_as::<_, (uuid::Uuid, String, String, String, shared::models::UserRole, shared::models::Gender, chrono::NaiveDate, Option<String>, Json<Vec<Skill>>, Option<i32>, String)>(
        "SELECT u.id, u.email, u.first_name, u.last_name, u.role, u.gender, u.birthday, u.phone, u.skills, u.grade, c.password_hash
         FROM users u
         INNER JOIN credentials c ON u.id = c.user_id
         WHERE u.email = $1",
    )
    .bind(email)
    .fetch_optional(pool)
    .await?;

    Ok(row.map(|(id, email, first_name, last_name, role, gender, birthday, phone, skills, grade, password_hash)| {
        UserWithPassword {
            user: User {
                id,
                email,
                first_name,
                last_name,
                role,
                gender,
                birthday,
                phone,
                skills: skills.0,
                grade,
            },
            password_hash,
        }
    }))
}

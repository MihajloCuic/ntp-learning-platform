use shared::models::{CreateUserDto, Skill, SortDirection, UpdateUserDto, User, UserFilter};
use sqlx::PgPool;
use sqlx::types::Json;
use uuid::Uuid;

pub async fn find_all(pool: &PgPool, filter: &UserFilter) -> Result<Vec<User>, sqlx::Error> {
    let mut sql = String::from("SELECT * FROM users WHERE 1=1");
    let mut param_index = 1u32;

    if filter.role.is_some() {
        sql.push_str(&format!(" AND role = ${param_index}"));
        param_index += 1;
    }

    if filter.name.is_some() {
        sql.push_str(&format!(
            " AND (LOWER(first_name) LIKE ${p} OR LOWER(last_name) LIKE ${p})",
            p = param_index
        ));
        param_index += 1;
    }

    if filter.skill_name.is_some() {
        sql.push_str(&format!(
            " AND EXISTS (SELECT 1 FROM jsonb_array_elements(skills) s WHERE LOWER(s->>'name') LIKE ${param_index})"
        ));
        param_index += 1;
    }

    if filter.skill_level.is_some() {
        sql.push_str(&format!(
            " AND EXISTS (SELECT 1 FROM jsonb_array_elements(skills) s WHERE s->>'level' = ${param_index})"
        ));
        param_index += 1;
    }

    if filter.grade.is_some() {
        sql.push_str(&format!(" AND grade > ${param_index}"));
        param_index += 1;
    }

    // Sorting: first by name, then by grade (as requested)
    let mut order_parts: Vec<String> = Vec::new();
    if let Some(ref dir) = filter.sort_name {
        let d = match dir {
            SortDirection::Ascending => "ASC",
            SortDirection::Descending => "DESC",
        };
        order_parts.push(format!("last_name {d}, first_name {d}"));
    }
    if let Some(ref dir) = filter.sort_grade {
        let d = match dir {
            SortDirection::Ascending => "ASC",
            SortDirection::Descending => "DESC",
        };
        order_parts.push(format!("grade {d} NULLS LAST"));
    }
    if order_parts.is_empty() {
        sql.push_str(" ORDER BY last_name");
    } else {
        sql.push_str(&format!(" ORDER BY {}", order_parts.join(", ")));
    }

    // Build and bind query dynamically
    let mut query = sqlx::query_as::<_, User>(&sql);

    if let Some(ref role) = filter.role {
        query = query.bind(role);
    }
    if let Some(ref name) = filter.name {
        let pattern = format!("%{}%", name.to_lowercase());
        query = query.bind(pattern);
    }
    if let Some(ref skill_name) = filter.skill_name {
        let pattern = format!("%{}%", skill_name.to_lowercase());
        query = query.bind(pattern);
    }
    if let Some(ref skill_level) = filter.skill_level {
        let level_str = serde_json::to_value(skill_level)
            .unwrap()
            .as_str()
            .unwrap()
            .to_string();
        query = query.bind(level_str);
    }
    if let Some(grade) = filter.grade {
        query = query.bind(grade);
    }

    query.fetch_all(pool).await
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

    let skills: Vec<Skill> = dto.skills.unwrap_or_default();

    let user = sqlx::query_as::<_, User>(
        "INSERT INTO users (email, first_name, last_name, role, gender, birthday, phone, skills)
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
    .bind(Json(&skills))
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
    let skills_json = dto.skills.as_ref().map(Json);

    sqlx::query_as::<_, User>(
        "UPDATE users SET
            email = COALESCE($2, email),
            first_name = COALESCE($3, first_name),
            last_name = COALESCE($4, last_name),
            role = COALESCE($5, role),
            gender = COALESCE($6, gender),
            birthday = COALESCE($7, birthday),
            phone = COALESCE($8, phone),
            skills = COALESCE($9, skills)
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
    .bind(skills_json)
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

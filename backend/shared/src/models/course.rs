use chrono::{DateTime, NaiveDate, Utc};
use serde::{Deserialize, Serialize};
use sqlx::FromRow;
use uuid::Uuid;

// ──────────────────────────── Enums ────────────────────────────

#[derive(Debug, Clone, Serialize, Deserialize, sqlx::Type, PartialEq)]
#[sqlx(type_name = "course_level", rename_all = "snake_case")]
#[serde(rename_all = "snake_case")]
pub enum CourseLevel {
    Basic,
    Intermediate,
    Advanced,
}

impl std::fmt::Display for CourseLevel {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        match self {
            CourseLevel::Basic => write!(f, "basic"),
            CourseLevel::Intermediate => write!(f, "intermediate"),
            CourseLevel::Advanced => write!(f, "advanced"),
        }
    }
}

#[derive(Debug, Clone, Serialize, Deserialize, sqlx::Type, PartialEq)]
#[sqlx(type_name = "course_status", rename_all = "snake_case")]
#[serde(rename_all = "snake_case")]
pub enum CourseStatus {
    Draft,
    EnrollmentOpen,
    EnrollmentClosed,
    InProgress,
    ReviewPeriod,
    Completed,
}

#[derive(Debug, Clone, Serialize, Deserialize, sqlx::Type, PartialEq)]
#[sqlx(type_name = "enrollment_status", rename_all = "snake_case")]
#[serde(rename_all = "snake_case")]
pub enum EnrollmentStatus {
    Pending,
    Accepted,
    Rejected,
    DroppedOut,
}

#[derive(Debug, Clone, Serialize, Deserialize, sqlx::Type, PartialEq)]
#[sqlx(type_name = "material_type", rename_all = "snake_case")]
#[serde(rename_all = "snake_case")]
pub enum MaterialType {
    Pdf,
    YoutubeVideo,
}

// ──────────────────────────── Entities ────────────────────────────

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct CourseType {
    pub id: Uuid,
    pub name: String,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct Course {
    pub id: Uuid,
    pub name: String,
    pub description: Option<String>,
    pub course_type_id: Uuid,
    pub level: CourseLevel,
    pub professor_id: Uuid,
    pub max_students: i32,
    pub duration_weeks: i32,
    pub start_date: NaiveDate,
    pub status: CourseStatus,
    pub created_at: DateTime<Utc>,
    pub updated_at: DateTime<Utc>,
    pub completed_at: Option<DateTime<Utc>>,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct Lesson {
    pub id: Uuid,
    pub course_id: Uuid,
    pub title: String,
    pub description: Option<String>,
    pub order_index: i32,
    pub deadline: NaiveDate,
    pub created_at: DateTime<Utc>,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct CourseEnrollment {
    pub id: Uuid,
    pub course_id: Uuid,
    pub student_id: Uuid,
    pub status: EnrollmentStatus,
    pub rejection_reason: Option<String>,
    pub enrolled_at: DateTime<Utc>,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct Material {
    pub id: Uuid,
    pub lesson_id: Uuid,
    pub title: String,
    pub material_type: MaterialType,
    pub file_path: Option<String>,
    pub url: Option<String>,
    pub created_at: DateTime<Utc>,
}

#[derive(Debug, Clone, Serialize)]
pub struct MaterialResponse {
    pub id: Uuid,
    pub lesson_id: Uuid,
    pub title: String,
    pub material_type: MaterialType,
    pub url: String,
    pub created_at: DateTime<Utc>,
}

impl Material {
    pub fn to_response(&self, course_id: &Uuid) -> MaterialResponse {
        let url = match self.material_type {
            MaterialType::Pdf => format!(
                "/api/courses/{}/lessons/{}/materials/download/{}",
                course_id, self.lesson_id, self.id
            ),
            MaterialType::YoutubeVideo => self.url.clone().unwrap_or_default(),
        };

        MaterialResponse {
            id: self.id,
            lesson_id: self.lesson_id,
            title: self.title.clone(),
            material_type: self.material_type.clone(),
            url,
            created_at: self.created_at,
        }
    }
}

// ──────────────────────── Enriched responses ─────────────────────────

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct CourseWithDetails {
    pub id: Uuid,
    pub name: String,
    pub description: Option<String>,
    pub course_type_id: Uuid,
    pub level: CourseLevel,
    pub professor_id: Uuid,
    pub max_students: i32,
    pub duration_weeks: i32,
    pub start_date: NaiveDate,
    pub status: CourseStatus,
    pub created_at: DateTime<Utc>,
    pub updated_at: DateTime<Utc>,
    pub completed_at: Option<DateTime<Utc>>,
    pub course_type_name: String,
    pub professor_first_name: String,
    pub professor_last_name: String,
    pub enrolled_count: Option<i64>,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct EnrollmentWithStudent {
    pub id: Uuid,
    pub course_id: Uuid,
    pub student_id: Uuid,
    pub status: EnrollmentStatus,
    pub rejection_reason: Option<String>,
    pub enrolled_at: DateTime<Utc>,
    pub student_email: String,
    pub student_first_name: String,
    pub student_last_name: String,
}

// ──────────────────────────── DTOs ────────────────────────────

#[derive(Debug, Deserialize)]
pub struct CreateCourseDto {
    pub name: String,
    pub description: Option<String>,
    pub course_type_id: Uuid,
    pub level: CourseLevel,
    pub professor_id: Option<Uuid>,
    pub max_students: i32,
    pub duration_weeks: i32,
    pub start_date: NaiveDate,
}

#[derive(Debug, Deserialize)]
pub struct UpdateCourseDto {
    pub name: Option<String>,
    pub description: Option<String>,
    pub course_type_id: Option<Uuid>,
    pub level: Option<CourseLevel>,
    pub max_students: Option<i32>,
    pub duration_weeks: Option<i32>,
    pub start_date: Option<NaiveDate>,
}

#[derive(Debug, Deserialize)]
pub struct CreateLessonDto {
    pub title: String,
    pub description: Option<String>,
    pub order_index: i32,
    pub deadline: NaiveDate,
}

#[derive(Debug, Deserialize)]
pub struct UpdateLessonDto {
    pub title: Option<String>,
    pub description: Option<String>,
    pub order_index: Option<i32>,
    pub deadline: Option<NaiveDate>,
}

#[derive(Debug, Deserialize)]
pub struct CourseFilter {
    pub course_type_id: Option<Uuid>,
    pub status: Option<CourseStatus>,
    pub professor_id: Option<Uuid>,
    pub level: Option<CourseLevel>,
    pub search: Option<String>,
}

#[derive(Debug, Deserialize)]
pub struct RejectEnrollmentDto {
    pub reason: String,
}

#[derive(Debug, Deserialize)]
pub struct CreateCourseTypeDto {
    pub name: String,
}

#[derive(Debug, Deserialize)]
pub struct RateProfessorDto {
    pub rating: i16,
}

#[derive(Debug, Serialize)]
pub struct MyRatingDto {
    pub has_rated: bool,
    pub rating: Option<i16>,
    pub course_grade: Option<f64>,
}

#[derive(Debug, Deserialize)]
pub struct AddYoutubeMaterialDto {
    pub title: String,
    pub url: String,
}

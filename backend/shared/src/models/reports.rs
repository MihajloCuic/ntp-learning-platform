use serde::{Deserialize, Serialize};
use sqlx::FromRow;
use uuid::Uuid;

use super::course::CourseLevel;

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct CourseTypeCount {
    pub course_type_id: Uuid,
    pub name: String,
    pub count: i64,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct CourseTypeStudentCount {
    pub course_type_id: Uuid,
    pub name: String,
    pub student_count: i64,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct ProfessorCourseGrade {
    pub professor_id: Uuid,
    pub first_name: String,
    pub last_name: String,
    pub avg_grade: Option<f64>,
    pub course_count: i64,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct ProfessorExamPassRate {
    pub professor_id: Uuid,
    pub avg_pass_rate: Option<f64>,
    pub exam_count: i64,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct DropoutByLevel {
    pub level: CourseLevel,
    pub total: i64,
    pub dropouts: i64,
    pub dropout_rate: f64,
}

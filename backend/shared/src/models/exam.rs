use chrono::{DateTime, Utc};
use serde::{Deserialize, Serialize};
use sqlx::FromRow;
use uuid::Uuid;

use super::course::CourseLevel;

// ──────────────────────────── Enums ────────────────────────────

#[derive(Debug, Clone, Serialize, Deserialize, sqlx::Type, PartialEq)]
#[sqlx(type_name = "exam_status", rename_all = "snake_case")]
#[serde(rename_all = "snake_case")]
pub enum ExamStatus {
    Draft,
    Published,
    InProgress,
    GradingPending,
    Completed,
}

#[derive(Debug, Clone, Serialize, Deserialize, sqlx::Type, PartialEq)]
#[sqlx(type_name = "exam_enrollment_status", rename_all = "snake_case")]
#[serde(rename_all = "snake_case")]
pub enum ExamEnrollmentStatus {
    Registered,
    Started,
    Submitted,
    Expired,
    Cancelled,
}

// ──────────────────────────── Quiz (mini test per lesson) ────────────────────────────

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct Quiz {
    pub id: Uuid,
    pub lesson_id: Uuid,
    pub created_at: DateTime<Utc>,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct QuizQuestion {
    pub id: Uuid,
    pub quiz_id: Uuid,
    pub text: String,
    pub order_index: i32,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct QuizAnswer {
    pub id: Uuid,
    pub question_id: Uuid,
    pub text: String,
    pub is_correct: bool,
}

/// Answer without is_correct — sent to students
#[derive(Debug, Clone, Serialize)]
pub struct QuizAnswerStudent {
    pub id: Uuid,
    pub question_id: Uuid,
    pub text: String,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct QuizSubmission {
    pub id: Uuid,
    pub quiz_id: Uuid,
    pub student_id: Uuid,
    pub score: i32,
    pub max_score: i32,
    pub submitted_at: DateTime<Utc>,
}

// ──────────────────────────── Exam (standalone) ────────────────────────────

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct Exam {
    pub id: Uuid,
    pub name: String,
    pub course_type_id: Uuid,
    pub level: CourseLevel,
    pub professor_id: Uuid,
    pub scheduled_at: DateTime<Utc>,
    pub duration_minutes: i32,
    pub max_students: i32,
    pub status: ExamStatus,
    pub created_at: DateTime<Utc>,
    pub updated_at: DateTime<Utc>,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct ExamWithDetails {
    pub id: Uuid,
    pub name: String,
    pub course_type_id: Uuid,
    pub level: CourseLevel,
    pub professor_id: Uuid,
    pub scheduled_at: DateTime<Utc>,
    pub duration_minutes: i32,
    pub max_students: i32,
    pub status: ExamStatus,
    pub created_at: DateTime<Utc>,
    pub updated_at: DateTime<Utc>,
    pub course_type_name: String,
    pub professor_first_name: String,
    pub professor_last_name: String,
    pub enrolled_count: Option<i64>,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct ExamQuestion {
    pub id: Uuid,
    pub exam_id: Uuid,
    pub text: String,
    pub order_index: i32,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct ExamAnswer {
    pub id: Uuid,
    pub question_id: Uuid,
    pub text: String,
    pub is_correct: bool,
}

/// Answer without is_correct — sent to students
#[derive(Debug, Clone, Serialize)]
pub struct ExamAnswerStudent {
    pub id: Uuid,
    pub question_id: Uuid,
    pub text: String,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct ExamEnrollment {
    pub id: Uuid,
    pub exam_id: Uuid,
    pub student_id: Uuid,
    pub status: ExamEnrollmentStatus,
    pub started_at: Option<DateTime<Utc>>,
    pub submitted_at: Option<DateTime<Utc>>,
    pub score: Option<i32>,
    pub max_score: Option<i32>,
    pub enrolled_at: DateTime<Utc>,
}

#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct ExamEnrollmentWithStudent {
    pub id: Uuid,
    pub exam_id: Uuid,
    pub student_id: Uuid,
    pub status: ExamEnrollmentStatus,
    pub started_at: Option<DateTime<Utc>>,
    pub submitted_at: Option<DateTime<Utc>>,
    pub score: Option<i32>,
    pub max_score: Option<i32>,
    pub enrolled_at: DateTime<Utc>,
    pub student_email: String,
    pub student_first_name: String,
    pub student_last_name: String,
}

/// Tracks which course the student completed that makes them eligible
#[derive(Debug, Clone, Serialize, Deserialize, FromRow)]
pub struct StudentCompletedCourse {
    pub course_id: Uuid,
    pub course_name: String,
    pub course_type_id: Uuid,
    pub level: CourseLevel,
}

// ──────────────────────────── DTOs ────────────────────────────

// -- Quiz DTOs --

#[derive(Debug, Deserialize)]
pub struct CreateQuizQuestionDto {
    pub text: String,
    pub order_index: i32,
    pub answers: Vec<CreateQuizAnswerDto>,
}

#[derive(Debug, Deserialize)]
pub struct CreateQuizAnswerDto {
    pub text: String,
    pub is_correct: bool,
}

#[derive(Debug, Deserialize)]
pub struct CreateQuizBulkDto {
    pub questions: Vec<CreateQuizQuestionDto>,
}

#[derive(Debug, Deserialize)]
pub struct SubmitQuizDto {
    pub answers: Vec<QuizAnswerSubmission>,
}

#[derive(Debug, Deserialize)]
pub struct QuizAnswerSubmission {
    pub question_id: Uuid,
    pub answer_id: Uuid,
}

// -- Exam DTOs --

#[derive(Debug, Deserialize)]
pub struct CreateExamDto {
    pub name: String,
    pub course_type_id: Uuid,
    pub level: CourseLevel,
    pub scheduled_at: DateTime<Utc>,
    pub duration_minutes: i32,
    pub max_students: i32,
}

#[derive(Debug, Deserialize)]
pub struct UpdateExamDto {
    pub name: Option<String>,
    pub course_type_id: Option<Uuid>,
    pub level: Option<CourseLevel>,
    pub scheduled_at: Option<DateTime<Utc>>,
    pub duration_minutes: Option<i32>,
    pub max_students: Option<i32>,
}

#[derive(Debug, Deserialize)]
pub struct CreateExamQuestionDto {
    pub text: String,
    pub order_index: i32,
    pub answers: Vec<CreateExamAnswerDto>,
}

#[derive(Debug, Deserialize)]
pub struct CreateExamAnswerDto {
    pub text: String,
    pub is_correct: bool,
}

#[derive(Debug, Deserialize)]
pub struct CreateExamBulkQuestionsDto {
    pub questions: Vec<CreateExamQuestionDto>,
}

#[derive(Debug, Deserialize)]
pub struct SubmitExamDto {
    pub answers: Vec<ExamAnswerSubmission>,
}

#[derive(Debug, Deserialize)]
pub struct ExamAnswerSubmission {
    pub question_id: Uuid,
    pub answer_id: Uuid,
}

#[derive(Debug, Deserialize)]
pub struct ExamFilter {
    pub course_type_id: Option<Uuid>,
    pub level: Option<CourseLevel>,
    pub status: Option<ExamStatus>,
    pub search: Option<String>,
}

// -- Response DTOs --

#[derive(Debug, Serialize)]
pub struct QuizWithQuestions {
    pub quiz: Quiz,
    pub questions: Vec<QuestionWithAnswers>,
}

#[derive(Debug, Serialize)]
pub struct QuizWithQuestionsStudent {
    pub quiz: Quiz,
    pub questions: Vec<QuestionWithAnswersStudent>,
}

#[derive(Debug, Serialize)]
pub struct QuestionWithAnswers {
    pub id: Uuid,
    pub text: String,
    pub order_index: i32,
    pub answers: Vec<AnswerDto>,
}

#[derive(Debug, Serialize)]
pub struct QuestionWithAnswersStudent {
    pub id: Uuid,
    pub text: String,
    pub order_index: i32,
    pub answers: Vec<AnswerStudentDto>,
}

#[derive(Debug, Serialize)]
pub struct AnswerDto {
    pub id: Uuid,
    pub text: String,
    pub is_correct: bool,
}

#[derive(Debug, Serialize)]
pub struct AnswerStudentDto {
    pub id: Uuid,
    pub text: String,
}

#[derive(Debug, Serialize)]
pub struct SubmissionResult {
    pub score: i32,
    pub max_score: i32,
    pub passed: bool,
}

#[derive(Debug, Serialize)]
pub struct ExamSubmissionResult {
    pub message: String,
}

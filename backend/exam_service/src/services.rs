use chrono::Utc;
use shared::errors::AppError;
use shared::NotificationClient;
use shared::models::{
    AnswerDto, AnswerStudentDto, CourseLevel, CourseTypeCount, CourseTypeStudentCount,
    CreateExamBulkQuestionsDto, CreateExamDto, CreateExamQuestionDto, CreateQuizBulkDto,
    CreateQuizQuestionDto, Exam, ExamEnrollment, ExamEnrollmentStatus, ExamEnrollmentWithStudent,
    ExamFilter, ExamStatus, ExamSubmissionResult, ExamWithDetails, ProfessorExamPassRate,
    QuestionWithAnswers, QuestionWithAnswersStudent, Quiz, QuizWithQuestions,
    QuizWithQuestionsStudent, SkillLevel, StudentCompletedCourse, SubmissionResult, SubmitExamDto,
    SubmitQuizDto, UpdateExamDto, UserRole,
};
use sqlx::PgPool;
use uuid::Uuid;

use crate::repository;

const MAX_QUIZ_QUESTIONS: i64 = 5;
const MAX_QUIZ_ANSWERS: usize = 4;
const MAX_EXAM_QUESTIONS: i64 = 50;
const MAX_EXAM_ANSWERS: usize = 4;
const EXAM_START_WINDOW_MINUTES: i64 = 10;
const EXAM_MODIFY_DAYS_BEFORE: i64 = 30;

// ═══════════════════════════════════════════════════════════════
//  Quiz — Professor CRUD
// ═══════════════════════════════════════════════════════════════

pub async fn add_quiz_question(
    pool: &PgPool,
    lesson_id: Uuid,
    dto: CreateQuizQuestionDto,
    caller_id: Uuid,
) -> Result<QuestionWithAnswers, AppError> {
    let lesson = repository::find_lesson_with_professor(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    if lesson.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can manage quizzes".to_string(),
        ));
    }

    if dto.text.trim().is_empty() {
        return Err(AppError::BadRequest("Question text is required".to_string()));
    }
    if dto.answers.is_empty() || dto.answers.len() > MAX_QUIZ_ANSWERS {
        return Err(AppError::BadRequest(
            format!("Between 1 and {MAX_QUIZ_ANSWERS} answers are required"),
        ));
    }
    if !dto.answers.iter().any(|a| a.is_correct) {
        return Err(AppError::BadRequest(
            "At least one answer must be correct".to_string(),
        ));
    }

    // Get or create quiz
    let quiz = match repository::find_quiz_by_lesson(pool, lesson_id).await? {
        Some(q) => q,
        None => repository::create_quiz(pool, lesson_id).await.map_err(AppError::from)?,
    };

    // Check question limit
    let count = repository::count_quiz_questions(pool, quiz.id).await?;
    if count >= MAX_QUIZ_QUESTIONS {
        return Err(AppError::BadRequest(
            format!("Quiz already has {count} questions (max {MAX_QUIZ_QUESTIONS})"),
        ));
    }

    let question = repository::create_quiz_question(pool, quiz.id, dto.text.trim(), dto.order_index)
        .await
        .map_err(AppError::from)?;

    let mut answers = Vec::new();
    for a in &dto.answers {
        let answer = repository::create_quiz_answer(pool, question.id, a.text.trim(), a.is_correct)
            .await
            .map_err(AppError::from)?;
        answers.push(AnswerDto {
            id: answer.id,
            text: answer.text,
            is_correct: answer.is_correct,
        });
    }

    Ok(QuestionWithAnswers {
        id: question.id,
        text: question.text,
        order_index: question.order_index,
        answers,
    })
}

pub async fn add_quiz_questions_bulk(
    pool: &PgPool,
    lesson_id: Uuid,
    dto: CreateQuizBulkDto,
    caller_id: Uuid,
) -> Result<QuizWithQuestions, AppError> {
    let lesson = repository::find_lesson_with_professor(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    if lesson.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can manage quizzes".to_string(),
        ));
    }

    if dto.questions.is_empty() {
        return Err(AppError::BadRequest("At least one question is required".to_string()));
    }
    if dto.questions.len() > MAX_QUIZ_QUESTIONS as usize {
        return Err(AppError::BadRequest(
            format!("Maximum {MAX_QUIZ_QUESTIONS} questions allowed per quiz"),
        ));
    }

    // Validate all questions before creating anything
    for (i, q) in dto.questions.iter().enumerate() {
        if q.text.trim().is_empty() {
            return Err(AppError::BadRequest(format!("Question {} has empty text", i + 1)));
        }
        if q.answers.is_empty() || q.answers.len() > MAX_QUIZ_ANSWERS {
            return Err(AppError::BadRequest(
                format!("Question {} must have between 1 and {MAX_QUIZ_ANSWERS} answers", i + 1),
            ));
        }
        if !q.answers.iter().any(|a| a.is_correct) {
            return Err(AppError::BadRequest(
                format!("Question {} must have at least one correct answer", i + 1),
            ));
        }
    }

    // Delete existing quiz if any, then create fresh
    if let Some(existing) = repository::find_quiz_by_lesson(pool, lesson_id).await? {
        repository::delete_quiz(pool, existing.id).await?;
    }

    let quiz = repository::create_quiz(pool, lesson_id).await.map_err(AppError::from)?;

    let mut questions = Vec::new();
    for q in &dto.questions {
        let question = repository::create_quiz_question(pool, quiz.id, q.text.trim(), q.order_index)
            .await
            .map_err(AppError::from)?;

        let mut answers = Vec::new();
        for a in &q.answers {
            let answer = repository::create_quiz_answer(pool, question.id, a.text.trim(), a.is_correct)
                .await
                .map_err(AppError::from)?;
            answers.push(AnswerDto {
                id: answer.id,
                text: answer.text,
                is_correct: answer.is_correct,
            });
        }

        questions.push(QuestionWithAnswers {
            id: question.id,
            text: question.text,
            order_index: question.order_index,
            answers,
        });
    }

    Ok(QuizWithQuestions { quiz, questions })
}

pub async fn delete_quiz_question(
    pool: &PgPool,
    lesson_id: Uuid,
    question_id: Uuid,
    caller_id: Uuid,
) -> Result<(), AppError> {
    let lesson = repository::find_lesson_with_professor(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    if lesson.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can manage quizzes".to_string(),
        ));
    }

    let deleted = repository::delete_quiz_question(pool, question_id).await?;
    if !deleted {
        return Err(AppError::NotFound("Question not found".to_string()));
    }
    Ok(())
}

pub async fn get_quiz_for_professor(
    pool: &PgPool,
    lesson_id: Uuid,
    caller_id: Uuid,
) -> Result<QuizWithQuestions, AppError> {
    let lesson = repository::find_lesson_with_professor(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    if lesson.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can view quiz answers".to_string(),
        ));
    }

    let quiz = repository::find_quiz_by_lesson(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound("No quiz exists for this lesson".to_string()))?;

    let questions = build_questions_with_answers(pool, &quiz, true).await?;

    Ok(QuizWithQuestions { quiz, questions })
}

pub async fn delete_quiz(
    pool: &PgPool,
    lesson_id: Uuid,
    caller_id: Uuid,
) -> Result<(), AppError> {
    let lesson = repository::find_lesson_with_professor(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Lesson with id {lesson_id} not found")))?;

    if lesson.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the course professor can delete quizzes".to_string(),
        ));
    }

    let quiz = repository::find_quiz_by_lesson(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound("No quiz exists for this lesson".to_string()))?;

    repository::delete_quiz(pool, quiz.id).await?;
    Ok(())
}

// ═══════════════════════════════════════════════════════════════
//  Quiz — Student
// ═══════════════════════════════════════════════════════════════

pub async fn get_quiz_for_student(
    pool: &PgPool,
    lesson_id: Uuid,
    student_id: Uuid,
) -> Result<QuizWithQuestionsStudent, AppError> {
    // Check enrollment
    let enrolled = repository::is_student_enrolled_in_lesson_course(pool, lesson_id, student_id).await?;
    if !enrolled {
        return Err(AppError::Forbidden(
            "You must be enrolled in this course to access the quiz".to_string(),
        ));
    }

    let quiz = repository::find_quiz_by_lesson(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound("No quiz exists for this lesson".to_string()))?;

    let raw_questions = repository::find_quiz_questions(pool, quiz.id).await?;
    let mut questions = Vec::new();
    for q in &raw_questions {
        let raw_answers = repository::find_quiz_answers(pool, q.id).await?;
        let answers = raw_answers
            .iter()
            .map(|a| AnswerStudentDto {
                id: a.id,
                text: a.text.clone(),
            })
            .collect();
        questions.push(QuestionWithAnswersStudent {
            id: q.id,
            text: q.text.clone(),
            order_index: q.order_index,
            answers,
        });
    }

    Ok(QuizWithQuestionsStudent { quiz, questions })
}

pub async fn submit_quiz(
    pool: &PgPool,
    lesson_id: Uuid,
    student_id: Uuid,
    dto: SubmitQuizDto,
) -> Result<SubmissionResult, AppError> {
    // Check enrollment
    let enrolled = repository::is_student_enrolled_in_lesson_course(pool, lesson_id, student_id).await?;
    if !enrolled {
        return Err(AppError::Forbidden(
            "You must be enrolled in this course to submit a quiz".to_string(),
        ));
    }

    let quiz = repository::find_quiz_by_lesson(pool, lesson_id)
        .await?
        .ok_or_else(|| AppError::NotFound("No quiz exists for this lesson".to_string()))?;

    // Check if already submitted
    if repository::find_quiz_submission(pool, quiz.id, student_id).await?.is_some() {
        return Err(AppError::Conflict("You have already submitted this quiz".to_string()));
    }

    // Check deadline
    if let Some(deadline) = repository::find_lesson_deadline(pool, lesson_id).await? {
        let today = Utc::now().date_naive();
        if today > deadline.deadline {
            return Err(AppError::BadRequest(
                "The deadline for this quiz has passed".to_string(),
            ));
        }
    }

    // Grade by key
    let all_answers = repository::find_quiz_answers_for_quiz(pool, quiz.id).await?;
    let questions = repository::find_quiz_questions(pool, quiz.id).await?;
    let max_score = questions.len() as i32;

    let mut score = 0;
    for submission in &dto.answers {
        if let Some(answer) = all_answers.iter().find(|a| a.id == submission.answer_id) {
            if answer.is_correct && answer.question_id == submission.question_id {
                score += 1;
            }
        }
    }

    let sub = repository::create_quiz_submission(pool, quiz.id, student_id, score, max_score)
        .await
        .map_err(AppError::from)?;

    // Save individual answers
    for submission in &dto.answers {
        let _ = repository::save_quiz_student_answer(pool, sub.id, submission.question_id, submission.answer_id).await;
    }

    Ok(SubmissionResult {
        score,
        max_score,
        passed: true, // quizzes don't have a pass threshold
    })
}

// ═══════════════════════════════════════════════════════════════
//  Exam — Professor CRUD
// ═══════════════════════════════════════════════════════════════

pub async fn create_exam(
    pool: &PgPool,
    dto: CreateExamDto,
    professor_id: Uuid,
) -> Result<Exam, AppError> {
    if dto.name.trim().is_empty() {
        return Err(AppError::BadRequest("Exam name is required".to_string()));
    }
    if dto.duration_minutes <= 0 {
        return Err(AppError::BadRequest("Duration must be positive".to_string()));
    }
    if dto.max_students <= 0 {
        return Err(AppError::BadRequest("Max students must be positive".to_string()));
    }
    if dto.scheduled_at <= Utc::now() {
        return Err(AppError::BadRequest("Scheduled time must be in the future".to_string()));
    }

    repository::create_exam(pool, &dto, professor_id)
        .await
        .map_err(AppError::from)
}

pub async fn create_exam_director(
    pool: &PgPool,
    dto: CreateExamDto,
) -> Result<Exam, AppError> {
    if dto.name.trim().is_empty() {
        return Err(AppError::BadRequest("Exam name is required".to_string()));
    }
    if dto.duration_minutes <= 0 {
        return Err(AppError::BadRequest("Duration must be positive".to_string()));
    }
    if dto.max_students <= 0 {
        return Err(AppError::BadRequest("Max students must be positive".to_string()));
    }
    if dto.scheduled_at <= Utc::now() {
        return Err(AppError::BadRequest("Scheduled time must be in the future".to_string()));
    }
    let professor_id = find_best_professor(pool, dto.course_type_id, &dto.level).await?;
    repository::create_exam(pool, &dto, professor_id)
        .await
        .map_err(AppError::from)
}

pub async fn update_exam(
    pool: &PgPool,
    exam_id: Uuid,
    dto: UpdateExamDto,
    caller_id: Uuid,
    caller_role: &UserRole,
) -> Result<Exam, AppError> {
    let exam = if *caller_role == UserRole::Director {
        repository::find_exam_raw(pool, exam_id)
            .await?
            .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?
    } else {
        get_exam_checked(pool, exam_id, caller_id).await?
    };
    check_can_modify_exam(&exam)?;

    repository::update_exam(pool, exam_id, &dto)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))
}

pub async fn delete_exam(
    pool: &PgPool,
    exam_id: Uuid,
    caller_id: Uuid,
    caller_role: &UserRole,
) -> Result<(), AppError> {
    let exam = if *caller_role == UserRole::Director {
        repository::find_exam_raw(pool, exam_id)
            .await?
            .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?
    } else {
        get_exam_checked(pool, exam_id, caller_id).await?
    };
    check_can_modify_exam(&exam)?;

    let deleted = repository::delete_exam(pool, exam_id).await?;
    if !deleted {
        return Err(AppError::NotFound(format!("Exam with id {exam_id} not found")));
    }
    Ok(())
}

pub async fn publish_exam(
    pool: &PgPool,
    exam_id: Uuid,
    caller_id: Uuid,
) -> Result<Exam, AppError> {
    let exam = get_exam_checked(pool, exam_id, caller_id).await?;

    if exam.status != ExamStatus::Draft {
        return Err(AppError::BadRequest("Only draft exams can be published".to_string()));
    }

    // Must have at least one question
    let qcount = repository::count_exam_questions(pool, exam_id).await?;
    if qcount == 0 {
        return Err(AppError::BadRequest(
            "Cannot publish an exam with no questions".to_string(),
        ));
    }

    repository::update_exam_status(pool, exam_id, &ExamStatus::Published)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))
}

pub async fn list_my_exams(
    pool: &PgPool,
    professor_id: Uuid,
) -> Result<Vec<ExamWithDetails>, AppError> {
    repository::find_exams_by_professor(pool, professor_id)
        .await
        .map_err(AppError::from)
}

pub async fn get_exam(pool: &PgPool, exam_id: Uuid) -> Result<ExamWithDetails, AppError> {
    repository::find_exam_by_id(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))
}

pub async fn list_exams(pool: &PgPool, filter: ExamFilter) -> Result<Vec<ExamWithDetails>, AppError> {
    repository::find_exams(pool, &filter)
        .await
        .map_err(AppError::from)
}

// ═══════════════════════════════════════════════════════════════
//  Exam Questions — Professor
// ═══════════════════════════════════════════════════════════════

pub async fn add_exam_question(
    pool: &PgPool,
    exam_id: Uuid,
    dto: CreateExamQuestionDto,
    caller_id: Uuid,
) -> Result<QuestionWithAnswers, AppError> {
    let exam = get_exam_checked(pool, exam_id, caller_id).await?;

    if exam.status != ExamStatus::Draft {
        return Err(AppError::BadRequest(
            "Can only add questions to draft exams".to_string(),
        ));
    }

    if dto.text.trim().is_empty() {
        return Err(AppError::BadRequest("Question text is required".to_string()));
    }
    if dto.answers.is_empty() || dto.answers.len() > MAX_EXAM_ANSWERS {
        return Err(AppError::BadRequest(
            format!("Between 1 and {MAX_EXAM_ANSWERS} answers are required"),
        ));
    }
    if !dto.answers.iter().any(|a| a.is_correct) {
        return Err(AppError::BadRequest(
            "At least one answer must be correct".to_string(),
        ));
    }

    let count = repository::count_exam_questions(pool, exam_id).await?;
    if count >= MAX_EXAM_QUESTIONS {
        return Err(AppError::BadRequest(
            format!("Exam already has {count} questions (max {MAX_EXAM_QUESTIONS})"),
        ));
    }

    let question = repository::create_exam_question(pool, exam_id, dto.text.trim(), dto.order_index)
        .await
        .map_err(AppError::from)?;

    let mut answers = Vec::new();
    for a in &dto.answers {
        let answer = repository::create_exam_answer(pool, question.id, a.text.trim(), a.is_correct)
            .await
            .map_err(AppError::from)?;
        answers.push(AnswerDto {
            id: answer.id,
            text: answer.text,
            is_correct: answer.is_correct,
        });
    }

    Ok(QuestionWithAnswers {
        id: question.id,
        text: question.text,
        order_index: question.order_index,
        answers,
    })
}

pub async fn add_exam_questions_bulk(
    pool: &PgPool,
    exam_id: Uuid,
    dto: CreateExamBulkQuestionsDto,
    caller_id: Uuid,
) -> Result<Vec<QuestionWithAnswers>, AppError> {
    let exam = get_exam_checked(pool, exam_id, caller_id).await?;

    if exam.status != ExamStatus::Draft {
        return Err(AppError::BadRequest(
            "Can only add questions to draft exams".to_string(),
        ));
    }

    if dto.questions.is_empty() {
        return Err(AppError::BadRequest("At least one question is required".to_string()));
    }

    let existing_count = repository::count_exam_questions(pool, exam_id).await?;
    if existing_count + dto.questions.len() as i64 > MAX_EXAM_QUESTIONS {
        return Err(AppError::BadRequest(
            format!(
                "Too many questions. Exam has {} and you're adding {}. Max is {MAX_EXAM_QUESTIONS}",
                existing_count,
                dto.questions.len()
            ),
        ));
    }

    // Validate all before creating
    for (i, q) in dto.questions.iter().enumerate() {
        if q.text.trim().is_empty() {
            return Err(AppError::BadRequest(format!("Question {} has empty text", i + 1)));
        }
        if q.answers.is_empty() || q.answers.len() > MAX_EXAM_ANSWERS {
            return Err(AppError::BadRequest(
                format!("Question {} must have between 1 and {MAX_EXAM_ANSWERS} answers", i + 1),
            ));
        }
        if !q.answers.iter().any(|a| a.is_correct) {
            return Err(AppError::BadRequest(
                format!("Question {} must have at least one correct answer", i + 1),
            ));
        }
    }

    let mut result = Vec::new();
    for q in &dto.questions {
        let question = repository::create_exam_question(pool, exam_id, q.text.trim(), q.order_index)
            .await
            .map_err(AppError::from)?;

        let mut answers = Vec::new();
        for a in &q.answers {
            let answer = repository::create_exam_answer(pool, question.id, a.text.trim(), a.is_correct)
                .await
                .map_err(AppError::from)?;
            answers.push(AnswerDto {
                id: answer.id,
                text: answer.text,
                is_correct: answer.is_correct,
            });
        }

        result.push(QuestionWithAnswers {
            id: question.id,
            text: question.text,
            order_index: question.order_index,
            answers,
        });
    }

    Ok(result)
}

pub async fn delete_exam_question(
    pool: &PgPool,
    exam_id: Uuid,
    question_id: Uuid,
    caller_id: Uuid,
) -> Result<(), AppError> {
    let exam = get_exam_checked(pool, exam_id, caller_id).await?;

    if exam.status != ExamStatus::Draft {
        return Err(AppError::BadRequest(
            "Can only delete questions from draft exams".to_string(),
        ));
    }

    let deleted = repository::delete_exam_question(pool, question_id).await?;
    if !deleted {
        return Err(AppError::NotFound("Question not found".to_string()));
    }
    Ok(())
}

pub async fn get_exam_questions_professor(
    pool: &PgPool,
    exam_id: Uuid,
    caller_id: Uuid,
) -> Result<Vec<QuestionWithAnswers>, AppError> {
    let _exam = get_exam_checked(pool, exam_id, caller_id).await?;

    let questions = repository::find_exam_questions(pool, exam_id).await?;
    let mut result = Vec::new();
    for q in &questions {
        let raw_answers = repository::find_exam_answers(pool, q.id).await?;
        let answers = raw_answers
            .iter()
            .map(|a| AnswerDto {
                id: a.id,
                text: a.text.clone(),
                is_correct: a.is_correct,
            })
            .collect();
        result.push(QuestionWithAnswers {
            id: q.id,
            text: q.text.clone(),
            order_index: q.order_index,
            answers,
        });
    }
    Ok(result)
}

// ═══════════════════════════════════════════════════════════════
//  Exam — Student enrollment
// ═══════════════════════════════════════════════════════════════

pub async fn list_available_exams(
    pool: &PgPool,
    student_id: Uuid,
    filter: ExamFilter,
) -> Result<Vec<ExamWithDetails>, AppError> {
    // Get student's completed courses
    let completed = repository::find_student_completed_courses(pool, student_id).await?;

    // Get all published exams matching filter
    let mut filter_with_status = filter;
    filter_with_status.status = Some(ExamStatus::Published);
    let exams = repository::find_exams(pool, &filter_with_status).await?;

    // Filter by eligibility: student completed a course of same type + same or higher level
    let eligible: Vec<ExamWithDetails> = exams
        .into_iter()
        .filter(|exam| is_eligible_for_exam(exam, &completed))
        .collect();

    Ok(eligible)
}

pub async fn enroll_in_exam(
    pool: &PgPool,
    exam_id: Uuid,
    student_id: Uuid,
) -> Result<ExamEnrollment, AppError> {
    let exam = repository::find_exam_raw(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    if exam.status != ExamStatus::Published {
        return Err(AppError::BadRequest("Exam is not open for registration".to_string()));
    }

    // Check eligibility
    let completed = repository::find_student_completed_courses(pool, student_id).await?;
    let exam_details = repository::find_exam_by_id(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    if !is_eligible_for_exam(&exam_details, &completed) {
        return Err(AppError::Forbidden(
            "You are not eligible for this exam. You must complete a course of the same type and level (or higher).".to_string(),
        ));
    }

    // Check if already enrolled
    if repository::find_exam_enrollment(pool, exam_id, student_id).await?.is_some() {
        return Err(AppError::Conflict("Already enrolled in this exam".to_string()));
    }

    // Check capacity
    let enrolled_count = repository::count_active_exam_enrollments(pool, exam_id).await?;
    if enrolled_count >= exam.max_students as i64 {
        return Err(AppError::BadRequest("Exam is full".to_string()));
    }

    repository::create_exam_enrollment(pool, exam_id, student_id)
        .await
        .map_err(AppError::from)
}

pub async fn cancel_exam_enrollment(
    pool: &PgPool,
    exam_id: Uuid,
    student_id: Uuid,
) -> Result<(), AppError> {
    let exam = repository::find_exam_raw(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    // Can only cancel 7+ days before exam
    let days_until = (exam.scheduled_at - Utc::now()).num_days();
    if days_until < 7 {
        return Err(AppError::BadRequest(
            "Cannot cancel enrollment within 7 days of the exam".to_string(),
        ));
    }

    let cancelled = repository::cancel_exam_enrollment(pool, exam_id, student_id).await?;
    if !cancelled {
        return Err(AppError::NotFound(
            "No active enrollment found for this exam".to_string(),
        ));
    }
    Ok(())
}

pub async fn my_exam_enrollments(
    pool: &PgPool,
    student_id: Uuid,
) -> Result<Vec<ExamEnrollment>, AppError> {
    repository::find_exam_enrollments_by_student(pool, student_id)
        .await
        .map_err(AppError::from)
}

// ═══════════════════════════════════════════════════════════════
//  Exam — Student takes exam
// ═══════════════════════════════════════════════════════════════

pub async fn start_exam(
    pool: &PgPool,
    exam_id: Uuid,
    student_id: Uuid,
) -> Result<Vec<QuestionWithAnswersStudent>, AppError> {
    let exam = repository::find_exam_raw(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    // Check the exam is within the start window.
    // Students can start any time in [scheduled_at, scheduled_at + grace + duration].
    let now = Utc::now();
    let grace_end = exam.scheduled_at + chrono::Duration::minutes(EXAM_START_WINDOW_MINUTES);
    let window_end = grace_end + chrono::Duration::minutes(exam.duration_minutes as i64);

    if now < exam.scheduled_at {
        return Err(AppError::BadRequest("Exam has not started yet".to_string()));
    }
    if now > window_end {
        return Err(AppError::BadRequest(
            "The start window for this exam has passed".to_string(),
        ));
    }

    let enrollment = repository::find_exam_enrollment(pool, exam_id, student_id)
        .await?
        .ok_or_else(|| AppError::NotFound("You are not enrolled in this exam".to_string()))?;

    if enrollment.status != ExamEnrollmentStatus::Registered {
        return Err(AppError::BadRequest(
            format!("Cannot start exam: your status is {:?}", enrollment.status),
        ));
    }

    // Mark as started
    repository::start_exam_enrollment(pool, enrollment.id).await?;

    // Update exam status to in_progress if needed
    if exam.status == ExamStatus::Published {
        let _ = repository::update_exam_status(pool, exam_id, &ExamStatus::InProgress).await;
    }

    // Return questions without correct answers
    let questions = repository::find_exam_questions(pool, exam_id).await?;
    let mut result = Vec::new();
    for q in &questions {
        let raw_answers = repository::find_exam_answers(pool, q.id).await?;
        let answers = raw_answers
            .iter()
            .map(|a| AnswerStudentDto {
                id: a.id,
                text: a.text.clone(),
            })
            .collect();
        result.push(QuestionWithAnswersStudent {
            id: q.id,
            text: q.text.clone(),
            order_index: q.order_index,
            answers,
        });
    }

    Ok(result)
}

pub async fn submit_exam(
    pool: &PgPool,
    exam_id: Uuid,
    student_id: Uuid,
    dto: SubmitExamDto,
) -> Result<ExamSubmissionResult, AppError> {
    let exam = repository::find_exam_raw(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    let enrollment = repository::find_exam_enrollment(pool, exam_id, student_id)
        .await?
        .ok_or_else(|| AppError::NotFound("You are not enrolled in this exam".to_string()))?;

    if enrollment.status != ExamEnrollmentStatus::Started {
        return Err(AppError::BadRequest(
            "You have not started this exam or have already submitted".to_string(),
        ));
    }

    // Check if time has expired.
    // Deadline = min(started_at + duration, scheduled_at + grace + duration).
    // This ensures late starters get reduced time while on-time starters get full duration.
    let started_at = enrollment.started_at.ok_or_else(|| {
        AppError::InternalError("Missing started_at timestamp".to_string())
    })?;
    let rolling_deadline = started_at + chrono::Duration::minutes(exam.duration_minutes as i64);
    let grace_end = exam.scheduled_at + chrono::Duration::minutes(EXAM_START_WINDOW_MINUTES);
    let absolute_deadline = grace_end + chrono::Duration::minutes(exam.duration_minutes as i64);
    let deadline = rolling_deadline.min(absolute_deadline);
    let now = Utc::now();

    if now > deadline {
        return Err(AppError::BadRequest(
            "Your exam time has expired".to_string(),
        ));
    }

    // Grade
    let all_answers = repository::find_exam_answers_for_exam(pool, exam_id).await?;
    let questions = repository::find_exam_questions(pool, exam_id).await?;
    let max_score = questions.len() as i32;

    let mut score = 0;
    for sub in &dto.answers {
        if let Some(answer) = all_answers.iter().find(|a| a.id == sub.answer_id) {
            if answer.is_correct && answer.question_id == sub.question_id {
                score += 1;
            }
        }
    }

    // Save individual answers
    for sub in &dto.answers {
        let _ = repository::save_exam_student_answer(pool, enrollment.id, sub.question_id, sub.answer_id).await;
    }

    // Update enrollment
    repository::submit_exam_enrollment(pool, enrollment.id, score, max_score).await?;

    Ok(ExamSubmissionResult {
        message: "Exam submitted successfully. Results will be sent after director review.".to_string(),
    })
}

// ═══════════════════════════════════════════════════════════════
//  Exam — Director / Results
// ═══════════════════════════════════════════════════════════════

pub async fn get_exam_results(
    pool: &PgPool,
    exam_id: Uuid,
) -> Result<Vec<ExamEnrollmentWithStudent>, AppError> {
    let exam = repository::find_exam_raw(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    if exam.status != ExamStatus::GradingPending && exam.status != ExamStatus::Completed {
        return Err(AppError::BadRequest(
            "Exam results are not yet available".to_string(),
        ));
    }

    repository::find_exam_results_sorted(pool, exam_id)
        .await
        .map_err(AppError::from)
}

pub async fn complete_exam(
    pool: &PgPool,
    exam_id: Uuid,
    notifier: &NotificationClient,
) -> Result<Exam, AppError> {
    let exam = repository::find_exam_raw(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    if exam.status != ExamStatus::GradingPending {
        return Err(AppError::BadRequest(
            "Exam must be in grading_pending status to complete".to_string(),
        ));
    }

    let updated = repository::update_exam_status(pool, exam_id, &ExamStatus::Completed)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    // Notify all students who took the exam that results are available
    if let Ok(results) = repository::find_exam_results_sorted(pool, exam_id).await {
        let student_ids: Vec<Uuid> = results.iter().map(|r| r.student_id).collect();
        if !student_ids.is_empty() {
            let n = notifier.clone();
            let name = exam.name.clone();
            tokio::spawn(async move {
                n.notify_bulk(
                    &student_ids,
                    "exam_results_available",
                    "Rezultati ispita su dostupni",
                    &format!("Rezultati za ispit '{name}' su objavljeni. Proverite svoje ocene."),
                    Some(serde_json::json!({"entity_type": "exam", "entity_id": exam_id.to_string()})),
                ).await;
            });
        }

        // Notify top performer (first in sorted list = highest score)
        if let Some(top) = results.first() {
            if top.score.unwrap_or(0) > 0 {
                let n = notifier.clone();
                let name = exam.name.clone();
                let top_id = top.student_id;
                let score = top.score.unwrap_or(0);
                let max_score = top.max_score.unwrap_or(0);
                tokio::spawn(async move {
                    n.notify(
                        &top_id,
                        "exam_top_performer",
                        "Čestitamo! Najbolji rezultat na ispitu",
                        &format!("Ostvarili ste najbolji rezultat na ispitu '{name}' ({score}/{max_score}). Čestitamo!"),
                        Some(serde_json::json!({"entity_type": "exam", "entity_id": exam_id.to_string()})),
                    ).await;
                });
            }
        }
    }

    Ok(updated)
}

pub async fn get_exam_enrollments(
    pool: &PgPool,
    exam_id: Uuid,
    caller_id: Uuid,
    caller_role: &UserRole,
) -> Result<Vec<ExamEnrollmentWithStudent>, AppError> {
    let exam = repository::find_exam_raw(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    match caller_role {
        UserRole::Director => {},
        UserRole::Professor if exam.professor_id == caller_id => {},
        _ => return Err(AppError::Forbidden(
            "Only the exam professor or director can view enrollments".to_string(),
        )),
    }

    repository::find_exam_enrollments_by_exam(pool, exam_id)
        .await
        .map_err(AppError::from)
}

// ═══════════════════════════════════════════════════════════════
//  Background task: close expired exams
// ═══════════════════════════════════════════════════════════════

pub async fn close_expired_exams(pool: &PgPool, notifier: &NotificationClient) {
    match repository::find_exams_to_close(pool).await {
        Ok(exams) => {
            for exam in exams {
                log::info!("Closing expired exam: {} ({})", exam.name, exam.id);

                // Get all active enrollments and expire them
                if let Ok(enrollments) = repository::find_active_enrollments_for_exam(pool, exam.id).await {
                    let questions = repository::find_exam_questions(pool, exam.id).await.unwrap_or_default();
                    let max_score = questions.len() as i32;

                    for enrollment in enrollments {
                        let score = match enrollment.status {
                            ExamEnrollmentStatus::Registered => 0, // didn't show up
                            ExamEnrollmentStatus::Started => {
                                // Auto-grade what they answered so far
                                0 // they get 0 if they didn't submit
                            }
                            _ => continue,
                        };

                        let _ = repository::expire_enrollment(pool, enrollment.id, score, max_score).await;
                    }
                }

                // Move to grading_pending
                let _ = repository::update_exam_status(pool, exam.id, &ExamStatus::GradingPending).await;

                // Notify directors that exam needs review
                if let Ok(director_ids) = repository::find_director_ids(pool).await {
                    if !director_ids.is_empty() {
                        let n = notifier.clone();
                        let name = exam.name.clone();
                        let exam_id_val = exam.id;
                        tokio::spawn(async move {
                            n.notify_bulk(
                                &director_ids,
                                "exam_needs_review",
                                "Ispit čeka pregled",
                                &format!("Ispit '{name}' je završen i čeka pregled rezultata."),
                                Some(serde_json::json!({"entity_type": "exam", "entity_id": exam_id_val.to_string()})),
                            ).await;
                        });
                    }
                }
            }
        }
        Err(e) => {
            log::error!("Error finding expired exams: {e}");
        }
    }
}

// ═══════════════════════════════════════════════════════════════
//  Helpers
// ═══════════════════════════════════════════════════════════════

async fn get_exam_checked(
    pool: &PgPool,
    exam_id: Uuid,
    caller_id: Uuid,
) -> Result<Exam, AppError> {
    let exam = repository::find_exam_raw(pool, exam_id)
        .await?
        .ok_or_else(|| AppError::NotFound(format!("Exam with id {exam_id} not found")))?;

    if exam.professor_id != caller_id {
        return Err(AppError::Forbidden(
            "Only the exam creator can perform this action".to_string(),
        ));
    }
    Ok(exam)
}

fn check_can_modify_exam(exam: &Exam) -> Result<(), AppError> {
    if exam.status != ExamStatus::Draft && exam.status != ExamStatus::Published {
        return Err(AppError::BadRequest(
            "Cannot modify an exam that is in progress or completed".to_string(),
        ));
    }

    let days_until = (exam.scheduled_at - Utc::now()).num_days();
    if days_until < EXAM_MODIFY_DAYS_BEFORE {
        return Err(AppError::BadRequest(
            format!("Cannot modify exam within {EXAM_MODIFY_DAYS_BEFORE} days of scheduled date"),
        ));
    }

    Ok(())
}

fn skill_level_rank(level: &SkillLevel) -> i32 {
    match level {
        SkillLevel::Basic => 1,
        SkillLevel::Intermediate => 2,
        SkillLevel::Advanced => 3,
    }
}

async fn find_best_professor(
    pool: &PgPool,
    course_type_id: Uuid,
    exam_level: &CourseLevel,
) -> Result<Uuid, AppError> {
    let course_type_name = repository::find_course_type_name(pool, course_type_id)
        .await?
        .ok_or_else(|| AppError::NotFound("Course type not found".to_string()))?;

    let professors = repository::find_professors(pool).await?;
    if professors.is_empty() {
        return Err(AppError::NotFound("No professors found in the system".to_string()));
    }

    let exam_level_rank = level_rank(exam_level);

    let mut candidates: Vec<(Uuid, bool, i32, i64)> = Vec::new();
    for prof in &professors {
        let eligible = prof.skills.iter().any(|s| {
            s.name.to_lowercase() == course_type_name.to_lowercase()
                && skill_level_rank(&s.level) >= exam_level_rank
        });
        let exam_count = repository::count_professor_active_exams(pool, prof.id)
            .await
            .unwrap_or(0);
        let grade = prof.grade.unwrap_or(0);
        candidates.push((prof.id, eligible, grade, exam_count));
    }

    // Prefer professors with matching skills, sorted by grade DESC then exam_count ASC
    candidates.sort_by(|a, b| {
        b.1.cmp(&a.1)
            .then(b.2.cmp(&a.2))
            .then(a.3.cmp(&b.3))
    });

    candidates
        .first()
        .map(|(id, _, _, _)| *id)
        .ok_or_else(|| AppError::NotFound("No professors available".to_string()))
}

fn level_rank(level: &CourseLevel) -> i32 {
    match level {
        CourseLevel::Basic => 1,
        CourseLevel::Intermediate => 2,
        CourseLevel::Advanced => 3,
    }
}

fn is_eligible_for_exam(exam: &ExamWithDetails, completed_courses: &[StudentCompletedCourse]) -> bool {
    let exam_level = level_rank(&exam.level);
    completed_courses.iter().any(|c| {
        c.course_type_id == exam.course_type_id && level_rank(&c.level) >= exam_level
    })
}

async fn build_questions_with_answers(
    pool: &PgPool,
    quiz: &Quiz,
    include_correct: bool,
) -> Result<Vec<QuestionWithAnswers>, AppError> {
    let questions = repository::find_quiz_questions(pool, quiz.id).await?;
    let mut result = Vec::new();
    for q in &questions {
        let raw_answers = repository::find_quiz_answers(pool, q.id).await?;
        let answers = raw_answers
            .iter()
            .map(|a| AnswerDto {
                id: a.id,
                text: a.text.clone(),
                is_correct: if include_correct { a.is_correct } else { false },
            })
            .collect();
        result.push(QuestionWithAnswers {
            id: q.id,
            text: q.text.clone(),
            order_index: q.order_index,
            answers,
        });
    }
    Ok(result)
}

// ═══════════════════════════════════════════════════════════════
//  Reports
// ═══════════════════════════════════════════════════════════════

pub async fn report_exam_course_type_counts(
    pool: &PgPool,
) -> Result<Vec<CourseTypeCount>, AppError> {
    repository::report_exam_course_type_counts(pool)
        .await
        .map_err(AppError::from)
}

pub async fn report_exam_course_type_passes(
    pool: &PgPool,
) -> Result<Vec<CourseTypeStudentCount>, AppError> {
    repository::report_exam_course_type_passes(pool)
        .await
        .map_err(AppError::from)
}

pub async fn report_professor_exam_pass_rates(
    pool: &PgPool,
) -> Result<Vec<ProfessorExamPassRate>, AppError> {
    repository::report_professor_exam_pass_rates(pool)
        .await
        .map_err(AppError::from)
}

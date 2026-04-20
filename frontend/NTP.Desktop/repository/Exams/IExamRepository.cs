using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Exams;

namespace NTP.Desktop.repository.Exams
{
    public interface IExamRepository
    {
        // Exams
        Task<List<ExamWithDetails>> GetExamsAsync(ExamFilter? filter = null);
        Task<ExamWithDetails> GetExamAsync(Guid id);
        Task<List<ExamWithDetails>> GetMyExamsAsync();
        Task<List<ExamWithDetails>> GetAvailableExamsAsync(ExamFilter? filter = null);
        Task<Exam> CreateExamAsync(CreateExamDto dto);
        Task<Exam> CreateExamDirectorAsync(CreateExamDto dto);
        Task<Exam> UpdateExamAsync(Guid id, UpdateExamDto dto);
        Task DeleteExamAsync(Guid id);
        Task<Exam> PublishExamAsync(Guid id);

        // Exam Questions
        Task<List<QuestionWithAnswers>> GetExamQuestionsAsync(Guid examId);
        Task<QuestionWithAnswers> AddExamQuestionAsync(Guid examId, CreateExamQuestionDto dto);
        Task<List<QuestionWithAnswers>> AddExamQuestionsBulkAsync(Guid examId, CreateExamBulkQuestionsDto dto);
        Task DeleteExamQuestionAsync(Guid examId, Guid questionId);

        // Exam Enrollments
        Task<ExamEnrollment> EnrollInExamAsync(Guid examId);
        Task CancelExamEnrollmentAsync(Guid examId);
        Task<List<ExamEnrollmentWithStudent>> GetExamEnrollmentsAsync(Guid examId);
        Task<List<ExamEnrollment>> GetMyExamEnrollmentsAsync();

        // Taking Exam
        Task<List<QuestionWithAnswersStudent>> StartExamAsync(Guid examId);
        Task<ExamSubmissionResult> SubmitExamAsync(Guid examId, SubmitExamDto dto);

        // Director
        Task<List<ExamEnrollmentWithStudent>> GetExamResultsAsync(Guid examId);
        Task<Exam> CompleteExamAsync(Guid examId);

        // Quizzes
        Task<QuizWithQuestions> GetQuizProfessorAsync(Guid lessonId);
        Task<QuizWithQuestionsStudent> GetQuizStudentAsync(Guid lessonId);
        Task<QuestionWithAnswers> AddQuizQuestionAsync(Guid lessonId, CreateQuizQuestionDto dto);
        Task<QuizWithQuestions> AddQuizQuestionsBulkAsync(Guid lessonId, CreateQuizBulkDto dto);
        Task DeleteQuizQuestionAsync(Guid lessonId, Guid questionId);
        Task DeleteQuizAsync(Guid lessonId);
        Task<SubmissionResult> SubmitQuizAsync(Guid lessonId, SubmitQuizDto dto);
    }
}

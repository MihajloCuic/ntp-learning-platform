using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Exams;
using NTP.Desktop.repository.Exams;

namespace NTP.Desktop.service.Exams
{
    public class ExamService : IExamService
    {
        private readonly IExamRepository _examRepository;

        public ExamService(IExamRepository examRepository)
        {
            _examRepository = examRepository;
        }

        // ── Exams ──

        public async Task<List<ExamWithDetails>> GetExamsAsync(ExamFilter? filter = null)
        {
            return await _examRepository.GetExamsAsync(filter);
        }

        public async Task<ExamWithDetails> GetExamAsync(Guid id)
        {
            return await _examRepository.GetExamAsync(id);
        }

        public async Task<List<ExamWithDetails>> GetMyExamsAsync()
        {
            return await _examRepository.GetMyExamsAsync();
        }

        public async Task<List<ExamWithDetails>> GetAvailableExamsAsync(ExamFilter? filter = null)
        {
            return await _examRepository.GetAvailableExamsAsync(filter);
        }

        public async Task<Exam> CreateExamAsync(CreateExamDto dto)
        {
            return await _examRepository.CreateExamAsync(dto);
        }

        public async Task<Exam> CreateExamDirectorAsync(CreateExamDto dto)
        {
            return await _examRepository.CreateExamDirectorAsync(dto);
        }

        public async Task<Exam> UpdateExamAsync(Guid id, UpdateExamDto dto)
        {
            return await _examRepository.UpdateExamAsync(id, dto);
        }

        public async Task DeleteExamAsync(Guid id)
        {
            await _examRepository.DeleteExamAsync(id);
        }

        public async Task<Exam> PublishExamAsync(Guid id)
        {
            return await _examRepository.PublishExamAsync(id);
        }

        // ── Exam Questions ──

        public async Task<List<QuestionWithAnswers>> GetExamQuestionsAsync(Guid examId)
        {
            return await _examRepository.GetExamQuestionsAsync(examId);
        }

        public async Task<QuestionWithAnswers> AddExamQuestionAsync(Guid examId, CreateExamQuestionDto dto)
        {
            return await _examRepository.AddExamQuestionAsync(examId, dto);
        }

        public async Task<List<QuestionWithAnswers>> AddExamQuestionsBulkAsync(Guid examId, CreateExamBulkQuestionsDto dto)
        {
            return await _examRepository.AddExamQuestionsBulkAsync(examId, dto);
        }

        public async Task DeleteExamQuestionAsync(Guid examId, Guid questionId)
        {
            await _examRepository.DeleteExamQuestionAsync(examId, questionId);
        }

        // ── Exam Enrollments ──

        public async Task<ExamEnrollment> EnrollInExamAsync(Guid examId)
        {
            return await _examRepository.EnrollInExamAsync(examId);
        }

        public async Task CancelExamEnrollmentAsync(Guid examId)
        {
            await _examRepository.CancelExamEnrollmentAsync(examId);
        }

        public async Task<List<ExamEnrollmentWithStudent>> GetExamEnrollmentsAsync(Guid examId)
        {
            return await _examRepository.GetExamEnrollmentsAsync(examId);
        }

        public async Task<List<ExamEnrollment>> GetMyExamEnrollmentsAsync()
        {
            return await _examRepository.GetMyExamEnrollmentsAsync();
        }

        // ── Taking Exam ──

        public async Task<List<QuestionWithAnswersStudent>> StartExamAsync(Guid examId)
        {
            return await _examRepository.StartExamAsync(examId);
        }

        public async Task<ExamSubmissionResult> SubmitExamAsync(Guid examId, SubmitExamDto dto)
        {
            return await _examRepository.SubmitExamAsync(examId, dto);
        }

        // ── Director ──

        public async Task<List<ExamEnrollmentWithStudent>> GetExamResultsAsync(Guid examId)
        {
            return await _examRepository.GetExamResultsAsync(examId);
        }

        public async Task<Exam> CompleteExamAsync(Guid examId)
        {
            return await _examRepository.CompleteExamAsync(examId);
        }

        // ── Quizzes ──

        public async Task<QuizWithQuestions> GetQuizProfessorAsync(Guid lessonId)
        {
            return await _examRepository.GetQuizProfessorAsync(lessonId);
        }

        public async Task<QuizWithQuestionsStudent> GetQuizStudentAsync(Guid lessonId)
        {
            return await _examRepository.GetQuizStudentAsync(lessonId);
        }

        public async Task<QuestionWithAnswers> AddQuizQuestionAsync(Guid lessonId, CreateQuizQuestionDto dto)
        {
            return await _examRepository.AddQuizQuestionAsync(lessonId, dto);
        }

        public async Task<QuizWithQuestions> AddQuizQuestionsBulkAsync(Guid lessonId, CreateQuizBulkDto dto)
        {
            return await _examRepository.AddQuizQuestionsBulkAsync(lessonId, dto);
        }

        public async Task DeleteQuizQuestionAsync(Guid lessonId, Guid questionId)
        {
            await _examRepository.DeleteQuizQuestionAsync(lessonId, questionId);
        }

        public async Task DeleteQuizAsync(Guid lessonId)
        {
            await _examRepository.DeleteQuizAsync(lessonId);
        }

        public async Task<SubmissionResult> SubmitQuizAsync(Guid lessonId, SubmitQuizDto dto)
        {
            return await _examRepository.SubmitQuizAsync(lessonId, dto);
        }
    }
}

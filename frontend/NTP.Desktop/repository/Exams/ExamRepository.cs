using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Exams;
using NTP.Desktop.service.Api;

namespace NTP.Desktop.repository.Exams
{
    public class ExamRepository : IExamRepository
    {
        private readonly ApiClient _api;

        public ExamRepository(ApiClient api)
        {
            _api = api;
        }

        // ── Exams ──

        public async Task<List<ExamWithDetails>> GetExamsAsync(ExamFilter? filter = null)
        {
            var queryParams = new Dictionary<string, string?>();
            if (filter != null)
            {
                if (filter.CourseTypeId.HasValue)
                    queryParams["course_type_id"] = filter.CourseTypeId.Value.ToString();
                if (filter.Level.HasValue)
                    queryParams["level"] = filter.Level.Value.ToString().ToLower();
                if (filter.Status.HasValue)
                    queryParams["status"] = filter.Status.Value.ToString().ToLower();
                if (!string.IsNullOrEmpty(filter.Search))
                    queryParams["search"] = filter.Search;
            }
            return await _api.GetAsync<List<ExamWithDetails>>("/api/exams", queryParams);
        }

        public async Task<ExamWithDetails> GetExamAsync(Guid id)
        {
            return await _api.GetAsync<ExamWithDetails>($"/api/exams/{id}");
        }

        public async Task<List<ExamWithDetails>> GetMyExamsAsync()
        {
            return await _api.GetAsync<List<ExamWithDetails>>("/api/exams/my");
        }

        public async Task<List<ExamWithDetails>> GetAvailableExamsAsync(ExamFilter? filter = null)
        {
            var queryParams = new Dictionary<string, string?>();
            if (filter != null)
            {
                if (filter.CourseTypeId.HasValue)
                    queryParams["course_type_id"] = filter.CourseTypeId.Value.ToString();
                if (filter.Level.HasValue)
                    queryParams["level"] = filter.Level.Value.ToString().ToLower();
                if (!string.IsNullOrEmpty(filter.Search))
                    queryParams["search"] = filter.Search;
            }
            return await _api.GetAsync<List<ExamWithDetails>>("/api/exams/available", queryParams);
        }

        public async Task<Exam> CreateExamAsync(CreateExamDto dto)
        {
            return await _api.PostAsync<Exam>("/api/exams", dto);
        }

        public async Task<Exam> CreateExamDirectorAsync(CreateExamDto dto)
        {
            return await _api.PostAsync<Exam>("/api/exams/smart", dto);
        }

        public async Task<Exam> UpdateExamAsync(Guid id, UpdateExamDto dto)
        {
            return await _api.PutAsync<Exam>($"/api/exams/{id}", dto);
        }

        public async Task DeleteExamAsync(Guid id)
        {
            await _api.DeleteAsync($"/api/exams/{id}");
        }

        public async Task<Exam> PublishExamAsync(Guid id)
        {
            return await _api.PutAsync<Exam>($"/api/exams/{id}/publish");
        }

        // ── Exam Questions ──

        public async Task<List<QuestionWithAnswers>> GetExamQuestionsAsync(Guid examId)
        {
            return await _api.GetAsync<List<QuestionWithAnswers>>($"/api/exams/{examId}/questions");
        }

        public async Task<QuestionWithAnswers> AddExamQuestionAsync(Guid examId, CreateExamQuestionDto dto)
        {
            return await _api.PostAsync<QuestionWithAnswers>($"/api/exams/{examId}/questions", dto);
        }

        public async Task<List<QuestionWithAnswers>> AddExamQuestionsBulkAsync(Guid examId, CreateExamBulkQuestionsDto dto)
        {
            return await _api.PostAsync<List<QuestionWithAnswers>>($"/api/exams/{examId}/questions/bulk", dto);
        }

        public async Task DeleteExamQuestionAsync(Guid examId, Guid questionId)
        {
            await _api.DeleteAsync($"/api/exams/{examId}/questions/{questionId}");
        }

        // ── Exam Enrollments ──

        public async Task<ExamEnrollment> EnrollInExamAsync(Guid examId)
        {
            return await _api.PostAsync<ExamEnrollment>($"/api/exams/{examId}/enroll");
        }

        public async Task CancelExamEnrollmentAsync(Guid examId)
        {
            await _api.DeleteAsync($"/api/exams/{examId}/enroll");
        }

        public async Task<List<ExamEnrollmentWithStudent>> GetExamEnrollmentsAsync(Guid examId)
        {
            return await _api.GetAsync<List<ExamEnrollmentWithStudent>>($"/api/exams/{examId}/enrollments");
        }

        public async Task<List<ExamEnrollment>> GetMyExamEnrollmentsAsync()
        {
            return await _api.GetAsync<List<ExamEnrollment>>("/api/exams/my-enrollments");
        }

        // ── Taking Exam ──

        public async Task<List<QuestionWithAnswersStudent>> StartExamAsync(Guid examId)
        {
            return await _api.PostAsync<List<QuestionWithAnswersStudent>>($"/api/exams/{examId}/start");
        }

        public async Task<ExamSubmissionResult> SubmitExamAsync(Guid examId, SubmitExamDto dto)
        {
            return await _api.PostAsync<ExamSubmissionResult>($"/api/exams/{examId}/submit", dto);
        }

        // ── Director ──

        public async Task<List<ExamEnrollmentWithStudent>> GetExamResultsAsync(Guid examId)
        {
            return await _api.GetAsync<List<ExamEnrollmentWithStudent>>($"/api/exams/{examId}/results");
        }

        public async Task<Exam> CompleteExamAsync(Guid examId)
        {
            return await _api.PutAsync<Exam>($"/api/exams/{examId}/complete");
        }

        // ── Quizzes ──

        public async Task<QuizWithQuestions> GetQuizProfessorAsync(Guid lessonId)
        {
            return await _api.GetAsync<QuizWithQuestions>($"/api/quizzes/lessons/{lessonId}");
        }

        public async Task<QuizWithQuestionsStudent> GetQuizStudentAsync(Guid lessonId)
        {
            return await _api.GetAsync<QuizWithQuestionsStudent>($"/api/quizzes/student/lessons/{lessonId}");
        }

        public async Task<QuestionWithAnswers> AddQuizQuestionAsync(Guid lessonId, CreateQuizQuestionDto dto)
        {
            return await _api.PostAsync<QuestionWithAnswers>($"/api/quizzes/lessons/{lessonId}/questions", dto);
        }

        public async Task<QuizWithQuestions> AddQuizQuestionsBulkAsync(Guid lessonId, CreateQuizBulkDto dto)
        {
            return await _api.PostAsync<QuizWithQuestions>($"/api/quizzes/lessons/{lessonId}/questions/bulk", dto);
        }

        public async Task DeleteQuizQuestionAsync(Guid lessonId, Guid questionId)
        {
            await _api.DeleteAsync($"/api/quizzes/lessons/{lessonId}/questions/{questionId}");
        }

        public async Task DeleteQuizAsync(Guid lessonId)
        {
            await _api.DeleteAsync($"/api/quizzes/lessons/{lessonId}");
        }

        public async Task<SubmissionResult> SubmitQuizAsync(Guid lessonId, SubmitQuizDto dto)
        {
            return await _api.PostAsync<SubmissionResult>($"/api/quizzes/student/lessons/{lessonId}/submit", dto);
        }
    }
}

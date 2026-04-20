using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NTP.Desktop.model.Courses;
using NTP.Desktop.service.Api;

namespace NTP.Desktop.repository.Courses
{
    public class CourseRepository : ICourseRepository
    {
        private readonly ApiClient _api;

        // PascalCase → snake_case: "EnrollmentOpen" → "enrollment_open"
        private static string ToSnakeCase(string s) =>
            Regex.Replace(s, "(?<!^)([A-Z])", "_$1").ToLower();

        public CourseRepository(ApiClient api)
        {
            _api = api;
        }

        // ── Course Types ──

        public async Task<List<CourseType>> GetCourseTypesAsync()
        {
            return await _api.GetAsync<List<CourseType>>("/api/course-types");
        }

        public async Task<CourseType> CreateCourseTypeAsync(CreateCourseTypeDto dto)
        {
            return await _api.PostAsync<CourseType>("/api/course-types", dto);
        }

        public async Task DeleteCourseTypeAsync(Guid id)
        {
            await _api.DeleteAsync($"/api/course-types/{id}");
        }

        // ── Courses ──

        public async Task<List<CourseWithDetails>> GetCoursesAsync(CourseFilter? filter = null)
        {
            var queryParams = new Dictionary<string, string?>();
            if (filter != null)
            {
                if (filter.CourseTypeId.HasValue)
                    queryParams["course_type_id"] = filter.CourseTypeId.Value.ToString();
                if (filter.Status.HasValue)
                    queryParams["status"] = ToSnakeCase(filter.Status.Value.ToString());
                if (filter.ProfessorId.HasValue)
                    queryParams["professor_id"] = filter.ProfessorId.Value.ToString();
                if (filter.Level.HasValue)
                    queryParams["level"] = ToSnakeCase(filter.Level.Value.ToString());
                if (!string.IsNullOrEmpty(filter.Search))
                    queryParams["search"] = filter.Search;
            }
            return await _api.GetAsync<List<CourseWithDetails>>("/api/courses", queryParams);
        }

        public async Task<CourseWithDetails> GetCourseAsync(Guid id)
        {
            return await _api.GetAsync<CourseWithDetails>($"/api/courses/{id}");
        }

        public async Task<List<CourseWithDetails>> GetMyCoursesAsync(string? status = null)
        {
            var queryParams = new Dictionary<string, string?>();
            if (!string.IsNullOrEmpty(status))
                queryParams["status"] = status;
            return await _api.GetAsync<List<CourseWithDetails>>("/api/courses/my", queryParams);
        }

        public async Task<List<CourseWithDetails>> GetEnrolledCoursesAsync()
        {
            return await _api.GetAsync<List<CourseWithDetails>>("/api/courses/enrolled");
        }

        public async Task<Course> CreateCourseAsync(CreateCourseDto dto)
        {
            return await _api.PostAsync<Course>("/api/courses", dto);
        }

        public async Task<Course> UpdateCourseAsync(Guid id, UpdateCourseDto dto)
        {
            return await _api.PutAsync<Course>($"/api/courses/{id}", dto);
        }

        public async Task DeleteCourseAsync(Guid id)
        {
            await _api.DeleteAsync($"/api/courses/{id}");
        }

        public async Task<Course> PublishCourseAsync(Guid id)
        {
            return await _api.PutAsync<Course>($"/api/courses/{id}/publish");
        }

        public async Task<Course> CompleteCourseAsync(Guid id)
        {
            return await _api.PutAsync<Course>($"/api/courses/{id}/complete");
        }

        // ── Lessons ──

        public async Task<List<Lesson>> GetLessonsAsync(Guid courseId)
        {
            return await _api.GetAsync<List<Lesson>>($"/api/courses/{courseId}/lessons");
        }

        public async Task<Lesson> GetLessonAsync(Guid courseId, Guid lessonId)
        {
            return await _api.GetAsync<Lesson>($"/api/courses/{courseId}/lessons/{lessonId}");
        }

        public async Task<Lesson> CreateLessonAsync(Guid courseId, CreateLessonDto dto)
        {
            return await _api.PostAsync<Lesson>($"/api/courses/{courseId}/lessons", dto);
        }

        public async Task<Lesson> UpdateLessonAsync(Guid courseId, Guid lessonId, UpdateLessonDto dto)
        {
            return await _api.PutAsync<Lesson>($"/api/courses/{courseId}/lessons/{lessonId}", dto);
        }

        public async Task DeleteLessonAsync(Guid courseId, Guid lessonId)
        {
            await _api.DeleteAsync($"/api/courses/{courseId}/lessons/{lessonId}");
        }

        // ── Materials ──

        public async Task<List<MaterialResponse>> GetMaterialsAsync(Guid courseId, Guid lessonId)
        {
            return await _api.GetAsync<List<MaterialResponse>>(
                $"/api/courses/{courseId}/lessons/{lessonId}/materials");
        }

        public async Task<MaterialResponse> UploadPdfAsync(Guid courseId, Guid lessonId, string title, byte[] fileBytes)
        {
            var content = new MultipartFormDataContent();
            content.Add(new StringContent(title), "title");
            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
            content.Add(fileContent, "file", "document.pdf");

            return await _api.PostMultipartAsync<MaterialResponse>(
                $"/api/courses/{courseId}/lessons/{lessonId}/materials/upload", content);
        }

        public async Task<MaterialResponse> AddYoutubeMaterialAsync(Guid courseId, Guid lessonId, AddYoutubeMaterialDto dto)
        {
            return await _api.PostAsync<MaterialResponse>(
                $"/api/courses/{courseId}/lessons/{lessonId}/materials/youtube", dto);
        }

        public async Task<byte[]> DownloadMaterialAsync(Guid courseId, Guid lessonId, Guid materialId)
        {
            return await _api.GetBytesAsync(
                $"/api/courses/{courseId}/lessons/{lessonId}/materials/download/{materialId}");
        }

        public async Task DeleteMaterialAsync(Guid courseId, Guid lessonId, Guid materialId)
        {
            await _api.DeleteAsync(
                $"/api/courses/{courseId}/lessons/{lessonId}/materials/delete/{materialId}");
        }

        // ── Enrollments ──

        public async Task<List<CourseEnrollment>> GetMyEnrollmentsAsync()
        {
            return await _api.GetAsync<List<CourseEnrollment>>("/api/courses/my-enrollments");
        }

        public async Task<CourseEnrollment> EnrollAsync(Guid courseId)
        {
            return await _api.PostAsync<CourseEnrollment>($"/api/courses/{courseId}/enroll");
        }

        public async Task UnenrollAsync(Guid courseId)
        {
            await _api.DeleteAsync($"/api/courses/{courseId}/enroll");
        }

        public async Task<List<EnrollmentWithStudent>> GetEnrollmentsAsync(Guid courseId)
        {
            return await _api.GetAsync<List<EnrollmentWithStudent>>($"/api/courses/{courseId}/enrollments");
        }

        public async Task<CourseEnrollment> AcceptEnrollmentAsync(Guid courseId, Guid enrollmentId)
        {
            return await _api.PutAsync<CourseEnrollment>(
                $"/api/courses/{courseId}/enrollments/{enrollmentId}/accept");
        }

        public async Task<CourseEnrollment> RejectEnrollmentAsync(Guid courseId, Guid enrollmentId, RejectEnrollmentDto dto)
        {
            return await _api.PutAsync<CourseEnrollment>(
                $"/api/courses/{courseId}/enrollments/{enrollmentId}/reject", dto);
        }

        // ── Ratings ──

        public async Task<MyRatingDto> GetMyRatingAsync(Guid courseId)
        {
            return await _api.GetAsync<MyRatingDto>($"/api/courses/{courseId}/my-rating");
        }

        public async Task RateProfessorAsync(Guid courseId, int rating)
        {
            await _api.PostAsync($"/api/courses/{courseId}/rate", new RateProfessorDto { Rating = rating });
        }
    }
}

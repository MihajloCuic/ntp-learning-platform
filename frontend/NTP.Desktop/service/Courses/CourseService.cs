using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Courses;
using NTP.Desktop.repository.Courses;

namespace NTP.Desktop.service.Courses
{
    public class CourseService : ICourseService
    {
        private readonly ICourseRepository _courseRepository;

        public CourseService(ICourseRepository courseRepository)
        {
            _courseRepository = courseRepository;
        }

        // ── Course Types ──

        public async Task<List<CourseType>> GetCourseTypesAsync()
        {
            return await _courseRepository.GetCourseTypesAsync();
        }

        public async Task<CourseType> CreateCourseTypeAsync(CreateCourseTypeDto dto)
        {
            return await _courseRepository.CreateCourseTypeAsync(dto);
        }

        public async Task DeleteCourseTypeAsync(Guid id)
        {
            await _courseRepository.DeleteCourseTypeAsync(id);
        }

        // ── Courses ──

        public async Task<List<CourseWithDetails>> GetCoursesAsync(CourseFilter? filter = null)
        {
            return await _courseRepository.GetCoursesAsync(filter);
        }

        public async Task<CourseWithDetails> GetCourseAsync(Guid id)
        {
            return await _courseRepository.GetCourseAsync(id);
        }

        public async Task<List<CourseWithDetails>> GetMyCoursesAsync(string? status = null)
        {
            return await _courseRepository.GetMyCoursesAsync(status);
        }

        public async Task<List<CourseWithDetails>> GetEnrolledCoursesAsync()
        {
            return await _courseRepository.GetEnrolledCoursesAsync();
        }

        public async Task<Course> CreateCourseAsync(CreateCourseDto dto)
        {
            return await _courseRepository.CreateCourseAsync(dto);
        }

        public async Task<Course> UpdateCourseAsync(Guid id, UpdateCourseDto dto)
        {
            return await _courseRepository.UpdateCourseAsync(id, dto);
        }

        public async Task DeleteCourseAsync(Guid id)
        {
            await _courseRepository.DeleteCourseAsync(id);
        }

        public async Task<Course> PublishCourseAsync(Guid id)
        {
            return await _courseRepository.PublishCourseAsync(id);
        }

        public async Task<Course> CompleteCourseAsync(Guid id)
        {
            return await _courseRepository.CompleteCourseAsync(id);
        }

        // ── Lessons ──

        public async Task<List<Lesson>> GetLessonsAsync(Guid courseId)
        {
            return await _courseRepository.GetLessonsAsync(courseId);
        }

        public async Task<Lesson> GetLessonAsync(Guid courseId, Guid lessonId)
        {
            return await _courseRepository.GetLessonAsync(courseId, lessonId);
        }

        public async Task<Lesson> CreateLessonAsync(Guid courseId, CreateLessonDto dto)
        {
            return await _courseRepository.CreateLessonAsync(courseId, dto);
        }

        public async Task<Lesson> UpdateLessonAsync(Guid courseId, Guid lessonId, UpdateLessonDto dto)
        {
            return await _courseRepository.UpdateLessonAsync(courseId, lessonId, dto);
        }

        public async Task DeleteLessonAsync(Guid courseId, Guid lessonId)
        {
            await _courseRepository.DeleteLessonAsync(courseId, lessonId);
        }

        // ── Materials ──

        public async Task<List<MaterialResponse>> GetMaterialsAsync(Guid courseId, Guid lessonId)
        {
            return await _courseRepository.GetMaterialsAsync(courseId, lessonId);
        }

        public async Task<MaterialResponse> UploadPdfAsync(Guid courseId, Guid lessonId, string title, byte[] fileBytes)
        {
            return await _courseRepository.UploadPdfAsync(courseId, lessonId, title, fileBytes);
        }

        public async Task<MaterialResponse> AddYoutubeMaterialAsync(Guid courseId, Guid lessonId, AddYoutubeMaterialDto dto)
        {
            return await _courseRepository.AddYoutubeMaterialAsync(courseId, lessonId, dto);
        }

        public async Task<byte[]> DownloadMaterialAsync(Guid courseId, Guid lessonId, Guid materialId)
        {
            return await _courseRepository.DownloadMaterialAsync(courseId, lessonId, materialId);
        }

        public async Task DeleteMaterialAsync(Guid courseId, Guid lessonId, Guid materialId)
        {
            await _courseRepository.DeleteMaterialAsync(courseId, lessonId, materialId);
        }

        // ── Enrollments ──

        public async Task<List<CourseEnrollment>> GetMyEnrollmentsAsync()
        {
            return await _courseRepository.GetMyEnrollmentsAsync();
        }

        public async Task<CourseEnrollment> EnrollAsync(Guid courseId)
        {
            return await _courseRepository.EnrollAsync(courseId);
        }

        public async Task UnenrollAsync(Guid courseId)
        {
            await _courseRepository.UnenrollAsync(courseId);
        }

        public async Task<List<EnrollmentWithStudent>> GetEnrollmentsAsync(Guid courseId)
        {
            return await _courseRepository.GetEnrollmentsAsync(courseId);
        }

        public async Task<CourseEnrollment> AcceptEnrollmentAsync(Guid courseId, Guid enrollmentId)
        {
            return await _courseRepository.AcceptEnrollmentAsync(courseId, enrollmentId);
        }

        public async Task<CourseEnrollment> RejectEnrollmentAsync(Guid courseId, Guid enrollmentId, RejectEnrollmentDto dto)
        {
            return await _courseRepository.RejectEnrollmentAsync(courseId, enrollmentId, dto);
        }

        // ── Ratings ──

        public async Task<MyRatingDto> GetMyRatingAsync(Guid courseId)
        {
            return await _courseRepository.GetMyRatingAsync(courseId);
        }

        public async Task RateProfessorAsync(Guid courseId, int rating)
        {
            await _courseRepository.RateProfessorAsync(courseId, rating);
        }
    }
}

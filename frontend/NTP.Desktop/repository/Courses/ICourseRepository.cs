using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NTP.Desktop.model.Courses;

namespace NTP.Desktop.repository.Courses
{
    public interface ICourseRepository
    {
        // Course Types
        Task<List<CourseType>> GetCourseTypesAsync();
        Task<CourseType> CreateCourseTypeAsync(CreateCourseTypeDto dto);
        Task DeleteCourseTypeAsync(Guid id);

        // Courses
        Task<List<CourseWithDetails>> GetCoursesAsync(CourseFilter? filter = null);
        Task<CourseWithDetails> GetCourseAsync(Guid id);
        Task<List<CourseWithDetails>> GetMyCoursesAsync(string? status = null);
        Task<List<CourseWithDetails>> GetEnrolledCoursesAsync();
        Task<Course> CreateCourseAsync(CreateCourseDto dto);
        Task<Course> UpdateCourseAsync(Guid id, UpdateCourseDto dto);
        Task DeleteCourseAsync(Guid id);
        Task<Course> PublishCourseAsync(Guid id);
        Task<Course> CompleteCourseAsync(Guid id);

        // Lessons
        Task<List<Lesson>> GetLessonsAsync(Guid courseId);
        Task<Lesson> GetLessonAsync(Guid courseId, Guid lessonId);
        Task<Lesson> CreateLessonAsync(Guid courseId, CreateLessonDto dto);
        Task<Lesson> UpdateLessonAsync(Guid courseId, Guid lessonId, UpdateLessonDto dto);
        Task DeleteLessonAsync(Guid courseId, Guid lessonId);

        // Materials
        Task<List<MaterialResponse>> GetMaterialsAsync(Guid courseId, Guid lessonId);
        Task<MaterialResponse> UploadPdfAsync(Guid courseId, Guid lessonId, string title, byte[] fileBytes);
        Task<MaterialResponse> AddYoutubeMaterialAsync(Guid courseId, Guid lessonId, AddYoutubeMaterialDto dto);
        Task<byte[]> DownloadMaterialAsync(Guid courseId, Guid lessonId, Guid materialId);
        Task DeleteMaterialAsync(Guid courseId, Guid lessonId, Guid materialId);

        // Enrollments
        Task<List<CourseEnrollment>> GetMyEnrollmentsAsync();
        Task<CourseEnrollment> EnrollAsync(Guid courseId);
        Task UnenrollAsync(Guid courseId);
        Task<List<EnrollmentWithStudent>> GetEnrollmentsAsync(Guid courseId);
        Task<CourseEnrollment> AcceptEnrollmentAsync(Guid courseId, Guid enrollmentId);
        Task<CourseEnrollment> RejectEnrollmentAsync(Guid courseId, Guid enrollmentId, RejectEnrollmentDto dto);

        // Ratings
        Task<MyRatingDto> GetMyRatingAsync(Guid courseId);
        Task RateProfessorAsync(Guid courseId, int rating);
    }
}

using System;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Courses
{
    public class Course
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("course_type_id")]
        public Guid CourseTypeId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel Level { get; set; }

        [JsonPropertyName("professor_id")]
        public Guid ProfessorId { get; set; }

        [JsonPropertyName("max_students")]
        public int MaxStudents { get; set; }

        [JsonPropertyName("duration_weeks")]
        public int DurationWeeks { get; set; }

        [JsonPropertyName("start_date")]
        public string StartDate { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public CourseStatus Status { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }

    public class CourseWithDetails
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("course_type_id")]
        public Guid CourseTypeId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel Level { get; set; }

        [JsonPropertyName("professor_id")]
        public Guid ProfessorId { get; set; }

        [JsonPropertyName("max_students")]
        public int MaxStudents { get; set; }

        [JsonPropertyName("duration_weeks")]
        public int DurationWeeks { get; set; }

        [JsonPropertyName("start_date")]
        public string StartDate { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public CourseStatus Status { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("updated_at")]
        public DateTime UpdatedAt { get; set; }

        [JsonPropertyName("completed_at")]
        public DateTime? CompletedAt { get; set; }

        [JsonPropertyName("course_type_name")]
        public string CourseTypeName { get; set; } = string.Empty;

        [JsonPropertyName("professor_first_name")]
        public string ProfessorFirstName { get; set; } = string.Empty;

        [JsonPropertyName("professor_last_name")]
        public string ProfessorLastName { get; set; } = string.Empty;

        [JsonPropertyName("enrolled_count")]
        public int? EnrolledCount { get; set; }

        public string ProfessorFullName => $"{ProfessorFirstName} {ProfessorLastName}";
    }

    public class MyRatingDto
    {
        [JsonPropertyName("has_rated")]
        public bool HasRated { get; set; }

        [JsonPropertyName("rating")]
        public int? Rating { get; set; }

        [JsonPropertyName("course_grade")]
        public double? CourseGrade { get; set; }
    }

    public class RateProfessorDto
    {
        [JsonPropertyName("rating")]
        public int Rating { get; set; }
    }

    public class CreateCourseDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("course_type_id")]
        public Guid CourseTypeId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel Level { get; set; }

        [JsonPropertyName("professor_id")]
        public Guid? ProfessorId { get; set; }

        [JsonPropertyName("max_students")]
        public int MaxStudents { get; set; }

        [JsonPropertyName("duration_weeks")]
        public int DurationWeeks { get; set; }

        [JsonPropertyName("start_date")]
        public string StartDate { get; set; } = string.Empty;
    }

    public class UpdateCourseDto
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("course_type_id")]
        public Guid? CourseTypeId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel? Level { get; set; }

        [JsonPropertyName("max_students")]
        public int? MaxStudents { get; set; }

        [JsonPropertyName("duration_weeks")]
        public int? DurationWeeks { get; set; }

        [JsonPropertyName("start_date")]
        public string? StartDate { get; set; }
    }

    public class CourseFilter
    {
        [JsonPropertyName("course_type_id")]
        public Guid? CourseTypeId { get; set; }

        [JsonPropertyName("status")]
        public CourseStatus? Status { get; set; }

        [JsonPropertyName("professor_id")]
        public Guid? ProfessorId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel? Level { get; set; }

        [JsonPropertyName("search")]
        public string? Search { get; set; }
    }
}

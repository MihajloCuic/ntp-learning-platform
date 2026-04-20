using System;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Exams
{
    public class Exam
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("course_type_id")]
        public Guid CourseTypeId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel Level { get; set; }

        [JsonPropertyName("professor_id")]
        public Guid ProfessorId { get; set; }

        [JsonPropertyName("scheduled_at")]
        public DateTime ScheduledAt { get; set; }

        [JsonPropertyName("duration_minutes")]
        public int DurationMinutes { get; set; }

        [JsonPropertyName("max_students")]
        public int MaxStudents { get; set; }

        [JsonPropertyName("status")]
        public ExamStatus Status { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }

    public class ExamWithDetails
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("course_type_id")]
        public Guid CourseTypeId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel Level { get; set; }

        [JsonPropertyName("professor_id")]
        public Guid ProfessorId { get; set; }

        [JsonPropertyName("scheduled_at")]
        public DateTime ScheduledAt { get; set; }

        [JsonPropertyName("duration_minutes")]
        public int DurationMinutes { get; set; }

        [JsonPropertyName("max_students")]
        public int MaxStudents { get; set; }

        [JsonPropertyName("status")]
        public ExamStatus Status { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("updated_at")]
        public DateTime UpdatedAt { get; set; }

        [JsonPropertyName("course_type_name")]
        public string CourseTypeName { get; set; } = string.Empty;

        [JsonPropertyName("professor_first_name")]
        public string ProfessorFirstName { get; set; } = string.Empty;

        [JsonPropertyName("professor_last_name")]
        public string ProfessorLastName { get; set; } = string.Empty;

        [JsonPropertyName("enrolled_count")]
        public int? EnrolledCount { get; set; }

        public string ProfessorFullName => $"{ProfessorFirstName} {ProfessorLastName}";

        /// <summary>Shows "X / Max" enrollment count, e.g. "4 / 25"</summary>
        public string EnrolledDisplay => $"{EnrolledCount ?? 0} / {MaxStudents}";
    }

    public class CreateExamDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("course_type_id")]
        public Guid CourseTypeId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel Level { get; set; }

        [JsonPropertyName("scheduled_at")]
        public string ScheduledAt { get; set; } = string.Empty;

        [JsonPropertyName("duration_minutes")]
        public int DurationMinutes { get; set; }

        [JsonPropertyName("max_students")]
        public int MaxStudents { get; set; }
    }

    public class UpdateExamDto
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("course_type_id")]
        public Guid? CourseTypeId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel? Level { get; set; }

        [JsonPropertyName("scheduled_at")]
        public string? ScheduledAt { get; set; }

        [JsonPropertyName("duration_minutes")]
        public int? DurationMinutes { get; set; }

        [JsonPropertyName("max_students")]
        public int? MaxStudents { get; set; }
    }

    public class ExamFilter
    {
        [JsonPropertyName("course_type_id")]
        public Guid? CourseTypeId { get; set; }

        [JsonPropertyName("level")]
        public CourseLevel? Level { get; set; }

        [JsonPropertyName("status")]
        public ExamStatus? Status { get; set; }

        [JsonPropertyName("search")]
        public string? Search { get; set; }
    }
}

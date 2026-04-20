using System;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Courses
{
    public class CourseEnrollment
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("course_id")]
        public Guid CourseId { get; set; }

        [JsonPropertyName("student_id")]
        public Guid StudentId { get; set; }

        [JsonPropertyName("status")]
        public EnrollmentStatus Status { get; set; }

        [JsonPropertyName("rejection_reason")]
        public string? RejectionReason { get; set; }

        [JsonPropertyName("enrolled_at")]
        public DateTime EnrolledAt { get; set; }
    }

    public class EnrollmentWithStudent
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("course_id")]
        public Guid CourseId { get; set; }

        [JsonPropertyName("student_id")]
        public Guid StudentId { get; set; }

        [JsonPropertyName("status")]
        public EnrollmentStatus Status { get; set; }

        [JsonPropertyName("rejection_reason")]
        public string? RejectionReason { get; set; }

        [JsonPropertyName("enrolled_at")]
        public DateTime EnrolledAt { get; set; }

        [JsonPropertyName("student_email")]
        public string StudentEmail { get; set; } = string.Empty;

        [JsonPropertyName("student_first_name")]
        public string StudentFirstName { get; set; } = string.Empty;

        [JsonPropertyName("student_last_name")]
        public string StudentLastName { get; set; } = string.Empty;

        public string StudentFullName => $"{StudentFirstName} {StudentLastName}";
    }

    public class RejectEnrollmentDto
    {
        [JsonPropertyName("reason")]
        public string Reason { get; set; } = string.Empty;
    }
}

using System;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Exams
{
    public class ExamEnrollment
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("exam_id")]
        public Guid ExamId { get; set; }

        [JsonPropertyName("student_id")]
        public Guid StudentId { get; set; }

        [JsonPropertyName("status")]
        public ExamEnrollmentStatus Status { get; set; }

        [JsonPropertyName("started_at")]
        public DateTime? StartedAt { get; set; }

        [JsonPropertyName("submitted_at")]
        public DateTime? SubmittedAt { get; set; }

        [JsonPropertyName("score")]
        public int? Score { get; set; }

        [JsonPropertyName("max_score")]
        public int? MaxScore { get; set; }

        [JsonPropertyName("enrolled_at")]
        public DateTime EnrolledAt { get; set; }
    }

    public class ExamEnrollmentWithStudent
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("exam_id")]
        public Guid ExamId { get; set; }

        [JsonPropertyName("student_id")]
        public Guid StudentId { get; set; }

        [JsonPropertyName("status")]
        public ExamEnrollmentStatus Status { get; set; }

        [JsonPropertyName("started_at")]
        public DateTime? StartedAt { get; set; }

        [JsonPropertyName("submitted_at")]
        public DateTime? SubmittedAt { get; set; }

        [JsonPropertyName("score")]
        public int? Score { get; set; }

        [JsonPropertyName("max_score")]
        public int? MaxScore { get; set; }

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
}

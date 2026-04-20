using System;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Courses
{
    public class Lesson
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("course_id")]
        public Guid CourseId { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("order_index")]
        public int OrderIndex { get; set; }

        [JsonPropertyName("deadline")]
        public string Deadline { get; set; } = string.Empty;

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }
    }

    public class CreateLessonDto
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("order_index")]
        public int OrderIndex { get; set; }

        [JsonPropertyName("deadline")]
        public string Deadline { get; set; } = string.Empty;
    }

    public class UpdateLessonDto
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("order_index")]
        public int? OrderIndex { get; set; }

        [JsonPropertyName("deadline")]
        public string? Deadline { get; set; }
    }
}

using System;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Courses
{
    public class CourseType
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    public class CreateCourseTypeDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}

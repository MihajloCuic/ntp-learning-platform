using System;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Reports
{
    public class CourseTypeCount
    {
        [JsonPropertyName("course_type_id")]
        public Guid CourseTypeId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("count")]
        public long Count { get; set; }
    }

    public class CourseTypeStudentCount
    {
        [JsonPropertyName("course_type_id")]
        public Guid CourseTypeId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("student_count")]
        public long StudentCount { get; set; }
    }

    public class ProfessorCourseGrade
    {
        [JsonPropertyName("professor_id")]
        public Guid ProfessorId { get; set; }

        [JsonPropertyName("first_name")]
        public string FirstName { get; set; } = string.Empty;

        [JsonPropertyName("last_name")]
        public string LastName { get; set; } = string.Empty;

        [JsonPropertyName("avg_grade")]
        public double? AvgGrade { get; set; }

        [JsonPropertyName("course_count")]
        public long CourseCount { get; set; }
    }

    public class ProfessorExamPassRate
    {
        [JsonPropertyName("professor_id")]
        public Guid ProfessorId { get; set; }

        [JsonPropertyName("avg_pass_rate")]
        public double? AvgPassRate { get; set; }

        [JsonPropertyName("exam_count")]
        public long ExamCount { get; set; }
    }

    public class DropoutByLevel
    {
        [JsonPropertyName("level")]
        public CourseLevel Level { get; set; }

        [JsonPropertyName("total")]
        public long Total { get; set; }

        [JsonPropertyName("dropouts")]
        public long Dropouts { get; set; }

        [JsonPropertyName("dropout_rate")]
        public double DropoutRate { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Exams
{
    public class CreateExamQuestionDto
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("order_index")]
        public int OrderIndex { get; set; }

        [JsonPropertyName("answers")]
        public List<CreateAnswerDto> Answers { get; set; } = new();
    }

    public class CreateExamBulkQuestionsDto
    {
        [JsonPropertyName("questions")]
        public List<CreateExamQuestionDto> Questions { get; set; } = new();
    }

    public class SubmitExamDto
    {
        [JsonPropertyName("answers")]
        public List<ExamAnswerSubmission> Answers { get; set; } = new();
    }

    public class ExamAnswerSubmission
    {
        [JsonPropertyName("question_id")]
        public Guid QuestionId { get; set; }

        [JsonPropertyName("answer_id")]
        public Guid AnswerId { get; set; }
    }

    public class ExamSubmissionResult
    {
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }
}

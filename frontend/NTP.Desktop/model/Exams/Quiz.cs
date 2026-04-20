using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Exams
{
    public class Quiz
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("lesson_id")]
        public Guid LessonId { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }
    }

    public class QuizWithQuestions
    {
        [JsonPropertyName("quiz")]
        public Quiz Quiz { get; set; } = null!;

        [JsonPropertyName("questions")]
        public List<QuestionWithAnswers> Questions { get; set; } = new();
    }

    public class QuizWithQuestionsStudent
    {
        [JsonPropertyName("quiz")]
        public Quiz Quiz { get; set; } = null!;

        [JsonPropertyName("questions")]
        public List<QuestionWithAnswersStudent> Questions { get; set; } = new();
    }

    public class QuestionWithAnswers
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("order_index")]
        public int OrderIndex { get; set; }

        [JsonPropertyName("answers")]
        public List<AnswerDto> Answers { get; set; } = new();
    }

    public class QuestionWithAnswersStudent
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("order_index")]
        public int OrderIndex { get; set; }

        [JsonPropertyName("answers")]
        public List<AnswerStudentDto> Answers { get; set; } = new();
    }

    public class AnswerDto
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("is_correct")]
        public bool IsCorrect { get; set; }
    }

    public class AnswerStudentDto
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }

    public class CreateQuizQuestionDto
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("order_index")]
        public int OrderIndex { get; set; }

        [JsonPropertyName("answers")]
        public List<CreateAnswerDto> Answers { get; set; } = new();
    }

    public class CreateAnswerDto
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("is_correct")]
        public bool IsCorrect { get; set; }
    }

    public class CreateQuizBulkDto
    {
        [JsonPropertyName("questions")]
        public List<CreateQuizQuestionDto> Questions { get; set; } = new();
    }

    public class SubmitQuizDto
    {
        [JsonPropertyName("answers")]
        public List<QuizAnswerSubmission> Answers { get; set; } = new();
    }

    public class QuizAnswerSubmission
    {
        [JsonPropertyName("question_id")]
        public Guid QuestionId { get; set; }

        [JsonPropertyName("answer_id")]
        public Guid AnswerId { get; set; }
    }

    public class SubmissionResult
    {
        [JsonPropertyName("score")]
        public int Score { get; set; }

        [JsonPropertyName("max_score")]
        public int MaxScore { get; set; }

        [JsonPropertyName("passed")]
        public bool Passed { get; set; }
    }
}

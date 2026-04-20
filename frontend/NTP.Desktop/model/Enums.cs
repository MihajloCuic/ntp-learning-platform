using System.Text.Json.Serialization;

namespace NTP.Desktop.model
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum Gender
    {
        Male,
        Female
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum UserRole
    {
        Student,
        Professor,
        Director
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CourseLevel
    {
        Basic,
        Intermediate,
        Advanced
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SkillLevel
    {
        Basic,
        Intermediate,
        Advanced
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CourseStatus
    {
        Draft,
        EnrollmentOpen,
        EnrollmentClosed,
        InProgress,
        ReviewPeriod,
        Completed
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EnrollmentStatus
    {
        Pending,
        Accepted,
        Rejected,
        DroppedOut
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum MaterialType
    {
        Pdf,
        YoutubeVideo
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ExamStatus
    {
        Draft,
        Published,
        InProgress,
        GradingPending,
        Completed
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ExamEnrollmentStatus
    {
        Registered,
        Started,
        Submitted,
        Expired,
        Cancelled
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum NotificationType
    {
        EnrollmentAccepted,
        EnrollmentRejected,
        CourseModified,
        CourseDeleted,
        CourseCompleted,
        ExamResultsAvailable,
        ExamTopPerformer,
        PenaltyPoint,
        CourseAssigned,
        CourseModifiedByDirector,
        CourseDeletedByDirector,
        CourseCompletedProfessor,
        NewEnrollmentRequest,
        ExamNeedsReview,
        CourseCompletedDirector
    }

    public enum SortingDirection
    {
        None,
        Ascending,
        Descending
    }
}

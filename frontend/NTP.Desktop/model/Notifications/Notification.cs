using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Notifications
{
    public class Notification
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonPropertyName("notification_type")]
        public NotificationType NotificationType { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("is_read")]
        public bool IsRead { get; set; }

        [JsonPropertyName("read_at")]
        public DateTime? ReadAt { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("metadata")]
        public JsonElement? Metadata { get; set; }

        public string? EntityType =>
            Metadata.HasValue && Metadata.Value.ValueKind == JsonValueKind.Object
            && Metadata.Value.TryGetProperty("entity_type", out var v)
                ? v.GetString() : null;

        public string? EntityId =>
            Metadata.HasValue && Metadata.Value.ValueKind == JsonValueKind.Object
            && Metadata.Value.TryGetProperty("entity_id", out var v)
                ? v.GetString() : null;
    }

    public class UnreadCount
    {
        [JsonPropertyName("count")]
        public long Count { get; set; }
    }
}

using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Auth
{
    public class RegisterDto
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("password")]
        public string Password { get; set; } = string.Empty;

        [JsonPropertyName("first_name")]
        public string FirstName { get; set; } = string.Empty;

        [JsonPropertyName("last_name")]
        public string LastName { get; set; } = string.Empty;

        [JsonPropertyName("gender")]
        public Gender Gender { get; set; }

        [JsonPropertyName("birthday")]
        public string Birthday { get; set; } = string.Empty;

        [JsonPropertyName("phone")]
        public string? Phone { get; set; }
    }
}

using System.Text.Json.Serialization;
using NTP.Desktop.model.Users;

namespace NTP.Desktop.model.Auth
{
    public class AuthResponse
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;

        [JsonPropertyName("user")]
        public User User { get; set; } = null!;
    }
}

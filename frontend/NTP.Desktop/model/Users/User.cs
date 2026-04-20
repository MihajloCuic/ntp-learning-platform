using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace NTP.Desktop.model.Users
{
    public class Skill
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("level")]
        public SkillLevel Level { get; set; }

        public override string ToString() => $"{Name} ({Level})";
    }

    public class User
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("first_name")]
        public string FirstName { get; set; } = string.Empty;

        [JsonPropertyName("last_name")]
        public string LastName { get; set; } = string.Empty;

        [JsonPropertyName("role")]
        public UserRole Role { get; set; }

        [JsonPropertyName("gender")]
        public Gender Gender { get; set; }

        [JsonPropertyName("birthday")]
        public DateTime Birthday { get; set; }

        [JsonPropertyName("phone")]
        public string? Phone { get; set; }

        [JsonPropertyName("skills")]
        public List<Skill> Skills { get; set; } = new();

        [JsonPropertyName("grade")]
        public int? Grade { get; set; }

        public string FullName => $"{FirstName} {LastName}";

        public string SkillsDisplay => Skills.Count == 0
            ? "—"
            : string.Join(", ", Skills.ConvertAll(s => s.ToString()));
    }

    public class CreateUserDto
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("password")]
        public string Password { get; set; } = string.Empty;

        [JsonPropertyName("first_name")]
        public string FirstName { get; set; } = string.Empty;

        [JsonPropertyName("last_name")]
        public string LastName { get; set; } = string.Empty;

        [JsonPropertyName("role")]
        public UserRole Role { get; set; }

        [JsonPropertyName("gender")]
        public Gender Gender { get; set; }

        [JsonPropertyName("birthday")]
        public string Birthday { get; set; } = string.Empty;

        [JsonPropertyName("phone")]
        public string? Phone { get; set; }

        [JsonPropertyName("skills")]
        public List<Skill>? Skills { get; set; }
    }

    public class UpdateUserDto
    {
        [JsonPropertyName("email")]
        public string? Email { get; set; }

        [JsonPropertyName("first_name")]
        public string? FirstName { get; set; }

        [JsonPropertyName("last_name")]
        public string? LastName { get; set; }

        [JsonPropertyName("gender")]
        public Gender? Gender { get; set; }

        [JsonPropertyName("birthday")]
        public string? Birthday { get; set; }

        [JsonPropertyName("phone")]
        public string? Phone { get; set; }

        [JsonPropertyName("skills")]
        public List<Skill>? Skills { get; set; }
    }

    public class UserFilter
    {
        [JsonPropertyName("role")]
        public UserRole? Role { get; set; }
    }
}

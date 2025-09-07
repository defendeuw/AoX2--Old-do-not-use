using System.Text.Json.Serialization;

namespace AoXClient.Models
{
    public class DiscordUser
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("username")] public string Username { get; set; }
        [JsonPropertyName("global_name")] public string GlobalName { get; set; }
        [JsonPropertyName("avatar")] public string Avatar { get; set; }

        public string AvatarUrl =>
            !string.IsNullOrEmpty(Id) && !string.IsNullOrEmpty(Avatar)
                ? $"https://cdn.discordapp.com/avatars/{Id}/{Avatar}.png"
                : null;
    }
}

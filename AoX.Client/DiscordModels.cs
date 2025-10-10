using System.Text.Json.Serialization;

namespace AoX.Client
{
    public class DiscordUser
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";
        
        [JsonPropertyName("username")]
        public string Username { get; set; } = "";
        
        [JsonPropertyName("discriminator")]
        public string Discriminator { get; set; } = "";
        
        [JsonPropertyName("avatar")]
        public string? Avatar { get; set; }
        
        [JsonPropertyName("global_name")]
        public string? GlobalName { get; set; }

        public string AvatarUrl => !string.IsNullOrEmpty(Avatar)
            ? $"https://cdn.discordapp.com/avatars/{Id}/{Avatar}.png?size=128"
            : $"https://cdn.discordapp.com/embed/avatars/{int.Parse(Discriminator) % 5}.png";

        public string DisplayName => GlobalName ?? Username;
    }
}
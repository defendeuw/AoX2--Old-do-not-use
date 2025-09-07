using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace AoXClient.Services
{
    public class DiscordAuthService
    {
        private static readonly Lazy<DiscordAuthService> _instance = new(() => new DiscordAuthService());
        public static DiscordAuthService Instance => _instance.Value;

        private readonly HttpClient _http = new HttpClient();
        private const string TokenFile = "discord_tokens.json";
        private string _accessToken;
        private JsonElement _user;

        public async Task<bool> LoginAsync()
        {
            // TODO: Launch OAuth URL here or reuse saved token
            if (File.Exists(TokenFile))
            {
                var json = File.ReadAllText(TokenFile);
                var doc = JsonDocument.Parse(json);
                _accessToken = doc.RootElement.GetProperty("access_token").GetString();
                return await LoadUser();
            }
            return false;
        }

        public async Task<bool> LoadUser()
        {
            if (string.IsNullOrEmpty(_accessToken)) return false;
            _http.DefaultRequestHeaders.Clear();
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {_accessToken}");

            var response = await _http.GetAsync("https://discord.com/api/users/@me");
            if (!response.IsSuccessStatusCode) return false;

            var json = await response.Content.ReadAsStringAsync();
            _user = JsonDocument.Parse(json).RootElement;

            return true;
        }

        public string GetUsername()
        {
            if (_user.ValueKind == JsonValueKind.Object && _user.TryGetProperty("username", out var name))
                return name.GetString();
            return null;
        }

        public string GetAvatarUrl()
        {
            if (_user.ValueKind == JsonValueKind.Object &&
                _user.TryGetProperty("id", out var id) &&
                _user.TryGetProperty("avatar", out var avatar))
            {
                return $"https://cdn.discordapp.com/avatars/{id.GetString()}/{avatar.GetString()}.png";
            }
            return null;
        }

        public void Logout()
        {
            _accessToken = null;
            _user = default;
            if (File.Exists(TokenFile)) File.Delete(TokenFile);
        }
    }
}

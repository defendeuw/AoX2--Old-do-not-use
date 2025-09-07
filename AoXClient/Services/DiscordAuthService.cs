using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace AoXClient.Services
{
    public class DiscordUser
    {
        public string id { get; set; }
        public string username { get; set; }
        public string avatar { get; set; }

        public string avatar_url =>
            !string.IsNullOrEmpty(avatar)
                ? $"https://cdn.discordapp.com/avatars/{id}/{avatar}.png"
                : null;
    }

    public class DiscordAuthService
    {
        private static readonly Lazy<DiscordAuthService> _instance =
            new Lazy<DiscordAuthService>(() => new DiscordAuthService());
        public static DiscordAuthService Instance => _instance.Value;

        private readonly HttpClient _http = new HttpClient();
        private const string TokenFile = "discord_tokens.json";
        private string _accessToken;

        private DiscordAuthService() { }

        public async Task<bool> LoginAsync()
        {
            // For now, assume token already exists in file
            if (!File.Exists(TokenFile))
                return false;

            var tokens = JsonSerializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(TokenFile));
            if (tokens != null && tokens.ContainsKey("access_token"))
            {
                _accessToken = tokens["access_token"].ToString();
                return true;
            }
            return false;
        }

        public void Logout()
        {
            _accessToken = null;
            if (File.Exists(TokenFile))
                File.Delete(TokenFile);
        }

        public async Task<DiscordUser?> GetUserAsync()
        {
            if (string.IsNullOrEmpty(_accessToken))
                return null;

            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
            var resp = await _http.GetAsync("https://discord.com/api/users/@me");
            if (!resp.IsSuccessStatusCode)
                return null;

            var json = await resp.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<DiscordUser>(json);
        }
    }
}

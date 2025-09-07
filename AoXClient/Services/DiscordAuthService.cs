using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace AoXClient.Services
{
    public class DiscordAuthService
    {
        private static readonly Lazy<DiscordAuthService> _instance = new Lazy<DiscordAuthService>(() => new DiscordAuthService());
        public static DiscordAuthService Instance => _instance.Value;

        private readonly HttpClient _http = new HttpClient();
        private const string TokenFile = "discord_tokens.json";
        private const string ClientId = "1410748499519209512";
        private const string RedirectUri = "https://aox.217-154-63-61.nip.io/auth/discord/callback";

        public string AccessToken { get; private set; }
        public string Username { get; private set; }
        public string AvatarUrl { get; private set; }

        private DiscordAuthService() { LoadTokens(); }

        private void LoadTokens()
        {
            if (File.Exists(TokenFile))
            {
                var json = File.ReadAllText(TokenFile);
                var doc = JsonDocument.Parse(json);
                AccessToken = doc.RootElement.GetProperty("access_token").GetString();
            }
        }

        private void SaveTokens(string json) => File.WriteAllText(TokenFile, json);

        public async Task<bool> LoginAsync()
        {
            try
            {
                string url = $"https://discord.com/api/oauth2/authorize?client_id={ClientId}&redirect_uri={Uri.EscapeDataString(RedirectUri)}&response_type=code&scope=identify";
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
                return true;
            }
            catch { return false; }
        }

        public async Task<bool> LoadUserAsync()
        {
            if (string.IsNullOrEmpty(AccessToken)) return false;
            _http.DefaultRequestHeaders.Clear();
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {AccessToken}");

            var resp = await _http.GetAsync("https://discord.com/api/users/@me");
            if (!resp.IsSuccessStatusCode) return false;

            var json = await resp.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(json);

            Username = doc.RootElement.GetProperty("username").GetString();
            var id = doc.RootElement.GetProperty("id").GetString();
            var avatar = doc.RootElement.GetProperty("avatar").GetString();
            AvatarUrl = $"https://cdn.discordapp.com/avatars/{id}/{avatar}.png";

            return true;
        }

        public void Logout()
        {
            AccessToken = null;
            Username = null;
            AvatarUrl = null;
            if (File.Exists(TokenFile)) File.Delete(TokenFile);
        }
    }
}

using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;

namespace AoXClient.Services
{
    public class DiscordAuthService
    {
        private static readonly Lazy<DiscordAuthService> _instance = new(() => new DiscordAuthService());
        public static DiscordAuthService Instance => _instance.Value;

        private readonly HttpClient _http = new HttpClient();
        private const string ClientId = "1410748499519209512";
        private const string ClientSecret = "WUWgMQ_hqh8ykh7IMkhVk3pXE_QsnJk3";
        private const string RedirectUri = "https://localhost/callback"; // dummy
        private const string TokenFile = "discord_tokens.json";

        private string _accessToken;
        private string _refreshToken;
        private JsonElement _user;

        public async Task<bool> LoginAsync()
        {
            if (File.Exists(TokenFile))
            {
                try
                {
                    var json = File.ReadAllText(TokenFile);
                    var doc = JsonDocument.Parse(json);
                    _accessToken = doc.RootElement.GetProperty("access_token").GetString();
                    _refreshToken = doc.RootElement.GetProperty("refresh_token").GetString();
                    return await LoadUser();
                }
                catch { }
            }

            // Browser login
            string url = $"https://discord.com/oauth2/authorize?client_id={ClientId}&redirect_uri={Uri.EscapeDataString(RedirectUri)}&response_type=code&scope=identify";
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });

            MessageBox.Show("After authorizing, copy the ?code=... from the browser URL and paste it here.", "Discord Login");
            Console.Write("Paste code: ");
            string code = Console.ReadLine();
            if (string.IsNullOrEmpty(code)) return false;

            return await ExchangeCode(code);
        }

        private async Task<bool> ExchangeCode(string code)
        {
            var body = new Dictionary<string, string>
            {
                {"client_id", ClientId},
                {"client_secret", ClientSecret},
                {"grant_type", "authorization_code"},
                {"code", code},
                {"redirect_uri", RedirectUri}
            };

            var response = await _http.PostAsync("https://discord.com/api/oauth2/token", new FormUrlEncodedContent(body));
            if (!response.IsSuccessStatusCode) return false;

            var tokenJson = await response.Content.ReadAsStringAsync();
            File.WriteAllText(TokenFile, tokenJson);

            var doc = JsonDocument.Parse(tokenJson);
            _accessToken = doc.RootElement.GetProperty("access_token").GetString();
            _refreshToken = doc.RootElement.GetProperty("refresh_token").GetString();

            return await LoadUser();
        }

        public async Task<bool> RefreshAsync()
        {
            if (string.IsNullOrEmpty(_refreshToken)) return false;

            var body = new Dictionary<string, string>
            {
                {"client_id", ClientId},
                {"client_secret", ClientSecret},
                {"grant_type", "refresh_token"},
                {"refresh_token", _refreshToken}
            };

            var response = await _http.PostAsync("https://discord.com/api/oauth2/token", new FormUrlEncodedContent(body));
            if (!response.IsSuccessStatusCode) return false;

            var tokenJson = await response.Content.ReadAsStringAsync();
            File.WriteAllText(TokenFile, tokenJson);

            var doc = JsonDocument.Parse(tokenJson);
            _accessToken = doc.RootElement.GetProperty("access_token").GetString();
            _refreshToken = doc.RootElement.GetProperty("refresh_token").GetString();

            return await LoadUser();
        }

        public async Task<bool> LoadUser()
        {
            if (string.IsNullOrEmpty(_accessToken)) return false;
            _http.DefaultRequestHeaders.Clear();
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {_accessToken}");

            var response = await _http.GetAsync("https://discord.com/api/users/@me");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return await RefreshAsync();
            }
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
            _refreshToken = null;
            _user = default;
            if (File.Exists(TokenFile)) File.Delete(TokenFile);
        }
    }
}

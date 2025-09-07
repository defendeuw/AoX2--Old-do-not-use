using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace AoXClient.Services
{
    public class DiscordAuthService
    {
        private const string ClientId = "1410748499519209512";
        private const string ClientSecret = "WUWgMQ_hqh8ykh7IMkhVk3pXE_QsnJk3";
        private const string RedirectUri = "https://aox.217-154-63-61.nip.io/auth/discord/callback";
        private const string TokenFile = "discord_tokens.json";

        private readonly HttpClient _http = new HttpClient();

        public async Task<string> ExchangeCodeAsync(string code)
        {
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string,string>("client_id", ClientId),
                new KeyValuePair<string,string>("client_secret", ClientSecret),
                new KeyValuePair<string,string>("grant_type", "authorization_code"),
                new KeyValuePair<string,string>("code", code),
                new KeyValuePair<string,string>("redirect_uri", RedirectUri),
            });

            var response = await _http.PostAsync("https://discord.com/api/oauth2/token", content);
            var json = await response.Content.ReadAsStringAsync();

            File.WriteAllText(TokenFile, json);
            return json;
        }

        public async Task<string> RefreshAsync(string refreshToken)
        {
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string,string>("client_id", ClientId),
                new KeyValuePair<string,string>("client_secret", ClientSecret),
                new KeyValuePair<string,string>("grant_type", "refresh_token"),
                new KeyValuePair<string,string>("refresh_token", refreshToken),
            });

            var response = await _http.PostAsync("https://discord.com/api/oauth2/token", content);
            var json = await response.Content.ReadAsStringAsync();

            File.WriteAllText(TokenFile, json);
            return json;
        }

        public async Task<string> GetUserAsync(string accessToken)
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var json = await _http.GetStringAsync("https://discord.com/api/users/@me");
            File.WriteAllText("discord_user.json", json);
            return json;
        }
    }
}

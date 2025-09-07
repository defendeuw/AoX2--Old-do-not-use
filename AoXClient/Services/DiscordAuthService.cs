using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using AoXClient.Models;

namespace AoXClient.Services
{
    public class DiscordAuthService
    {
        private static readonly Lazy<DiscordAuthService> _instance = new(() => new DiscordAuthService());
        public static DiscordAuthService Instance => _instance.Value;

        private readonly HttpClient _http = new();
        private readonly AuthConfig _cfg = AuthConfig.Load();
        private TokenState _tokens;
        private DiscordUser _user;
        private string _codeVerifier;
        private string _redirectOverride; // set per flow (loopback)

        private static string AppDataPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AoX2");
        private static string TokenFilePath => Path.Combine(AppDataPath, "discord_tokens.json");

        // === PUBLIC: interactive auto-login (loopback) ===
        public async Task<bool> BeginInteractiveLoginAsync()
        {
            using var loop = new LocalCallbackServer();
            _redirectOverride = loop.RedirectUri.ToString();

            var url = GetAuthorizationUrl(); // uses _redirectOverride
            try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); } catch { }

            // wait for code up to 3 minutes
            var code = await loop.WaitForCodeAsync(TimeSpan.FromMinutes(3));
            if (string.IsNullOrWhiteSpace(code)) return false;

            var ok = await ExchangeCodeAsync(code);
            _redirectOverride = null; // reset
            return ok;
        }

        public string GetAuthorizationUrl()
        {
            _codeVerifier = GenerateCodeVerifier();
            var codeChallenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(_codeVerifier)));

            // prefer per-flow override, else configured RedirectUri
            var redirect = _redirectOverride ?? _cfg.RedirectUri;

            var q = new Dictionary<string, string>
            {
                ["client_id"] = _cfg.ClientId,
                ["redirect_uri"] = redirect,
                ["response_type"] = "code",
                ["scope"] = "identify email guilds", // email/guilds OK, Discord ignores unknown if not whitelisted
                ["code_challenge"] = codeChallenge,
                ["code_challenge_method"] = "S256"
            };
            return "https://discord.com/oauth2/authorize?" + ToQuery(q);
        }

        public async Task<bool> ExchangeCodeAsync(string codeOrUrl)
        {
            var code = ExtractCode(codeOrUrl);
            if (string.IsNullOrWhiteSpace(code)) return false;

            var redirect = _redirectOverride ?? _cfg.RedirectUri;

            var body = new Dictionary<string, string>
            {
                ["client_id"]   = _cfg.ClientId,
                ["grant_type"]  = "authorization_code",
                ["code"]        = code,
                ["redirect_uri"]= redirect
            };

            if (!string.IsNullOrEmpty(_codeVerifier))
                body["code_verifier"] = _codeVerifier;
            else if (!string.IsNullOrEmpty(_cfg.ClientSecret))
                body["client_secret"] = _cfg.ClientSecret;

            var (ok, tokens, _) = await TokenPostAsync(body);
            if (!ok) return false;

            _tokens = tokens;
            await SaveTokensAsync();
            return await LoadUserAsync();
        }

        public async Task<DiscordUser> GetUserAsync()
        {
            if (_user != null) return _user;
            var ok = await LoadUserAsync();
            return ok ? _user : null;
        }

        public async Task SaveTokensAsync()
        {
            Directory.CreateDirectory(AppDataPath);
            var json = JsonSerializer.Serialize(_tokens, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(TokenFilePath, json);
        }

        public async Task<bool> LoadTokensAsync()
        {
            if (!File.Exists(TokenFilePath)) return false;
            try
            {
                var json = await File.ReadAllTextAsync(TokenFilePath);
                _tokens = JsonSerializer.Deserialize<TokenState>(json);
                return _tokens != null;
            }
            catch { return false; }
        }

        public void ClearTokens()
        {
            _tokens = null;
            _user = null;
            if (File.Exists(TokenFilePath)) File.Delete(TokenFilePath);
        }

        public async Task<bool> RefreshAsync()
        {
            if (_tokens?.RefreshToken == null) return false;
            var body = new Dictionary<string, string>
            {
                ["client_id"] = _cfg.ClientId,
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = _tokens.RefreshToken
            };
            if (!string.IsNullOrEmpty(_cfg.ClientSecret))
                body["client_secret"] = _cfg.ClientSecret;

            var (ok, tokens, _) = await TokenPostAsync(body);
            if (!ok) return false;

            _tokens = tokens;
            await SaveTokensAsync();
            return true;
        }

        private async Task<bool> LoadUserAsync()
        {
            if (_tokens?.AccessToken == null) return false;
            _http.DefaultRequestHeaders.Clear();
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {_tokens.AccessToken}");

            var resp = await _http.GetAsync("https://discord.com/api/users/@me");
            if (resp.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                if (await RefreshAsync())
                {
                    _http.DefaultRequestHeaders.Clear();
                    _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {_tokens.AccessToken}");
                    resp = await _http.GetAsync("https://discord.com/api/users/@me");
                }
            }
            if (!resp.IsSuccessStatusCode) return false;

            var json = await resp.Content.ReadAsStringAsync();
            _user = JsonSerializer.Deserialize<DiscordUser>(json);
            return true;
        }

        private static string ExtractCode(string codeOrUrl)
        {
            if (string.IsNullOrWhiteSpace(codeOrUrl)) return null;
            if (Uri.TryCreate(codeOrUrl, UriKind.Absolute, out var uri))
            {
                var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
                var c = query.Get("code");
                if (!string.IsNullOrEmpty(c)) return c;
            }
            return codeOrUrl.Trim();
        }

        private async Task<(bool ok, TokenState tokens, string error)> TokenPostAsync(Dictionary<string, string> body)
        {
            var resp = await _http.PostAsync("https://discord.com/api/oauth2/token", new FormUrlEncodedContent(body));
            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync();
                return (false, null, err);
            }
            var json = await resp.Content.ReadAsStringAsync();
            var t = JsonSerializer.Deserialize<TokenResponse>(json);
            var now = DateTimeOffset.UtcNow;
            var state = new TokenState
            {
                AccessToken = t.AccessToken,
                RefreshToken = t.RefreshToken,
                TokenType = t.TokenType,
                Scope = t.Scope,
                ExpiresAt = now.AddSeconds(t.ExpiresIn)
            };
            return (true, state, null);
        }

        private static string GenerateCodeVerifier()
        {
            var bytes = new byte[32];
            RandomNumberGenerator.Fill(bytes);
            return Base64Url(bytes);
        }
        private static string Base64Url(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        private static string ToQuery(Dictionary<string, string> kvp)
        {
            var sb = new StringBuilder();
            var first = true;
            foreach (var p in kvp)
            {
                if (!first) sb.Append('&');
                first = false;
                sb.Append(Uri.EscapeDataString(p.Key));
                sb.Append('=');
                sb.Append(Uri.EscapeDataString(p.Value));
            }
            return sb.ToString();
        }

        private class TokenResponse
        {
            [JsonPropertyName("access_token")] public string AccessToken { get; set; }
            [JsonPropertyName("token_type")] public string TokenType { get; set; }
            [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; }
            [JsonPropertyName("refresh_token")] public string RefreshToken { get; set; }
            [JsonPropertyName("scope")] public string Scope { get; set; }
        }
        private class TokenState
        {
            public string AccessToken { get; set; }
            public string RefreshToken { get; set; }
            public string TokenType { get; set; }
            public string Scope { get; set; }
            public DateTimeOffset ExpiresAt { get; set; }
        }
    }
}

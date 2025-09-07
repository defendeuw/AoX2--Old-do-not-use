# === Phase 3.1: Token persistence + auto-refresh ===

$servicePath = "AoXClient\Services\DiscordAuthService.cs"
$panelPath   = "AoXClient\UI\Forms\Panels\ConnectPanel.cs"

# --- DiscordAuthService.cs ---
$discordAuthService = @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace AoXClient.Services
{
    public class DiscordAuthService
    {
        private readonly HttpClient _http = new HttpClient();
        private const string ClientId = "1410748499519209512";
        private const string ClientSecret = "WUWgMQ_hqh8ykh7IMkhVk3pXE_QsnJk3";
        private const string RedirectUri = "http://localhost:5005/callback";
        private const string TokenUrl = "https://discord.com/api/oauth2/token";
        private const string UserUrl = "https://discord.com/api/users/@me";
        private const string TokenFile = "discord_tokens.json";

        public string AccessToken { get; private set; }
        public string RefreshToken { get; private set; }
        public string Username { get; private set; }
        public string AvatarUrl { get; private set; }

        public async Task<bool> LoginAsync()
        {
            string authUrl =
                $"https://discord.com/oauth2/authorize?client_id={ClientId}" +
                $"&redirect_uri={Uri.EscapeDataString(RedirectUri)}" +
                $"&response_type=code&scope=identify%20email";

            Process.Start(new ProcessStartInfo(authUrl) { UseShellExecute = true });

            var listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:5005/callback/");
            listener.Start();

            var ctx = await listener.GetContextAsync();
            string code = ctx.Request.QueryString["code"];

            var responseString = "<html><body>✅ You may now close this window.</body></html>";
            byte[] buffer = System.Text.Encoding.UTF8.GetBytes(responseString);
            ctx.Response.ContentLength64 = buffer.Length;
            await ctx.Response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
            ctx.Response.OutputStream.Close();
            listener.Stop();

            if (string.IsNullOrEmpty(code)) return false;

            var tokenRequest = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string,string>("client_id", ClientId),
                new KeyValuePair<string,string>("client_secret", ClientSecret),
                new KeyValuePair<string,string>("grant_type", "authorization_code"),
                new KeyValuePair<string,string>("code", code),
                new KeyValuePair<string,string>("redirect_uri", RedirectUri)
            });

            var tokenResponse = await _http.PostAsync(TokenUrl, tokenRequest);
            var tokenJson = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());

            if (!tokenResponse.IsSuccessStatusCode) return false;

            AccessToken = tokenJson.RootElement.GetProperty("access_token").GetString();
            RefreshToken = tokenJson.RootElement.GetProperty("refresh_token").GetString();

            SaveTokens();

            return await LoadUserInfoAsync();
        }

        public async Task<bool> TryLoadSessionAsync()
        {
            if (!File.Exists(TokenFile)) return false;

            var json = await File.ReadAllTextAsync(TokenFile);
            var tokens = JsonDocument.Parse(json).RootElement;

            AccessToken = tokens.GetProperty("access_token").GetString();
            RefreshToken = tokens.GetProperty("refresh_token").GetString();

            // Test access token
            if (await LoadUserInfoAsync()) return true;

            // Refresh if expired
            var body = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string,string>("client_id", ClientId),
                new KeyValuePair<string,string>("client_secret", ClientSecret),
                new KeyValuePair<string,string>("grant_type", "refresh_token"),
                new KeyValuePair<string,string>("refresh_token", RefreshToken)
            });

            var refreshResponse = await _http.PostAsync(TokenUrl, body);
            var refreshJson = JsonDocument.Parse(await refreshResponse.Content.ReadAsStringAsync());
            if (!refreshResponse.IsSuccessStatusCode) return false;

            AccessToken = refreshJson.RootElement.GetProperty("access_token").GetString();
            RefreshToken = refreshJson.RootElement.GetProperty("refresh_token").GetString();

            SaveTokens();
            return await LoadUserInfoAsync();
        }

        public async Task<bool> LoadUserInfoAsync()
        {
            try
            {
                _http.DefaultRequestHeaders.Clear();
                _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {AccessToken}");
                var userResponse = await _http.GetStringAsync(UserUrl);
                var userJson = JsonDocument.Parse(userResponse).RootElement;

                Username = userJson.GetProperty("username").GetString();
                string avatar = userJson.GetProperty("avatar").GetString();
                string userId = userJson.GetProperty("id").GetString();

                AvatarUrl = $"https://cdn.discordapp.com/avatars/{userId}/{avatar}.png";

                return true;
            }
            catch
            {
                return false;
            }
        }

        public void Logout()
        {
            AccessToken = null;
            RefreshToken = null;
            Username = null;
            AvatarUrl = null;
            if (File.Exists(TokenFile)) File.Delete(TokenFile);
        }

        private void SaveTokens()
        {
            var json = JsonSerializer.Serialize(new
            {
                access_token = AccessToken,
                refresh_token = RefreshToken
            });
            File.WriteAllText(TokenFile, json);
        }
    }
}
'@

# --- ConnectPanel.cs ---
$connectPanel = @'
using System.Drawing;
using System.Windows.Forms;
using AoXClient.Services;

namespace AoXClient.UI.Forms.Panels
{
    public class ConnectPanel : Panel
    {
        private readonly DiscordAuthService _auth = new DiscordAuthService();
        private Button loginButton;
        private Button logoutButton;
        private Label userLabel;
        private PictureBox avatarBox;

        public ConnectPanel()
        {
            loginButton = new Button { Text = "Login with Discord", Dock = DockStyle.Top, Height = 40 };
            logoutButton = new Button { Text = "Logout", Dock = DockStyle.Top, Height = 40, Visible = false };
            userLabel = new Label { Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleCenter };
            avatarBox = new PictureBox { Dock = DockStyle.Top, Height = 100, SizeMode = PictureBoxSizeMode.Zoom };

            loginButton.Click += async (s, e) =>
            {
                if (await _auth.LoginAsync())
                    UpdateUI();
                else
                    MessageBox.Show("Login failed.");
            };

            logoutButton.Click += (s, e) =>
            {
                _auth.Logout();
                UpdateUI();
            };

            Controls.Add(avatarBox);
            Controls.Add(userLabel);
            Controls.Add(logoutButton);
            Controls.Add(loginButton);

            // Auto-restore session
            Load += async (s, e) =>
            {
                if (await _auth.TryLoadSessionAsync())
                    UpdateUI();
            };
        }

        private void UpdateUI()
        {
            if (!string.IsNullOrEmpty(_auth.Username))
            {
                userLabel.Text = $"👤 {_auth.Username}";
                avatarBox.LoadAsync(_auth.AvatarUrl);
                loginButton.Visible = false;
                logoutButton.Visible = true;
            }
            else
            {
                userLabel.Text = "";
                avatarBox.Image = null;
                loginButton.Visible = true;
                logoutButton.Visible = false;
            }
        }
    }
}
'@

Set-Content -Path $servicePath -Value $discordAuthService -Encoding UTF8
Set-Content -Path $panelPath -Value $connectPanel -Encoding UTF8

Write-Host "✅ Updated DiscordAuthService.cs and ConnectPanel.cs with token persistence."

git add $servicePath
git add $panelPath
git commit -m "feat: add Discord token persistence + auto-refresh"
git push origin codex/work

Write-Host "🚀 Phase 3.1 pushed. Run 'dotnet run' to test login/logout persistence."

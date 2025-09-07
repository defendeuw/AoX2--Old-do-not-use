# === Phase 3: Add Discord Login/Logout with Avatar + Username ===

$servicePath = "AoXClient\Services\DiscordAuthService.cs"
$panelPath   = "AoXClient\UI\Forms\Panels\ConnectPanel.cs"

# --- DiscordAuthService.cs ---
$discordAuthService = @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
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

            return await LoadUserInfoAsync();
        }

        public async Task<bool> LoadUserInfoAsync()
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

        public void Logout()
        {
            AccessToken = null;
            RefreshToken = null;
            Username = null;
            AvatarUrl = null;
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
                {
                    UpdateUI();
                }
                else
                {
                    MessageBox.Show("Login failed.");
                }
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

# --- Write files ---
Set-Content -Path $servicePath -Value $discordAuthService -Encoding UTF8
Set-Content -Path $panelPath -Value $connectPanel -Encoding UTF8

Write-Host "✅ Wrote DiscordAuthService.cs and ConnectPanel.cs"

# --- Git Commit & Push ---
git add $servicePath
git add $panelPath
git commit -m "feat: add Discord login/logout with avatar and username"
git push origin codex/work

Write-Host "🚀 Phase 3 changes pushed. Run 'dotnet run' to test login/logout + avatar."

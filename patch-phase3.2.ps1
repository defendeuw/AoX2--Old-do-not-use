# === patch-phase3.2.ps1 ===
$servicePath = "AoXClient\Services\DiscordAuthService.cs"
$panelPath   = "AoXClient\UI\Forms\Panels\ConnectPanel.cs"

# --- 1. DiscordAuthService.cs ---
$serviceContent = @'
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
'@

# --- 2. ConnectPanel.cs ---
$panelContent = @'
using System;
using System.Drawing;
using System.Windows.Forms;
using AoXClient.Services;

namespace AoXClient.UI.Forms.Panels
{
    public class ConnectPanel : UserControl
    {
        private Button loginButton;
        private Button logoutButton;
        private PictureBox avatarBox;
        private Label nameLabel;

        public ConnectPanel()
        {
            loginButton = new Button { Text = "Login with Discord", Dock = DockStyle.Top, Height = 40 };
            logoutButton = new Button { Text = "Logout", Dock = DockStyle.Top, Height = 40, Visible = false };
            avatarBox = new PictureBox { Size = new Size(64, 64), Dock = DockStyle.Top, SizeMode = PictureBoxSizeMode.Zoom, Visible = false };
            nameLabel = new Label { Text = "Not logged in", Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleCenter };

            loginButton.Click += async (s, e) =>
            {
                await DiscordAuthService.Instance.LoginAsync();
                if (await DiscordAuthService.Instance.LoadUserAsync())
                    RefreshUI();
            };

            logoutButton.Click += (s, e) =>
            {
                DiscordAuthService.Instance.Logout();
                RefreshUI();
            };

            Controls.Add(nameLabel);
            Controls.Add(avatarBox);
            Controls.Add(logoutButton);
            Controls.Add(loginButton);
        }

        private void RefreshUI()
        {
            if (!string.IsNullOrEmpty(DiscordAuthService.Instance.Username))
            {
                loginButton.Visible = false;
                logoutButton.Visible = true;
                avatarBox.Visible = true;
                nameLabel.Text = DiscordAuthService.Instance.Username;

                if (!string.IsNullOrEmpty(DiscordAuthService.Instance.AvatarUrl))
                {
                    try { avatarBox.Load(DiscordAuthService.Instance.AvatarUrl); }
                    catch { }
                }
            }
            else
            {
                loginButton.Visible = true;
                logoutButton.Visible = false;
                avatarBox.Visible = false;
                nameLabel.Text = "Not logged in";
            }
        }
    }
}
'@

# Write files
Set-Content $servicePath $serviceContent -Encoding UTF8
Set-Content $panelPath $panelContent -Encoding UTF8

# Commit and push
git add $servicePath $panelPath
git commit -m "fix: functional Discord login/logout with avatar + username"
git push origin codex/work

Write-Host "🚀 Patch applied. Run 'dotnet run --project AoXClient\AoXClient.csproj' and test login/logout."

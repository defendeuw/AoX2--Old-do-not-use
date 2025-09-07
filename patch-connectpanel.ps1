# === Patch ConnectPanel.cs ===
$panelPath = "AoXClient\UI\Forms\Panels\ConnectPanel.cs"

$connectPanel = @'
using System;
using System.Drawing;
using System.Windows.Forms;
using AoXClient.Services;

namespace AoXClient.UI.Forms.Panels
{
    public class ConnectPanel : Panel
    {
        private Button loginButton;
        private Button logoutButton;
        private PictureBox avatarBox;
        private Label nameLabel;

        public ConnectPanel()
        {
            Dock = DockStyle.Fill;

            loginButton = new Button { Text = "Login with Discord", Dock = DockStyle.Top, Height = 40 };
            logoutButton = new Button { Text = "Logout", Dock = DockStyle.Top, Height = 40, Visible = false };
            avatarBox = new PictureBox { Size = new Size(64, 64), Dock = DockStyle.Top, SizeMode = PictureBoxSizeMode.Zoom };
            nameLabel = new Label { Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleCenter };

            loginButton.Click += async (s, e) =>
            {
                await DiscordAuthService.Instance.LoginAsync();
                LoadUser();
            };

            logoutButton.Click += (s, e) =>
            {
                DiscordAuthService.Instance.Logout();
                LoadUser();
            };

            Controls.Add(nameLabel);
            Controls.Add(avatarBox);
            Controls.Add(logoutButton);
            Controls.Add(loginButton);

            LoadUser();
        }

        private async void LoadUser()
        {
            var user = await DiscordAuthService.Instance.GetUserAsync();
            if (user != null)
            {
                loginButton.Visible = false;
                logoutButton.Visible = true;
                nameLabel.Text = user.username;
                avatarBox.ImageLocation = user.avatar_url;
            }
            else
            {
                loginButton.Visible = true;
                logoutButton.Visible = false;
                nameLabel.Text = "Not logged in";
                avatarBox.Image = null;
            }
        }
    }
}
'@

Set-Content -Path $panelPath -Value $connectPanel -Encoding UTF8
Write-Host "✅ Fixed ConnectPanel.cs"

# Stage, commit, push
git add $panelPath
git commit -m "fix: repair ConnectPanel (login/logout + avatar + username)"
git push origin codex/work
Write-Host "🚀 Patch pushed. Run 'dotnet run' to test."

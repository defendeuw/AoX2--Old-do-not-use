using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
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
            // Login button
            loginButton = new Button {
                Text = "Login with Discord",
                Dock = DockStyle.Top,
                Height = 40
            };
            loginButton.Click += async (s, e) => await Login();

            // Logout button
            logoutButton = new Button {
                Text = "Logout",
                Dock = DockStyle.Top,
                Height = 40,
                Visible = false
            };
            logoutButton.Click += (s, e) => Logout();

            // Avatar box
            avatarBox = new PictureBox {
                Size = new Size(128, 128),
                SizeMode = PictureBoxSizeMode.StretchImage,
                Dock = DockStyle.Top,
                Visible = false
            };

            // Name label
            nameLabel = new Label {
                Text = "Not logged in",
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleCenter,
                Height = 30
            };

            Controls.Add(nameLabel);
            Controls.Add(avatarBox);
            Controls.Add(logoutButton);
            Controls.Add(loginButton);

            LoadState();
        }

        private async Task Login()
        {
            var authUrl = DiscordAuthService.Instance.GetAuthorizationUrl();
            Process.Start(new ProcessStartInfo(authUrl) { UseShellExecute = true });

            MessageBox.Show("After logging in through the browser, refresh tokens using the PowerShell script.", 
                "Login Flow", MessageBoxButtons.OK, MessageBoxIcon.Information);

            await Task.Delay(1000);
            LoadState();
        }

        private void Logout()
        {
            DiscordAuthService.Instance.ClearTokens();
            nameLabel.Text = "Not logged in";
            avatarBox.Visible = false;
            logoutButton.Visible = false;
            loginButton.Visible = true;
        }

        private async void LoadState()
        {
            var user = await DiscordAuthService.Instance.GetCurrentUser();
            if (user != null)
            {
                nameLabel.Text = $"{user.Username}#{user.Discriminator}";
                if (!string.IsNullOrEmpty(user.AvatarUrl))
                {
                    using var http = new HttpClient();
                    var bytes = await http.GetByteArrayAsync(user.AvatarUrl);
                    using var ms = new MemoryStream(bytes);
                    avatarBox.Image = Image.FromStream(ms);
                    avatarBox.Visible = true;
                }
                loginButton.Visible = false;
                logoutButton.Visible = true;
            }
            else
            {
                nameLabel.Text = "Not logged in";
                avatarBox.Visible = false;
                loginButton.Visible = true;
                logoutButton.Visible = false;
            }
        }
    }
}

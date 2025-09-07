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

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

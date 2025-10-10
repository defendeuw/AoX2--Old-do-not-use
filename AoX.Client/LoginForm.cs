using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AoX.Client
{
    public class LoginForm : Form
    {
        private Button _loginButton;
        private Label _statusLabel;
        private DiscordAuth _auth;

        public DiscordUser? User => _auth.CurrentUser;
        public string? AccessToken => _auth.AccessToken;

        public LoginForm()
        {
            Text = "AoX Client - Login";
            StartPosition = FormStartPosition.CenterScreen;
            Width = 500;
            Height = 350;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var config = LoadDiscordConfig();
            if (config.clientId == null)
            {
                MessageBox.Show("Discord configuration not found!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Application.Exit();
                return;
            }

            _auth = new DiscordAuth(config.clientId, config.clientSecret ?? "");

            var titleLabel = new Label
            {
                Text = "AoX - Armies of Exigo Online",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                AutoSize = false,
                Width = 450,
                Height = 50,
                Top = 30,
                Left = 25,
                TextAlign = ContentAlignment.MiddleCenter
            };

            _loginButton = new Button
            {
                Text = "Login with Discord",
                Width = 200,
                Height = 50,
                Top = 150,
                Left = 150,
                Font = new Font("Segoe UI", 12),
                BackColor = Color.FromArgb(88, 101, 242),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _loginButton.FlatAppearance.BorderSize = 0;
            _loginButton.Click += async (s, e) => await LoginAsync();

            _statusLabel = new Label
            {
                Text = "Click the button to login with Discord",
                AutoSize = false,
                Width = 450,
                Height = 40,
                Top = 220,
                Left = 25,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Gray
            };

            Controls.AddRange(new Control[] { titleLabel, _loginButton, _statusLabel });
        }

        private async Task LoginAsync()
        {
            _loginButton.Enabled = false;
            _statusLabel.Text = "Opening browser for Discord login...";
            _statusLabel.ForeColor = Color.Blue;

            var success = await _auth.LoginAsync();

            if (success && _auth.CurrentUser != null)
            {
                _statusLabel.Text = $"Login successful! Welcome {_auth.CurrentUser.DisplayName}";
                _statusLabel.ForeColor = Color.Green;

                await Task.Delay(1000);
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                _statusLabel.Text = "Login failed. Please try again.";
                _statusLabel.ForeColor = Color.Red;
                _loginButton.Enabled = true;
            }
        }

        private static (string? clientId, string? clientSecret) LoadDiscordConfig()
        {
            try
            {
                var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", ".discord-config");
                if (!File.Exists(configPath))
                    return (null, null);

                var lines = File.ReadAllLines(configPath);
                var clientId = lines.FirstOrDefault(l => l.StartsWith("ClientId"))?.Split('=')[1].Trim();
                var clientSecret = lines.FirstOrDefault(l => l.StartsWith("ClientSecret"))?.Split('=')[1].Trim();
                return (clientId, clientSecret);
            }
            catch
            {
                return (null, null);
            }
        }
    }
}

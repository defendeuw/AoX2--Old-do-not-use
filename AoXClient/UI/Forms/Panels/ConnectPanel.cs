using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using AoXClient.Services;

namespace AoXClient.UI.Forms.Panels
{
    public partial class ConnectPanel : UserControl
    {
        private readonly Button _loginButton;
        private readonly Button _submitButton;
        private readonly Button _logoutButton;
        private readonly Label _statusLabel;
        private readonly PictureBox _avatarBox;
        private readonly TextBox _codeBox;

        public ConnectPanel()
        {
            _loginButton = new Button { Text = "Login with Discord", Dock = DockStyle.Top, Height = 40 };
            _codeBox = new TextBox { PlaceholderText = "Paste full callback URL or ?code=...", Dock = DockStyle.Top, Height = 30, Visible = false };
            _submitButton = new Button { Text = "Submit", Dock = DockStyle.Top, Height = 30, Visible = false };
            _logoutButton = new Button { Text = "Logout", Dock = DockStyle.Top, Height = 32, Visible = false };
            _statusLabel = new Label { Text = "Not logged in", Dock = DockStyle.Top, Height = 22, TextAlign = ContentAlignment.MiddleCenter };
            _avatarBox = new PictureBox { Dock = DockStyle.Top, Height = 96, SizeMode = PictureBoxSizeMode.Zoom };

            Controls.Add(_avatarBox);
            Controls.Add(_statusLabel);
            Controls.Add(_logoutButton);
            Controls.Add(_submitButton);
            Controls.Add(_codeBox);
            Controls.Add(_loginButton);

            Load += async (_, __) =>
            {
                if (await DiscordAuthService.Instance.LoadTokensAsync())
                {
                    var user = await DiscordAuthService.Instance.GetUserAsync();
                    if (user != null)
                    {
                        ApplyLoggedIn(user.Username, user.AvatarUrl);
                        return;
                    }
                }
                ApplyLoggedOut("Not logged in");
            };

            // Auto flow: open browser + loopback listener
            _loginButton.Click += async (s, e) =>
            {
                _statusLabel.Text = "Opening browser…";
                _codeBox.Visible = true;      // still offer manual backup
                _submitButton.Visible = true;

                var ok = await DiscordAuthService.Instance.BeginInteractiveLoginAsync();
                if (!ok)
                {
                    _statusLabel.Text = "Auto login failed — paste code below";
                    return;
                }
                var user = await DiscordAuthService.Instance.GetUserAsync();
                if (user == null) { ApplyLoggedOut("Failed to load profile"); return; }
                ApplyLoggedIn(user.Username, user.AvatarUrl);
            };

            // Manual paste fallback
            _submitButton.Click += async (s, e) =>
            {
                var code = _codeBox.Text.Trim();
                if (string.IsNullOrEmpty(code))
                {
                    MessageBox.Show("Paste the ?code=... from the URL first.");
                    return;
                }

                var ok = await DiscordAuthService.Instance.ExchangeCodeAsync(code);
                if (!ok) { ApplyLoggedOut("Login failed"); return; }

                var user = await DiscordAuthService.Instance.GetUserAsync();
                if (user == null) { ApplyLoggedOut("Failed to load profile"); return; }
                ApplyLoggedIn(user.Username, user.AvatarUrl);
            };

            _logoutButton.Click += (s, e) =>
            {
                DiscordAuthService.Instance.ClearTokens();
                ApplyLoggedOut("Logged out");
            };
        }

        private void ApplyLoggedIn(string username, string avatarUrl)
        {
            _statusLabel.Text = username ?? "Logged in";
            if (!string.IsNullOrEmpty(avatarUrl))
            {
                try { _avatarBox.Load(avatarUrl); } catch {}
            }
            _codeBox.Visible = false;
            _submitButton.Visible = false;
            _logoutButton.Visible = true;
            _loginButton.Enabled = false;
        }

        private void ApplyLoggedOut(string status)
        {
            _statusLabel.Text = status;
            _avatarBox.Image = null;
            _codeBox.Visible = false;
            _submitButton.Visible = false;
            _logoutButton.Visible = false;
            _loginButton.Enabled = true;
        }
    }
}

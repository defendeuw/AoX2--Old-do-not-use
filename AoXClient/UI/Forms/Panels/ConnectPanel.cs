using System;
using System.Drawing;
using System.Windows.Forms;
using AoXClient.Services;

namespace AoXClient.UI.Forms.Panels
{
    public partial class ConnectPanel : UserControl
    {
        private readonly Button _loginButton;
        private readonly Button _submitButton;
        private readonly Label _statusLabel;
        private readonly PictureBox _avatarBox;
        private readonly TextBox _codeBox;

        public ConnectPanel()
        {
            _loginButton = new Button { Text = "Login with Discord", Dock = DockStyle.Top, Height = 40 };
            _codeBox = new TextBox { PlaceholderText = "Paste code here", Dock = DockStyle.Top, Height = 30, Visible = false };
            _submitButton = new Button { Text = "Submit Code", Dock = DockStyle.Top, Height = 30, Visible = false };
            _statusLabel = new Label { Text = "Not logged in", Dock = DockStyle.Top, Height = 20, TextAlign = ContentAlignment.MiddleCenter };
            _avatarBox = new PictureBox { Dock = DockStyle.Top, Height = 80, SizeMode = PictureBoxSizeMode.Zoom };

            Controls.Add(_avatarBox);
            Controls.Add(_statusLabel);
            Controls.Add(_submitButton);
            Controls.Add(_codeBox);
            Controls.Add(_loginButton);

            // Open browser for Discord login
            _loginButton.Click += (s, e) =>
            {
                _ = DiscordAuthService.Instance.LoginAsync();
                _codeBox.Visible = true;
                _submitButton.Visible = true;
            };

            // Submit pasted code
            _submitButton.Click += async (s, e) =>
            {
                var code = _codeBox.Text.Trim();
                if (string.IsNullOrEmpty(code))
                {
                    MessageBox.Show("Paste the ?code=... from the URL first.");
                    return;
                }

                var success = await DiscordAuthService.Instance.LoginAsync(code);
                if (success)
                {
                    _statusLabel.Text = DiscordAuthService.Instance.GetUsername();
                    var avatar = DiscordAuthService.Instance.GetAvatarUrl();
                    if (!string.IsNullOrEmpty(avatar))
                        _avatarBox.Load(avatar);

                    _codeBox.Visible = false;
                    _submitButton.Visible = false;
                }
                else
                {
                    _statusLabel.Text = "Login failed";
                }
            };
        }
    }
}

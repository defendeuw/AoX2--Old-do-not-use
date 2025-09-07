using System;
using System.Drawing;
using System.Windows.Forms;
using AoXClient.Services;

namespace AoXClient.UI.Forms.Panels
{
    public partial class ConnectPanel : UserControl
    {
        private readonly Button _loginButton;
        private readonly Label _statusLabel;
        private readonly PictureBox _avatarBox;

        public ConnectPanel()
        {
            _loginButton = new Button { Text = "Login with Discord", Dock = DockStyle.Top, Height = 40 };
            _statusLabel = new Label { Text = "Not logged in", Dock = DockStyle.Top, Height = 20, TextAlign = ContentAlignment.MiddleCenter };
            _avatarBox = new PictureBox { Dock = DockStyle.Top, Height = 80, SizeMode = PictureBoxSizeMode.Zoom };

            Controls.Add(_avatarBox);
            Controls.Add(_statusLabel);
            Controls.Add(_loginButton);

            _loginButton.Click += async (s, e) =>
            {
                var success = await DiscordAuthService.Instance.LoginAsync();
                if (success)
                {
                    _statusLabel.Text = DiscordAuthService.Instance.GetUsername();
                    var avatar = DiscordAuthService.Instance.GetAvatarUrl();
                    if (!string.IsNullOrEmpty(avatar))
                        _avatarBox.Load(avatar);
                }
                else
                {
                    _statusLabel.Text = "Login failed";
                }
            };
        }
    }
}

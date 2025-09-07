using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace AoXClient.UI.Forms.Panels
{
    public class ConnectPanel : Panel
    {
        private Button loginButton;

        public ConnectPanel()
        {
            loginButton = new Button
            {
                Text = "Login with Discord",
                Width = 200,
                Height = 40,
                Top = 20,
                Left = 20
            };
            loginButton.Click += LoginButton_Click;

            Controls.Add(loginButton);
        }

        private void LoginButton_Click(object sender, EventArgs e)
        {
            // Discord OAuth2 URL
            string clientId = Environment.GetEnvironmentVariable("DISCORD_CLIENT_ID") ?? "1410748499519209512";
            string redirectUri = Uri.EscapeDataString("https://aox.217-154-63-61.nip.io/auth/discord/callback");
            string scope = "identify%20guilds";
            string responseType = "code";

            string url = $"https://discord.com/api/oauth2/authorize?client_id={clientId}&redirect_uri={redirectUri}&response_type={responseType}&scope={scope}";

            try
            {
                // Open default browser
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to open browser: {ex.Message}");
            }
        }
    }
}

using System.Diagnostics;
using System.Windows.Forms;

namespace AoXClient.UI.Forms.Panels
{
    public class ConnectPanel : Panel
    {
        public ConnectPanel()
        {
            var loginBtn = new Button {
                Text = "Login with Discord",
                Dock = DockStyle.Top,
                Height = 40
            };
            loginBtn.Click += (s, e) =>
            {
                string url = "https://discord.com/oauth2/authorize?client_id=1410748499519209512&redirect_uri=" +
                             System.Uri.EscapeDataString("https://aox.217-154-63-61.nip.io/auth/discord/callback") +
                             "&response_type=code&scope=identify%20email%20guilds";
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            };
            Controls.Add(loginBtn);
        }
    }
}

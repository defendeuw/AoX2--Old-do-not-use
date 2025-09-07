using System;
using System.Windows.Forms;
using AoXClient.UI.Forms.Panels;

namespace AoXClient.UI.Forms
{
    public class ShellForm : Form
    {
        private Panel navPanel;
        private Panel contentPanel;

        public ShellForm()
        {
            Text = "AoX2 Client (Shell)";
            Width = 800;
            Height = 600;

            navPanel = new Panel { Dock = DockStyle.Left, Width = 150 };
            contentPanel = new Panel { Dock = DockStyle.Fill };

            Controls.Add(contentPanel);
            Controls.Add(navPanel);

            AddNavButton("Home", new HomePanel());
            AddNavButton("Connect", new ConnectPanel());
            AddNavButton("Presence", new PresencePanel());
            AddNavButton("Profile", new ProfilePanel());
            AddNavButton("Settings", new SettingsPanel());
        }

        private void AddNavButton(string text, Control panel)
        {
            var btn = new Button { Text = text, Dock = DockStyle.Top, Height = 40 };
            btn.Click += (s, e) =>
            {
                contentPanel.Controls.Clear();
                contentPanel.Controls.Add(panel);
                panel.Dock = DockStyle.Fill;
            };
            navPanel.Controls.Add(btn);
        }
    }
}

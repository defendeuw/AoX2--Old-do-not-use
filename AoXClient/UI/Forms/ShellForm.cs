using System;
using System.Windows.Forms;
using AoXClient.UI.Forms.Panels;

namespace AoXClient.UI.Forms
{
    public class ShellForm : Form
    {
        private FlowLayoutPanel navPanel;
        private Panel contentPanel;

        public ShellForm()
        {
            Text = "AoX2 Client (Shell)";
            Width = 800;
            Height = 600;

            navPanel = new FlowLayoutPanel { 
                Dock = DockStyle.Left, 
                Width = 150, 
                FlowDirection = FlowDirection.TopDown, 
                WrapContents = false 
            };
            contentPanel = new Panel { Dock = DockStyle.Fill };

            Controls.Add(contentPanel);
            Controls.Add(navPanel);

            // Create panels
            var homePanel = new HomePanel();
            var connectPanel = new ConnectPanel();
            var presencePanel = new PresencePanel();
            var profilePanel = new ProfilePanel();
            var settingsPanel = new SettingsPanel();

            // Add nav buttons
            AddNavButton("Home", homePanel);
            AddNavButton("Connect", connectPanel);
            AddNavButton("Presence", presencePanel);
            AddNavButton("Profile", profilePanel);
            AddNavButton("Settings", settingsPanel);

            // Show default panel
            ShowPanel(homePanel);
        }

        private void AddNavButton(string text, Control panel)
        {
            var btn = new Button { Text = text, Width = 130, Height = 40, TextAlign = System.Drawing.ContentAlignment.MiddleLeft };
            btn.Click += (s, e) => ShowPanel(panel);
            navPanel.Controls.Add(btn);
        }

        private void ShowPanel(Control panel)
        {
            contentPanel.Controls.Clear();
            contentPanel.Controls.Add(panel);
            panel.Dock = DockStyle.Fill;
        }
    }
}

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

            // Left nav bar
            navPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                Width = 150,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            // Main content
            contentPanel = new Panel { Dock = DockStyle.Fill };

            Controls.Add(contentPanel);
            Controls.Add(navPanel);

            // Add nav buttons
            AddNavButton("Home", new HomePanel());
            AddNavButton("Connect", new ConnectPanel());
            AddNavButton("Presence", new PresencePanel());
            AddNavButton("Profile", new ProfilePanel());
            AddNavButton("Settings", new SettingsPanel());

            // Show Home by default
            ShowPanel(new HomePanel());
        }

        private void AddNavButton(string text, Control panel)
        {
            var btn = new Button { Text = text, Width = 140, Height = 40 };
            btn.Click += (s, e) => ShowPanel(panel);
            navPanel.Controls.Add(btn);
        }

        private void ShowPanel(Control panel)
        {
            contentPanel.Controls.Clear();
            panel.Dock = DockStyle.Fill;
            contentPanel.Controls.Add(panel);
        }
    }
}

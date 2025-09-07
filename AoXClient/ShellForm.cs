using System;
using System.Windows.Forms;

namespace AoXClient
{
    public class ShellForm : Form
    {
        private Button loginButton;

        public ShellForm()
        {
            Text = "AoX2 Client (Shell)";
            Width = 800;
            Height = 600;

            loginButton = new Button();
            loginButton.Text = "Login with Discord";
            loginButton.Dock = DockStyle.Top;
            Controls.Add(loginButton);
        }
    }
}

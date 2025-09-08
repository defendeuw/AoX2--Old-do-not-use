using System;
using System.Windows.Forms;

namespace AoX.Client
{
    public class ShellForm : Form
    {
        public ShellForm()
        {
            Text = ""AoX Client"";
            StartPosition = FormStartPosition.CenterScreen;
            Width = 1000;
            Height = 700;

            Controls.Add(new Label {
                Dock = DockStyle.Fill,
                Text = ""Fresh UI shell — ready for Codex redesign"",
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Font = new System.Drawing.Font(""Segoe UI"", 16)
            });
        }
    }

    internal static class Program
    {
        [STAThread] static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ShellForm());
        }
    }
}

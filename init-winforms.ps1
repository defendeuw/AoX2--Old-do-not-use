param(
  [string]$repo = "defendeuw/AoX2"
)

# Ensure AoXClient folder exists
New-Item -ItemType Directory -Force -Path "AoXClient" | Out-Null

# Create WinForms project if missing
if (-Not (Test-Path "AoXClient\AoXClient.csproj")) {
    dotnet new winforms -n AoXClient -o AoXClient --framework net8.0
}

# Add stub ShellForm.cs
$shellForm = @'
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
'@
$shellForm | Out-File "AoXClient\ShellForm.cs" -Encoding utf8 -Force

# Overwrite Program.cs to launch ShellForm
$program = @'
using System;
using System.Windows.Forms;

namespace AoXClient
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new ShellForm());
        }
    }
}
'@
$program | Out-File "AoXClient\Program.cs" -Encoding utf8 -Force

# Commit and push to codex/work
git add AoXClient
git commit -m "feat: seed WinForms project with ShellForm stub"
git push origin codex/work

Write-Host "✅ WinForms project seeded and pushed to codex/work."

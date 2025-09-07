using System;
using System.Windows.Forms;
using AoXClient.UI.Forms;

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

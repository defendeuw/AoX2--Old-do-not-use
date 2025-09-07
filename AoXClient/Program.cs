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

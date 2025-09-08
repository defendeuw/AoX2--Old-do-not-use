using System;
using System.Windows.Forms;

namespace AoX.Client
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new Form { Text = "AoX Client (blank)" });
        }
    }
}

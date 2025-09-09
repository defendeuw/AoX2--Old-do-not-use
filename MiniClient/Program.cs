using System;
using System.Drawing;
using System.Windows.Forms;

internal class MainForm : Form
{
    Button btnConnect = new Button();
    Label  lblStatus  = new Label();
    System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
    bool   connected  = false;

    public MainForm()
    {
        Text = "AoXHost (Preview)";
        ClientSize = new Size(360,140);
        StartPosition = FormStartPosition.CenterScreen;

        btnConnect.Text = "Connect";
        btnConnect.Location = new Point(20,20);
        btnConnect.Size = new Size(120,40);
        btnConnect.Click += (_,__) => Toggle();

        lblStatus.Text = "Status: Disconnected";
        lblStatus.AutoSize = true;
        lblStatus.Location = new Point(20,80);

        Controls.Add(btnConnect);
        Controls.Add(lblStatus);

        t.Interval = 1000;
        t.Tick += (_,__) => { if(connected) lblStatus.Text = "Status: Connected  (" + DateTime.Now.ToLongTimeString() + ")"; };
        t.Start();
    }

    void Toggle()
    {
        if (!connected)
        {
            // TODO: integrate your real tunnel start here
            connected = true;
            btnConnect.Text = "Disconnect";
            lblStatus.Text = "Status: Connected";
        }
        else
        {
            connected = false;
            btnConnect.Text = "Connect";
            lblStatus.Text = "Status: Disconnected";
        }
    }
}

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

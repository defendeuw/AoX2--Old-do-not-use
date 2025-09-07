using System.Windows.Forms;

namespace AoXClient.UI.Forms.Panels
{
    public class ConnectPanel : Panel
    {
        public ConnectPanel()
        {
            Controls.Add(new Label {
                Text = "Connect Panel",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            });
        }
    }
}

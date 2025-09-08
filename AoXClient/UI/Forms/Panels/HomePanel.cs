using System.Windows.Forms;

namespace AoXClient.UI.Forms.Panels
{
    public class HomePanel : Panel
    {
        public HomePanel()
        {
            Controls.Add(new Label {
                Text = "Home Panel",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            });
        }
    }
}

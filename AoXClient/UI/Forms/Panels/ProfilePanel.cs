using System.Windows.Forms;

namespace AoXClient.UI.Forms.Panels
{
    public class ProfilePanel : Panel
    {
        public ProfilePanel()
        {
            Controls.Add(new Label {
                Text = "Profile Panel",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            });
        }
    }
}

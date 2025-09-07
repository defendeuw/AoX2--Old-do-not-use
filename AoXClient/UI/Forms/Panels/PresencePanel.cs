using System.Windows.Forms;

namespace AoXClient.UI.Forms.Panels
{
    public class PresencePanel : Panel
    {
        public PresencePanel()
        {
            Controls.Add(new Label {
                Text = "Presence Panel",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            });
        }
    }
}

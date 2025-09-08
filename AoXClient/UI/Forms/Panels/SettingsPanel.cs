using System.Windows.Forms;

namespace AoXClient.UI.Forms.Panels
{
    public class SettingsPanel : Panel
    {
        public SettingsPanel()
        {
            Controls.Add(new Label {
                Text = "Settings Panel",
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            });
        }
    }
}

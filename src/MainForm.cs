// Main window. Step 1: empty shell with a status line. Buttons are added in build step 5.
using System.Drawing;
using System.Windows.Forms;

class MainForm : Form
{
    Label status;

    public MainForm()
    {
        Text = "Autonomous Makro";
        ClientSize = new Size(360, 90);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        TopMost = true;

        status = new Label();
        status.Dock = DockStyle.Bottom;
        status.Text = "Status: Ready";
        Controls.Add(status);
    }
}

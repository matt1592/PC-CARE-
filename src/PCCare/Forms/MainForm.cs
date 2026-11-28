using System;
using System.Drawing;
using System.Windows.Forms;
using PCCare.Forms;

namespace PCCare
{
    public partial class MainForm : Form
    {
        private readonly UserControl[] pages = new UserControl[7];
        private Button selectedButton;

        public MainForm()
        {
            InitializeComponent();
            OpenPage(0, dashboardButton);
        }

        private void Navigate(object sender, EventArgs e)
        {
            var button = (Button)sender;
            OpenPage(int.Parse((string)button.Tag), button);
        }

        private void OpenPage(int index, Button button)
        {
            if (selectedButton == button)
                return;

            content.SuspendLayout();
            try
            {
                if (selectedButton != null)
                    selectedButton.BackColor = Color.FromArgb(18, 32, 50);
                selectedButton = button;
                button.BackColor = Color.FromArgb(37, 77, 110);

                foreach (Control child in content.Controls)
                    child.Hide();
                if (pages[index] == null)
                {
                    UserControl page = CreatePage(index);
                    page.Dock = DockStyle.Fill;
                    pages[index] = page;
                    content.Controls.Add(page);
                }
                pages[index].Show();
                pages[index].BringToFront();
            }
            finally { content.ResumeLayout(); }
        }

        private static UserControl CreatePage(int index)
        {
            switch (index)
            {
                case 0: return new DashboardPage();
                case 1: return new HardwarePage();
                case 2: return new ProcessesPage();
                case 3: return new StoragePage();
                case 4: return new NetworkPage();
                case 5: return new DiagnosticsPage();
                default: return new IssuePage();
            }
        }
    }
}

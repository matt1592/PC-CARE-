using System.Drawing;
using System.Windows.Forms;

namespace PCCare
{
    partial class MainForm
    {
        private TableLayoutPanel layout;
        private TableLayoutPanel navigation;
        private Label brand;
        private Label subtitle;
        private Panel content;
        private Button dashboardButton;
        private Button hardwareButton;
        private Button processesButton;
        private Button storageButton;
        private Button networkButton;
        private Button diagnosticsButton;
        private Button issuesButton;

        private void InitializeComponent()
        {
            this.layout = new TableLayoutPanel();
            this.navigation = new TableLayoutPanel();
            this.brand = new Label();
            this.subtitle = new Label();
            this.content = new Panel();
            this.dashboardButton = new Button();
            this.hardwareButton = new Button();
            this.processesButton = new Button();
            this.storageButton = new Button();
            this.networkButton = new Button();
            this.diagnosticsButton = new Button();
            this.issuesButton = new Button();
            this.layout.SuspendLayout();
            this.navigation.SuspendLayout();
            this.SuspendLayout();

            this.layout.ColumnCount = 2;
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 198F));
            this.layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.layout.RowCount = 1;
            this.layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this.layout.Dock = DockStyle.Fill;
            this.layout.Margin = new Padding(0);
            this.layout.Controls.Add(this.navigation, 0, 0);
            this.layout.Controls.Add(this.content, 1, 0);

            this.navigation.BackColor = Color.FromArgb(18, 32, 50);
            this.navigation.Dock = DockStyle.Fill;
            this.navigation.Margin = new Padding(0);
            this.navigation.Padding = new Padding(12, 26, 12, 20);
            this.navigation.ColumnCount = 1;
            this.navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.navigation.RowCount = 10;
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            this.navigation.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            this.brand.Dock = DockStyle.Fill;
            this.brand.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            this.brand.ForeColor = Color.White;
            this.brand.Text = "PC CARE";
            this.brand.Margin = new Padding(8, 0, 0, 0);
            this.subtitle.Dock = DockStyle.Fill;
            this.subtitle.ForeColor = Color.FromArgb(188, 209, 230);
            this.subtitle.Text = "PC 진단 및 장애 관리";
            this.subtitle.Margin = new Padding(10, 0, 0, 0);

            this.dashboardButton.Text = "대시보드";
            this.dashboardButton.Tag = "0";
            this.hardwareButton.Text = "하드웨어";
            this.hardwareButton.Tag = "1";
            this.processesButton.Text = "프로세스";
            this.processesButton.Tag = "2";
            this.storageButton.Text = "저장장치";
            this.storageButton.Tag = "3";
            this.networkButton.Text = "네트워크";
            this.networkButton.Tag = "4";
            this.diagnosticsButton.Text = "시스템 진단";
            this.diagnosticsButton.Tag = "5";
            this.issuesButton.Text = "장애 이력";
            this.issuesButton.Tag = "6";

            this.navigation.Controls.Add(this.brand, 0, 0);
            this.navigation.Controls.Add(this.subtitle, 0, 1);
            this.navigation.Controls.Add(this.dashboardButton, 0, 2);
            this.navigation.Controls.Add(this.hardwareButton, 0, 3);
            this.navigation.Controls.Add(this.processesButton, 0, 4);
            this.navigation.Controls.Add(this.storageButton, 0, 5);
            this.navigation.Controls.Add(this.networkButton, 0, 6);
            this.navigation.Controls.Add(this.diagnosticsButton, 0, 7);
            this.navigation.Controls.Add(this.issuesButton, 0, 8);
            this.dashboardButton.Dock = DockStyle.Fill;
            this.dashboardButton.FlatStyle = FlatStyle.Flat;
            this.dashboardButton.FlatAppearance.BorderSize = 0;
            this.dashboardButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 57, 79);
            this.dashboardButton.ForeColor = Color.White;
            this.dashboardButton.TextAlign = ContentAlignment.MiddleLeft;
            this.dashboardButton.Padding = new Padding(12, 0, 0, 0);
            this.dashboardButton.Margin = new Padding(0, 2, 0, 2);
            this.dashboardButton.Click += new System.EventHandler(this.Navigate);

            this.hardwareButton.Dock = DockStyle.Fill;
            this.hardwareButton.FlatStyle = FlatStyle.Flat;
            this.hardwareButton.FlatAppearance.BorderSize = 0;
            this.hardwareButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 57, 79);
            this.hardwareButton.ForeColor = Color.White;
            this.hardwareButton.TextAlign = ContentAlignment.MiddleLeft;
            this.hardwareButton.Padding = new Padding(12, 0, 0, 0);
            this.hardwareButton.Margin = new Padding(0, 2, 0, 2);
            this.hardwareButton.Click += new System.EventHandler(this.Navigate);

            this.processesButton.Dock = DockStyle.Fill;
            this.processesButton.FlatStyle = FlatStyle.Flat;
            this.processesButton.FlatAppearance.BorderSize = 0;
            this.processesButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 57, 79);
            this.processesButton.ForeColor = Color.White;
            this.processesButton.TextAlign = ContentAlignment.MiddleLeft;
            this.processesButton.Padding = new Padding(12, 0, 0, 0);
            this.processesButton.Margin = new Padding(0, 2, 0, 2);
            this.processesButton.Click += new System.EventHandler(this.Navigate);

            this.storageButton.Dock = DockStyle.Fill;
            this.storageButton.FlatStyle = FlatStyle.Flat;
            this.storageButton.FlatAppearance.BorderSize = 0;
            this.storageButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 57, 79);
            this.storageButton.ForeColor = Color.White;
            this.storageButton.TextAlign = ContentAlignment.MiddleLeft;
            this.storageButton.Padding = new Padding(12, 0, 0, 0);
            this.storageButton.Margin = new Padding(0, 2, 0, 2);
            this.storageButton.Click += new System.EventHandler(this.Navigate);

            this.networkButton.Dock = DockStyle.Fill;
            this.networkButton.FlatStyle = FlatStyle.Flat;
            this.networkButton.FlatAppearance.BorderSize = 0;
            this.networkButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 57, 79);
            this.networkButton.ForeColor = Color.White;
            this.networkButton.TextAlign = ContentAlignment.MiddleLeft;
            this.networkButton.Padding = new Padding(12, 0, 0, 0);
            this.networkButton.Margin = new Padding(0, 2, 0, 2);
            this.networkButton.Click += new System.EventHandler(this.Navigate);

            this.diagnosticsButton.Dock = DockStyle.Fill;
            this.diagnosticsButton.FlatStyle = FlatStyle.Flat;
            this.diagnosticsButton.FlatAppearance.BorderSize = 0;
            this.diagnosticsButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 57, 79);
            this.diagnosticsButton.ForeColor = Color.White;
            this.diagnosticsButton.TextAlign = ContentAlignment.MiddleLeft;
            this.diagnosticsButton.Padding = new Padding(12, 0, 0, 0);
            this.diagnosticsButton.Margin = new Padding(0, 2, 0, 2);
            this.diagnosticsButton.Click += new System.EventHandler(this.Navigate);

            this.issuesButton.Dock = DockStyle.Fill;
            this.issuesButton.FlatStyle = FlatStyle.Flat;
            this.issuesButton.FlatAppearance.BorderSize = 0;
            this.issuesButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 57, 79);
            this.issuesButton.ForeColor = Color.White;
            this.issuesButton.TextAlign = ContentAlignment.MiddleLeft;
            this.issuesButton.Padding = new Padding(12, 0, 0, 0);
            this.issuesButton.Margin = new Padding(0, 2, 0, 2);
            this.issuesButton.Click += new System.EventHandler(this.Navigate);

            this.content.BackColor = Color.FromArgb(243, 247, 251);
            this.content.Dock = DockStyle.Fill;
            this.content.Margin = new Padding(0);
            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new Size(1230, 780);
            this.Controls.Add(this.layout);
            this.Font = new Font("맑은 고딕", 10F);
            this.MinimumSize = new Size(840, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "PC CARE";
            this.navigation.ResumeLayout(false);
            this.layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}

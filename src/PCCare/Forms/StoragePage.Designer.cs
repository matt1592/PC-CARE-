using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace PCCare
{
    public sealed partial class StoragePage
    {
        private IContainer components;
        private TabControl storageTabs;
        private TabPage capacityTab;
        private TabPage smartTab;
        private TabPage scanTab;
        private Button capacityRefresh;
        private ProgressBar aggregateBar;
        private Label aggregateText;
        private Label capacityNote;
        private DataGridView capacityGrid;
        private Button smartRefresh;
        private Label smartNote;
        private DataGridView smartGrid;
        private TextBox smartDetails;
        private TextBox scanPath;
        private NumericUpDown minimumSize;
        private Button pickFolder;
        private Button startScan;
        private Button cancelScan;
        private ProgressBar scanProgress;
        private Label scanStatus;
        private DataGridView scanGrid;
        private FolderBrowserDialog folderPicker;
        private TableLayoutPanel capacityLayout;
        private TableLayoutPanel smartLayout;
        private TableLayoutPanel scanLayout;
        private TableLayoutPanel scanPathLayout;
        private FlowLayoutPanel scanCommandLayout;
        private Label minimumSizeLabel;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                scanCancellation?.Cancel();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new Container();
            storageTabs = new TabControl();
            capacityTab = new TabPage();
            smartTab = new TabPage();
            scanTab = new TabPage();
            capacityRefresh = new Button();
            aggregateBar = new ProgressBar();
            aggregateText = new Label();
            capacityNote = new Label();
            capacityGrid = new DataGridView();
            smartRefresh = new Button();
            smartNote = new Label();
            smartGrid = new DataGridView();
            smartDetails = new TextBox();
            scanPath = new TextBox();
            minimumSize = new NumericUpDown();
            pickFolder = new Button();
            startScan = new Button();
            cancelScan = new Button();
            scanProgress = new ProgressBar();
            scanStatus = new Label();
            scanGrid = new DataGridView();
            folderPicker = new FolderBrowserDialog();
            components.Add(folderPicker);
            capacityLayout = new TableLayoutPanel();
            smartLayout = new TableLayoutPanel();
            scanLayout = new TableLayoutPanel();
            scanPathLayout = new TableLayoutPanel();
            scanCommandLayout = new FlowLayoutPanel();
            minimumSizeLabel = new Label();
            SuspendLayout();
            storageTabs.SuspendLayout();
            capacityTab.SuspendLayout();
            smartTab.SuspendLayout();
            scanTab.SuspendLayout();
            capacityLayout.SuspendLayout();
            smartLayout.SuspendLayout();
            scanLayout.SuspendLayout();
            scanPathLayout.SuspendLayout();
            scanCommandLayout.SuspendLayout();
            ((ISupportInitialize)capacityGrid).BeginInit();
            ((ISupportInitialize)smartGrid).BeginInit();
            ((ISupportInitialize)scanGrid).BeginInit();
            ((ISupportInitialize)minimumSize).BeginInit();
            //
            // storageTabs
            //
            storageTabs.Controls.AddRange(new Control[] { capacityTab, smartTab, scanTab });
            storageTabs.Dock = DockStyle.Fill;
            storageTabs.Name = "storageTabs";
            storageTabs.SelectedIndex = 0;
            storageTabs.SelectedIndexChanged += StorageTabs_SelectedIndexChanged;
            //
            // capacityTab
            //
            capacityTab.Controls.Add(capacityLayout);
            capacityTab.Name = "capacityTab";
            capacityTab.Padding = new Padding(9);
            capacityTab.Text = "저장 공간";
            capacityTab.UseVisualStyleBackColor = true;
            capacityLayout.ColumnCount = 1;
            capacityLayout.Name = "capacityLayout";
            capacityLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            capacityLayout.Dock = DockStyle.Fill;
            capacityLayout.RowCount = 5;
            capacityLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            capacityLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            capacityLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            capacityLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            capacityLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            capacityLayout.Controls.Add(capacityRefresh, 0, 0);
            capacityLayout.Controls.Add(aggregateText, 0, 1);
            capacityLayout.Controls.Add(aggregateBar, 0, 2);
            capacityLayout.Controls.Add(capacityGrid, 0, 3);
            capacityLayout.Controls.Add(capacityNote, 0, 4);
            capacityRefresh.AutoSize = true;
            capacityRefresh.Name = "capacityRefresh";
            capacityRefresh.Text = "용량 새로고침";
            capacityRefresh.UseVisualStyleBackColor = true;
            capacityRefresh.Click += CapacityRefresh_Click;
            aggregateText.AutoSize = true;
            aggregateText.Name = "aggregateText";
            aggregateText.Margin = new Padding(3, 9, 3, 3);
            aggregateText.Text = "전체 저장 공간";
            aggregateBar.AccessibleName = "전체 저장 공간 사용률";
            aggregateBar.Dock = DockStyle.Top;
            aggregateBar.Name = "aggregateBar";
            aggregateBar.Height = 18;
            aggregateBar.Margin = new Padding(3, 3, 3, 9);
            capacityGrid.Dock = DockStyle.Fill;
            capacityGrid.Name = "capacityGrid";
            capacityGrid.CellPainting += CapacityGrid_CellPainting;
            capacityNote.AutoSize = true;
            capacityNote.Name = "capacityNote";
            capacityNote.Dock = DockStyle.Top;
            capacityNote.Margin = new Padding(3, 8, 3, 3);
            //
            // smartTab
            //
            smartTab.Controls.Add(smartLayout);
            smartTab.Name = "smartTab";
            smartTab.Padding = new Padding(9);
            smartTab.Text = "SMART 상태";
            smartTab.UseVisualStyleBackColor = true;
            smartLayout.ColumnCount = 1;
            smartLayout.Name = "smartLayout";
            smartLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            smartLayout.Dock = DockStyle.Fill;
            smartLayout.RowCount = 4;
            smartLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            smartLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            smartLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 62F));
            smartLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 38F));
            smartLayout.Controls.Add(smartRefresh, 0, 0);
            smartLayout.Controls.Add(smartNote, 0, 1);
            smartLayout.Controls.Add(smartGrid, 0, 2);
            smartLayout.Controls.Add(smartDetails, 0, 3);
            smartRefresh.AutoSize = true;
            smartRefresh.Name = "smartRefresh";
            smartRefresh.Text = "SMART 새로고침";
            smartRefresh.UseVisualStyleBackColor = true;
            smartRefresh.Click += SmartRefresh_Click;
            smartNote.AutoSize = true;
            smartNote.Name = "smartNote";
            smartNote.Dock = DockStyle.Top;
            smartNote.Margin = new Padding(3, 6, 3, 6);
            smartGrid.Dock = DockStyle.Fill;
            smartGrid.Name = "smartGrid";
            smartGrid.SelectionChanged += SmartGrid_SelectionChanged;
            smartDetails.AcceptsReturn = true;
            smartDetails.AccessibleName = "선택한 저장장치 SMART 정보";
            smartDetails.BackColor = SystemColors.Window;
            smartDetails.Dock = DockStyle.Fill;
            smartDetails.Name = "smartDetails";
            smartDetails.Margin = new Padding(3, 8, 3, 3);
            smartDetails.Multiline = true;
            smartDetails.ReadOnly = true;
            smartDetails.ScrollBars = ScrollBars.Vertical;
            //
            // scanTab
            //
            scanTab.Controls.Add(scanLayout);
            scanTab.Name = "scanTab";
            scanTab.Padding = new Padding(9);
            scanTab.Text = "대용량 파일";
            scanTab.UseVisualStyleBackColor = true;
            scanLayout.ColumnCount = 1;
            scanLayout.Name = "scanLayout";
            scanLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            scanLayout.Dock = DockStyle.Fill;
            scanLayout.RowCount = 5;
            scanLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            scanLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            scanLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            scanLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            scanLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            scanLayout.Controls.Add(scanPathLayout, 0, 0);
            scanLayout.Controls.Add(scanCommandLayout, 0, 1);
            scanLayout.Controls.Add(scanProgress, 0, 2);
            scanLayout.Controls.Add(scanStatus, 0, 3);
            scanLayout.Controls.Add(scanGrid, 0, 4);
            scanPathLayout.AutoSize = true;
            scanPathLayout.Name = "scanPathLayout";
            scanPathLayout.ColumnCount = 2;
            scanPathLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            scanPathLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            scanPathLayout.Dock = DockStyle.Top;
            scanPathLayout.Margin = new Padding(0);
            scanPathLayout.RowCount = 1;
            scanPathLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            scanPathLayout.Controls.Add(scanPath, 0, 0);
            scanPathLayout.Controls.Add(pickFolder, 1, 0);
            scanPath.AccessibleName = "탐색할 드라이브 또는 폴더 경로";
            scanPath.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            scanPath.Name = "scanPath";
            pickFolder.AutoSize = true;
            pickFolder.Name = "pickFolder";
            pickFolder.Text = "드라이브 또는 폴더 선택";
            pickFolder.UseVisualStyleBackColor = true;
            pickFolder.Click += PickFolder_Click;
            scanCommandLayout.AutoSize = true;
            scanCommandLayout.Name = "scanCommandLayout";
            scanCommandLayout.Dock = DockStyle.Top;
            scanCommandLayout.Margin = new Padding(0);
            scanCommandLayout.Controls.AddRange(new Control[] { minimumSizeLabel, minimumSize, startScan, cancelScan });
            minimumSizeLabel.AutoSize = true;
            minimumSizeLabel.Name = "minimumSizeLabel";
            minimumSizeLabel.Margin = new Padding(3, 8, 3, 3);
            minimumSizeLabel.Text = "최소 크기(MiB)";
            minimumSize.AccessibleName = "최소 크기(MiB)";
            minimumSize.Margin = new Padding(3, 5, 10, 3);
            minimumSize.Maximum = 1048576M;
            minimumSize.Minimum = 1M;
            minimumSize.Name = "minimumSize";
            minimumSize.ThousandsSeparator = true;
            minimumSize.Value = 100M;
            minimumSize.Width = 105;
            startScan.AutoSize = true;
            startScan.Name = "startScan";
            startScan.Text = "탐색 시작";
            startScan.UseVisualStyleBackColor = true;
            startScan.Click += StartScan_Click;
            cancelScan.AutoSize = true;
            cancelScan.Name = "cancelScan";
            cancelScan.Enabled = false;
            cancelScan.Text = "취소";
            cancelScan.UseVisualStyleBackColor = true;
            cancelScan.Click += CancelScan_Click;
            scanProgress.AccessibleName = "대용량 파일 탐색 진행 상태";
            scanProgress.Dock = DockStyle.Top;
            scanProgress.Name = "scanProgress";
            scanProgress.Height = 14;
            scanStatus.AutoSize = true;
            scanStatus.Name = "scanStatus";
            scanStatus.Dock = DockStyle.Top;
            scanStatus.Text = "탐색할 드라이브나 폴더를 선택하세요.";
            scanGrid.Dock = DockStyle.Fill;
            scanGrid.Name = "scanGrid";
            folderPicker.Description = "탐색할 드라이브 또는 폴더";
            folderPicker.ShowNewFolderButton = false;
            //
            // StoragePage
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(storageTabs);
            Name = "StoragePage";
            Size = new Size(846, 578);
            Load += StoragePage_Load;
            ((ISupportInitialize)capacityGrid).EndInit();
            ((ISupportInitialize)smartGrid).EndInit();
            ((ISupportInitialize)scanGrid).EndInit();
            ((ISupportInitialize)minimumSize).EndInit();
            scanCommandLayout.ResumeLayout(false);
            scanCommandLayout.PerformLayout();
            scanPathLayout.ResumeLayout(false);
            scanPathLayout.PerformLayout();
            capacityLayout.ResumeLayout(false);
            capacityLayout.PerformLayout();
            smartLayout.ResumeLayout(false);
            smartLayout.PerformLayout();
            scanLayout.ResumeLayout(false);
            scanLayout.PerformLayout();
            capacityTab.ResumeLayout(false);
            smartTab.ResumeLayout(false);
            scanTab.ResumeLayout(false);
            storageTabs.ResumeLayout(false);
            ResumeLayout(false);
        }
    }
}

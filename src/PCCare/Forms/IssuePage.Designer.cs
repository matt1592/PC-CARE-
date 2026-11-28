using System.Drawing;
using System.Windows.Forms;

namespace PCCare.Forms
{
    partial class IssuePage
    {
        private TableLayoutPanel layout;
        private FlowLayoutPanel filters;
        private FlowLayoutPanel actions;
        private Label keywordLabel;
        private TextBox keywordBox;
        private ComboBox categoryFilter;
        private ComboBox statusFilter;
        private Button searchButton;
        private Button addButton;
        private Button editButton;
        private Button deleteButton;
        private Label feedbackLabel;
        private DataGridView grid;

        private void InitializeComponent()
        {
            layout = new TableLayoutPanel();
            filters = new FlowLayoutPanel();
            actions = new FlowLayoutPanel();
            keywordLabel = new Label();
            keywordBox = new TextBox();
            categoryFilter = new ComboBox();
            statusFilter = new ComboBox();
            searchButton = new Button();
            addButton = new Button();
            editButton = new Button();
            deleteButton = new Button();
            feedbackLabel = new Label();
            grid = new DataGridView();
            layout.SuspendLayout();
            filters.SuspendLayout();
            actions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
            SuspendLayout();
            //
            // layout
            //
            layout.ColumnCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.Controls.Add(filters, 0, 0);
            layout.Controls.Add(grid, 0, 1);
            layout.Controls.Add(actions, 0, 2);
            layout.Controls.Add(feedbackLabel, 0, 3);
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(11);
            layout.RowCount = 4;
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            //
            // filters
            //
            filters.AutoSize = true;
            filters.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            filters.Controls.Add(keywordLabel);
            filters.Controls.Add(keywordBox);
            filters.Controls.Add(categoryFilter);
            filters.Controls.Add(statusFilter);
            filters.Controls.Add(searchButton);
            filters.Dock = DockStyle.Fill;
            filters.Margin = new Padding(0, 0, 0, 8);
            //
            // search controls
            //
            keywordLabel.AutoSize = true;
            keywordLabel.Margin = new Padding(3, 8, 5, 0);
            keywordLabel.Text = "키워드";
            keywordBox.AccessibleName = "장애 검색 키워드";
            keywordBox.Margin = new Padding(3, 5, 7, 3);
            keywordBox.MaxLength = 200;
            keywordBox.Width = 205;
            keywordBox.KeyDown += KeywordKeyDown;
            categoryFilter.AccessibleName = "유형 필터";
            categoryFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            categoryFilter.Margin = new Padding(3, 5, 6, 3);
            categoryFilter.Width = 124;
            statusFilter.AccessibleName = "상태 필터";
            statusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            statusFilter.Margin = new Padding(3, 5, 6, 3);
            statusFilter.Width = 98;
            searchButton.AutoSize = true;
            searchButton.Text = "검색";
            searchButton.UseVisualStyleBackColor = true;
            searchButton.Click += SearchClicked;
            //
            // grid
            //
            grid.AccessibleName = "장애 이력 검색 결과";
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoGenerateColumns = false;
            grid.BackgroundColor = SystemColors.Window;
            grid.BorderStyle = BorderStyle.Fixed3D;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            grid.Dock = DockStyle.Fill;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.CellDoubleClick += GridDoubleClicked;
            grid.SelectionChanged += SelectionChanged;
            //
            // actions
            //
            actions.AutoSize = true;
            actions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            actions.Controls.Add(addButton);
            actions.Controls.Add(editButton);
            actions.Controls.Add(deleteButton);
            actions.Dock = DockStyle.Fill;
            actions.Margin = new Padding(0, 7, 0, 3);
            addButton.AutoSize = true;
            addButton.Text = "새 기록";
            addButton.UseVisualStyleBackColor = true;
            addButton.Click += AddClicked;
            editButton.AutoSize = true;
            editButton.Text = "상세 / 수정";
            editButton.UseVisualStyleBackColor = true;
            editButton.Click += EditClicked;
            deleteButton.AutoSize = true;
            deleteButton.Text = "삭제";
            deleteButton.UseVisualStyleBackColor = true;
            deleteButton.Click += DeleteClicked;
            //
            // feedbackLabel
            //
            feedbackLabel.AutoSize = true;
            feedbackLabel.Dock = DockStyle.Fill;
            //
            // IssuePage
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(layout);
            Font = new Font("맑은 고딕", 9F, FontStyle.Regular, GraphicsUnit.Point);
            Name = "IssuePage";
            Size = new Size(850, 580);
            Load += StartWhenVisible;
            VisibleChanged += StartWhenVisible;
            ((System.ComponentModel.ISupportInitialize)grid).EndInit();
            actions.ResumeLayout(false);
            actions.PerformLayout();
            filters.ResumeLayout(false);
            filters.PerformLayout();
            layout.ResumeLayout(false);
            layout.PerformLayout();
            ResumeLayout(false);
        }
    }
}

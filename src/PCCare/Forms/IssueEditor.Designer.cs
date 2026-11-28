using System.Drawing;
using System.Windows.Forms;

namespace PCCare.Forms
{
    partial class IssueEditor
    {
        private TableLayoutPanel layout;
        private FlowLayoutPanel buttons;
        private Label titleLabel;
        private Label categoryLabel;
        private Label occurredLabel;
        private Label statusLabel;
        private Label resolvedLabel;
        private Label symptomsLabel;
        private Label eventLabel;
        private Label causeLabel;
        private Label resolutionLabel;
        private Label auditLabel;
        private TextBox titleBox;
        private ComboBox categoryBox;
        private DateTimePicker occurredPicker;
        private ComboBox statusBox;
        private DateTimePicker resolvedPicker;
        private TextBox symptomsBox;
        private TextBox eventBox;
        private TextBox causeBox;
        private TextBox resolutionBox;
        private Button saveButton;
        private Button cancelButton;

        private void InitializeComponent()
        {
            layout = new TableLayoutPanel();
            buttons = new FlowLayoutPanel();
            titleLabel = new Label();
            categoryLabel = new Label();
            occurredLabel = new Label();
            statusLabel = new Label();
            resolvedLabel = new Label();
            symptomsLabel = new Label();
            eventLabel = new Label();
            causeLabel = new Label();
            resolutionLabel = new Label();
            auditLabel = new Label();
            titleBox = new TextBox();
            categoryBox = new ComboBox();
            occurredPicker = new DateTimePicker();
            statusBox = new ComboBox();
            resolvedPicker = new DateTimePicker();
            symptomsBox = new TextBox();
            eventBox = new TextBox();
            causeBox = new TextBox();
            resolutionBox = new TextBox();
            saveButton = new Button();
            cancelButton = new Button();
            SuspendLayout();
            layout.SuspendLayout();
            buttons.SuspendLayout();
            //
            // layout
            //
            layout.AutoScroll = true;
            layout.ColumnCount = 2;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.Controls.Add(titleLabel, 0, 0);
            layout.Controls.Add(titleBox, 1, 0);
            layout.Controls.Add(categoryLabel, 0, 1);
            layout.Controls.Add(categoryBox, 1, 1);
            layout.Controls.Add(occurredLabel, 0, 2);
            layout.Controls.Add(occurredPicker, 1, 2);
            layout.Controls.Add(statusLabel, 0, 3);
            layout.Controls.Add(statusBox, 1, 3);
            layout.Controls.Add(resolvedLabel, 0, 4);
            layout.Controls.Add(resolvedPicker, 1, 4);
            layout.Controls.Add(symptomsLabel, 0, 5);
            layout.Controls.Add(symptomsBox, 1, 5);
            layout.Controls.Add(eventLabel, 0, 6);
            layout.Controls.Add(eventBox, 1, 6);
            layout.Controls.Add(causeLabel, 0, 7);
            layout.Controls.Add(causeBox, 1, 7);
            layout.Controls.Add(resolutionLabel, 0, 8);
            layout.Controls.Add(resolutionBox, 1, 8);
            layout.Controls.Add(auditLabel, 0, 9);
            layout.Controls.Add(buttons, 0, 10);
            layout.SetColumnSpan(auditLabel, 2);
            layout.SetColumnSpan(buttons, 2);
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(14);
            layout.RowCount = 11;
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            //
            // labels
            //
            titleLabel.Anchor = AnchorStyles.Left;
            titleLabel.AutoSize = true;
            titleLabel.Text = "장애 제목";
            categoryLabel.Anchor = AnchorStyles.Left;
            categoryLabel.AutoSize = true;
            categoryLabel.Text = "유형";
            occurredLabel.Anchor = AnchorStyles.Left;
            occurredLabel.AutoSize = true;
            occurredLabel.Text = "발생 일시";
            statusLabel.Anchor = AnchorStyles.Left;
            statusLabel.AutoSize = true;
            statusLabel.Text = "처리 상태";
            resolvedLabel.Anchor = AnchorStyles.Left;
            resolvedLabel.AutoSize = true;
            resolvedLabel.Text = "해결 일시";
            symptomsLabel.Anchor = AnchorStyles.Left;
            symptomsLabel.AutoSize = true;
            symptomsLabel.Text = "상세 증상";
            eventLabel.Anchor = AnchorStyles.Left;
            eventLabel.AutoSize = true;
            eventLabel.Text = "관련 이벤트";
            causeLabel.Anchor = AnchorStyles.Left;
            causeLabel.AutoSize = true;
            causeLabel.Text = "추정 원인";
            resolutionLabel.Anchor = AnchorStyles.Left;
            resolutionLabel.AutoSize = true;
            resolutionLabel.Text = "해결 방법";
            auditLabel.AutoSize = true;
            auditLabel.Margin = new Padding(3, 9, 3, 3);
            //
            // inputs
            //
            titleBox.AccessibleName = "장애 제목";
            titleBox.Dock = DockStyle.Fill;
            titleBox.MaxLength = 160;
            titleBox.TabIndex = 0;
            categoryBox.AccessibleName = "유형";
            categoryBox.DropDownStyle = ComboBoxStyle.DropDownList;
            categoryBox.TabIndex = 1;
            occurredPicker.AccessibleName = "발생 일시";
            occurredPicker.CustomFormat = "yyyy-MM-dd HH:mm:ss";
            occurredPicker.Format = DateTimePickerFormat.Custom;
            occurredPicker.Width = 192;
            occurredPicker.TabIndex = 2;
            statusBox.AccessibleName = "처리 상태";
            statusBox.DropDownStyle = ComboBoxStyle.DropDownList;
            statusBox.TabIndex = 3;
            statusBox.SelectedIndexChanged += StatusChanged;
            resolvedPicker.AccessibleName = "해결 일시";
            resolvedPicker.CustomFormat = "yyyy-MM-dd HH:mm:ss";
            resolvedPicker.Enabled = false;
            resolvedPicker.Format = DateTimePickerFormat.Custom;
            resolvedPicker.Width = 192;
            resolvedPicker.TabIndex = 4;
            symptomsBox.AccessibleName = "상세 증상";
            symptomsBox.Dock = DockStyle.Fill;
            symptomsBox.MaxLength = 4000;
            symptomsBox.Multiline = true;
            symptomsBox.ScrollBars = ScrollBars.Vertical;
            symptomsBox.TabIndex = 5;
            eventBox.AccessibleName = "관련 이벤트";
            eventBox.Dock = DockStyle.Fill;
            eventBox.MaxLength = 4000;
            eventBox.Multiline = true;
            eventBox.ScrollBars = ScrollBars.Vertical;
            eventBox.TabIndex = 6;
            causeBox.AccessibleName = "추정 원인";
            causeBox.Dock = DockStyle.Fill;
            causeBox.MaxLength = 4000;
            causeBox.Multiline = true;
            causeBox.ScrollBars = ScrollBars.Vertical;
            causeBox.TabIndex = 7;
            resolutionBox.AccessibleName = "해결 방법";
            resolutionBox.Dock = DockStyle.Fill;
            resolutionBox.MaxLength = 4000;
            resolutionBox.Multiline = true;
            resolutionBox.ScrollBars = ScrollBars.Vertical;
            resolutionBox.TabIndex = 8;
            //
            // buttons
            //
            buttons.AutoSize = true;
            buttons.Controls.Add(cancelButton);
            buttons.Controls.Add(saveButton);
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Margin = new Padding(0, 7, 0, 0);
            buttons.TabIndex = 9;
            saveButton.AutoSize = true;
            saveButton.TabIndex = 0;
            saveButton.Text = "저장";
            saveButton.UseVisualStyleBackColor = true;
            saveButton.Click += SaveClicked;
            cancelButton.AutoSize = true;
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.TabIndex = 1;
            cancelButton.Text = "닫기";
            cancelButton.UseVisualStyleBackColor = true;
            //
            // IssueEditor
            //
            AcceptButton = saveButton;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            CancelButton = cancelButton;
            ClientSize = new Size(608, 538);
            Controls.Add(layout);
            Font = new Font("맑은 고딕", 9F, FontStyle.Regular, GraphicsUnit.Point);
            MaximizeBox = false;
            MinimizeBox = false;
            MinimumSize = new Size(420, 430);
            Name = "IssueEditor";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "장애 기록";
            buttons.ResumeLayout(false);
            buttons.PerformLayout();
            layout.ResumeLayout(false);
            layout.PerformLayout();
            ResumeLayout(false);
        }
    }
}

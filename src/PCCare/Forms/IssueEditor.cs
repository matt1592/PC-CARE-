using System;
using System.Windows.Forms;
using PCCare.Models;

namespace PCCare.Forms
{
    internal partial class IssueEditor : Form
    {
        private readonly Issue original;

        public IssueEditor()
            : this(null)
        {
        }

        public IssueEditor(Issue issue)
        {
            original = issue;
            InitializeComponent();
            categoryBox.Items.AddRange(IssuePage.Categories);
            statusBox.Items.AddRange(IssuePage.Statuses);
            if (issue == null)
            {
                Text = "새 장애 기록";
                categoryBox.SelectedIndex = 0;
                statusBox.SelectedIndex = 0;
                auditLabel.Visible = false;
            }
            else
            {
                Text = "장애 기록 상세 / 수정";
                titleBox.Text = issue.Title;
                categoryBox.SelectedItem = issue.Category;
                if (categoryBox.SelectedIndex == -1)
                {
                    categoryBox.Items.Add(issue.Category);
                    categoryBox.SelectedItem = issue.Category;
                }

                occurredPicker.Value = issue.OccurredAt;
                symptomsBox.Text = issue.Symptoms;
                eventBox.Text = issue.RelatedEvent;
                causeBox.Text = issue.SuspectedCause;
                resolutionBox.Text = issue.Resolution;
                statusBox.SelectedItem = issue.Status;
                resolvedPicker.Value = issue.ResolvedAt ?? DateTime.Now;
                auditLabel.Text = $"등록 {issue.CreatedAt:yyyy-MM-dd HH:mm:ss}  ·  수정 {issue.UpdatedAt:yyyy-MM-dd HH:mm:ss}";
            }
        }

        public Issue Value { get; private set; }

        private bool IsResolved => statusBox.SelectedIndex == 2;

        private void StatusChanged(object sender, EventArgs e)
        {
            resolvedPicker.Enabled = IsResolved;
        }

        private void SaveClicked(object sender, EventArgs e)
        {
            string title = titleBox.Text.Trim();
            if (title.Length == 0)
            {
                ShowInputError("장애 제목을 입력하세요.", titleBox);
                return;
            }

            if (IsResolved && resolvedPicker.Value < occurredPicker.Value)
            {
                ShowInputError("해결 일시는 발생 일시 이후로 지정하세요.", resolvedPicker);
                return;
            }

            Value = new Issue
            {
                Id = original?.Id ?? 0,
                RowVersion = original?.RowVersion,
                Title = title,
                Category = (string)categoryBox.SelectedItem,
                OccurredAt = occurredPicker.Value,
                Symptoms = symptomsBox.Text.Trim(),
                RelatedEvent = eventBox.Text.Trim(),
                SuspectedCause = causeBox.Text.Trim(),
                Resolution = resolutionBox.Text.Trim(),
                Status = (string)statusBox.SelectedItem,
                ResolvedAt = IsResolved ? resolvedPicker.Value : (DateTime?)null
            };
            DialogResult = DialogResult.OK;
        }

        private void ShowInputError(string message, Control field)
        {
            MessageBox.Show(this, message, "입력 확인", MessageBoxButtons.OK, MessageBoxIcon.Information);
            field.Focus();
        }
    }
}

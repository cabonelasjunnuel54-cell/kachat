using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SigmaChat
{
    public partial class SearchForm : Form
    {
        public string SearchKeyword { get; private set; }
        public string SearchUser { get; private set; }
        public DateTime? StartDate { get; private set; }
        public DateTime? EndDate { get; private set; }

        private TextBox textBoxKeyword;
        private ComboBox comboBoxUser;
        private DateTimePicker dateTimePickerStart;
        private DateTimePicker dateTimePickerEnd;
        private CheckBox checkBoxUseStartDate;
        private CheckBox checkBoxUseEndDate;
        private Button buttonSearch;
        private Button buttonClear;
        private Label labelKeyword;
        private Label labelUser;
        private Label labelDateRange;
        private Button buttonCancel;

        public SearchForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.labelKeyword = new System.Windows.Forms.Label();
            this.textBoxKeyword = new System.Windows.Forms.TextBox();
            this.labelUser = new System.Windows.Forms.Label();
            this.comboBoxUser = new System.Windows.Forms.ComboBox();
            this.labelDateRange = new System.Windows.Forms.Label();
            this.checkBoxUseStartDate = new System.Windows.Forms.CheckBox();
            this.dateTimePickerStart = new System.Windows.Forms.DateTimePicker();
            this.checkBoxUseEndDate = new System.Windows.Forms.CheckBox();
            this.dateTimePickerEnd = new System.Windows.Forms.DateTimePicker();
            this.buttonSearch = new System.Windows.Forms.Button();
            this.buttonClear = new System.Windows.Forms.Button();
            this.buttonCancel = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // labelKeyword
            // 
            this.labelKeyword.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.labelKeyword.Location = new System.Drawing.Point(20, 20);
            this.labelKeyword.Name = "labelKeyword";
            this.labelKeyword.Size = new System.Drawing.Size(120, 20);
            this.labelKeyword.TabIndex = 0;
            this.labelKeyword.Text = "Search by keyword:";
            // 
            // textBoxKeyword
            // 
            this.textBoxKeyword.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.textBoxKeyword.ForeColor = System.Drawing.Color.Gray;
            this.textBoxKeyword.Location = new System.Drawing.Point(20, 45);
            this.textBoxKeyword.Name = "textBoxKeyword";
            this.textBoxKeyword.Size = new System.Drawing.Size(390, 23);
            this.textBoxKeyword.TabIndex = 1;
            this.textBoxKeyword.Text = "Enter keyword to search...";
            // 
            // labelUser
            // 
            this.labelUser.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.labelUser.Location = new System.Drawing.Point(20, 85);
            this.labelUser.Name = "labelUser";
            this.labelUser.Size = new System.Drawing.Size(120, 20);
            this.labelUser.TabIndex = 2;
            this.labelUser.Text = "Search by user:";
            // 
            // comboBoxUser
            // 
            this.comboBoxUser.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.comboBoxUser.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.comboBoxUser.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.comboBoxUser.Items.AddRange(new object[] {
            "(All users)"});
            this.comboBoxUser.Location = new System.Drawing.Point(20, 110);
            this.comboBoxUser.Name = "comboBoxUser";
            this.comboBoxUser.Size = new System.Drawing.Size(390, 23);
            this.comboBoxUser.TabIndex = 3;
            // 
            // labelDateRange
            // 
            this.labelDateRange.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.labelDateRange.Location = new System.Drawing.Point(20, 150);
            this.labelDateRange.Name = "labelDateRange";
            this.labelDateRange.Size = new System.Drawing.Size(120, 20);
            this.labelDateRange.TabIndex = 4;
            this.labelDateRange.Text = "Date range:";
            // 
            // checkBoxUseStartDate
            // 
            this.checkBoxUseStartDate.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.checkBoxUseStartDate.Location = new System.Drawing.Point(20, 175);
            this.checkBoxUseStartDate.Name = "checkBoxUseStartDate";
            this.checkBoxUseStartDate.Size = new System.Drawing.Size(60, 20);
            this.checkBoxUseStartDate.TabIndex = 5;
            this.checkBoxUseStartDate.Text = "From:";
            // 
            // dateTimePickerStart
            // 
            this.dateTimePickerStart.Enabled = false;
            this.dateTimePickerStart.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.dateTimePickerStart.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dateTimePickerStart.Location = new System.Drawing.Point(85, 173);
            this.dateTimePickerStart.Name = "dateTimePickerStart";
            this.dateTimePickerStart.Size = new System.Drawing.Size(150, 23);
            this.dateTimePickerStart.TabIndex = 6;
            this.dateTimePickerStart.Value = new System.DateTime(2025, 5, 28, 9, 3, 0, 67);
            // 
            // checkBoxUseEndDate
            // 
            this.checkBoxUseEndDate.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.checkBoxUseEndDate.Location = new System.Drawing.Point(250, 175);
            this.checkBoxUseEndDate.Name = "checkBoxUseEndDate";
            this.checkBoxUseEndDate.Size = new System.Drawing.Size(45, 20);
            this.checkBoxUseEndDate.TabIndex = 7;
            this.checkBoxUseEndDate.Text = "To:";
            // 
            // dateTimePickerEnd
            // 
            this.dateTimePickerEnd.Enabled = false;
            this.dateTimePickerEnd.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.dateTimePickerEnd.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dateTimePickerEnd.Location = new System.Drawing.Point(300, 173);
            this.dateTimePickerEnd.Name = "dateTimePickerEnd";
            this.dateTimePickerEnd.Size = new System.Drawing.Size(150, 23);
            this.dateTimePickerEnd.TabIndex = 8;
            this.dateTimePickerEnd.Value = new System.DateTime(2025, 6, 27, 9, 3, 0, 76);
            // 
            // buttonSearch
            // 
            this.buttonSearch.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(93)))), ((int)(((byte)(14)))), ((int)(((byte)(65)))));
            this.buttonSearch.FlatAppearance.BorderSize = 0;
            this.buttonSearch.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonSearch.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.buttonSearch.ForeColor = System.Drawing.Color.White;
            this.buttonSearch.Location = new System.Drawing.Point(180, 230);
            this.buttonSearch.Name = "buttonSearch";
            this.buttonSearch.Size = new System.Drawing.Size(80, 30);
            this.buttonSearch.TabIndex = 9;
            this.buttonSearch.Text = "Search";
            this.buttonSearch.UseVisualStyleBackColor = false;
            // 
            // buttonClear
            // 
            this.buttonClear.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(220)))), ((int)(((byte)(220)))));
            this.buttonClear.FlatAppearance.BorderSize = 0;
            this.buttonClear.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonClear.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.buttonClear.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.buttonClear.Location = new System.Drawing.Point(270, 230);
            this.buttonClear.Name = "buttonClear";
            this.buttonClear.Size = new System.Drawing.Size(80, 30);
            this.buttonClear.TabIndex = 10;
            this.buttonClear.Text = "Clear";
            this.buttonClear.UseVisualStyleBackColor = false;
            // 
            // buttonCancel
            // 
            this.buttonCancel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(220)))), ((int)(((byte)(220)))));
            this.buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.buttonCancel.FlatAppearance.BorderSize = 0;
            this.buttonCancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonCancel.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.buttonCancel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.buttonCancel.Location = new System.Drawing.Point(360, 230);
            this.buttonCancel.Name = "buttonCancel";
            this.buttonCancel.Size = new System.Drawing.Size(80, 30);
            this.buttonCancel.TabIndex = 11;
            this.buttonCancel.Text = "Cancel";
            this.buttonCancel.UseVisualStyleBackColor = false;
            // 
            // SearchForm
            // 
            this.AcceptButton = this.buttonSearch;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(248)))), ((int)(((byte)(248)))), ((int)(((byte)(248)))));
            this.CancelButton = this.buttonCancel;
            this.ClientSize = new System.Drawing.Size(481, 281);
            this.Controls.Add(this.labelKeyword);
            this.Controls.Add(this.textBoxKeyword);
            this.Controls.Add(this.labelUser);
            this.Controls.Add(this.comboBoxUser);
            this.Controls.Add(this.labelDateRange);
            this.Controls.Add(this.checkBoxUseStartDate);
            this.Controls.Add(this.dateTimePickerStart);
            this.Controls.Add(this.checkBoxUseEndDate);
            this.Controls.Add(this.dateTimePickerEnd);
            this.Controls.Add(this.buttonSearch);
            this.Controls.Add(this.buttonClear);
            this.Controls.Add(this.buttonCancel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SearchForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Search Chat History";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        private void TextBoxKeyword_Enter(object sender, EventArgs e)
        {
            if (textBoxKeyword.Text == "Enter keyword to search...")
            {
                textBoxKeyword.Text = "";
                textBoxKeyword.ForeColor = Color.Black;
            }
        }

        private void TextBoxKeyword_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBoxKeyword.Text))
            {
                textBoxKeyword.Text = "Enter keyword to search...";
                textBoxKeyword.ForeColor = Color.Gray;
            }
        }

        public void PopulateUsers(List<string> users)
        {
            comboBoxUser.Items.Clear();
            comboBoxUser.Items.Add("(All users)");
            foreach (var user in users.OrderBy(u => u))
            {
                comboBoxUser.Items.Add(user);
            }
            comboBoxUser.SelectedIndex = 0;
        }

        private void CheckBoxUseStartDate_CheckedChanged(object sender, EventArgs e)
        {
            dateTimePickerStart.Enabled = checkBoxUseStartDate.Checked;
        }

        private void CheckBoxUseEndDate_CheckedChanged(object sender, EventArgs e)
        {
            dateTimePickerEnd.Enabled = checkBoxUseEndDate.Checked;
        }

        private void ButtonSearch_Click(object sender, EventArgs e)
        {
            // Validate date range
            if (checkBoxUseStartDate.Checked && checkBoxUseEndDate.Checked)
            {
                if (dateTimePickerStart.Value.Date > dateTimePickerEnd.Value.Date)
                {
                    MessageBox.Show("Start date cannot be later than end date.", "Invalid Date Range",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            // Check if at least one search criteria is provided
            bool hasKeyword = !string.IsNullOrWhiteSpace(textBoxKeyword.Text) && textBoxKeyword.Text != "Enter keyword to search...";
            bool hasUser = comboBoxUser.SelectedIndex > 0 && !string.IsNullOrWhiteSpace(comboBoxUser.Text);
            bool hasDateRange = checkBoxUseStartDate.Checked || checkBoxUseEndDate.Checked;

            if (!hasKeyword && !hasUser && !hasDateRange)
            {
                MessageBox.Show("Please provide at least one search criteria.", "No Search Criteria",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Set search parameters
            SearchKeyword = hasKeyword ? textBoxKeyword.Text.Trim() : null;
            SearchUser = hasUser ? comboBoxUser.Text.Trim() : null;
            StartDate = checkBoxUseStartDate.Checked ? dateTimePickerStart.Value.Date : (DateTime?)null;
            EndDate = checkBoxUseEndDate.Checked ? dateTimePickerEnd.Value.Date.AddDays(1).AddSeconds(-1) : (DateTime?)null;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void ButtonClear_Click(object sender, EventArgs e)
        {
            textBoxKeyword.Text = "Enter keyword to search...";
            textBoxKeyword.ForeColor = Color.Gray;
            comboBoxUser.SelectedIndex = 0;
            checkBoxUseStartDate.Checked = false;
            checkBoxUseEndDate.Checked = false;
            dateTimePickerStart.Value = DateTime.Now.AddDays(-30);
            dateTimePickerEnd.Value = DateTime.Now;
        }
    }
} 
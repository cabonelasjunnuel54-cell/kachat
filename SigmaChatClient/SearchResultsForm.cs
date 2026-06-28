using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SigmaChat
{
    public partial class SearchResultsForm : Form
    {
        private ListView listViewResults;
        private Label labelResultsCount;
        private Button buttonClose;
        private TextBox textBoxSearch;
        private Label labelQuickSearch;
        private Button buttonNewSearch;

        public List<MessageDto> SearchResults { get; set; } = new List<MessageDto>();
        public event EventHandler<string> UserSelected;

        public SearchResultsForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.labelQuickSearch = new System.Windows.Forms.Label();
            this.textBoxSearch = new System.Windows.Forms.TextBox();
            this.buttonNewSearch = new System.Windows.Forms.Button();
            this.labelResultsCount = new System.Windows.Forms.Label();
            this.listViewResults = new System.Windows.Forms.ListView();
            this.buttonClose = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // labelQuickSearch
            // 
            this.labelQuickSearch.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.labelQuickSearch.Location = new System.Drawing.Point(20, 20);
            this.labelQuickSearch.Name = "labelQuickSearch";
            this.labelQuickSearch.Size = new System.Drawing.Size(80, 20);
            this.labelQuickSearch.TabIndex = 0;
            this.labelQuickSearch.Text = "Quick filter:";
            // 
            // textBoxSearch
            // 
            this.textBoxSearch.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.textBoxSearch.Location = new System.Drawing.Point(105, 18);
            this.textBoxSearch.Name = "textBoxSearch";
            this.textBoxSearch.Size = new System.Drawing.Size(525, 23);
            this.textBoxSearch.TabIndex = 1;
            // 
            // buttonNewSearch
            // 
            this.buttonNewSearch.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(93)))), ((int)(((byte)(14)))), ((int)(((byte)(65)))));
            this.buttonNewSearch.FlatAppearance.BorderSize = 0;
            this.buttonNewSearch.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonNewSearch.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.buttonNewSearch.ForeColor = System.Drawing.Color.White;
            this.buttonNewSearch.Location = new System.Drawing.Point(636, 18);
            this.buttonNewSearch.Name = "buttonNewSearch";
            this.buttonNewSearch.Size = new System.Drawing.Size(100, 25);
            this.buttonNewSearch.TabIndex = 2;
            this.buttonNewSearch.Text = "New Search";
            this.buttonNewSearch.UseVisualStyleBackColor = false;
            // 
            // labelResultsCount
            // 
            this.labelResultsCount.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.labelResultsCount.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.labelResultsCount.Location = new System.Drawing.Point(20, 55);
            this.labelResultsCount.Name = "labelResultsCount";
            this.labelResultsCount.Size = new System.Drawing.Size(400, 20);
            this.labelResultsCount.TabIndex = 3;
            // 
            // listViewResults
            // 
            this.listViewResults.BackColor = System.Drawing.Color.White;
            this.listViewResults.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.listViewResults.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.listViewResults.FullRowSelect = true;
            this.listViewResults.GridLines = true;
            this.listViewResults.HideSelection = false;
            this.listViewResults.Location = new System.Drawing.Point(20, 85);
            this.listViewResults.Name = "listViewResults";
            this.listViewResults.Size = new System.Drawing.Size(740, 450);
            this.listViewResults.TabIndex = 4;
            this.listViewResults.UseCompatibleStateImageBehavior = false;
            this.listViewResults.View = System.Windows.Forms.View.Details;
            // 
            // buttonClose
            // 
            this.buttonClose.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(220)))), ((int)(((byte)(220)))));
            this.buttonClose.FlatAppearance.BorderSize = 0;
            this.buttonClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonClose.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.buttonClose.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.buttonClose.Location = new System.Drawing.Point(685, 550);
            this.buttonClose.Name = "buttonClose";
            this.buttonClose.Size = new System.Drawing.Size(80, 30);
            this.buttonClose.TabIndex = 5;
            this.buttonClose.Text = "Close";
            this.buttonClose.UseVisualStyleBackColor = false;
            // 
            // SearchResultsForm
            // 
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(248)))), ((int)(((byte)(248)))), ((int)(((byte)(248)))));
            this.ClientSize = new System.Drawing.Size(784, 561);
            this.Controls.Add(this.labelQuickSearch);
            this.Controls.Add(this.textBoxSearch);
            this.Controls.Add(this.buttonNewSearch);
            this.Controls.Add(this.labelResultsCount);
            this.Controls.Add(this.listViewResults);
            this.Controls.Add(this.buttonClose);
            this.Name = "SearchResultsForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Search Results";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        public void DisplayResults(List<MessageDto> results, string searchCriteria = "")
        {
            SearchResults = results ?? new List<MessageDto>();
            
            labelResultsCount.Text = $"Found {SearchResults.Count} message(s)";
            if (!string.IsNullOrEmpty(searchCriteria))
            {
                labelResultsCount.Text += $" for: {searchCriteria}";
            }

            PopulateListView(SearchResults);
        }

        private void PopulateListView(List<MessageDto> messages)
        {
            listViewResults.Items.Clear();

            foreach (var message in messages)
            {
                var item = new ListViewItem();
                
                // Content (truncated if too long)
                string content = message.Content ?? "";
                if (content.Length > 100)
                {
                    content = content.Substring(0, 97) + "...";
                }
                // Replace newlines with spaces for display
                content = content.Replace('\n', ' ').Replace('\r', ' ');
                item.Text = content;

                // From
                item.SubItems.Add(message.SenderUsername ?? "");

                // To
                item.SubItems.Add(message.ReceiverUsername ?? "");

                // Date
                item.SubItems.Add(message.SentAt.ToString("MMM dd, yyyy"));

                // Time
                item.SubItems.Add(message.SentAt.ToString("HH:mm"));

                // Type
                string type = message.MessageType ?? "text";
                if (message.IsEdited)
                {
                    type += " (edited)";
                }
                item.SubItems.Add(type);

                // Store the full message object in the tag
                item.Tag = message;

                listViewResults.Items.Add(item);
            }
        }

        private void TextBoxSearch_TextChanged(object sender, EventArgs e)
        {
            string filter = textBoxSearch.Text.ToLower();
            
            if (string.IsNullOrWhiteSpace(filter))
            {
                PopulateListView(SearchResults);
                return;
            }

            var filteredResults = SearchResults.Where(m => 
                (m.Content?.ToLower().Contains(filter) ?? false) ||
                (m.SenderUsername?.ToLower().Contains(filter) ?? false) ||
                (m.ReceiverUsername?.ToLower().Contains(filter) ?? false)
            ).ToList();

            PopulateListView(filteredResults);
            labelResultsCount.Text = $"Showing {filteredResults.Count} of {SearchResults.Count} message(s)";
        }

        private void ListViewResults_DoubleClick(object sender, EventArgs e)
        {
            if (listViewResults.SelectedItems.Count > 0)
            {
                var selectedItem = listViewResults.SelectedItems[0];
                var message = selectedItem.Tag as MessageDto;
                
                if (message != null)
                {
                    ShowMessageDetails(message);
                }
            }
        }

        private void ShowMessageDetails(MessageDto message)
        {
            string details = $"Message Details:\n\n";
            details += $"From: {message.SenderUsername}\n";
            details += $"To: {message.ReceiverUsername}\n";
            details += $"Date: {message.SentAt:MMM dd, yyyy HH:mm:ss}\n";
            details += $"Type: {message.MessageType}";
            
            if (message.IsEdited)
            {
                details += " (edited)";
                if (message.EditedAt.HasValue)
                {
                    details += $"\nEdited: {message.EditedAt.Value:MMM dd, yyyy HH:mm:ss}";
                }
            }
            
            details += $"\n\nContent:\n{message.Content}";

            var detailsForm = new Form();
            detailsForm.Text = "Message Details";
            detailsForm.Size = new Size(500, 400);
            detailsForm.StartPosition = FormStartPosition.CenterParent;
            detailsForm.FormBorderStyle = FormBorderStyle.FixedDialog;
            detailsForm.MaximizeBox = false;
            detailsForm.MinimizeBox = false;

            var textBox = new TextBox();
            textBox.Multiline = true;
            textBox.ReadOnly = true;
            textBox.ScrollBars = ScrollBars.Vertical;
            textBox.Dock = DockStyle.Fill;
            textBox.Font = new Font("Segoe UI", 9F);
            textBox.Text = details;

            var buttonPanel = new Panel();
            buttonPanel.Height = 50;
            buttonPanel.Dock = DockStyle.Bottom;

            var openChatButton = new Button();
            openChatButton.Text = "Open Chat";
            openChatButton.Size = new Size(100, 30);
            openChatButton.Location = new Point(280, 10);
            openChatButton.BackColor = Color.FromArgb(162, 170, 219);
            openChatButton.ForeColor = Color.White;
            openChatButton.FlatStyle = FlatStyle.Flat;
            openChatButton.FlatAppearance.BorderSize = 0;
            openChatButton.Click += (s, e) => {
                // Get the current user from the parent dashboard (we'll need to pass this)
                string currentUser = System.Environment.UserName; // This is a placeholder
                string otherUser = message.SenderUsername == currentUser ? 
                                 message.ReceiverUsername : message.SenderUsername;
                UserSelected?.Invoke(this, otherUser);
                detailsForm.Close();
                this.Close();
            };

            var closeButton = new Button();
            closeButton.Text = "Close";
            closeButton.Size = new Size(80, 30);
            closeButton.Location = new Point(390, 10);
            closeButton.BackColor = Color.FromArgb(220, 220, 220);
            closeButton.ForeColor = Color.FromArgb(70, 70, 70);
            closeButton.FlatStyle = FlatStyle.Flat;
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.Click += (s, e) => detailsForm.Close();

            buttonPanel.Controls.Add(openChatButton);
            buttonPanel.Controls.Add(closeButton);

            detailsForm.Controls.Add(textBox);
            detailsForm.Controls.Add(buttonPanel);

            detailsForm.ShowDialog();
        }

        private void ButtonNewSearch_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Retry; // Use Retry to indicate new search
            this.Close();
        }

        private void ButtonClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
} 
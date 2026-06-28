using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SigmaChat
{
    public partial class AddMemberForm : Form
    {
        private readonly List<UserInfo> allUsers;
        private readonly List<string> existingMembers;
        private List<UserInfo> filteredUsers;

        public string SelectedUsername { get; private set; }

        public AddMemberForm(List<UserInfo> users, List<string> currentMembers)
        {
            InitializeComponent();
            allUsers = users ?? new List<UserInfo>();
            existingMembers = currentMembers ?? new List<string>();
            
            SetupForm();
            LoadUsers();
        }

        private void SetupForm()
        {
            this.Text = "Add Member to Group";
            this.Size = new Size(400, 350);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(248, 248, 248);

            CreateControls();
        }

        private void CreateControls()
        {
            // Search label
            var lblSearch = new Label
            {
                Text = "Search Users:",
                Location = new Point(20, 20),
                Size = new Size(100, 23),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            this.Controls.Add(lblSearch);

            // Search textbox
            textBoxSearch = new TextBox
            {
                Location = new Point(20, 45),
                Size = new Size(340, 23),
                Font = new Font("Segoe UI", 9F)
            };
            textBoxSearch.TextChanged += TextBoxSearch_TextChanged;
            textBoxSearch.Enter += TextBoxSearch_Enter;
            textBoxSearch.Leave += TextBoxSearch_Leave;
            this.Controls.Add(textBoxSearch);

            // Set placeholder text
            SetPlaceholder(textBoxSearch, "Type to search users...");

            // Users list
            var lblUsers = new Label
            {
                Text = "Available Users:",
                Location = new Point(20, 80),
                Size = new Size(150, 23),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            this.Controls.Add(lblUsers);

            listBoxUsers = new ListBox
            {
                Location = new Point(20, 105),
                Size = new Size(340, 150),
                Font = new Font("Segoe UI", 9F),
                DisplayMember = "Display"
            };
            listBoxUsers.SelectedIndexChanged += ListBoxUsers_SelectedIndexChanged;
            listBoxUsers.DoubleClick += ListBoxUsers_DoubleClick;
            this.Controls.Add(listBoxUsers);

            // Buttons
            buttonAdd = new Button
            {
                Text = "Add Member",
                Location = new Point(180, 270),
                Size = new Size(100, 35),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Enabled = false
            };
            buttonAdd.Click += ButtonAdd_Click;
            this.Controls.Add(buttonAdd);

            buttonCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(290, 270),
                Size = new Size(70, 35),
                Font = new Font("Segoe UI", 9F),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            buttonCancel.Click += ButtonCancel_Click;
            this.Controls.Add(buttonCancel);
        }

        private void LoadUsers()
        {
            // Filter out users who are already members
            filteredUsers = allUsers.Where(u => !existingMembers.Contains(u.Username, StringComparer.OrdinalIgnoreCase))
                                   .OrderBy(u => u.Username)
                                   .ToList();
            
            UpdateUsersList();
        }

        private void UpdateUsersList()
        {
            listBoxUsers.Items.Clear();
            
            foreach (var user in filteredUsers)
            {
                var onlineIndicator = user.IsOnline ? "●" : "○";
                var display = $"{onlineIndicator} {user.Username} ({user.Email})";
                
                listBoxUsers.Items.Add(new UserListItem 
                { 
                    User = user, 
                    Display = display 
                });
            }

            if (listBoxUsers.Items.Count == 0)
            {
                listBoxUsers.Items.Add("No users available to add");
            }
        }

        private void TextBoxSearch_TextChanged(object sender, EventArgs e)
        {
            string searchText = textBoxSearch.Text;
            
            // Ignore placeholder text
            if (searchText == "Type to search users..." || string.IsNullOrWhiteSpace(searchText))
            {
                filteredUsers = allUsers.Where(u => !existingMembers.Contains(u.Username, StringComparer.OrdinalIgnoreCase))
                                       .OrderBy(u => u.Username)
                                       .ToList();
            }
            else
            {
                string lowerSearchText = searchText.ToLower();
                filteredUsers = allUsers.Where(u => !existingMembers.Contains(u.Username, StringComparer.OrdinalIgnoreCase) &&
                                                   (u.Username.ToLower().Contains(lowerSearchText) || 
                                                    u.Email.ToLower().Contains(lowerSearchText)))
                                       .OrderBy(u => u.Username)
                                       .ToList();
            }
            
            UpdateUsersList();
        }

        private void ListBoxUsers_SelectedIndexChanged(object sender, EventArgs e)
        {
            var selectedItem = listBoxUsers.SelectedItem as UserListItem;
            buttonAdd.Enabled = selectedItem != null;
        }

        private void ListBoxUsers_DoubleClick(object sender, EventArgs e)
        {
            if (buttonAdd.Enabled)
            {
                ButtonAdd_Click(sender, e);
            }
        }

        private void ButtonAdd_Click(object sender, EventArgs e)
        {
            var selectedItem = listBoxUsers.SelectedItem as UserListItem;
            if (selectedItem != null)
            {
                SelectedUsername = selectedItem.User.Username;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
        }

        private void ButtonCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void TextBoxSearch_Enter(object sender, EventArgs e)
        {
            RemovePlaceholder(textBoxSearch, "Type to search users...");
        }

        private void TextBoxSearch_Leave(object sender, EventArgs e)
        {
            RestorePlaceholder(textBoxSearch, "Type to search users...");
        }

        private void SetPlaceholder(TextBox textBox, string placeholder)
        {
            textBox.Text = placeholder;
            textBox.ForeColor = Color.FromArgb(150, 150, 150);
        }

        private void RemovePlaceholder(TextBox textBox, string placeholder)
        {
            if (textBox.Text == placeholder)
            {
                textBox.Text = "";
                textBox.ForeColor = Color.FromArgb(70, 70, 70);
            }
        }

        private void RestorePlaceholder(TextBox textBox, string placeholder)
        {
            if (string.IsNullOrWhiteSpace(textBox.Text))
            {
                textBox.Text = placeholder;
                textBox.ForeColor = Color.FromArgb(150, 150, 150);
            }
        }

        #region Controls Declaration
        private TextBox textBoxSearch;
        private ListBox listBoxUsers;
        private Button buttonAdd;
        private Button buttonCancel;
        #endregion

        #region Helper Classes
        private class UserListItem
        {
            public UserInfo User { get; set; }
            public string Display { get; set; }

            public override string ToString()
            {
                return Display;
            }
        }
        #endregion
    }
} 
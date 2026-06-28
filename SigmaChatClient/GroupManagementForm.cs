using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SigmaChat
{
    public partial class GroupManagementForm : Form
    {
        private readonly string currentUsername;
        private readonly SignalRClient signalRClient;
        private readonly List<UserInfo> allUsers;
        private GroupInfo currentGroup;
        private bool isCreatingNewGroup = false;

        // Events for future extensibility - currently handled through SignalR
        // public event EventHandler<GroupEventArgs> GroupCreated;
        // public event EventHandler<GroupEventArgs> GroupUpdated;
        // public event EventHandler<GroupEventArgs> GroupDeleted;

        public GroupManagementForm(string username, SignalRClient client, List<UserInfo> users, GroupInfo group = null)
        {
            InitializeComponent();
            currentUsername = username;
            signalRClient = client;
            allUsers = users ?? new List<UserInfo>();
            currentGroup = group;
            isCreatingNewGroup = (group == null);

            SetupForm();
            LoadGroupData();
        }

        private void SetupForm()
        {
            this.Text = isCreatingNewGroup ? "Create New Group" : "Manage Group";
            this.Size = new Size(650, 680);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            // Set background color
            this.BackColor = Color.FromArgb(255, 242, 224);

            CreateControls();
        }

        private void CreateControls()
        {
            // Header removed for cleaner design

            // Main Content Panel
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 30, 20, 20), // Extra top padding since header is removed
                BackColor = Color.White,
                AutoScroll = true
            };

            // Group Info Section
            var groupInfoPanel = CreateGroupInfoPanel();
            groupInfoPanel.Location = new Point(0, 0);
            mainPanel.Controls.Add(groupInfoPanel);

            // Members Section
            var membersPanel = CreateMembersPanel();
            membersPanel.Location = new Point(0, groupInfoPanel.Bottom + 20);
            mainPanel.Controls.Add(membersPanel);

            this.Controls.Add(mainPanel);

            // Footer Panel with Buttons
            var footerPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 80,
                BackColor = Color.FromArgb(255, 242, 224),
                Padding = new Padding(20, 15, 20, 15)
            };

            CreateFooterButtons(footerPanel);
            this.Controls.Add(footerPanel);
        }

        private Panel CreateGroupInfoPanel()
        {
            var panel = new Panel
            {
                Size = new Size(540, 200),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None
            };

            // Add subtle border
            panel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(162, 170, 219), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
                }
            };

            var sectionTitle = new Label
            {
                Text = "📋 Group Information",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70),
                Location = new Point(15, 15),
                AutoSize = true
            };
            panel.Controls.Add(sectionTitle);

            // Group Name
            var lblGroupName = new Label
            {
                Text = "Group Name *",
                Location = new Point(15, 50),
                Size = new Size(100, 20),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 100, 100)
            };
            panel.Controls.Add(lblGroupName);

            textBoxGroupName = new TextBox
            {
                Location = new Point(15, 75),
                Size = new Size(350, 25),
                Font = new Font("Segoe UI", 10F),
                MaxLength = 50,
                BorderStyle = BorderStyle.FixedSingle
            };
            panel.Controls.Add(textBoxGroupName);

            // Group Description
            var lblDescription = new Label
            {
                Text = "Description",
                Location = new Point(15, 110),
                Size = new Size(100, 20),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 100, 100)
            };
            panel.Controls.Add(lblDescription);

            textBoxDescription = new RichTextBox
            {
                Location = new Point(15, 135),
                Size = new Size(350, 50),
                Font = new Font("Segoe UI", 9F),
                MaxLength = 500,
                BorderStyle = BorderStyle.FixedSingle
            };
            panel.Controls.Add(textBoxDescription);

            // Private Group Checkbox with better styling
            var privacyPanel = new Panel
            {
                Location = new Point(380, 75),
                Size = new Size(140, 80),
                BackColor = Color.FromArgb(255, 242, 224),
                BorderStyle = BorderStyle.None
            };

            privacyPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(192, 201, 238), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, privacyPanel.Width - 1, privacyPanel.Height - 1);
                }
            };

            checkBoxPrivate = new CheckBox
            {
                Text = "🔒 Private Group",
                Location = new Point(10, 15),
                Size = new Size(120, 20),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70)
            };

            var privacyHint = new Label
            {
                Text = "Only invited members can join",
                Location = new Point(10, 35),
                Size = new Size(120, 30),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(120, 120, 120),
                AutoSize = false
            };

            privacyPanel.Controls.AddRange(new Control[] { checkBoxPrivate, privacyHint });
            panel.Controls.Add(privacyPanel);

            return panel;
        }

        private Panel CreateMembersPanel()
        {
            var panel = new Panel
            {
                Size = new Size(540, 300),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None
            };

            // Add subtle border
            panel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(162, 170, 219), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
                }
            };

            var sectionTitle = new Label
            {
                Text = "👥 Members",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70),
                Location = new Point(15, 15),
                AutoSize = true
            };
            panel.Controls.Add(sectionTitle);

            if (isCreatingNewGroup)
            {
                CreateNewGroupMembersUI(panel);
            }
            else
            {
                CreateExistingGroupMembersUI(panel);
            }

            return panel;
        }

        private void CreateNewGroupMembersUI(Panel parentPanel)
        {
            // Available Users Section
            var availableUsersPanel = new Panel
            {
                Location = new Point(15, 50),
                Size = new Size(250, 240),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None
            };

            availableUsersPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(162, 170, 219), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, availableUsersPanel.Width - 1, availableUsersPanel.Height - 1);
                }
            };

            var lblAvailableUsers = new Label
            {
                Text = "🔍 Available Users",
                Location = new Point(10, 10),
                Size = new Size(150, 20),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70)
            };
            availableUsersPanel.Controls.Add(lblAvailableUsers);

            listBoxAvailableUsers = new CheckedListBox
            {
                Location = new Point(10, 35),
                Size = new Size(230, 195),
                Font = new Font("Segoe UI", 9F),
                CheckOnClick = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(192, 201, 238)
            };
            availableUsersPanel.Controls.Add(listBoxAvailableUsers);

            // Selected Members Section
            var selectedMembersPanel = new Panel
            {
                Location = new Point(275, 50),
                Size = new Size(250, 240),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None
            };

            selectedMembersPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(162, 170, 219), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, selectedMembersPanel.Width - 1, selectedMembersPanel.Height - 1);
                }
            };

            var lblSelectedMembers = new Label
            {
                Text = "✅ Selected Members",
                Location = new Point(10, 10),
                Size = new Size(150, 20),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70)
            };
            selectedMembersPanel.Controls.Add(lblSelectedMembers);

            listBoxSelectedMembers = new ListBox
            {
                Location = new Point(10, 35),
                Size = new Size(230, 195),
                Font = new Font("Segoe UI", 9F),
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(255, 242, 224)
            };
            selectedMembersPanel.Controls.Add(listBoxSelectedMembers);

            parentPanel.Controls.AddRange(new Control[] { availableUsersPanel, selectedMembersPanel });
        }

        private void CreateExistingGroupMembersUI(Panel parentPanel)
        {
            // Current Members List
            var membersListPanel = new Panel
            {
                Location = new Point(15, 50),
                Size = new Size(340, 240),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None
            };

            membersListPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(162, 170, 219), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, membersListPanel.Width - 1, membersListPanel.Height - 1);
                }
            };

            var lblCurrentMembers = new Label
            {
                Text = "👤 Current Members",
                Location = new Point(10, 10),
                Size = new Size(150, 20),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70)
            };
            membersListPanel.Controls.Add(lblCurrentMembers);

            listBoxCurrentMembers = new ListBox
            {
                Location = new Point(10, 35),
                Size = new Size(320, 195),
                Font = new Font("Segoe UI", 9F),
                DisplayMember = "Display",
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(192, 201, 238)
            };
            listBoxCurrentMembers.SelectedIndexChanged += ListBoxCurrentMembers_SelectedIndexChanged;
            membersListPanel.Controls.Add(listBoxCurrentMembers);

            // Member Actions Panel
            var actionsPanel = new Panel
            {
                Location = new Point(365, 50),
                Size = new Size(160, 240),
                BackColor = Color.FromArgb(255, 242, 224),
                BorderStyle = BorderStyle.None
            };

            var lblActions = new Label
            {
                Text = "⚡ Actions",
                Location = new Point(10, 10),
                Size = new Size(150, 20),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70)
            };
            actionsPanel.Controls.Add(lblActions);

            buttonAddMember = CreateStyledButton("➕ Add Member", new Point(10, 40), new Size(140, 35), Color.FromArgb(137, 138, 196));
            buttonAddMember.Click += ButtonAddMember_Click;
            actionsPanel.Controls.Add(buttonAddMember);

            buttonRemoveMember = CreateStyledButton("❌ Remove", new Point(10, 85), new Size(140, 35), Color.FromArgb(162, 170, 219));
            buttonRemoveMember.Click += ButtonRemoveMember_Click;
            buttonRemoveMember.Enabled = false;
            actionsPanel.Controls.Add(buttonRemoveMember);

            buttonPromoteMember = CreateStyledButton("⬆️ Make Admin", new Point(10, 130), new Size(140, 35), Color.FromArgb(192, 201, 238));
            buttonPromoteMember.Click += ButtonPromoteMember_Click;
            buttonPromoteMember.Enabled = false;
            actionsPanel.Controls.Add(buttonPromoteMember);

            buttonDemoteMember = CreateStyledButton("⬇️ Remove Admin", new Point(10, 175), new Size(140, 35), Color.FromArgb(192, 201, 238));
            buttonDemoteMember.Click += ButtonDemoteMember_Click;
            buttonDemoteMember.Enabled = false;
            buttonDemoteMember.ForeColor = Color.FromArgb(70, 70, 70);
            actionsPanel.Controls.Add(buttonDemoteMember);

            parentPanel.Controls.AddRange(new Control[] { membersListPanel, actionsPanel });
        }

        private Button CreateStyledButton(string text, Point location, Size size, Color backColor)
        {
            var button = new Button
            {
                Text = text,
                Location = location,
                Size = size,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(backColor, 0.1f);
            return button;
        }

        private void CreateFooterButtons(Panel footerPanel)
        {
            // Save/Create button
            buttonSave = new Button
            {
                Text = isCreatingNewGroup ? "🏗️ Create Group" : "💾 Save Changes",
                Size = new Size(150, 40),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Location = new Point(footerPanel.Width - 280, 20),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Color.FromArgb(137, 138, 196),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            buttonSave.FlatAppearance.BorderSize = 0;
            buttonSave.Click += ButtonSave_Click;
            footerPanel.Controls.Add(buttonSave);

            // Cancel button
            buttonCancel = new Button
            {
                Text = "❌ Cancel",
                Size = new Size(100, 40),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Location = new Point(footerPanel.Width - 120, 20),
                Font = new Font("Segoe UI", 10F),
                BackColor = Color.FromArgb(162, 170, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            buttonCancel.FlatAppearance.BorderSize = 0;
            buttonCancel.Click += ButtonCancel_Click;
            footerPanel.Controls.Add(buttonCancel);

            // Delete Group button (only for existing groups and admins)
            if (!isCreatingNewGroup && currentGroup?.IsAdmin == true)
            {
                buttonDeleteGroup = new Button
                {
                    Text = "🗑️ Delete Group",
                    Size = new Size(140, 40),
                    Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                    Location = new Point(20, 20),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    BackColor = Color.FromArgb(162, 170, 219),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                buttonDeleteGroup.FlatAppearance.BorderSize = 0;
                buttonDeleteGroup.Click += ButtonDeleteGroup_Click;
                footerPanel.Controls.Add(buttonDeleteGroup);
            }
        }

        private void LoadGroupData()
        {
            if (isCreatingNewGroup)
            {
                LoadAvailableUsers();
                if (listBoxAvailableUsers != null)
                {
                    listBoxAvailableUsers.ItemCheck += ListBoxAvailableUsers_ItemCheck;
                }
            }
            else
            {
                // Load existing group data
                textBoxGroupName.Text = currentGroup.Name;
                textBoxDescription.Text = currentGroup.Description;
                checkBoxPrivate.Checked = currentGroup.IsPrivate;

                LoadCurrentMembers();

                // Disable editing for non-admins
                if (!currentGroup.IsAdmin)
                {
                    textBoxGroupName.ReadOnly = true;
                    textBoxDescription.ReadOnly = true;
                    checkBoxPrivate.Enabled = false;
                    buttonAddMember.Enabled = false;
                    buttonSave.Text = "Close";
                }
            }
        }

        private void LoadAvailableUsers()
        {
            listBoxAvailableUsers.Items.Clear();
            foreach (var user in allUsers)
            {
                if (user.Username != currentUsername) // Don't include current user
                {
                    listBoxAvailableUsers.Items.Add(new UserListItem { User = user, Display = $"{user.Username} ({user.Email})" });
                }
            }
        }

        private void LoadCurrentMembers()
        {
            listBoxCurrentMembers.Items.Clear();
            foreach (var member in currentGroup.Members.OrderByDescending(m => m.IsAdmin).ThenBy(m => m.Username))
            {
                var adminText = member.IsAdmin ? " (Admin)" : "";
                var onlineText = member.IsOnline ? " ●" : " ○";
                listBoxCurrentMembers.Items.Add(new MemberListItem 
                { 
                    Member = member, 
                    Display = $"{member.Username}{adminText}{onlineText}" 
                });
            }
        }

        private void ListBoxAvailableUsers_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            // Use BeginInvoke to ensure the change is processed before updating the selected list
            this.BeginInvoke(new Action(() =>
            {
                UpdateSelectedMembersList();
            }));
        }

        private void UpdateSelectedMembersList()
        {
            listBoxSelectedMembers.Items.Clear();
            foreach (int index in listBoxAvailableUsers.CheckedIndices)
            {
                var userItem = (UserListItem)listBoxAvailableUsers.Items[index];
                listBoxSelectedMembers.Items.Add(userItem.User.Username);
            }
        }

        private void ListBoxCurrentMembers_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!currentGroup.IsAdmin)
            {
                return; // Non-admins can't manage members
            }

            var selectedItem = listBoxCurrentMembers.SelectedItem as MemberListItem;
            bool hasSelection = selectedItem != null;
            bool canModify = hasSelection && selectedItem.Member.Username != currentUsername && 
                            selectedItem.Member.Username != currentGroup.CreatedBy;

            buttonRemoveMember.Enabled = canModify;
            buttonPromoteMember.Enabled = canModify && !selectedItem?.Member.IsAdmin == true;
            buttonDemoteMember.Enabled = canModify && selectedItem?.Member.IsAdmin == true;
        }

        private async void ButtonAddMember_Click(object sender, EventArgs e)
        {
            using (var addMemberForm = new AddMemberForm(allUsers, currentGroup.Members.Select(m => m.Username).ToList()))
            {
                if (addMemberForm.ShowDialog() == DialogResult.OK)
                {
                    string selectedUsername = addMemberForm.SelectedUsername;
                    if (!string.IsNullOrEmpty(selectedUsername))
                    {
                        try
                        {
                            await signalRClient.AddGroupMemberAsync(currentGroup.GroupId, selectedUsername);
                            // The member will be added through SignalR events
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Failed to add member: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
        }

        private async void ButtonRemoveMember_Click(object sender, EventArgs e)
        {
            var selectedItem = listBoxCurrentMembers.SelectedItem as MemberListItem;
            if (selectedItem != null)
            {
                var result = MessageBox.Show($"Are you sure you want to remove {selectedItem.Member.Username} from the group?", 
                                           "Confirm Remove Member", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    try
                    {
                        await signalRClient.RemoveGroupMemberAsync(currentGroup.GroupId, selectedItem.Member.Username);
                        // The member will be removed through SignalR events
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Failed to remove member: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private async void ButtonPromoteMember_Click(object sender, EventArgs e)
        {
            var selectedItem = listBoxCurrentMembers.SelectedItem as MemberListItem;
            if (selectedItem != null)
            {
                var result = MessageBox.Show($"Are you sure you want to make {selectedItem.Member.Username} an admin?", 
                                           "Confirm Promote Member", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    try
                    {
                        await signalRClient.PromoteGroupMemberAsync(currentGroup.GroupId, selectedItem.Member.Username);
                        // The member will be promoted through SignalR events
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Failed to promote member: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private async void ButtonDemoteMember_Click(object sender, EventArgs e)
        {
            var selectedItem = listBoxCurrentMembers.SelectedItem as MemberListItem;
            if (selectedItem != null)
            {
                var result = MessageBox.Show($"Are you sure you want to remove admin privileges from {selectedItem.Member.Username}?", 
                                           "Confirm Demote Member", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    try
                    {
                        await signalRClient.DemoteGroupMemberAsync(currentGroup.GroupId, selectedItem.Member.Username);
                        // The member will be demoted through SignalR events
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Failed to demote member: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private async void ButtonSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBoxGroupName.Text))
            {
                MessageBox.Show("Group name is required.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (isCreatingNewGroup)
                {
                    var selectedMembers = new List<string>();
                    foreach (int index in listBoxAvailableUsers.CheckedIndices)
                    {
                        var userItem = (UserListItem)listBoxAvailableUsers.Items[index];
                        selectedMembers.Add(userItem.User.Username);
                    }

                    await signalRClient.CreateGroupAsync(textBoxGroupName.Text.Trim(), 
                                                       textBoxDescription.Text.Trim(),
                                                       checkBoxPrivate.Checked, 
                                                       selectedMembers);
                    
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    if (currentGroup.IsAdmin)
                    {
                        await signalRClient.UpdateGroupInfoAsync(currentGroup.GroupId,
                                                               textBoxGroupName.Text.Trim(),
                                                               textBoxDescription.Text.Trim(),
                                                               checkBoxPrivate.Checked);
                    }
                    
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save group: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ButtonDeleteGroup_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show($"Are you sure you want to delete the group '{currentGroup.Name}'?\n\nThis action cannot be undone and will remove all messages and members.", 
                                       "Confirm Delete Group", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                try
                {
                    await signalRClient.DeleteGroupAsync(currentGroup.GroupId);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to delete group: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ButtonCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        // Update group info when received through SignalR
        public void UpdateGroupInfo(GroupInfo updatedGroup)
        {
            if (currentGroup != null && currentGroup.GroupId == updatedGroup.GroupId)
            {
                currentGroup = updatedGroup;
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => LoadCurrentMembers()));
                }
                else
                {
                    LoadCurrentMembers();
                }
            }
        }

        #region Controls Declaration
        private TextBox textBoxGroupName;
        private RichTextBox textBoxDescription;
        private CheckBox checkBoxPrivate;
        private CheckedListBox listBoxAvailableUsers;
        private ListBox listBoxSelectedMembers;
        private ListBox listBoxCurrentMembers;
        private Button buttonAddMember;
        private Button buttonRemoveMember;
        private Button buttonPromoteMember;
        private Button buttonDemoteMember;
        private Button buttonSave;
        private Button buttonCancel;
        private Button buttonDeleteGroup;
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

        private class MemberListItem
        {
            public GroupMember Member { get; set; }
            public string Display { get; set; }

            public override string ToString()
            {
                return Display;
            }
        }
        #endregion
    }
} 
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SigmaChat
{
    public partial class JoinGroupForm : Form
    {
        private SignalRClient signalRClient;
        private List<dynamic> availableGroups;
        private dynamic selectedGroup;
        private FlowLayoutPanel groupsFlowPanel;
        private Label statusLabel;
        private Button joinButton;
        private Button refreshButton;
        
        public event EventHandler<int> GroupSelected;
        
        public JoinGroupForm(SignalRClient client)
        {
            signalRClient = client;
            availableGroups = new List<dynamic>();
            
            InitializeComponent();
            SetupForm();
            SetupEventHandlers();
            LoadAvailableGroups();
        }
        
        private void InitializeComponent()
        {
            this.SuspendLayout();
            
            // Form properties
            this.Text = "Join Group";
            this.Size = new Size(600, 700);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(248, 248, 248);
            this.Font = new Font("Segoe UI", 9F);
            
            // Header removed to fix layout issues
            
            // Status panel
            var statusPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = Color.White,
                Padding = new Padding(20, 10, 20, 10)
            };
            
            statusLabel = new Label
            {
                Text = "Loading available groups...",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 100, 100),
                AutoSize = true,
                Location = new Point(20, 15)
            };
            
            refreshButton = new Button
            {
                Text = "🔄 Refresh",
                Size = new Size(80, 30),
                Anchor = AnchorStyles.Right,
                Location = new Point(statusPanel.Width - 100, 10),
                BackColor = Color.FromArgb(162, 170, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8F)
            };
            refreshButton.FlatAppearance.BorderSize = 0;
            refreshButton.Click += RefreshButton_Click;
            
            statusPanel.Controls.AddRange(new Control[] { statusLabel, refreshButton });
            this.Controls.Add(statusPanel);
            
            // Groups list panel
            var groupsPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 20, 10, 10), // Extra top padding to avoid status panel overlap
                BackColor = Color.White
            };
            
            groupsFlowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(5, 10, 5, 5) // Extra top padding
            };
            
            groupsPanel.Controls.Add(groupsFlowPanel);
            this.Controls.Add(groupsPanel);
            
            // Footer panel with buttons
            var footerPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 70,
                BackColor = Color.FromArgb(240, 240, 240),
                Padding = new Padding(20, 15, 20, 15)
            };
            
            joinButton = new Button
            {
                Text = "Join Selected Group",
                Size = new Size(150, 35),
                Anchor = AnchorStyles.Right,
                Location = new Point(footerPanel.Width - 290, 17),
                BackColor = Color.FromArgb(162, 170, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Enabled = false
            };
            joinButton.FlatAppearance.BorderSize = 0;
            joinButton.Click += JoinButton_Click;
            
            var cancelButton = new Button
            {
                Text = "Cancel",
                Size = new Size(100, 35),
                Anchor = AnchorStyles.Right,
                Location = new Point(footerPanel.Width - 120, 17),
                BackColor = Color.FromArgb(180, 180, 180),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F)
            };
            cancelButton.FlatAppearance.BorderSize = 0;
            cancelButton.Click += (s, e) => this.Close();
            
            footerPanel.Controls.AddRange(new Control[] { joinButton, cancelButton });
            this.Controls.Add(footerPanel);
            
            this.ResumeLayout(false);
        }
        
        private void SetupForm()
        {
            // Center refresh button properly
            refreshButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            
            // Center footer buttons properly
            joinButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            var cancelButton = this.Controls.Find("cancelButton", true).FirstOrDefault() as Button;
            if (cancelButton != null)
            {
                cancelButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            }
        }
        
        private void SetupEventHandlers()
        {
            if (signalRClient != null)
            {
                signalRClient.AvailableGroupsReceived += OnAvailableGroupsReceived;
                signalRClient.ErrorOccurred += OnErrorOccurred;
            }
        }
        
        private async void LoadAvailableGroups()
        {
            try
            {
                statusLabel.Text = "Loading available groups...";
                refreshButton.Enabled = false;
                
                if (signalRClient?.IsConnected() == true)
                {
                    await signalRClient.GetAvailableGroupsAsync();
                }
                else
                {
                    statusLabel.Text = "Not connected to server";
                    statusLabel.ForeColor = Color.Red;
                }
            }
            catch (Exception ex)
            {
                statusLabel.Text = $"Error loading groups: {ex.Message}";
                statusLabel.ForeColor = Color.Red;
            }
            finally
            {
                refreshButton.Enabled = true;
            }
        }
        
        private void OnAvailableGroupsReceived(List<dynamic> groups)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<List<dynamic>>(OnAvailableGroupsReceived), groups);
                return;
            }
            
            try
            {
                availableGroups = groups;
                
                // Groups received successfully
                
                DisplayGroups();
                
                statusLabel.Text = $"{groups.Count} group{(groups.Count != 1 ? "s" : "")} available to join";
                statusLabel.ForeColor = Color.FromArgb(100, 100, 100);
            }
            catch (Exception ex)
            {
                statusLabel.Text = $"Error displaying groups: {ex.Message}";
                statusLabel.ForeColor = Color.Red;
            }
        }
        
        private void OnErrorOccurred(string errorMessage)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(OnErrorOccurred), errorMessage);
                return;
            }
            
            statusLabel.Text = $"Error: {errorMessage}";
            statusLabel.ForeColor = Color.Red;
            refreshButton.Enabled = true;
        }
        
        private void DisplayGroups()
        {
            groupsFlowPanel.Controls.Clear();
            
            if (availableGroups.Count == 0)
            {
                var emptyLabel = new Label
                {
                    Text = "🏠 No public groups available to join\n\nCreate a new group or ask for an invitation to a private group.",
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = Color.Gray,
                    TextAlign = ContentAlignment.MiddleCenter,
                    AutoSize = false,
                    Size = new Size(500, 100),
                    Margin = new Padding(20, 30, 20, 20) // Extra top margin
                };
                groupsFlowPanel.Controls.Add(emptyLabel);
                return;
            }
            
            // Ensure layout is updated before creating panels
            groupsFlowPanel.PerformLayout();
            
            foreach (dynamic group in availableGroups)
            {
                try
                {
                    var groupPanel = CreateGroupPanel(group);
                    groupsFlowPanel.Controls.Add(groupPanel);
                }
                catch (Exception ex)
                {
                    // Handle exceptions during panel creation
                    statusLabel.Text = $"Error creating group panel: {ex.Message}";
                    statusLabel.ForeColor = Color.Red;
                }
            }
            
            // Force layout refresh
            groupsFlowPanel.Refresh();
        }
        
        private Panel CreateGroupPanel(dynamic group)
        {
            // Calculate panel width with a reasonable minimum
            int availableWidth = groupsFlowPanel.ClientSize.Width > 0 ? groupsFlowPanel.ClientSize.Width : this.ClientSize.Width - 50;
            int panelWidth = Math.Max(availableWidth - 30, 500);
            if (panelWidth <= 0) panelWidth = 500; // Fallback width
            
            // Panel created with calculated width
            
            var panel = new Panel
            {
                Width = panelWidth,
                Height = 100,
                Margin = new Padding(5, 10, 5, 5), // Extra top margin for better spacing
                Padding = new Padding(15),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None,
                Cursor = Cursors.Hand,
                Tag = group
            };
            
            // Add border effect
            panel.Paint += (s, e) =>
            {
                var color = selectedGroup == group ? Color.FromArgb(162, 170, 219) : Color.FromArgb(220, 220, 220);
                var thickness = selectedGroup == group ? 2 : 1;
                using (var pen = new Pen(color, thickness))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
                }
            };
            
            // Group name
            var nameLabel = new Label
            {
                Text = group.Name?.ToString() ?? "Unknown Group",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 50, 50),
                AutoSize = true,
                Location = new Point(15, 10)
            };
            
            // Group description
            var descLabel = new Label
            {
                Text = string.IsNullOrEmpty(group.Description?.ToString()) ? "No description" : group.Description.ToString(),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 100, 100),
                AutoSize = false,
                Size = new Size(350, 20),
                Location = new Point(15, 30)
            };
            
            // Group details
            var detailsLabel = new Label
            {
                Text = $"👤 {group.MemberCount} member{(group.MemberCount != 1 ? "s" : "")} • Created by {group.CreatedBy}",
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(120, 120, 120),
                AutoSize = true,
                Location = new Point(15, 55)
            };
            
            // Last activity
            if (group.LastMessageAt != null)
            {
                var lastActivityLabel = new Label
                {
                    Text = $"💬 {FormatLastActivity((DateTime)group.LastMessageAt)}",
                    Font = new Font("Segoe UI", 8F),
                    ForeColor = Color.FromArgb(120, 120, 120),
                    AutoSize = true,
                    Location = new Point(15, 70)
                };
                panel.Controls.Add(lastActivityLabel);
            }
            
            panel.Controls.AddRange(new Control[] { nameLabel, descLabel, detailsLabel });
            
            // Click event for selection
            EventHandler clickHandler = (s, e) => SelectGroup(group, panel);
            panel.Click += clickHandler;
            nameLabel.Click += clickHandler;
            descLabel.Click += clickHandler;
            detailsLabel.Click += clickHandler;
            
            // Hover effects
            panel.MouseEnter += (s, e) => {
                if (selectedGroup != group)
                {
                    panel.BackColor = Color.FromArgb(248, 250, 255);
                }
            };
            
            panel.MouseLeave += (s, e) => {
                if (selectedGroup != group)
                {
                    panel.BackColor = Color.White;
                }
            };
            
            return panel;
        }
        
        private void SelectGroup(dynamic group, Panel panel)
        {
            // Deselect previous selection
            if (selectedGroup != null)
            {
                foreach (Control control in groupsFlowPanel.Controls)
                {
                    if (control is Panel)
                    {
                        Panel p = (Panel)control;
                        if (p.Tag == selectedGroup)
                        {
                            p.BackColor = Color.White;
                            p.Invalidate(); // Trigger repaint for border
                            break;
                        }
                    }
                }
            }
            
            // Select new group
            selectedGroup = group;
            panel.BackColor = Color.FromArgb(240, 245, 255);
            panel.Invalidate(); // Trigger repaint for border
            
            // Enable join button
            joinButton.Enabled = true;
            joinButton.Text = $"Join '{group.Name}'";
        }
        
        private string FormatLastActivity(DateTime dateTime)
        {
            var diff = DateTime.Now - dateTime;
            
            if (diff.TotalMinutes < 1)
                return "Active now";
            if (diff.TotalMinutes < 60)
                return $"Active {(int)diff.TotalMinutes}m ago";
            if (diff.TotalHours < 24)
                return $"Active {(int)diff.TotalHours}h ago";
            if (diff.TotalDays < 7)
                return $"Active {(int)diff.TotalDays}d ago";
            
            return $"Last activity {dateTime:MMM dd}";
        }
        
        private async void RefreshButton_Click(object sender, EventArgs e)
        {
            LoadAvailableGroups();
        }
        
        private async void JoinButton_Click(object sender, EventArgs e)
        {
            if (selectedGroup == null) return;
            
            try
            {
                joinButton.Enabled = false;
                joinButton.Text = "Joining...";
                
                int groupId = selectedGroup.GroupId;
                
                if (signalRClient?.IsConnected() == true)
                {
                    bool success = await signalRClient.JoinGroupAsync(groupId);
                    if (success)
                    {
                        GroupSelected?.Invoke(this, groupId);
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Failed to join group. Please try again.", "Join Failed", 
                                      MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                else
                {
                    MessageBox.Show("Not connected to server. Please try again.", "Connection Error", 
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error joining group: {ex.Message}", "Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                joinButton.Enabled = selectedGroup != null;
                joinButton.Text = selectedGroup != null ? $"Join '{selectedGroup.Name}'" : "Join Selected Group";
            }
        }
        
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // Remove event handlers
                if (signalRClient != null)
                {
                    signalRClient.AvailableGroupsReceived -= OnAvailableGroupsReceived;
                    signalRClient.ErrorOccurred -= OnErrorOccurred;
                }
            }
            base.Dispose(disposing);
        }
    }
} 
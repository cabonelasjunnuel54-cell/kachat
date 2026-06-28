using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using System.Net;
using Microsoft.VisualBasic;
using System.Drawing.Drawing2D;

namespace SigmaChat
{
    public partial class Dashboard : Form
    {
        private UserInfo currentUser;
        private List<string> contacts = new List<string>();
        private string selectedContact = "";
        private SignalRClient signalRClient;

        // Typing indicator variables
        private System.Windows.Forms.Timer typingResetTimer;
        private bool isCurrentlyTyping = false;
        private string previousChatStatus = "";

        // NEW - UI container for contacts using custom UserComponent tiles
        private FlowLayoutPanel flowLayoutContacts;
        private readonly Dictionary<string, UserComponent> userTiles = new Dictionary<string, UserComponent>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> lastMessageCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Group chat related variables
        private List<GroupInfo> userGroups = new List<GroupInfo>();
        private GroupInfo selectedGroup = null;
        private FlowLayoutPanel flowLayoutGroups;
        private readonly Dictionary<int, GroupComponent> groupTiles = new Dictionary<int, GroupComponent>();
        private readonly Dictionary<int, string> groupLastMessageCache = new Dictionary<int, string>();
        private List<UserInfo> allUsers = new List<UserInfo>(); // For group member selection

        private FlowLayoutPanel messagesFlowPanel;
        private bool isDarkMode = false;
        private Button buttonCreateGroup;
        private Button buttonJoinGroup;
        private bool isLoggingOut = false;

        public Dashboard(UserInfo user)
        {
            InitializeComponent();
            currentUser = user;
            SetupDashboard();
            LoadContacts();
            
            // Initialize theme to light mode
            ApplyTheme();
        }

        public Dashboard() : this(new UserInfo { Username = "Guest", Email = "guest@example.com" })
        {
            // Default constructor for designer
        }

        private void SetupDashboard()
        {
            // Ensure the form handle is created before proceeding with UI operations
            if (!this.IsHandleCreated)
            {
                this.CreateHandle();
            }
            
            // Set user info
            labelUserName.Text = currentUser.Username;
            labelUserStatus.Text = "Connecting...";
            
            // User online status is now managed by the server through SignalR

            // Set avatar placeholder
            pictureBoxAvatar.BackColor = Color.FromArgb(60, 21, 62);
            pictureBoxChatAvatar.BackColor = Color.FromArgb(255, 32, 78);

            // Set search placeholder text behavior
            SetPlaceholder(textBoxSearch, "Search chats...");
            SetPlaceholder(textBoxMessage, "Type a message...");

            // Setup welcome screen state (hide elements initially)
            SetupWelcomeScreen();

            // Setup modern chat area styling
            SetupModernChatArea();

            // Create tabs for Users and Groups
            var tabPanelHeight = 480;
            var tabButtonHeight = 35;
            
            // Tab buttons container
            var tabButtonsPanel = new Panel
            {
                Location = new Point(10, 165),
                Size = new Size(280, tabButtonHeight),
                BackColor = Color.FromArgb(240, 240, 240)
            };
            panelSidebar.Controls.Add(tabButtonsPanel);

            // Users tab button
            var buttonUsersTab = new Button
            {
                Text = "USERS",
                Location = new Point(0, 0),
                Size = new Size(140, tabButtonHeight),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(162, 170, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Tag = "users"
            };
            buttonUsersTab.FlatAppearance.BorderSize = 0;
            buttonUsersTab.Click += TabButton_Click;
            tabButtonsPanel.Controls.Add(buttonUsersTab);

            // Groups tab button
            var buttonGroupsTab = new Button
            {
                Text = "GROUPS",
                Location = new Point(140, 0),
                Size = new Size(140, tabButtonHeight),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(220, 220, 220),
                ForeColor = Color.FromArgb(70, 70, 70),
                FlatStyle = FlatStyle.Flat,
                Tag = "groups"
            };
            buttonGroupsTab.FlatAppearance.BorderSize = 0;
            buttonGroupsTab.Click += TabButton_Click;
            tabButtonsPanel.Controls.Add(buttonGroupsTab);

            // Store tab buttons for later reference
            buttonUsersTab.Name = "buttonUsersTab";
            buttonGroupsTab.Name = "buttonGroupsTab";

            // NEW - create scrollable panel for User tiles
            flowLayoutContacts = new FlowLayoutPanel
            {
                Name = "flowLayoutContacts",
                Location = new Point(10, 200),
                BackColor = Color.FromArgb(255, 242, 224),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Visible = true // Users tab is active by default
            };
            panelSidebar.Controls.Add(flowLayoutContacts);

            // NEW - create scrollable panel for Group tiles
            flowLayoutGroups = new FlowLayoutPanel
            {
                Name = "flowLayoutGroups",
                Location = new Point(10, 200),
                BackColor = Color.FromArgb(255, 242, 224),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Visible = false // Hidden by default
            };
            panelSidebar.Controls.Add(flowLayoutGroups);

            // Set initial size for flowLayout panels (will be updated on resize)
            UpdateSidebarLayout();

            // Create Group button
            buttonCreateGroup = new Button
            {
                Text = "📝 Create Group",
                Size = new Size(135, 35),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            buttonCreateGroup.FlatAppearance.BorderSize = 0;
            buttonCreateGroup.Click += ButtonCreateGroup_Click;
            buttonCreateGroup.MouseEnter += (s, e) => buttonCreateGroup.BackColor = Color.FromArgb(0, 100, 195);
            buttonCreateGroup.MouseLeave += (s, e) => buttonCreateGroup.BackColor = Color.FromArgb(0, 120, 215);
            buttonCreateGroup.Location = new Point(10, panelSidebar.Height - buttonCreateGroup.Height - 10);
            panelSidebar.Controls.Add(buttonCreateGroup);

            // Join Group button
            buttonJoinGroup = new Button
            {
                Text = "➕ Join Group",
                Size = new Size(135, 35),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 150, 0),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            buttonJoinGroup.FlatAppearance.BorderSize = 0;
            buttonJoinGroup.Click += ButtonJoinGroup_Click;
            buttonJoinGroup.MouseEnter += (s, e) => buttonJoinGroup.BackColor = Color.FromArgb(0, 130, 0);
            buttonJoinGroup.MouseLeave += (s, e) => buttonJoinGroup.BackColor = Color.FromArgb(0, 150, 0);
            buttonJoinGroup.Location = new Point(panelSidebar.Width - buttonJoinGroup.Width - 10, panelSidebar.Height - buttonJoinGroup.Height - 10);
            panelSidebar.Controls.Add(buttonJoinGroup);

            // Hide group buttons initially since Users tab is active by default
            buttonCreateGroup.Visible = false;
            buttonJoinGroup.Visible = false;

            // Hide old list-box implementation
            listBoxContacts.Visible = false;

            // Attach typing handler initially
            textBoxMessage.TextChanged += textBoxMessage_TextChanged;

            // Initialize SignalR client
            InitializeSignalR();

            // Setup typing reset timer
            typingResetTimer = new System.Windows.Forms.Timer();
            typingResetTimer.Interval = 3000; // 3 seconds
            typingResetTimer.Tick += TypingResetTimer_Tick;

            // Setup keyboard shortcuts
            this.KeyPreview = true;
            this.KeyDown += Dashboard_KeyDown;

            // Setup context menu for search textbox
            SetupSearchContextMenu();
        }

        private void SetupWelcomeScreen()
        {
            // Hide elements that should not appear on welcome screen
            pictureBoxChatAvatar.Visible = false;
            buttonChatMenu.Visible = false;
            panelMessageInput.Visible = false;
            
            // Update header to show welcome state
            labelChatName.Text = "Welcome to KaCHAT";
            labelChatStatus.Text = "Select a contact to start chatting";
            labelChatStatus.ForeColor = Color.FromArgb(100, 100, 100); // Reset color to default
            
            // Clear selected contact
            selectedContact = "";
            
            // Disable message input
            textBoxMessage.Enabled = false;
            buttonSend.Enabled = false;
            
            // Update chat area size for welcome screen (after hiding input panel)
            try
            {
                if (this.IsHandleCreated)
                {
                    this.BeginInvoke(new Action(() => {
                        Dashboard_SizeChanged(this, EventArgs.Empty);
                    }));
                }
                else
                {
                    Dashboard_SizeChanged(this, EventArgs.Empty);
                }
            }
            catch (InvalidOperationException ex)
            {
                // Fallback: Call directly if BeginInvoke fails
                Console.WriteLine($"BeginInvoke failed, calling directly: {ex.Message}");
                Dashboard_SizeChanged(this, EventArgs.Empty);
            }
        }
        
        private void ReturnToWelcomeScreen()
        {
            // Clear any selected contact highlighting
            foreach (var kvp in userTiles)
            {
                kvp.Value.IsSelected = false;
            }
            
            // Clear messages and show welcome message
            messagesFlowPanel.Controls.Clear();
            
            // Welcome message bubble (without timestamp)
            var welcome = new MessageBubble
            {
                BubbleText = "👋 Welcome to KaCHAT!\n\nSelect a contact from the sidebar to start chatting.",
                IsMine = false,
                MessageType = "welcome", // Special type to hide timestamp
                ForeColor = Color.FromArgb(70,70,70),
                MaximumSize = new Size((messagesFlowPanel.ClientSize.Width - 30) * 3 / 4, 0)
            };
            
            var welcomeWrapper = CreateMessageWrapper(0); // Use 0 for system messages
            welcomeWrapper.Controls.Add(welcome);
            PositionBubbleInWrapper(welcome, welcomeWrapper);
            messagesFlowPanel.Controls.Add(welcomeWrapper);
            
            // Return to welcome screen state
            SetupWelcomeScreen();
        }

        private void labelChatName_Click(object sender, EventArgs e)
        {
            // Return to welcome screen when clicking the chat name if it's the welcome text
            if (labelChatName.Text == "Welcome to SigmaChat")
            {
                ReturnToWelcomeScreen();
            }
        }

        private async void InitializeSignalR()
        {
            try
            {
                signalRClient = new SignalRClient(currentUser.Username, this);
                
                // Subscribe to events
                signalRClient.UserStatusChanged += OnUserStatusChanged;
                signalRClient.OnlineUsersUpdated += OnOnlineUsersUpdated;
                signalRClient.AllUsersUpdated += OnAllUsersUpdated;
                signalRClient.MessageReceived += OnMessageReceived;
                signalRClient.ChatHistoryReceived += OnChatHistoryReceived;
                signalRClient.ErrorOccurred += OnErrorOccurred;
                signalRClient.MessageStatusUpdated += OnMessageStatusUpdated;
                signalRClient.TypingStatusReceived += OnTypingStatusUpdated;
                signalRClient.LastMessageReceived += OnLastMessageReceived;
                signalRClient.FileMessageReceived += OnFileMessageReceived;
                signalRClient.MessageEdited += OnMessageEdited;
                signalRClient.MessageDeleted += OnMessageDeleted;
                signalRClient.ReactionAdded += OnReactionAdded;
                signalRClient.ReactionRemoved += OnReactionRemoved;
                signalRClient.MessagePinned += OnMessagePinned;
                signalRClient.MessageUnpinned += OnMessageUnpinned;

                // Subscribe to group events
                            signalRClient.UserGroupsReceived += OnUserGroupsReceived;
            signalRClient.AvailableGroupsReceived += OnAvailableGroupsReceived;
            signalRClient.GroupCreated += OnGroupCreated;
                signalRClient.GroupUpdated += OnGroupUpdated;
                signalRClient.GroupDeleted += OnGroupDeleted;
                signalRClient.GroupMemberAdded += OnGroupMemberAdded;
                signalRClient.GroupMemberRemoved += OnGroupMemberRemoved;
                signalRClient.GroupMemberPromoted += OnGroupMemberPromoted;
                signalRClient.GroupMemberDemoted += OnGroupMemberDemoted;
                            signalRClient.GroupInfoReceived += OnGroupInfoReceived;
            signalRClient.GroupChatHistoryReceived += OnGroupChatHistoryReceived;
            signalRClient.PinnedMessagesReceived += OnPinnedMessagesReceived;
            signalRClient.GroupPinnedMessagesReceived += OnGroupPinnedMessagesReceived;

                // Connect to SignalR hub
                bool connected = await signalRClient.ConnectAsync();
                
                if (connected)
                {
                    labelUserStatus.Text = "Online";
                    labelUserStatus.ForeColor = Color.Green;
                }
                else
                {
                    labelUserStatus.Text = "Offline";
                    labelUserStatus.ForeColor = Color.Red;
                }
            }
            catch (Exception ex)
            {
                labelUserStatus.Text = "Connection Failed";
                labelUserStatus.ForeColor = Color.Red;
                MessageBox.Show($"Failed to connect to chat server: {ex.Message}", "Connection Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LoadContacts()
        {
            // Contacts are now managed through SignalR events
            // The OnAllUsersUpdated event handler will populate the contacts list
            listBoxContacts.Items.Clear();
            contacts.Clear();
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

        private void SetupModernChatArea()
        {
            // Create flow layout for modern bubbles
            messagesFlowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(248, 248, 248),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(15, 15, 15, 15)
            };
            
            // Add resize handler for responsive message bubbles
            messagesFlowPanel.SizeChanged += MessagesFlowPanel_SizeChanged;
            
            // Add resize handler for form to properly size chat area
            this.SizeChanged += Dashboard_SizeChanged;
            
            // Add the flow panel to the clean chat area panel
            panelChatArea.Controls.Add(messagesFlowPanel);

            // Initial sizing of chat area
            Dashboard_SizeChanged(this, EventArgs.Empty);

            // Welcome message bubble (without timestamp)
            var welcome = new MessageBubble
            {
                BubbleText = "👋 Welcome to KaCHAT!\n\nSelect a contact from the sidebar to start chatting.",
                IsMine = false,
                MessageType = "welcome", // Special type to hide timestamp
                ForeColor = Color.FromArgb(70,70,70),
                MaximumSize = new Size((messagesFlowPanel.ClientSize.Width - 30) * 3 / 4, 0)
            };
            
            var welcomeWrapper = CreateMessageWrapper(0); // Use 0 for system messages
            welcomeWrapper.Controls.Add(welcome);
            PositionBubbleInWrapper(welcome, welcomeWrapper);
            messagesFlowPanel.Controls.Add(welcomeWrapper);
            
            // Force layout update to ensure proper initial sizing
            messagesFlowPanel.PerformLayout();
        }

        private void MessagesFlowPanel_SizeChanged(object sender, EventArgs e)
        {
            // Update all message wrapper widths and bubble positions when the panel resizes
            if (messagesFlowPanel == null || messagesFlowPanel.ClientSize.Width <= 30) return;

            var newWrapperWidth = messagesFlowPanel.ClientSize.Width - 30; // Account for left/right padding (15+15)
            var newMaxBubbleWidth = (messagesFlowPanel.ClientSize.Width - 30) * 3 / 4; // 75% of available chat width

            messagesFlowPanel.SuspendLayout();
            
            foreach (Control wrapper in messagesFlowPanel.Controls)
            {
                if (wrapper is Panel wrapperPanel)
                {
                    // Update wrapper width
                    wrapperPanel.Width = newWrapperWidth;
                    
                    // Update bubble position and max size
                    foreach (Control control in wrapperPanel.Controls)
                    {
                        if (control is MessageBubble bubble)
                        {
                            // Update maximum size for text reflow
                            bubble.MaximumSize = new Size(newMaxBubbleWidth, 0);
                            
                            // Force layout recalculation
                            bubble.PerformLayout();
                            
                            // Reposition bubble within wrapper
                            bubble.Location = bubble.IsMine
                                ? new Point(wrapperPanel.Width - bubble.Width - 10, 3)
                                : new Point(10, 3);
                            
                            // Update wrapper height based on new bubble size
                            wrapperPanel.Height = bubble.Height + 6;
                        }
                    }
                }
            }
            
            messagesFlowPanel.ResumeLayout();
        }

        private void Dashboard_SizeChanged(object sender, EventArgs e)
        {
            // Properly size panelChatArea to fit between header and input panels
            if (panelChatArea != null && panelChatHeader != null && panelMessageInput != null && panelMain != null && this.IsHandleCreated)
            {
                int headerHeight = panelChatHeader.Height; // 70px
                int inputHeight = panelMessageInput.Visible ? panelMessageInput.Height : 0; // Only count input height if visible
                int availableHeight = panelMain.Height - headerHeight - inputHeight - 10; // 10px margin
                
                panelChatArea.Location = new Point(0, headerHeight + 5); // 5px margin from header
                panelChatArea.Size = new Size(panelMain.Width, availableHeight);
            }
            
            // Update sidebar layout to ensure buttons are always visible
            UpdateSidebarLayout();
        }

        private void UpdateSidebarLayout()
        {
            if (panelSidebar == null || flowLayoutContacts == null || flowLayoutGroups == null) return;

            // Calculate available height for flowLayout panels
            // Panel starts at y=200, need to leave space for buttons (35px height + 10px margin = 45px)
            int flowPanelTop = 200;
            int buttonSpace = 55; // 35px button height + 20px total margin (10px above + 10px below)
            int availableHeight = panelSidebar.Height - flowPanelTop - buttonSpace;
            
            // Ensure minimum height
            availableHeight = Math.Max(availableHeight, 100);
            
            // Update both flowLayout panels
            int panelWidth = panelSidebar.Width - 20; // 10px margin on each side
            flowLayoutContacts.Size = new Size(panelWidth, availableHeight);
            flowLayoutGroups.Size = new Size(panelWidth, availableHeight);
        }

        private Panel CreateMessageWrapper(int messageId)
        {
            return new Panel
            {
                AutoSize = false, // Don't auto-size, maintain explicit width for proper alignment
                Width = messagesFlowPanel.ClientSize.Width - 30, // Account for left/right padding (15+15)
                Padding = new Padding(0),
                Margin = new Padding(0, 2, 0, 2), // Small vertical margin between messages
                Tag = messageId // Store message ID in wrapper for easy lookup
            };
        }

        private void PositionBubbleInWrapper(MessageBubble bubble, Panel wrapper)
        {
            // Use the new method with no sender name label for backward compatibility
            PositionControlsInWrapper(bubble, wrapper, null);
        }

        private void AddMessageBubble(string sender, string message, DateTime timestamp, bool isFromMe, bool isDelivered = false, bool isRead = false, int messageId = 0, string messageType = "private", bool isEdited = false, DateTime? editedAt = null, bool isPinned = false, DateTime? pinnedAt = null, string pinnedBy = null)
        {
            if (messagesFlowPanel == null) return;

            // Check if we should show sender name (for group chats, not from current user, and not consecutive from same sender)
            bool shouldShowSenderName = messageType == "group" && !isFromMe && ShouldShowSenderName(sender);

            // Create the actual message bubble control
            var bubble = new MessageBubble
            {
                BubbleText = message,
                IsMine = isFromMe,
                IsDelivered = isDelivered,
                IsRead = isRead,
                Timestamp = timestamp,
                MaximumSize = new Size((messagesFlowPanel.ClientSize.Width - 30) * 3 / 4, 0), // 75% of available chat width
                MessageType = messageType,
                SenderUsername = sender,
                IsEdited = isEdited,
                EditedAt = editedAt,
                IsPinned = isPinned,
                PinnedAt = pinnedAt,
                PinnedBy = pinnedBy
            };

            // Set MessageId AFTER other properties to trigger context menu setup
            bubble.MessageId = messageId;

            // Set current username for reaction context
            bubble.Tag = currentUser.Username;
            
            // Apply current theme
            bubble.IsDarkMode = isDarkMode;

            // Subscribe to edit and delete events
            bubble.EditRequested += OnBubbleEditRequested;
            bubble.DeleteRequested += OnBubbleDeleteRequested;
            
            // Subscribe to reaction events
            bubble.ReactionAdded += OnBubbleReactionAdded;
            bubble.ReactionRemoved += OnBubbleReactionRemoved;
            
            // Subscribe to pin/unpin events
            bubble.PinRequested += OnBubblePinRequested;
            bubble.UnpinRequested += OnBubbleUnpinRequested;

            // Create wrapper and add sender name if needed
            var wrapper = CreateMessageWrapper(messageId);
            
            Label senderNameLabel = null;
            if (shouldShowSenderName)
            {
                senderNameLabel = new Label
                {
                    Text = sender,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = GetSenderNameColor(sender),
                    BackColor = Color.Transparent,
                    AutoSize = true,
                    Padding = new Padding(0),
                    Margin = new Padding(0, 0, 0, 2) // Small margin below sender name
                };
                wrapper.Controls.Add(senderNameLabel);
            }
            
            wrapper.Controls.Add(bubble);
            PositionControlsInWrapper(bubble, wrapper, senderNameLabel);

            // Finally, add to the flow panel and scroll into view
            messagesFlowPanel.Controls.Add(wrapper);
            messagesFlowPanel.ScrollControlIntoView(wrapper);
            
            // Force visual refresh for pinned messages (ensures styling is applied after control is fully added to parent)
            if (isPinned)
            {
                bubble.Invalidate();
            }
        }

        // Helper method to determine if sender name should be shown
        private bool ShouldShowSenderName(string sender)
        {
            // Always show sender name for the first message
            if (messagesFlowPanel.Controls.Count == 0) return true;

            // Check the last message to see if it's from the same sender
            var lastWrapper = messagesFlowPanel.Controls[messagesFlowPanel.Controls.Count - 1] as Panel;
            if (lastWrapper != null)
            {
                foreach (Control control in lastWrapper.Controls)
                {
                    if (control is MessageBubble lastBubble)
                    {
                        // Don't show sender name if last message was from the same sender and it was recent (within 5 minutes)
                        if (lastBubble.SenderUsername == sender && 
                            DateTime.Now - lastBubble.Timestamp < TimeSpan.FromMinutes(5))
                        {
                            return false;
                        }
                        break;
                    }
                }
            }

            return true;
        }

        // Helper method to get a consistent color for each sender
        private Color GetSenderNameColor(string sender)
        {
            // Generate a consistent color based on sender name hash
            var hash = sender.GetHashCode();
            var colors = new[]
            {
                Color.FromArgb(0, 120, 215),    // Blue
                Color.FromArgb(0, 150, 0),      // Green  
                Color.FromArgb(150, 0, 150),    // Purple
                Color.FromArgb(200, 100, 0),    // Orange
                Color.FromArgb(150, 0, 0),      // Red
                Color.FromArgb(0, 130, 130),    // Teal
                Color.FromArgb(100, 100, 0),    // Olive
                Color.FromArgb(120, 0, 120)     // Magenta
            };

            return colors[Math.Abs(hash) % colors.Length];
        }

        // Updated positioning method that handles both bubble and sender name label
        private void PositionControlsInWrapper(MessageBubble bubble, Panel wrapper, Label senderNameLabel)
        {
            bubble.PerformLayout();
            
            int currentY = 3; // Start position
            
            if (senderNameLabel != null)
            {
                // Position sender name label
                senderNameLabel.Location = new Point(10, currentY); // Always left-aligned for sender names
                currentY += senderNameLabel.Height + 2; // 2px spacing between name and bubble
            }
            
            // Position the message bubble
            bubble.Location = bubble.IsMine
                ? new Point(wrapper.Width - bubble.Width - 10, currentY) // Right-align for own messages
                : new Point(10, currentY); // Left-align for others' messages
            
            // Update wrapper height to accommodate both sender name and bubble
            wrapper.Height = currentY + bubble.Height + 3;
        }

        // Handle edit request from message bubble
        private async void OnBubbleEditRequested(object sender, MessageEditEventArgs e)
        {
            var editDialog = new MessageEditDialog(e.CurrentContent);
            var result = editDialog.ShowDialog();
            
            if (result == DialogResult.OK && !string.IsNullOrWhiteSpace(editDialog.EditedContent))
            {
                if (signalRClient != null && signalRClient.IsConnected())
                {
                    await signalRClient.EditMessageAsync(e.MessageId, editDialog.EditedContent);
                }
                else
                {
                    MessageBox.Show("Not connected to chat server", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // Handle delete request from message bubble
        private async void OnBubbleDeleteRequested(object sender, MessageDeleteEventArgs e)
        {
            if (signalRClient != null && signalRClient.IsConnected())
            {
                await signalRClient.DeleteMessageAsync(e.MessageId);
            }
            else
            {
                MessageBox.Show("Not connected to chat server", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Handle reaction added from message bubble
        private async void OnBubbleReactionAdded(object sender, ReactionEventArgs e)
        {
            if (signalRClient != null && signalRClient.IsConnected())
            {
                await signalRClient.AddReactionAsync(e.MessageId, e.Emoji);
            }
            else
            {
                MessageBox.Show("Not connected to chat server", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Handle reaction removed from message bubble
        private async void OnBubbleReactionRemoved(object sender, ReactionEventArgs e)
        {
            if (signalRClient != null && signalRClient.IsConnected())
            {
                await signalRClient.RemoveReactionAsync(e.MessageId, e.Emoji);
            }
            else
            {
                MessageBox.Show("Not connected to chat server", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Handle pin request from message bubble
        private async void OnBubblePinRequested(object sender, MessagePinEventArgs e)
        {
            if (signalRClient != null && signalRClient.IsConnected())
            {
                await signalRClient.PinMessageAsync(e.MessageId);
            }
            else
            {
                MessageBox.Show("Not connected to chat server", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Handle unpin request from message bubble
        private async void OnBubbleUnpinRequested(object sender, MessagePinEventArgs e)
        {
            if (signalRClient != null && signalRClient.IsConnected())
            {
                await signalRClient.UnpinMessageAsync(e.MessageId);
            }
            else
            {
                MessageBox.Show("Not connected to chat server", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Handle message edited event from SignalR
        private void OnMessageEdited(dynamic messageData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    int messageId = messageData.MessageId;
                    string newContent = messageData.Content;
                    bool isEdited = messageData.IsEdited;
                    DateTime? editedAt = messageData.EditedAt;

                    Console.WriteLine($"Processing message edit - ID: {messageId}, Content: {newContent}");
                    
                    // Find the message bubble and update it
                    UpdateMessageBubbleContent(messageId, newContent, isEdited, editedAt);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing message edit: {ex.Message}");
                }
            }));
        }

        // Handle message deleted event from SignalR
        private void OnMessageDeleted(dynamic messageData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    int messageId = messageData.MessageId;
                    string deletedContent = messageData.Content;
                    string messageType = messageData.MessageType;

                    Console.WriteLine($"Processing message delete - ID: {messageId}, Type: {messageType}");
                    
                    // Find the message bubble and update it
                    UpdateMessageBubbleContent(messageId, deletedContent, false, null, messageType);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing message delete: {ex.Message}");
                }
            }));
        }

        // Handle reaction added event from SignalR
        private void OnReactionAdded(dynamic reactionData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    int messageId = reactionData.MessageId;
                    string emoji = reactionData.Emoji;
                    string username = reactionData.Username;

                    Console.WriteLine($"Processing reaction added - Message ID: {messageId}, Emoji: {emoji}, User: {username}");
                    
                    // Find the message bubble and add the reaction
                    UpdateMessageBubbleReaction(messageId, emoji, username, true);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing reaction added: {ex.Message}");
                }
            }));
        }

        // Handle reaction removed event from SignalR
        private void OnReactionRemoved(dynamic reactionData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    int messageId = reactionData.MessageId;
                    string emoji = reactionData.Emoji;
                    string username = reactionData.Username;

                    Console.WriteLine($"Processing reaction removed - Message ID: {messageId}, Emoji: {emoji}, User: {username}");
                    
                    // Find the message bubble and remove the reaction
                    UpdateMessageBubbleReaction(messageId, emoji, username, false);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing reaction removed: {ex.Message}");
                }
            }));
        }

        // Handle message pinned event from SignalR
        private void OnMessagePinned(dynamic pinData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    int messageId = pinData.MessageId;
                    bool isPinned = pinData.IsPinned;
                    DateTime? pinnedAt = pinData.PinnedAt;
                    string pinnedBy = pinData.PinnedBy;

                    Console.WriteLine($"Processing message pinned - Message ID: {messageId}, PinnedBy: {pinnedBy}");
                    
                    // Find the message bubble and update pin status
                    UpdateMessageBubblePinStatus(messageId, isPinned, pinnedAt, pinnedBy);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing message pinned: {ex.Message}");
                }
            }));
        }

        // Handle message unpinned event from SignalR
        private void OnMessageUnpinned(dynamic unpinData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    int messageId = unpinData.MessageId;

                    Console.WriteLine($"Processing message unpinned - Message ID: {messageId}");
                    
                    // Find the message bubble and update pin status
                    UpdateMessageBubblePinStatus(messageId, false, null, null);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing message unpinned: {ex.Message}");
                }
            }));
        }

        // Helper method to update message bubble content
        private void UpdateMessageBubbleContent(int messageId, string newContent, bool isEdited, DateTime? editedAt, string messageType = null)
        {
            if (messagesFlowPanel == null) 
            {
                Console.WriteLine("UpdateMessageBubbleContent: messagesFlowPanel is null");
                return;
            }

            bool found = false;
            int wrapperCount = 0;
            
            foreach (Control wrapper in messagesFlowPanel.Controls)
            {
                wrapperCount++;
                if (wrapper.Tag != null && wrapper.Tag.Equals(messageId))
                {
                    Console.WriteLine($"Found wrapper for message ID {messageId} at index {wrapperCount}");
                    found = true;
                    
                    foreach (Control control in wrapper.Controls)
                    {
                        if (control is MessageBubble bubble)
                        {
                            Console.WriteLine($"Updating bubble - Old content: '{bubble.BubbleText}', New content: '{newContent}'");
                            
                            // For deleted messages, clear the edited state and image
                            if (messageType == "deleted")
                            {
                                bubble.IsEdited = false;
                                bubble.EditedAt = null;
                                bubble.BubbleImage = null; // Clear any image for deleted messages
                            }
                            else
                            {
                                bubble.IsEdited = isEdited;
                                bubble.EditedAt = editedAt;
                            }
                            
                            bubble.BubbleText = newContent;
                            
                            if (!string.IsNullOrEmpty(messageType))
                            {
                                bubble.MessageType = messageType;
                            }
                            
                            // Force layout update with proper sizing
                            bubble.InvalidateMeasure();
                            
                            // Recalculate wrapper size after bubble update
                            wrapper.PerformLayout();
                            
                            // Position bubble correctly within wrapper
                            bool isFromMe = bubble.IsMine;
                            bubble.Location = isFromMe
                                ? new Point(wrapper.Width - bubble.Width - 10, 3) // Reduced gap since we already have FlowLayoutPanel padding
                                : new Point(10, 3);                                // Reduced gap since we already have FlowLayoutPanel padding
                            
                            wrapper.Height = bubble.Height + 6;
                            
                            // Refresh the entire wrapper to ensure proper display
                            wrapper.Invalidate();
                            wrapper.Update();
                            
                            // Force refresh of the entire messages panel
                            messagesFlowPanel.Invalidate();
                            messagesFlowPanel.Update();
                            
                            Console.WriteLine($"Successfully updated bubble for message ID {messageId}");
                            break;
                        }
                    }
                    break;
                }
            }
            
            if (!found)
            {
                Console.WriteLine($"Could not find wrapper for message ID {messageId}. Total wrappers: {wrapperCount}");
                
                // Debug: list all wrapper tags
                foreach (Control wrapper in messagesFlowPanel.Controls)
                {
                    Console.WriteLine($"Wrapper tag: {wrapper.Tag}");
                }
            }
        }

        // Helper method to update message bubble status (read/delivered indicators)
        private void UpdateMessageBubbleStatus(int messageId, bool isDelivered, bool isRead)
        {
            if (messagesFlowPanel == null) 
            {
                Console.WriteLine("UpdateMessageBubbleStatus: messagesFlowPanel is null");
                return;
            }

            bool found = false;
            
            foreach (Control wrapper in messagesFlowPanel.Controls)
            {
                if (wrapper.Tag != null && wrapper.Tag.Equals(messageId))
                {
                    Console.WriteLine($"Found wrapper for message ID {messageId} to update status");
                    found = true;
                    
                    foreach (Control control in wrapper.Controls)
                    {
                        if (control is MessageBubble bubble)
                        {
                            Console.WriteLine($"Updating bubble status - ID: {messageId}, Old IsDelivered: {bubble.IsDelivered}, Old IsRead: {bubble.IsRead}, New IsDelivered: {isDelivered}, New IsRead: {isRead}");
                            
                            // Update the status properties
                            bubble.IsDelivered = isDelivered;
                            bubble.IsRead = isRead;
                            
                            // Force refresh to show the updated status indicators
                            bubble.Invalidate();
                            
                            Console.WriteLine($"Successfully updated status for message ID {messageId}");
                            break;
                        }
                    }
                    break;
                }
            }
            
            if (!found)
            {
                Console.WriteLine($"Could not find message bubble for ID {messageId} to update status");
            }
        }

        // Helper method to update message bubble reactions
        private void UpdateMessageBubbleReaction(int messageId, string emoji, string username, bool isAdded)
        {
            if (messagesFlowPanel == null) 
            {
                Console.WriteLine("UpdateMessageBubbleReaction: messagesFlowPanel is null");
                return;
            }

            bool found = false;
            
            foreach (Control wrapper in messagesFlowPanel.Controls)
            {
                if (wrapper.Tag != null && wrapper.Tag.Equals(messageId))
                {
                    Console.WriteLine($"Found wrapper for message ID {messageId} to update reaction");
                    found = true;
                    
                    foreach (Control control in wrapper.Controls)
                    {
                        if (control is MessageBubble bubble)
                        {
                            if (isAdded)
                            {
                                bubble.AddReaction(emoji, username);
                                Console.WriteLine($"Added reaction {emoji} by {username} to message {messageId}");
                            }
                            else
                            {
                                bubble.RemoveReaction(emoji, username);
                                Console.WriteLine($"Removed reaction {emoji} by {username} from message {messageId}");
                            }
                            
                            // Update wrapper height in case reactions changed the bubble size
                            PositionBubbleInWrapper(bubble, wrapper as Panel);
                            
                            Console.WriteLine($"Successfully updated reaction for message ID {messageId}");
                            break;
                        }
                    }
                    break;
                }
            }
            
            if (!found)
            {
                Console.WriteLine($"Could not find message bubble for ID {messageId} to update reaction");
            }
        }

        // Helper method to update message bubble pin status
        private void UpdateMessageBubblePinStatus(int messageId, bool isPinned, DateTime? pinnedAt, string pinnedBy)
        {
            if (messagesFlowPanel == null) 
            {
                Console.WriteLine("UpdateMessageBubblePinStatus: messagesFlowPanel is null");
                return;
            }

            bool found = false;
            
            foreach (Control wrapper in messagesFlowPanel.Controls)
            {
                if (wrapper.Tag != null && wrapper.Tag.Equals(messageId))
                {
                    Console.WriteLine($"Found wrapper for message ID {messageId} to update pin status");
                    found = true;
                    
                    foreach (Control control in wrapper.Controls)
                    {
                        if (control is MessageBubble bubble)
                        {
                            bubble.IsPinned = isPinned;
                            bubble.PinnedAt = pinnedAt;
                            bubble.PinnedBy = pinnedBy;
                            
                            Console.WriteLine($"Updated pin status for message ID {messageId} - Pinned: {isPinned}");
                            break;
                        }
                    }
                    break;
                }
            }
            
            if (!found)
            {
                Console.WriteLine($"Could not find message bubble for ID {messageId} to update pin status");
            }
        }

        // SignalR Event Handlers
        private void OnUserStatusChanged(string username, bool isOnline)
        {
            this.Invoke(new Action(() =>
            {
                // NEW: update tile status
                if (userTiles.TryGetValue(username, out var tileControl))
                {
                    tileControl.IsOnline = isOnline;
                }

                // Maintain previous behaviour for chat header
                if (string.Equals(username, selectedContact, StringComparison.OrdinalIgnoreCase))
                {
                    labelChatStatus.Text = isOnline ? "Active now" : "Last seen just now";
                    labelChatStatus.ForeColor = isOnline ? Color.Green : Color.Gray;
                }
            }));
        }

        private void OnOnlineUsersUpdated(List<string> onlineUsers)
        {
            this.Invoke(new Action(() =>
            {
                Console.WriteLine($"Online users updated for {currentUser.Username}: {string.Join(", ", onlineUsers)}");
                // This event is kept for compatibility but the main UI update is done in OnAllUsersUpdated
            }));
        }

        private void OnAllUsersUpdated(List<dynamic> allUsers)
        {
            this.Invoke(new Action(() =>
            {
                Console.WriteLine($"All users updated for {currentUser.Username}: {allUsers.Count} users");

                // Store all users for group management
                this.allUsers.Clear();
                foreach (var user in allUsers)
                {
                    this.allUsers.Add(new UserInfo
                    {
                        Username = user.Username,
                        Email = user.Email,
                        IsOnline = user.IsOnline,
                        LastLogin = user.LastLogin
                    });
                }

                // NEW: rebuild tile list
                flowLayoutContacts.SuspendLayout();
                flowLayoutContacts.Controls.Clear();
                contacts.Clear();
                userTiles.Clear();

                foreach (var user in allUsers)
                {
                    string username = user.Username;
                    bool isOnline = user.IsOnline;
                    DateTime? lastLogin = user.LastLogin;

                    if (username == currentUser.Username) continue; // skip myself

                    contacts.Add(username);

                    var tile = new UserComponent
                    {
                        Username = username,
                        LastMessage = "No messages yet", // default placeholder
                        IsOnline = isOnline
                    };
                    tile.UserClicked += (s, e) => SelectContact(username);
                    userTiles[username] = tile;
                    flowLayoutContacts.Controls.Add(tile);

                    // Update chat status if this is the selected contact
                    if (string.Equals(username, selectedContact, StringComparison.OrdinalIgnoreCase))
                    {
                        labelChatStatus.Text = isOnline ? "Active now" : (lastLogin.HasValue ? $"Last seen {GetTimeAgo(lastLogin.Value)}" : "Offline");
                        labelChatStatus.ForeColor = isOnline ? Color.Green : Color.Gray;
                    }

                    // if this user is currently selected, mark selected
                    if (string.Equals(username, selectedContact, StringComparison.OrdinalIgnoreCase))
                    {
                        tile.IsSelected = true;
                    }
                }
                flowLayoutContacts.ResumeLayout();

                // Request last message for each contact
                foreach (string user in contacts)
                {
                    _ = signalRClient.RequestLastMessageAsync(user);
                }
            }));
        }

        private void OnMessageReceived(dynamic messageData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    string from = messageData.From;
                    string to = messageData.To;
                    string message = messageData.Message;
                    DateTime timestamp = messageData.Timestamp;
                    bool isDelivered = messageData.IsDelivered ?? false;
                    bool isRead = messageData.IsRead ?? false;
                    string messageType = messageData.MessageType ?? "private";
                    
                    Console.WriteLine($"Message received - From: {from}, To: {to}, Content: {message}, Type: {messageType}, Current user: {currentUser.Username}");
                    
                    // Handle group messages
                    if (messageType == "group")
                    {
                        int groupId = messageData.GroupId;
                        int messageId = messageData.MessageId ?? 0;

                        // Update group tile last message
                        if (groupTiles.TryGetValue(groupId, out var groupTile))
                        {
                            string preview = $"{from}: {(message.Length > 30 ? message.Substring(0, 30) + "..." : message)}";
                            groupTile.UpdateLastMessage(preview, timestamp);
                        }

                        // If this group is currently selected, display the message
                        if (selectedGroup?.GroupId == groupId)
                        {
                            bool isFromMe = from == currentUser.Username;
                            AddMessageBubble(from, message, timestamp, isFromMe, isDelivered, isRead, messageId, messageType);
                        }
                        else if (from != currentUser.Username)
                        {
                            // Show notification for group messages when not in the group
                            var groupInfo = userGroups.FirstOrDefault(g => g.GroupId == groupId);
                            if (groupInfo != null)
                            {
                                ShowNotification($"New message in {groupInfo.Name}", $"{from}: {message}");
                            }
                        }
                        return; // Exit early for group messages
                    }
                    
                    // Handle private messages (existing logic)
                    bool shouldDisplay = false;
                    
                    // Only process private messages if we're NOT currently in a group chat
                    if (selectedGroup == null && !string.IsNullOrEmpty(selectedContact))
                    {
                        // Case 1: I sent a message to the selected contact
                        if (from == currentUser.Username && to == selectedContact)
                        {
                            shouldDisplay = true;
                        }
                        // Case 2: The selected contact sent a message to me
                        else if (from == selectedContact && to == currentUser.Username)
                        {
                            shouldDisplay = true;
                            // Mark as delivered & read immediately if the chat is active
                            if (signalRClient != null && signalRClient.IsConnected())
                            {
                                try
                                {
                                    int messageId = messageData.MessageId;
                                    // Delivered
                                    _ = signalRClient.MarkMessageAsDelivered(messageId);
                                    // Read (seen)
                                    _ = signalRClient.MarkMessageAsRead(messageId);
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error marking message status: {ex.Message}");
                                }
                            }
                        }
                    }
                    
                    if (shouldDisplay)
                    {
                        int msgId = messageData.MessageId ?? 0;
                        AppendStyledMessage(from, message, timestamp, from == currentUser.Username, isDelivered, isRead, true, msgId, messageType);
                        Console.WriteLine($"Message displayed in chat window - ID: {msgId}, Type: {messageType}");
                    }
                    else
                    {
                        Console.WriteLine($"Message not displayed - not for current chat");
                    }
                    
                    // Show notification if message is from someone else to me
                    if (from != currentUser.Username && to == currentUser.Username)
                    {
                        ShowNotification($"New message from {from}", message);
                    }

                    // After determining we should display or regardless, update preview
                    if (from == currentUser.Username)
                    {
                        UpdateLastMessagePreview(to, message, true);
                    }
                    else if (to == currentUser.Username)
                    {
                        UpdateLastMessagePreview(from, message, false);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing received message: {ex.Message}");
                    MessageBox.Show($"Error processing message: {ex.Message}", "Message Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }));
        }

        private void OnChatHistoryReceived(List<ChatMessage> messages)
        {
            this.Invoke(new Action(() =>
            {
                // Sort messages by timestamp to ensure correct order
                var orderedMessages = messages.OrderBy(m => m.SentAt).ToList();

                messagesFlowPanel.Controls.Clear();
                messagesFlowPanel.SuspendLayout();
                Panel lastWrapper = null;
                foreach (var message in orderedMessages)
                {
                    bool isFromMe = message.SenderUsername == currentUser.Username;
                    if (message.MessageType == "file" && message.Content.StartsWith("file:"))
                    {
                        var parts = message.Content.Substring(5).Split('|');
                        if (parts.Length == 2)
                        {
                            var fileName = parts[0];
                            var fileUrl = parts[1];
                            if (IsImage(fileName))
                            {
                                    AddImageBubble(message.SenderUsername, fileUrl, message.SentAt, isFromMe, message.IsDelivered, message.IsRead, message.Id, message.MessageType);
                            }
                            else
                            {
                                    AddFileBubble(message.SenderUsername, fileName, fileUrl, message.SentAt, isFromMe, message.Id, message.IsDelivered, message.IsRead, message.MessageType);
                            }
                        }
                    }
                    else
                    {
                        AddMessageBubble(message.SenderUsername, message.Content, message.SentAt, isFromMe, message.IsDelivered, message.IsRead, message.Id, message.MessageType, message.IsEdited, message.EditedAt, message.IsPinned, message.PinnedAt, message.PinnedBy);
                    }

                    // Keep reference to the last added wrapper to scroll into view later
                    if (messagesFlowPanel.Controls.Count > 0)
                    {
                        lastWrapper = (Panel)messagesFlowPanel.Controls[messagesFlowPanel.Controls.Count - 1];
                        
                        // Set reactions on the message bubble if any exist
                        if (message.Reactions != null && message.Reactions.Count > 0)
                        {
                            foreach (Control control in lastWrapper.Controls)
                            {
                                if (control is MessageBubble bubble)
                                {
                                    bubble.Reactions = message.Reactions;
                                    break;
                                }
                            }
                        }
                    }
                }
                messagesFlowPanel.ResumeLayout();

                // Ensure latest message is visible
                if (lastWrapper != null)
                {
                    messagesFlowPanel.ScrollControlIntoView(lastWrapper);
                }
            }));
        }

        private void OnErrorOccurred(string errorMessage)
        {
            this.Invoke(new Action(() =>
            {
                MessageBox.Show(errorMessage, "Chat Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }));
        }

        private void OnMessageStatusUpdated(int messageId, DateTime timestamp, bool isDelivered, bool isRead)
        {
            this.Invoke(new Action(() =>
            {
                Console.WriteLine($"Message status updated - ID: {messageId}, Delivered: {isDelivered}, Read: {isRead}");
                UpdateMessageBubbleStatus(messageId, isDelivered, isRead);
            }));
        }

        private void OnTypingStatusUpdated(string username, bool isTyping)
        {
            this.Invoke(new Action(() =>
            {
                if (string.Equals(username, selectedContact, StringComparison.OrdinalIgnoreCase))
                {
                    if (isTyping)
                    {
                        previousChatStatus = labelChatStatus.Text;
                        labelChatStatus.Text = "typing...";
                    }
                    else
                    {
                        labelChatStatus.Text = previousChatStatus;
                    }
                }

                if (userTiles.TryGetValue(username, out var tile) && !string.Equals(username, selectedContact, StringComparison.OrdinalIgnoreCase))
                {
                    if (isTyping)
                    {
                        // backup current preview if not already typing
                        if (!tile.LastMessage.StartsWith("typing"))
                        {
                            lastMessageCache[username] = tile.LastMessage;
                        }
                        tile.LastMessage = "typing...";
                    }
                    else
                    {
                        // restore preview
                        if (lastMessageCache.TryGetValue(username, out var cached))
                        {
                            tile.LastMessage = cached;
                        }
                    }
                }
            }));
        }

        private void TypingResetTimer_Tick(object sender, EventArgs e)
        {
            typingResetTimer.Stop();

            if (isCurrentlyTyping && signalRClient != null && signalRClient.IsConnected() && !string.IsNullOrEmpty(selectedContact))
            {
                isCurrentlyTyping = false;
                _ = signalRClient.SendTypingIndicatorAsync(selectedContact, false);
            }
        }

        private void textBoxMessage_TextChanged(object sender, EventArgs e)
        {
            if (signalRClient == null || !signalRClient.IsConnected() || string.IsNullOrEmpty(selectedContact)) return;

            if (!isCurrentlyTyping && textBoxMessage.TextLength > 0)
            {
                isCurrentlyTyping = true;
                _ = signalRClient.SendTypingIndicatorAsync(selectedContact, true);
            }

            // Reset timer on every change
            typingResetTimer.Stop();

            if (textBoxMessage.TextLength == 0)
            {
                // User erased message, stop typing
                if (isCurrentlyTyping)
                {
                    isCurrentlyTyping = false;
                    _ = signalRClient.SendTypingIndicatorAsync(selectedContact, false);
                }
            }
            else
            {
                typingResetTimer.Start();
            }
        }

        private void ShowNotification(string title, string message)
        {
            try
            {
                string notificationSource = "";
                bool isGroupNotification = false;
                
                // Handle different notification formats
                if (title.StartsWith("New message from "))
                {
                    // Private message format: "New message from {username}"
                    notificationSource = title.Replace("New message from ", "");
                    isGroupNotification = false;
                }
                else if (title.StartsWith("New message in "))
                {
                    // Group message format: "New message in {groupName}"
                    notificationSource = title.Replace("New message in ", "");
                    isGroupNotification = true;
                }
                else if (title.StartsWith("New file in "))
                {
                    // Group file format: "New file in {groupName}"
                    notificationSource = title.Replace("New file in ", "");
                    isGroupNotification = true;
                }
                else
                {
                    // Fallback - use the title as-is
                    notificationSource = title;
                    isGroupNotification = false;
                }
                
                Console.WriteLine($"Showing notification - Title: '{title}', Source: '{notificationSource}', Message: '{message}', IsGroup: {isGroupNotification}");
                
                // Create and show the notification form
                var notification = new Notification(notificationSource, message, this, isGroupNotification);
                notification.Show();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error showing notification: {ex.Message}");
                
                // Fallback to simple taskbar notification
                if (this.WindowState == FormWindowState.Minimized)
                {
                    this.ShowInTaskbar = true;
                }
            }
        }
        
        // Public method to select a contact from notification
        public void SelectContactFromNotification(string username)
        {
            try
            {
                // Find the contact in the list
                for (int i = 0; i < contacts.Count; i++)
                {
                    if (contacts[i].Equals(username, StringComparison.OrdinalIgnoreCase))
                    {
                        // Update the listbox selection
                        listBoxContacts.SelectedIndex = i;
                        
                        // Trigger the selection changed event manually if needed
                        listBoxContacts_SelectedIndexChanged(listBoxContacts, EventArgs.Empty);
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error selecting contact from notification: {ex.Message}");
            }
        }

        // Public method to select a group from notification
        public void SelectGroupFromNotification(string groupName)
        {
            try
            {
                // Switch to groups tab first
                var groupsTab = panelSidebar.Controls.Find("buttonGroupsTab", true).FirstOrDefault() as Button;
                if (groupsTab != null)
                {
                    TabButton_Click(groupsTab, EventArgs.Empty);
                }

                // Find the group by name and select it
                var group = userGroups.FirstOrDefault(g => g.Name.Equals(groupName, StringComparison.OrdinalIgnoreCase));
                if (group != null)
                {
                    SelectGroup(group);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error selecting group from notification: {ex.Message}");
            }
        }

        private void AppendStyledMessage(string sender, string message, DateTime timestamp, bool isFromMe, bool isDelivered = false, bool isRead = false, bool scroll = true, int messageId = 0, string messageType = "private", bool isEdited = false, DateTime? editedAt = null)
        {
            AddMessageBubble(sender, message, timestamp, isFromMe, isDelivered, isRead, messageId, messageType, isEdited, editedAt);
        }

        // Event Handlers
        private async void listBoxContacts_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBoxContacts.SelectedIndex >= 0)
            {
                selectedContact = contacts[listBoxContacts.SelectedIndex];
                selectedGroup = null; // Clear group selection when selecting a contact
                labelChatName.Text = selectedContact;
                
                // Get the selected item text to parse the status
                string selectedItem = listBoxContacts.SelectedItem.ToString();
                if (selectedItem.Contains("🟢"))
                {
                    labelChatStatus.Text = "Active now";
                    labelChatStatus.ForeColor = Color.Green;
                }
                else
                {
                    // Extract the "Last seen" part from the status
                    int lastSeenIndex = selectedItem.IndexOf("Last seen");
                    if (lastSeenIndex >= 0)
                    {
                        string lastSeen = selectedItem.Substring(lastSeenIndex);
                        labelChatStatus.Text = lastSeen;
                    }
                    else
                    {
                        labelChatStatus.Text = "Offline";
                    }
                    labelChatStatus.ForeColor = Color.White;
                }
                
                // Clear messages and show modern loading message
                messagesFlowPanel.Controls.Clear();
                
                // Add loading message bubble
                var loadingBubble = new MessageBubble
                {
                    BubbleText = $"💬 Chat with {selectedContact}\n\nLoading chat history...",
                    IsMine = false,
                    Timestamp = DateTime.Now,
                    MessageType = "system",
                    ForeColor = Color.FromArgb(120, 120, 120),
                    MaximumSize = new Size((messagesFlowPanel.ClientSize.Width - 30) * 3 / 4, 0)
                };
                
                var loadingWrapper = CreateMessageWrapper(0); // Use 0 for system messages
                loadingWrapper.Controls.Add(loadingBubble);
                PositionBubbleInWrapper(loadingBubble, loadingWrapper);
                messagesFlowPanel.Controls.Add(loadingWrapper);
                
                // Enable message input
                textBoxMessage.Enabled = true;
                buttonSend.Enabled = true;

                // Load chat history via SignalR
                if (signalRClient != null && signalRClient.IsConnected())
                {
                    await signalRClient.GetChatHistoryAsync(selectedContact);
                    // Mark all messages in this conversation as read
                    await signalRClient.MarkConversationAsRead(selectedContact);
                }
            }
        }

        private async void buttonSend_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBoxMessage.Text) || textBoxMessage.Text == "Type a message...")
                return;

                string message = textBoxMessage.Text;
            bool sent = false;
                
                // Clear input immediately for better UX
                textBoxMessage.Text = "";
                SetPlaceholder(textBoxMessage, "Type a message...");
                
                // Send message via SignalR Hub
                if (signalRClient != null && signalRClient.IsConnected())
                {
                if (selectedGroup != null)
                {
                    // Send group message
                    sent = await signalRClient.SendGroupMessageAsync(selectedGroup.GroupId, message);
                    
                    // Update group tile last message preview
                    if (groupTiles.TryGetValue(selectedGroup.GroupId, out var groupTile))
                    {
                        string preview = $"You: {(message.Length > 30 ? message.Substring(0, 30) + "..." : message)}";
                        groupTile.UpdateLastMessage(preview, DateTime.Now);
                    }
                }
                else if (!string.IsNullOrEmpty(selectedContact))
                {
                    // Send private message
                    sent = await signalRClient.SendPrivateMessageAsync(selectedContact, message);
                    
                    // Update contact tile last message preview
                    UpdateLastMessagePreview(selectedContact, message, true);
                }
                else
                {
                    MessageBox.Show("Please select a contact or group to send a message.", "No Selection", 
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                    
                    // Stop typing indicator immediately
                if (isCurrentlyTyping && !string.IsNullOrEmpty(selectedContact))
                    {
                        isCurrentlyTyping = false;
                        typingResetTimer.Stop();
                        _ = signalRClient.SendTypingIndicatorAsync(selectedContact, false);
                    }

                    if (!sent)
                    {
                        // If failed to send, show error message bubble
                        var errorBubble = new MessageBubble
                        {
                            BubbleText = $"❌ Failed to send: {message}",
                            IsMine = true,
                            Timestamp = DateTime.Now,
                            MessageType = "error",
                            ForeColor = Color.Red,
                            MaximumSize = new Size((messagesFlowPanel.ClientSize.Width - 30) * 3 / 4, 0)
                        };
                        
                        var wrapper = CreateMessageWrapper(0); // Use 0 for error messages
                        wrapper.Controls.Add(errorBubble);
                        PositionBubbleInWrapper(errorBubble, wrapper);
                        
                        messagesFlowPanel.Controls.Add(wrapper);
                        messagesFlowPanel.ScrollControlIntoView(wrapper);
                    }
                }
                else
                {
                    // Stop typing indicator even if not connected
                if (isCurrentlyTyping && !string.IsNullOrEmpty(selectedContact))
                    {
                        isCurrentlyTyping = false;
                        typingResetTimer.Stop();
                        _ = signalRClient.SendTypingIndicatorAsync(selectedContact, false);
                    }

                    // Show not connected error message bubble
                    var errorBubble = new MessageBubble
                    {
                        BubbleText = $"❌ Not connected: {message}",
                        IsMine = true,
                        Timestamp = DateTime.Now,
                        MessageType = "error",
                        ForeColor = Color.Red,
                        MaximumSize = new Size((messagesFlowPanel.ClientSize.Width - 30) * 3 / 4, 0)
                    };
                    
                    var wrapper = CreateMessageWrapper(0); // Use 0 for error messages
                    wrapper.Controls.Add(errorBubble);
                    PositionBubbleInWrapper(errorBubble, wrapper);
                    
                    messagesFlowPanel.Controls.Add(wrapper);
                    messagesFlowPanel.ScrollControlIntoView(wrapper);
            }
        }

        private void textBoxMessage_KeyPress(object sender, KeyPressEventArgs e)
        {
            // If placeholder is showing, remove it on first real character (not Enter)
            if (textBoxMessage.ForeColor == Color.FromArgb(150, 150, 150) && e.KeyChar != (char)Keys.Enter && !char.IsControl(e.KeyChar))
            {
                textBoxMessage.Text = "";
                textBoxMessage.ForeColor = Color.FromArgb(70, 70, 70);
            }

            if (e.KeyChar == (char)Keys.Enter)
            {
                buttonSend_Click(sender, e);
                e.Handled = true;
            }
        }

        private void textBoxMessage_Enter(object sender, EventArgs e)
        {
            RemovePlaceholder(textBoxMessage, "Type a message...");
        }

        private void textBoxMessage_Leave(object sender, EventArgs e)
        {
            RestorePlaceholder(textBoxMessage, "Type a message...");
            // Also send stop typing if needed when leaving the box
            if (isCurrentlyTyping && signalRClient != null && signalRClient.IsConnected() && !string.IsNullOrEmpty(selectedContact))
            {
                isCurrentlyTyping = false;
                _ = signalRClient.SendTypingIndicatorAsync(selectedContact, false);
            }
        }

        private void textBoxSearch_Enter(object sender, EventArgs e)
        {
            RemovePlaceholder(textBoxSearch, "Search chats...");
        }

        private void textBoxSearch_Leave(object sender, EventArgs e)
        {
            RestorePlaceholder(textBoxSearch, "Search chats...");
        }

        private void textBoxSearch_TextChanged(object sender, EventArgs e)
        {
            string searchText = textBoxSearch.Text.Trim();
            
            // Remove placeholder behavior and implement proper search
            if (searchText == "Search chats..." || string.IsNullOrWhiteSpace(searchText))
            {
                // Reset to show all contacts
                FilterContacts("");
                return;
            }

            // Filter contacts based on search text
            FilterContacts(searchText);
        }

        private void FilterContacts(string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
            {
                // Show all contacts
                foreach (var tile in userTiles.Values)
                {
                    tile.Visible = true;
                }
                return;
            }

            // Filter contacts by username
            foreach (var kvp in userTiles)
            {
                bool matchesSearch = kvp.Key.ToLower().Contains(searchText.ToLower());
                kvp.Value.Visible = matchesSearch;
            }
        }

        private async void OpenAdvancedSearch()
        {
            try
            {
                var searchForm = new SearchForm();
                
                // Populate with available users
                var allUsers = userTiles.Keys.ToList();
                searchForm.PopulateUsers(allUsers);

                var result = searchForm.ShowDialog();
                
                while (result == DialogResult.OK || result == DialogResult.Retry)
                {
                    if (result == DialogResult.OK)
                    {
                        // Perform search
                        await PerformSearch(searchForm.SearchKeyword, searchForm.SearchUser, 
                                          searchForm.StartDate, searchForm.EndDate);
                    }

                    if (result == DialogResult.Retry)
                    {
                        // User clicked "New Search" in results, show search form again
                        result = searchForm.ShowDialog();
                    }
                    else
                    {
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening search: {ex.Message}", "Search Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task PerformSearch(string keyword, string user, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                var apiClient = ApiClientProvider.Instance;
                var searchResponse = await apiClient.SearchMessagesAsync(keyword, user, startDate, endDate);

                if (searchResponse.Success)
                {
                    var resultsForm = new SearchResultsForm();
                    
                    // Build search criteria description
                    var criteria = new List<string>();
                    if (!string.IsNullOrEmpty(keyword)) criteria.Add($"keyword: '{keyword}'");
                    if (!string.IsNullOrEmpty(user)) criteria.Add($"user: '{user}'");
                    if (startDate.HasValue) criteria.Add($"from: {startDate.Value:MMM dd, yyyy}");
                    if (endDate.HasValue) criteria.Add($"to: {endDate.Value:MMM dd, yyyy}");
                    
                    string searchCriteria = criteria.Count > 0 ? string.Join(", ", criteria) : "all messages";

                    resultsForm.DisplayResults(searchResponse.Results, searchCriteria);
                    
                    // Handle user selection from search results
                    resultsForm.UserSelected += (sender, selectedUser) =>
                    {
                        SelectContact(selectedUser);
                    };

                    var resultsDialogResult = resultsForm.ShowDialog();
                    
                    // If user clicked "New Search", show search form again
                    if (resultsDialogResult == DialogResult.Retry)
                    {
                        OpenAdvancedSearch();
                    }
                }
                else
                {
                    MessageBox.Show($"Search failed: {searchResponse.Message}", "Search Error", 
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error performing search: {ex.Message}", "Search Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void buttonNewChat_Click(object sender, EventArgs e)
        {
            OpenAdvancedSearch();
        }

        private async void buttonAttach_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(selectedContact) && selectedGroup == null)
            {
                MessageBox.Show("Please select a contact or group before sending a file.", "No Chat Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "Image Files (*.jpg; *.jpeg; *.png; *.gif)|*.jpg;*.jpeg;*.png;*.gif|" +
                                      "PDF Files (*.pdf)|*.pdf|" +
                                      "Word Documents (*.doc; *.docx)|*.doc;*.docx|" +
                                      "Excel Spreadsheets (*.xls; *.xlsx)|*.xls;*.xlsx|" +
                                      "PowerPoint Presentations (*.ppt; *.pptx)|*.ppt;*.pptx|" +
                                      "All Files (*.*)|*.*";
                openFileDialog.FilterIndex = 1;
                openFileDialog.RestoreDirectory = true;

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    var filePath = openFileDialog.FileName;
                    var fileName = Path.GetFileName(filePath);
                    var fileContent = File.ReadAllBytes(filePath);

                    try
                    {
                        var apiClient = ApiClientProvider.Instance;
                        var uploadResponse = await apiClient.UploadFileAsync(fileName, fileContent);

                        if (uploadResponse.Success)
                        {
                            var fileUrl = uploadResponse.Data.fileUrl;
                            // Now send the file message via SignalR
                            if (signalRClient != null && signalRClient.IsConnected())
                            {
                                if (selectedGroup != null)
                                {
                                    // Send file to group - we need to add this method to SignalRClient
                                    await signalRClient.SendGroupFileMessageAsync(selectedGroup.GroupId, fileName, fileUrl);
                                }
                                else if (!string.IsNullOrEmpty(selectedContact))
                                {
                                    // Send file to private contact
                                await signalRClient.SendFileMessageAsync(selectedContact, fileName, fileUrl);
                                }
                            }
                        }
                        else
                        {
                            MessageBox.Show($"File upload failed: {uploadResponse.Message}", "Upload Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"An error occurred while uploading the file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void buttonChatMenu_Click(object sender, EventArgs e)
        {
            ShowChatMenu();
        }

        private void ShowChatMenu()
        {
            var contextMenu = new ContextMenuStrip();
            contextMenu.Font = new Font("Segoe UI", 9F);

            if (selectedGroup != null)
            {
                // Group chat menu
                bool isAdmin = selectedGroup.IsAdmin;

                if (isAdmin)
                {
                    // Group admin menu
                    var manageGroupItem = new ToolStripMenuItem("🛠️ Manage Group");
                    manageGroupItem.Click += ManageGroup_Click;
                    contextMenu.Items.Add(manageGroupItem);
                    
                    contextMenu.Items.Add(new ToolStripSeparator());
                }

                // Common group menu items
                var viewPinnedItem = new ToolStripMenuItem("📌 View Pinned Messages");
                viewPinnedItem.Click += ViewPinnedMessages_Click;
                contextMenu.Items.Add(viewPinnedItem);

                var exportChatItem = new ToolStripMenuItem("📤 Export Chat");
                exportChatItem.Click += ExportChat_Click;
                contextMenu.Items.Add(exportChatItem);

                contextMenu.Items.Add(new ToolStripSeparator());

                var leaveGroupItem = new ToolStripMenuItem("🚪 Leave Group");
                leaveGroupItem.Click += LeaveGroup_Click;
                leaveGroupItem.ForeColor = Color.FromArgb(200, 50, 50); // Red color for leave action
                contextMenu.Items.Add(leaveGroupItem);
            }
            else if (!string.IsNullOrEmpty(selectedContact))
            {
                // Private chat menu
                var viewPinnedItem = new ToolStripMenuItem("📌 View Pinned Messages");
                viewPinnedItem.Click += ViewPinnedMessages_Click;
                contextMenu.Items.Add(viewPinnedItem);

                var exportChatItem = new ToolStripMenuItem("📤 Export Chat");
                exportChatItem.Click += ExportChat_Click;
                contextMenu.Items.Add(exportChatItem);
            }

            if (contextMenu.Items.Count > 0)
            {
                // Position the menu below the button
                var buttonLocation = buttonChatMenu.PointToScreen(Point.Empty);
                contextMenu.Show(buttonLocation.X, buttonLocation.Y + buttonChatMenu.Height);
            }
        }

        private void ManageGroup_Click(object sender, EventArgs e)
        {
            try
            {
                if (selectedGroup == null) return;

                // Open group management form in edit mode
                using (var groupForm = new GroupManagementForm(currentUser.Username, signalRClient, allUsers, selectedGroup))
                {
                    if (groupForm.ShowDialog() == DialogResult.OK)
                    {
                        Console.WriteLine("Group management completed successfully");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening group management: {ex.Message}", "Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void ViewPinnedMessages_Click(object sender, EventArgs e)
        {
            try
            {
                if (selectedGroup != null)
                {
                    // Request group pinned messages
                    await signalRClient.GetGroupPinnedMessagesAsync(selectedGroup.GroupId);
                }
                else if (!string.IsNullOrEmpty(selectedContact))
                {
                    // Request private chat pinned messages
                    await signalRClient.GetPinnedMessagesAsync(selectedContact);
                }
                else
                {
                    MessageBox.Show("Please select a chat to view pinned messages.", 
                                  "No Chat Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error viewing pinned messages: {ex.Message}", "Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportChat_Click(object sender, EventArgs e)
        {
            try
            {
                using (var saveFileDialog = new SaveFileDialog())
                {
                    string chatName = selectedGroup?.Name ?? selectedContact ?? "Chat";
                    saveFileDialog.FileName = $"{chatName}_Export_{DateTime.Now:yyyy-MM-dd}";
                    saveFileDialog.Filter = "Text Files (*.txt)|*.txt|HTML Files (*.html)|*.html|JSON Files (*.json)|*.json";
                    saveFileDialog.FilterIndex = 1;

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        ExportChatToFile(saveFileDialog.FileName, saveFileDialog.FilterIndex);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting chat: {ex.Message}", "Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void LeaveGroup_Click(object sender, EventArgs e)
        {
            try
            {
                if (selectedGroup == null) return;

                var result = MessageBox.Show($"Are you sure you want to leave '{selectedGroup.Name}'?\n\nYou will no longer receive messages from this group.", 
                                           "Leave Group", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    if (signalRClient != null && signalRClient.IsConnected())
                    {
                        bool success = await signalRClient.LeaveGroupAsync(selectedGroup.GroupId);
                        if (success)
                        {
                            // Return to welcome screen after leaving
                            selectedGroup = null;
                            ReturnToWelcomeScreen();
                        }
                    }
                    else
                    {
                        MessageBox.Show("Not connected to server. Please try again.", "Connection Error", 
                                      MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error leaving group: {ex.Message}", "Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportChatToFile(string filePath, int formatIndex)
        {
            try
            {
                var messages = new List<string>();
                string chatTitle = selectedGroup?.Name ?? selectedContact ?? "Chat Export";

                // Collect messages from the UI
                foreach (Control wrapper in messagesFlowPanel.Controls)
                {
                    foreach (Control control in wrapper.Controls)
                    {
                        if (control is MessageBubble bubble)
                        {
                            string sender = bubble.SenderUsername;
                            string content = bubble.BubbleText;
                            DateTime timestamp = bubble.Timestamp;
                            
                            // Skip system messages
                            if (bubble.MessageType == "system" || bubble.MessageType == "error") continue;

                            string messageEntry = "";
                            switch (formatIndex)
                            {
                                case 1: // Text format
                                    messageEntry = $"[{timestamp:yyyy-MM-dd HH:mm:ss}] {sender}: {content}";
                                    break;
                                case 2: // HTML format
                                    messageEntry = $"<div class='message'><span class='timestamp'>{timestamp:yyyy-MM-dd HH:mm:ss}</span> <strong>{sender}:</strong> {content}</div>";
                                    break;
                                case 3: // JSON format
                                    messageEntry = $"{{\"timestamp\":\"{timestamp:yyyy-MM-dd HH:mm:ss}\",\"sender\":\"{sender}\",\"content\":\"{content.Replace("\"", "\\\"")}\"}}";
                                    break;
                            }
                            messages.Add(messageEntry);
                        }
                    }
                }

                // Write to file based on format
                string fileContent = "";
                switch (formatIndex)
                {
                    case 1: // Text format
                        fileContent = $"Chat Export: {chatTitle}\nExported on: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n" +
                                    $"Total Messages: {messages.Count}\n\n" +
                                    string.Join("\n", messages);
                        break;
                    case 2: // HTML format
                        fileContent = $@"<!DOCTYPE html>
<html><head><title>Chat Export: {chatTitle}</title>
<style>body{{font-family:Arial,sans-serif;margin:20px;}}
.header{{border-bottom:1px solid #ccc;padding-bottom:10px;margin-bottom:20px;}}
.message{{margin:5px 0;padding:5px;border-left:3px solid #007acc;}}
.timestamp{{color:#666;font-size:0.9em;}}</style>
</head><body>
<div class='header'><h1>Chat Export: {chatTitle}</h1>
<p>Exported on: {DateTime.Now:yyyy-MM-dd HH:mm:ss} | Total Messages: {messages.Count}</p></div>
{string.Join("\n", messages)}
</body></html>";
                        break;
                    case 3: // JSON format
                        fileContent = $@"{{
""chatTitle"": ""{chatTitle}"",
""exportDate"": ""{DateTime.Now:yyyy-MM-dd HH:mm:ss}"",
""totalMessages"": {messages.Count},
""messages"": [
{string.Join(",\n", messages)}
]
}}";
                        break;
                }

                File.WriteAllText(filePath, fileContent, Encoding.UTF8);
                MessageBox.Show($"Chat exported successfully to:\n{filePath}", "Export Complete", 
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error writing export file: {ex.Message}", "Export Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void buttonThemeToggle_Click(object sender, EventArgs e)
        {
            isDarkMode = !isDarkMode;
            ApplyTheme();
        }

        private async void buttonLogout_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to logout?", "Logout", 
                                       MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            
            if (result == DialogResult.Yes)
            {
                // Disconnect SignalR (server will handle offline status)
                try
                {
                    if (signalRClient != null)
                    {
                        await signalRClient.DisconnectAsync();
                        signalRClient = null;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during logout disconnect: {ex.Message}");
                }
                
                // Set logout flag before closing
                isLoggingOut = true;
                
                // Show login form
                Login loginForm = new Login();
                loginForm.Show();
                this.Close();
            }
        }

        private void Dashboard_FormClosed(object sender, FormClosedEventArgs e)
        {
            // Cleanup SignalR connection (server will handle offline status)
            try
            {
                if (signalRClient != null)
                {
                    signalRClient.Dispose();
                    signalRClient = null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error disposing SignalR client: {ex.Message}");
            }
            
            // Only exit application if we're not logging out (returning to login screen)
            if (!isLoggingOut)
            {
                // Close all other forms
                var formsToClose = new List<Form>();
                foreach (Form form in Application.OpenForms)
                {
                    if (form != this)
                    {
                        formsToClose.Add(form);
                    }
                }
                
                foreach (Form form in formsToClose)
                {
                    try
                    {
                        form.Close();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error closing form: {ex.Message}");
                    }
                }
                
                // Terminate the entire application when Dashboard closes (but not during logout)
                Application.Exit();
                
                // Force exit if normal shutdown doesn't work
                System.Threading.Tasks.Task.Delay(2000).ContinueWith(_ => 
                {
                    Environment.Exit(0);
                });
            }
        }

        // Hover effects for buttons
        private void buttonSend_MouseEnter(object sender, EventArgs e)
        {
            buttonSend.BackColor = Color.FromArgb(160, 21, 62); // Darker lavender
        }

        private void buttonSend_MouseLeave(object sender, EventArgs e)
        {
            buttonSend.BackColor = Color.FromArgb(160, 21, 62); // Original lavender
        }

        private void buttonNewChat_MouseEnter(object sender, EventArgs e)
        {
            buttonNewChat.BackColor = Color.FromArgb(160, 21, 62);
        }

        private void buttonNewChat_MouseLeave(object sender, EventArgs e)
        {
            buttonNewChat.BackColor = Color.FromArgb(160, 21, 62);
        }

        private void buttonThemeToggle_MouseEnter(object sender, EventArgs e)
        {
            if (isDarkMode)
                buttonThemeToggle.BackColor = Color.FromArgb(127, 140, 170); // Darker hover for dark mode
            else
                buttonThemeToggle.BackColor = Color.FromArgb(160, 21, 62);
        }

        private void buttonThemeToggle_MouseLeave(object sender, EventArgs e)
        {
            if (isDarkMode)
                buttonThemeToggle.BackColor = Color.FromArgb(51, 52, 70); // Dark mode color
            else
                buttonThemeToggle.BackColor = Color.FromArgb(160, 21, 62);
        }

        private void ApplyTheme()
        {
            if (isDarkMode)
            {
                ApplyDarkTheme();
                buttonThemeToggle.Text = "☀️"; // Sun icon for switching to light mode
            }
            else
            {
                ApplyLightTheme();
                buttonThemeToggle.Text = "🌙"; // Moon icon for switching to dark mode
            }
        }

        private void ApplyDarkTheme()
        {
            // Dark mode colors: #333446, #7F8CAA, #B8CFCE
            
            // Main form background
            this.BackColor = Color.FromArgb(51, 52, 70); // #333446

            panelChatHeader.BackColor = Color.FromArgb(64, 64, 64); // or any dark color


            // Sidebar
            panelSidebar.BackColor = Color.FromArgb(51, 52, 70); // #333446
            
            // User info panel
            panelUserInfo.BackColor = Color.FromArgb(127, 140, 170); // #7F8CAA
            labelUserName.ForeColor = Color.White;
            labelUserStatus.ForeColor = Color.FromArgb(184, 207, 206); // #B8CFCE

            // Avatar PictureBoxes — make background transparent or match dark theme
            pictureBoxAvatar.BackColor = Color.Transparent;
            pictureBoxChatAvatar.BackColor = Color.Transparent;

            // Optional: make them circular
            GraphicsPath gp1 = new GraphicsPath();
            gp1.AddEllipse(0, 0, pictureBoxAvatar.Width, pictureBoxAvatar.Height);
            pictureBoxAvatar.Region = new Region(gp1);

            GraphicsPath gp2 = new GraphicsPath();
            gp2.AddEllipse(0, 0, pictureBoxChatAvatar.Width, pictureBoxChatAvatar.Height);
            pictureBoxChatAvatar.Region = new Region(gp2);


            // Chat area
            panelChatArea.BackColor = Color.FromArgb(51, 52, 70); // #333446
            labelChatName.ForeColor = Color.White;
            labelChatStatus.ForeColor = Color.FromArgb(184, 207, 206); // #B8CFCE
            
            // Message input
            panelMessageInput.BackColor = Color.FromArgb(127, 140, 170); // #7F8CAA
            textBoxMessage.BackColor = Color.FromArgb(51, 52, 70); // #333446
            textBoxMessage.ForeColor = Color.White;
            

            // Buttons
            buttonThemeToggle.BackColor = Color.FromArgb(51, 52, 70); // #333446
            buttonLogout.BackColor = Color.FromArgb(127, 140, 170); // #7F8CAA
            buttonSend.BackColor = Color.FromArgb(184, 207, 206); // #B8CFCE
            buttonSend.ForeColor = Color.FromArgb(51, 52, 70); // Dark text on light button
            buttonNewChat.BackColor = Color.FromArgb(184, 207, 206); // #B8CFCE
            buttonNewChat.ForeColor = Color.FromArgb(51, 52, 70);
            buttonAttach.BackColor = Color.FromArgb(127, 140, 170); // #7F8CAA
            buttonChatMenu.BackColor = Color.FromArgb(127, 140, 170); // #7F8CAA
            
            // Search
            textBoxSearch.BackColor = Color.FromArgb(51, 52, 70); // #333446
            textBoxSearch.ForeColor = Color.White;
            
            // Contacts header
            labelContactsHeader.ForeColor = Color.White;
            
            // Tab buttons
            var usersTab = panelSidebar.Controls.Find("buttonUsersTab", true).FirstOrDefault() as Button;
            var groupsTab = panelSidebar.Controls.Find("buttonGroupsTab", true).FirstOrDefault() as Button;
            if (usersTab != null)
            {
                usersTab.BackColor = Color.FromArgb(184, 207, 206); // #B8CFCE
                usersTab.ForeColor = Color.FromArgb(51, 52, 70);
            }
            if (groupsTab != null)
            {
                groupsTab.BackColor = Color.FromArgb(127, 140, 170); // #7F8CAA
                groupsTab.ForeColor = Color.White;
            }
            
            // Update user and group components
            UpdateUserComponentsTheme(true);
            UpdateGroupComponentsTheme(true);
            
            // Update message bubbles
            UpdateMessageBubblesTheme(true);
        }

        private void ApplyLightTheme()
        {
            // Light mode colors: Your original palette
            
            // Main form background
            this.BackColor = Color.FromArgb(255, 242, 224); // #FFF2E0
            
            // Sidebar
            panelSidebar.BackColor = Color.FromArgb(0, 34, 77); // #FFF2E0 ge usab nako

            
            // User info panel
            panelUserInfo.BackColor = Color.FromArgb(60, 21, 62); // #C0C9EE
            panelChatHeader.BackColor = Color.FromArgb(255, 32, 78);
            labelUserName.ForeColor = Color.White;
            labelUserStatus.ForeColor = Color.FromArgb(0, 34, 77);
            
            // Chat area
            panelChatArea.BackColor = Color.White;
            labelChatName.ForeColor = Color.White;
            labelChatStatus.ForeColor = Color.FromArgb(0, 34, 77);
            
            // Message input
            panelMessageInput.BackColor = Color.FromArgb(93, 14, 65); // #C0C9EE
            textBoxMessage.BackColor = Color.White;
            textBoxMessage.ForeColor = Color.Black;

            // Set to light background if not transparent in light mode
            pictureBoxAvatar.BackColor = Color.FromArgb(255, 239, 224); // Light beige (or any light color)
            pictureBoxChatAvatar.BackColor = Color.FromArgb(255, 239, 224);

            // Still keep circular shape
            GraphicsPath gp1 = new GraphicsPath();
            gp1.AddEllipse(0, 0, pictureBoxAvatar.Width, pictureBoxAvatar.Height);
            pictureBoxAvatar.Region = new Region(gp1);

            GraphicsPath gp2 = new GraphicsPath();
            gp2.AddEllipse(0, 0, pictureBoxChatAvatar.Width, pictureBoxChatAvatar.Height);
            pictureBoxChatAvatar.Region = new Region(gp2);


            // Buttons ge usab ni nako

            buttonThemeToggle.BackColor = Color.FromArgb(160, 21, 62); // #A2AADB
            buttonLogout.BackColor = Color.FromArgb(160, 21, 62); // #898AC4
            buttonSend.BackColor = Color.FromArgb(160, 21, 62); // #A2AADB
            buttonSend.ForeColor = Color.White;
            buttonNewChat.BackColor = Color.FromArgb(160, 21, 62); // #A2AADB
            buttonNewChat.ForeColor = Color.White;
            buttonAttach.BackColor = Color.FromArgb(160, 21, 62); // #C0C9EE
            buttonChatMenu.BackColor = Color.FromArgb(160, 21, 62); // #A2AADB
            
            // Search
            textBoxSearch.BackColor = Color.White;
            textBoxSearch.ForeColor = Color.Black;
            
            // Contacts header
            labelContactsHeader.ForeColor = Color.White;
            
            // Tab buttons
            var usersTab = panelSidebar.Controls.Find("buttonUsersTab", true).FirstOrDefault() as Button;
            var groupsTab = panelSidebar.Controls.Find("buttonGroupsTab", true).FirstOrDefault() as Button;
            if (usersTab != null)
            {
                usersTab.BackColor = Color.FromArgb(160, 21, 62); // #A2AADB
                usersTab.ForeColor = Color.White;
            }
            if (groupsTab != null)
            {
                groupsTab.BackColor = Color.FromArgb(220, 220, 220);
                groupsTab.ForeColor = Color.FromArgb(70, 70, 70);
            }
            
            // Update user and group components
            UpdateUserComponentsTheme(false);
            UpdateGroupComponentsTheme(false);
            
            // Update message bubbles
            UpdateMessageBubblesTheme(false);
        }

        private void UpdateUserComponentsTheme(bool isDark)
        {
            if (flowLayoutContacts != null)
            {
                foreach (Control control in flowLayoutContacts.Controls)
                {
                    if (control is UserComponent userComp)
                    {
                        if (isDark)
                        {
                            userComp.BackColor = Color.FromArgb(127, 140, 170); // #7F8CAA
                            userComp.ForeColor = Color.White;
                        }
                        else
                        {
                            userComp.BackColor = Color.White;
                            userComp.ForeColor = Color.FromArgb(70, 70, 70);
                        }
                    }
                }
            }
        }

        private void UpdateGroupComponentsTheme(bool isDark)
        {
            if (flowLayoutGroups != null)
            {
                foreach (Control control in flowLayoutGroups.Controls)
                {
                    if (control is GroupComponent groupComp)
                    {
                        if (isDark)
                        {
                            groupComp.BackColor = Color.FromArgb(127, 140, 170); // #7F8CAA
                            groupComp.ForeColor = Color.White;
                        }
                        else
                        {
                            groupComp.BackColor = Color.White;
                            groupComp.ForeColor = Color.FromArgb(70, 70, 70);
                        }
                    }
                }
            }
        }

        private void UpdateMessageBubblesTheme(bool isDark)
        {
            if (messagesFlowPanel != null)
            {
                foreach (Control wrapper in messagesFlowPanel.Controls)
                {
                    if (wrapper is Panel wrapperPanel)
                    {
                        foreach (Control control in wrapperPanel.Controls)
                        {
                            if (control is MessageBubble bubble)
                            {
                                bubble.IsDarkMode = isDark;
                            }
                        }
                    }
                }
                
                // Update messages flow panel background
                if (isDark)
                {
                    messagesFlowPanel.BackColor = Color.FromArgb(51, 52, 70); // #333446
                }
                else
                {
                    messagesFlowPanel.BackColor = Color.FromArgb(248, 248, 248);
                }
            }
        }

        private void buttonLogout_MouseEnter(object sender, EventArgs e)
        {
            buttonLogout.BackColor = Color.FromArgb(160, 21, 62); // Even darker for logout
        }

        private void buttonLogout_MouseLeave(object sender, EventArgs e)
        {
            buttonLogout.BackColor = Color.FromArgb(160, 21, 62);
        }

        private void buttonChatMenu_MouseEnter(object sender, EventArgs e)
        {
            buttonChatMenu.BackColor = Color.FromArgb(160, 21, 62);
        }

        private void buttonChatMenu_MouseLeave(object sender, EventArgs e)
        {
            buttonChatMenu.BackColor = Color.FromArgb(160, 21, 62);
        }

        private void buttonAttach_MouseEnter(object sender, EventArgs e)
        {
            buttonAttach.BackColor = Color.FromArgb(160, 21, 62);
        }

        private void buttonAttach_MouseLeave(object sender, EventArgs e)
        {
            buttonAttach.BackColor = Color.FromArgb(160, 21, 62);
        }

        // Helper method to format time ago
        private string GetTimeAgo(DateTime dateTime)
        {
            var span = DateTime.Now - dateTime;
            
            if (span.TotalMinutes < 1)
                return "just now";
            if (span.TotalMinutes < 60)
                return $"{(int)span.TotalMinutes}m ago";
            if (span.TotalHours < 24)
                return $"{(int)span.TotalHours}h ago";
            if (span.TotalDays < 7)
                return $"{(int)span.TotalDays}d ago";
            if (span.TotalDays < 30)
                return $"{(int)(span.TotalDays / 7)}w ago";
            if (span.TotalDays < 365)
                return $"{(int)(span.TotalDays / 30)}mo ago";
            
            return $"{(int)(span.TotalDays / 365)}y ago";
        }

        // NEW helper --------------------------------------------------------
        private async void SelectContact(string username)
        {
            if (string.IsNullOrEmpty(username)) return;

            selectedContact = username;
            selectedGroup = null; // Clear group selection when selecting a contact
            
            // Show chat elements that were hidden on welcome screen
            pictureBoxChatAvatar.Visible = true;
            buttonChatMenu.Visible = true;
            panelMessageInput.Visible = true;
            
            // Trigger chat area resize after showing input panel (use BeginInvoke to ensure UI updates are complete)
            try
            {
                if (this.IsHandleCreated)
                {
                    this.BeginInvoke(new Action(() => {
                        Dashboard_SizeChanged(this, EventArgs.Empty);
                    }));
                }
                else
                {
                    Dashboard_SizeChanged(this, EventArgs.Empty);
                }
            }
            catch (InvalidOperationException ex)
            {
                // Fallback: Call directly if BeginInvoke fails
                Console.WriteLine($"BeginInvoke failed, calling directly: {ex.Message}");
                Dashboard_SizeChanged(this, EventArgs.Empty);
            }
            
            // Update header with contact info
            labelChatName.Text = selectedContact;

            bool isOnline = userTiles.TryGetValue(username, out var tile) && tile.IsOnline;
            labelChatStatus.Text = isOnline ? "Active now" : "Offline";
            labelChatStatus.ForeColor = isOnline ? Color.Green : Color.Gray;

            // Clear messages and show loading
            messagesFlowPanel.Controls.Clear();
            
            // Add loading message bubble
            var loadingBubble = new MessageBubble
            {
                BubbleText = $"💬 Chat with {selectedContact}\n\nLoading chat history...",
                IsMine = false,
                Timestamp = DateTime.Now,
                MessageType = "system",
                ForeColor = Color.FromArgb(120, 120, 120),
                MaximumSize = new Size((messagesFlowPanel.ClientSize.Width - 30) * 3 / 4, 0)
            };
            
            var loadingWrapper = CreateMessageWrapper(0); // Use 0 for system messages
            loadingWrapper.Controls.Add(loadingBubble);
            PositionBubbleInWrapper(loadingBubble, loadingWrapper);
            messagesFlowPanel.Controls.Add(loadingWrapper);

            textBoxMessage.Enabled = true;
            buttonSend.Enabled = true;

            if (signalRClient != null && signalRClient.IsConnected())
            {
                await signalRClient.GetChatHistoryAsync(selectedContact);
                await signalRClient.MarkConversationAsRead(selectedContact);
            }

            // Highlight selection and clear group selections
            foreach (var kvp in userTiles)
            {
                kvp.Value.IsSelected = kvp.Key.Equals(selectedContact, StringComparison.OrdinalIgnoreCase);
            }
            foreach (var kvp in groupTiles)
            {
                kvp.Value.IsSelected = false; // Clear group selections
            }
        }

        // ------------------------------------------------------------------
        // Helpers for Last-Message preview
        private static string BuildPreview(string message, int maxLen = 30)
        {
            if (string.IsNullOrWhiteSpace(message)) return string.Empty;
            message = message.Replace("\r", " ").Replace("\n", " "); // single-line
            return message.Length > maxLen ? message.Substring(0, maxLen) + "…" : message;
        }

        private void UpdateLastMessagePreview(string peerUsername, string message, bool fromMe)
        {
            if (userTiles.TryGetValue(peerUsername, out var tile))
            {
                string preview = fromMe ? $"You: {BuildPreview(message)}" : BuildPreview(message);
                tile.LastMessage = preview;
                lastMessageCache[peerUsername] = tile.LastMessage; // keep cache
            }
        }

        // Add handler method
        private void OnLastMessageReceived(string peerUsername, ChatMessage msg)
        {
            this.Invoke(new Action(() =>
            {
                if (userTiles.TryGetValue(peerUsername, out var tile))
                {
                    if (msg == null)
                    {
                        tile.LastMessage = ""; // no messages yet
                    }
                    else
                    {
                        bool fromMe = msg.SenderUsername == currentUser.Username;
                        string preview = BuildPreview(msg.Content);
                        tile.LastMessage = fromMe ? $"You: {preview}" : preview;
                        lastMessageCache[peerUsername] = tile.LastMessage;
                    }
                }
            }));
        }

        private void OnFileMessageReceived(dynamic messageData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    string from = messageData.From;
                    string to = messageData.To;
                    string fileName = messageData.FileName;
                    string fileUrl = messageData.FileUrl;
                    DateTime timestamp = messageData.Timestamp;
                    string messageType = messageData.MessageType ?? "private";
                    
                    Console.WriteLine($"File message received - From: {from}, To: {to}, FileName: {fileName}, Type: {messageType}");

                    bool shouldDisplay = false;

                    // Handle group file messages
                    if (messageType == "group")
                    {
                        int groupId = messageData.GroupId;
                        
                        // If this group is currently selected, display the file message
                        if (selectedGroup?.GroupId == groupId)
                        {
                            shouldDisplay = true;
                        }
                        else if (from != currentUser.Username)
                        {
                            // Show notification for group file messages when not in the group
                            var groupInfo = userGroups.FirstOrDefault(g => g.GroupId == groupId);
                            if (groupInfo != null)
                            {
                                ShowNotification($"New file in {groupInfo.Name}", $"{from} sent {fileName}");
                            }
                        }
                    }
                    else
                    {
                        // Handle private file messages (existing logic)
                        if (selectedGroup == null && !string.IsNullOrEmpty(selectedContact))
                    {
                        if (from == currentUser.Username && to == selectedContact)
                        {
                            shouldDisplay = true;
                        }
                        else if (from == selectedContact && to == currentUser.Username)
                        {
                            shouldDisplay = true;
                            }
                        }
                    }

                    if (shouldDisplay)
                    {
                        int messageId = messageData.MessageId ?? 0;
                        bool isDelivered = messageData.IsDelivered ?? false;
                        bool isRead = messageData.IsRead ?? false;
                        
                        if (IsImage(fileName))
                        {
                            AddImageBubble(from, fileUrl, timestamp, from == currentUser.Username, isDelivered, isRead, messageId, messageType);
                        }
                        else
                        {
                            AddFileBubble(from, fileName, fileUrl, timestamp, from == currentUser.Username, messageId, isDelivered, isRead, messageType);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing received file message: {ex.Message}");
                    MessageBox.Show($"Error processing file message: {ex.Message}", "Message Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }));
        }

        private bool IsImage(string fileName)
        {
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            return ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".gif";
        }

        private string GetFileTypeEmoji(string fileName)
        {
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            
            if (ext == ".pdf")
                return "📄";
            else if (ext == ".doc" || ext == ".docx")
                return "📝";
            else if (ext == ".xls" || ext == ".xlsx")
                return "📊";
            else if (ext == ".ppt" || ext == ".pptx")
                return "📋";
            else if (ext == ".txt")
                return "📃";
            else if (ext == ".zip" || ext == ".rar" || ext == ".7z")
                return "🗜️";
            else if (ext == ".mp3" || ext == ".wav" || ext == ".m4a")
                return "🎵";
            else if (ext == ".mp4" || ext == ".avi" || ext == ".mov")
                return "🎬";
            else if (ext == ".exe" || ext == ".msi")
                return "⚙️";
            else
                return "📁"; // Generic file icon
        }

        private async void AddImageBubble(string sender, string fileUrl, DateTime timestamp, bool isFromMe, bool isDelivered, bool isRead, int messageId = 0, string messageType = "private")
        {
            if (messagesFlowPanel == null) return;

            // Check if we should show sender name (for group chats, not from current user, and not consecutive from same sender)
            bool shouldShowSenderName = messageType == "group" && !isFromMe && ShouldShowSenderName(sender);

            // First, immediately create a placeholder bubble to maintain message order
            var placeholderBubble = new MessageBubble
            {
                BubbleText = "🖼️ Loading image...",
                IsMine = isFromMe,
                IsDelivered = isDelivered,
                IsRead = isRead,
                Timestamp = timestamp,
                MessageType = messageType,
                SenderUsername = sender,
                Tag = "placeholder"
            };

            // Set MessageId AFTER other properties to trigger context menu setup
            placeholderBubble.MessageId = messageId;

            // Set current username for reaction context
            placeholderBubble.Tag = currentUser.Username;
            
            // Apply current theme
            placeholderBubble.IsDarkMode = isDarkMode;

                            // Subscribe to edit and delete events
                placeholderBubble.EditRequested += OnBubbleEditRequested;
                placeholderBubble.DeleteRequested += OnBubbleDeleteRequested;
                
                // Subscribe to reaction events
                placeholderBubble.ReactionAdded += OnBubbleReactionAdded;
                placeholderBubble.ReactionRemoved += OnBubbleReactionRemoved;
                
                // Subscribe to pin/unpin events
                placeholderBubble.PinRequested += OnBubblePinRequested;
                placeholderBubble.UnpinRequested += OnBubbleUnpinRequested;

            var wrapper = CreateMessageWrapper(messageId);
            
            Label senderNameLabel = null;
            if (shouldShowSenderName)
            {
                senderNameLabel = new Label
                {
                    Text = sender,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = GetSenderNameColor(sender),
                    BackColor = Color.Transparent,
                    AutoSize = true,
                    Padding = new Padding(0),
                    Margin = new Padding(0, 0, 0, 2) // Small margin below sender name
                };
                wrapper.Controls.Add(senderNameLabel);
            }
            
            wrapper.Controls.Add(placeholderBubble);
            PositionControlsInWrapper(placeholderBubble, wrapper, senderNameLabel);
            
            // Add placeholder immediately to maintain chronological order
            messagesFlowPanel.Controls.Add(wrapper);
            messagesFlowPanel.ScrollControlIntoView(wrapper);
            
            // Store the wrapper index to replace the placeholder later
            int wrapperIndex = messagesFlowPanel.Controls.IndexOf(wrapper);

            try
            {
                // Now download the image asynchronously
                using (var webClient = new WebClient())
                {
                    var fullUrl = $"http://localhost:8080{fileUrl}";
                    byte[] data = await webClient.DownloadDataTaskAsync(fullUrl);
                    using (var mem = new MemoryStream(data))
                    {
                        var image = Image.FromStream(mem);
                        
                        // Replace the placeholder with the actual image
                        this.Invoke(new Action(() =>
                        {
                            // Check if the wrapper still exists at the expected index
                            if (wrapperIndex >= 0 && wrapperIndex < messagesFlowPanel.Controls.Count && 
                                messagesFlowPanel.Controls[wrapperIndex] == wrapper)
                            {
                                var realBubble = new MessageBubble
                                {
                                    BubbleImage = image,
                                    IsMine = isFromMe,
                                    IsDelivered = isDelivered,
                                    IsRead = isRead,
                                    Timestamp = timestamp,
                                    MessageType = messageType,
                                    SenderUsername = sender,
                                    Tag = fullUrl
                                };

                                // Set MessageId AFTER other properties to trigger context menu setup
                                realBubble.MessageId = messageId;

                                // Set current username for reaction context
                                realBubble.Tag = currentUser.Username;
                                
                                // Apply current theme
                                realBubble.IsDarkMode = isDarkMode;

                                // Subscribe to edit and delete events
                                realBubble.EditRequested += OnBubbleEditRequested;
                                realBubble.DeleteRequested += OnBubbleDeleteRequested;
                                
                                // Subscribe to reaction events
                                realBubble.ReactionAdded += OnBubbleReactionAdded;
                                realBubble.ReactionRemoved += OnBubbleReactionRemoved;
                                
                                // Subscribe to pin/unpin events
                                realBubble.PinRequested += OnBubblePinRequested;
                                realBubble.UnpinRequested += OnBubbleUnpinRequested;

                                wrapper.Controls.Clear();
                                
                                // Re-add sender name if needed
                                if (shouldShowSenderName)
                                {
                                    var newSenderNameLabel = new Label
                                    {
                                        Text = sender,
                                        Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                                        ForeColor = GetSenderNameColor(sender),
                                        BackColor = Color.Transparent,
                                        AutoSize = true,
                                        Padding = new Padding(0),
                                        Margin = new Padding(0, 0, 0, 2)
                                    };
                                    wrapper.Controls.Add(newSenderNameLabel);
                                wrapper.Controls.Add(realBubble);
                                    PositionControlsInWrapper(realBubble, wrapper, newSenderNameLabel);
                                }
                                else
                                {
                                    wrapper.Controls.Add(realBubble);
                                    PositionControlsInWrapper(realBubble, wrapper, null);
                                }
                            }
                        }));
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading image: {ex.Message}");
                // Replace placeholder with error message
                this.Invoke(new Action(() =>
                {
                    if (wrapperIndex >= 0 && wrapperIndex < messagesFlowPanel.Controls.Count && 
                        messagesFlowPanel.Controls[wrapperIndex] == wrapper)
                    {
                        var errorBubble = new MessageBubble
                        {
                            BubbleText = "❌ Error loading image",
                            IsMine = isFromMe,
                            IsDelivered = isDelivered,
                            IsRead = isRead,
                            Timestamp = timestamp,
                            MessageType = messageType,
                            SenderUsername = sender
                        };

                        // Set MessageId AFTER other properties to trigger context menu setup
                        errorBubble.MessageId = messageId;

                        // Set current username for reaction context
                        errorBubble.Tag = currentUser.Username;
                        
                        // Apply current theme
                        errorBubble.IsDarkMode = isDarkMode;

                        // Subscribe to edit and delete events
                        errorBubble.EditRequested += OnBubbleEditRequested;
                        errorBubble.DeleteRequested += OnBubbleDeleteRequested;
                        
                        // Subscribe to reaction events
                        errorBubble.ReactionAdded += OnBubbleReactionAdded;
                        errorBubble.ReactionRemoved += OnBubbleReactionRemoved;
                        
                        // Subscribe to pin/unpin events
                        errorBubble.PinRequested += OnBubblePinRequested;
                        errorBubble.UnpinRequested += OnBubbleUnpinRequested;

                        wrapper.Controls.Clear();
                        
                        // Re-add sender name if needed
                        if (shouldShowSenderName)
                        {
                            var errorSenderNameLabel = new Label
                            {
                                Text = sender,
                                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                                ForeColor = GetSenderNameColor(sender),
                                BackColor = Color.Transparent,
                                AutoSize = true,
                                Padding = new Padding(0),
                                Margin = new Padding(0, 0, 0, 2)
                            };
                            wrapper.Controls.Add(errorSenderNameLabel);
                        wrapper.Controls.Add(errorBubble);
                            PositionControlsInWrapper(errorBubble, wrapper, errorSenderNameLabel);
                        }
                        else
                        {
                            wrapper.Controls.Add(errorBubble);
                            PositionControlsInWrapper(errorBubble, wrapper, null);
                        }
                    }
                }));
            }
        }

        private void AddFileBubble(string sender, string fileName, string fileUrl, DateTime timestamp, bool isFromMe, int messageId = 0, bool isDelivered = false, bool isRead = false, string messageType = "private")
        {
            if (messagesFlowPanel == null) return;

            // Check if we should show sender name (for group chats, not from current user, and not consecutive from same sender)
            bool shouldShowSenderName = messageType == "group" && !isFromMe && ShouldShowSenderName(sender);

            // Get file type emoji based on extension
            string fileEmoji = GetFileTypeEmoji(fileName);
            
            var bubble = new MessageBubble
            {
                BubbleText = $"{fileEmoji} {fileName}\n📎 Click to download/open",
                IsMine = isFromMe,
                IsDelivered = isDelivered,
                IsRead = isRead,
                Timestamp = timestamp,
                MessageType = messageType,
                SenderUsername = sender,
                Tag = fileUrl, // Store URL in Tag property
                Cursor = Cursors.Hand,
                ForeColor = Color.FromArgb(25, 118, 210) // Blue link color
            };

            // Set MessageId AFTER other properties to trigger context menu setup
            bubble.MessageId = messageId;

            // Set current username for reaction context
            bubble.Tag = currentUser.Username;
            
            // Apply current theme
            bubble.IsDarkMode = isDarkMode;

            // Subscribe to edit and delete events
            bubble.EditRequested += OnBubbleEditRequested;
            bubble.DeleteRequested += OnBubbleDeleteRequested;
            
            // Subscribe to reaction events
            bubble.ReactionAdded += OnBubbleReactionAdded;
            bubble.ReactionRemoved += OnBubbleReactionRemoved;
            
            // Subscribe to pin/unpin events
            bubble.PinRequested += OnBubblePinRequested;
            bubble.UnpinRequested += OnBubbleUnpinRequested;

            // Add click handler to open file
            bubble.Click += (s, e) => {
                try 
                {
                    System.Diagnostics.Process.Start($"http://localhost:8080{fileUrl}");
                }
                catch(Exception ex)
                {
                    MessageBox.Show($"Could not open file: {ex.Message}");
                }
            };

            // Add hover effects to make it feel more like a link
            Color originalColor = bubble.ForeColor;
            bubble.MouseEnter += (s, e) => {
                bubble.ForeColor = Color.FromArgb(13, 71, 161); // Darker blue on hover
                bubble.Invalidate();
            };
            bubble.MouseLeave += (s, e) => {
                bubble.ForeColor = originalColor; // Restore original color
                bubble.Invalidate();
            };

            var wrapper = CreateMessageWrapper(messageId);
            
            Label senderNameLabel = null;
            if (shouldShowSenderName)
            {
                senderNameLabel = new Label
                {
                    Text = sender,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = GetSenderNameColor(sender),
                    BackColor = Color.Transparent,
                    AutoSize = true,
                    Padding = new Padding(0),
                    Margin = new Padding(0, 0, 0, 2) // Small margin below sender name
                };
                wrapper.Controls.Add(senderNameLabel);
            }
            
            wrapper.Controls.Add(bubble);
            PositionControlsInWrapper(bubble, wrapper, senderNameLabel);
            
            messagesFlowPanel.Controls.Add(wrapper);
            messagesFlowPanel.ScrollControlIntoView(wrapper);
        }

        private void SetupSearchContextMenu()
        {
            var contextMenu = new ContextMenuStrip();
            
            var advancedSearchMenuItem = new ToolStripMenuItem("Advanced Search...");
            advancedSearchMenuItem.Click += (sender, e) => OpenAdvancedSearch();
            advancedSearchMenuItem.ShortcutKeyDisplayString = "Ctrl+F";
            
            var clearSearchMenuItem = new ToolStripMenuItem("Clear Search");
            clearSearchMenuItem.Click += (sender, e) => {
                textBoxSearch.Text = "";
                FilterContacts("");
                SetPlaceholder(textBoxSearch, "Search chats...");
            };

            contextMenu.Items.Add(advancedSearchMenuItem);
            contextMenu.Items.Add(clearSearchMenuItem);
            
            textBoxSearch.ContextMenuStrip = contextMenu;
        }

        private void Dashboard_KeyDown(object sender, KeyEventArgs e)
        {
            // Ctrl+F - Open search
            if (e.Control && e.KeyCode == Keys.F)
            {
                OpenAdvancedSearch();
                e.Handled = true;
            }
        }

        // ==================== GROUP CHAT EVENT HANDLERS ====================

        // Tab switching between Users and Groups
        private void TabButton_Click(object sender, EventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;

            string tab = button.Tag?.ToString();
            
            // Find the tab buttons
            var usersTab = panelSidebar.Controls.Find("buttonUsersTab", true).FirstOrDefault() as Button;
            var groupsTab = panelSidebar.Controls.Find("buttonGroupsTab", true).FirstOrDefault() as Button;

            if (tab == "users")
            {
                // Switch to Users tab
                flowLayoutContacts.Visible = true;
                flowLayoutGroups.Visible = false;
                
                // Hide group management buttons for Users tab
                buttonCreateGroup.Visible = false;
                buttonJoinGroup.Visible = false;
                
                // Update button styles
                if (usersTab != null)
                {
                    usersTab.BackColor = Color.FromArgb(160, 21, 62);
                    usersTab.ForeColor = Color.White;
                }
                if (groupsTab != null)
                {
                    groupsTab.BackColor = Color.FromArgb(220, 220, 220);
                    groupsTab.ForeColor = Color.FromArgb(70, 70, 70);
                }
            }
            else if (tab == "groups")
            {
                // Switch to Groups tab
                flowLayoutContacts.Visible = false;
                flowLayoutGroups.Visible = true;
                
                // Show group management buttons for Groups tab
                buttonCreateGroup.Visible = true;
                buttonJoinGroup.Visible = true;
                
                // Update button styles
                if (usersTab != null)
                {
                    usersTab.BackColor = Color.FromArgb(220, 220, 220);
                    usersTab.ForeColor = Color.FromArgb(70, 70, 70);
                }
                if (groupsTab != null)
                {
                    groupsTab.BackColor = Color.FromArgb(160, 21, 62);
                    groupsTab.ForeColor = Color.White;
                }

                // Request user groups if not already loaded
                if (userGroups.Count == 0 && signalRClient?.IsConnected() == true)
                {
                    _ = signalRClient.GetUserGroupsAsync();
                }
            }
        }

        // Create Group button click
        private void ButtonCreateGroup_Click(object sender, EventArgs e)
        {
            try
            {
                using (var groupForm = new GroupManagementForm(currentUser.Username, signalRClient, allUsers))
                {
                    if (groupForm.ShowDialog() == DialogResult.OK)
                    {
                        // Group creation is handled through SignalR events
                        Console.WriteLine("Group creation dialog completed successfully");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening group creation form: {ex.Message}", "Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Join Group button click
        private void ButtonJoinGroup_Click(object sender, EventArgs e)
        {
            try
            {
                using (var joinGroupForm = new JoinGroupForm(signalRClient))
                {
                    joinGroupForm.GroupSelected += (s, groupId) =>
                    {
                        // Group joining is handled by the form
                        Console.WriteLine($"Joined group with ID: {groupId}");
                    };
                    
                    if (joinGroupForm.ShowDialog(this) == DialogResult.OK)
                    {
                        // Refresh groups list to show the newly joined group
                        if (signalRClient?.IsConnected() == true)
                        {
                            _ = signalRClient.GetUserGroupsAsync();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening join group dialog: {ex.Message}", "Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Group selection
        private async void SelectGroup(GroupInfo group)
        {
            try
            {
                // Clear previous selections
                foreach (var kvp in userTiles)
                {
                    kvp.Value.IsSelected = false;
                }
                foreach (var kvp in groupTiles)
                {
                    kvp.Value.IsSelected = false;
                }

                // Clear individual contact selection
                selectedContact = "";
                selectedGroup = group;

                // Update UI for group chat
                if (groupTiles.TryGetValue(group.GroupId, out var groupTile))
                {
                    groupTile.IsSelected = true;
                }

                // Update chat header
                labelChatName.Text = group.Name;
                labelChatStatus.Text = $"{group.MemberCount} member{(group.MemberCount != 1 ? "s" : "")}";
                labelChatStatus.ForeColor = Color.FromArgb(100, 100, 100);

                // Show chat elements
                pictureBoxChatAvatar.Visible = true;
                buttonChatMenu.Visible = true;
                panelMessageInput.Visible = true;
                textBoxMessage.Enabled = true;
                buttonSend.Enabled = true;

                // Clear messages and load group chat history
                messagesFlowPanel.Controls.Clear();
                await signalRClient.GetGroupChatHistoryAsync(group.GroupId);

                // Update chat area size
                Dashboard_SizeChanged(this, EventArgs.Empty);

                Console.WriteLine($"Selected group: {group.Name} (ID: {group.GroupId})");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error selecting group: {ex.Message}", "Error", 
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // SignalR Group Event Handlers
        private void OnUserGroupsReceived(List<dynamic> groups)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    Console.WriteLine($"User groups received: {groups.Count} groups");

                    userGroups.Clear();
                    flowLayoutGroups.Controls.Clear();
                    groupTiles.Clear();

                    foreach (dynamic group in groups)
                    {
                        var groupInfo = new GroupInfo
                        {
                            GroupId = group.GroupId,
                            Name = group.Name,
                            Description = group.Description ?? "",
                            IsPrivate = group.IsPrivate,
                            CreatedAt = group.CreatedAt,
                            CreatedBy = group.CreatedBy,
                            MemberCount = group.MemberCount,
                            IsAdmin = group.IsAdmin,
                            JoinedAt = group.JoinedAt,
                            LastMessageAt = group.LastMessageAt,
                            LastMessage = group.LastMessage
                        };

                        // Convert members if available
                        if (group.Members != null)
                        {
                            foreach (dynamic member in group.Members)
                            {
                                groupInfo.Members.Add(new GroupMember
                                {
                                    Username = member.Username,
                                    IsAdmin = member.IsAdmin,
                                    IsOnline = member.IsOnline,
                                    JoinedAt = member.JoinedAt
                                });
                            }
                        }

                        userGroups.Add(groupInfo);

                        // Create group tile
                        var groupTile = new GroupComponent(groupInfo);
                        groupTile.GroupSelected += (s, e) => SelectGroup(groupInfo);
                        groupTile.GroupDoubleClicked += (s, e) => SelectGroup(groupInfo);

                        groupTiles[groupInfo.GroupId] = groupTile;
                        flowLayoutGroups.Controls.Add(groupTile);
                    }

                    Console.WriteLine($"Loaded {userGroups.Count} groups into UI");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing user groups: {ex.Message}");
                }
            }));
        }

        private void OnAvailableGroupsReceived(List<dynamic> groups)
        {
            // This event is primarily handled by the JoinGroupForm
            // The Dashboard doesn't need to do anything specific with available groups
            Console.WriteLine($"Available groups received: {groups.Count} groups");
        }

        private void OnGroupCreated(dynamic groupData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    Console.WriteLine($"Group created: {groupData.Name}");
                    
                    // Refresh groups list
                    if (signalRClient?.IsConnected() == true)
                    {
                        _ = signalRClient.GetUserGroupsAsync();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling group created: {ex.Message}");
                }
            }));
        }

        private void OnGroupUpdated(dynamic groupData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    Console.WriteLine($"Group updated: {groupData.Name}");
                    
                    // Update group tile if exists
                    int groupId = groupData.GroupId;
                    if (groupTiles.TryGetValue(groupId, out var groupTile))
                    {
                        var groupInfo = userGroups.FirstOrDefault(g => g.GroupId == groupId);
                        if (groupInfo != null)
                        {
                            groupInfo.Name = groupData.Name;
                            groupInfo.Description = groupData.Description;
                            groupInfo.IsPrivate = groupData.IsPrivate;
                            
                            groupTile.GroupInfo = groupInfo;
                        }
                    }

                    // Update chat header if this group is currently selected
                    if (selectedGroup?.GroupId == groupId)
                    {
                        labelChatName.Text = groupData.Name;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling group updated: {ex.Message}");
                }
            }));
        }

        private void OnGroupDeleted(dynamic groupData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    Console.WriteLine($"Group deleted: {groupData.GroupId}");
                    
                    int groupId = groupData.GroupId;
                    
                    // Remove from collections
                    userGroups.RemoveAll(g => g.GroupId == groupId);
                    
                    if (groupTiles.TryGetValue(groupId, out var groupTile))
                    {
                        flowLayoutGroups.Controls.Remove(groupTile);
                        groupTiles.Remove(groupId);
                        groupTile.Dispose();
                    }

                    // If this was the selected group, return to welcome screen
                    if (selectedGroup?.GroupId == groupId)
                    {
                        selectedGroup = null;
                        ReturnToWelcomeScreen();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling group deleted: {ex.Message}");
                }
            }));
        }

        private void OnGroupMemberAdded(dynamic memberData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    Console.WriteLine($"Member added to group: {memberData.AddedUsername} to {memberData.GroupName}");
                    
                    int groupId = memberData.GroupId;
                    if (groupTiles.TryGetValue(groupId, out var groupTile))
                    {
                        groupTile.UpdateMemberCount(memberData.MemberCount);
                    }

                    // Update chat status if this group is currently selected
                    if (selectedGroup?.GroupId == groupId)
                    {
                        labelChatStatus.Text = $"{memberData.MemberCount} member{(memberData.MemberCount != 1 ? "s" : "")}";
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling member added: {ex.Message}");
                }
            }));
        }

        private void OnGroupMemberRemoved(dynamic memberData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    Console.WriteLine($"Member removed from group: {memberData.RemovedUsername} from {memberData.GroupName}");
                    
                    int groupId = memberData.GroupId;
                    if (groupTiles.TryGetValue(groupId, out var groupTile))
                    {
                        groupTile.UpdateMemberCount(memberData.MemberCount);
                    }

                    // Update chat status if this group is currently selected
                    if (selectedGroup?.GroupId == groupId)
                    {
                        labelChatStatus.Text = $"{memberData.MemberCount} member{(memberData.MemberCount != 1 ? "s" : "")}";
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling member removed: {ex.Message}");
                }
            }));
        }

        private void OnGroupMemberPromoted(dynamic memberData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    Console.WriteLine($"Member promoted in group: {memberData.PromotedUsername} in {memberData.GroupName}");
                    // Can add visual indicators or notifications here if needed
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling member promoted: {ex.Message}");
                }
            }));
        }

        private void OnGroupMemberDemoted(dynamic memberData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    Console.WriteLine($"Member demoted in group: {memberData.DemotedUsername} in {memberData.GroupName}");
                    // Can add visual indicators or notifications here if needed
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling member demoted: {ex.Message}");
                }
            }));
        }

        private void OnGroupInfoReceived(dynamic groupData)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    Console.WriteLine($"Group info received: {groupData.Name}");
                    // This can be used to show detailed group information if needed
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling group info received: {ex.Message}");
                }
            }));
        }

        private void OnGroupChatHistoryReceived(int groupId, List<ChatMessage> messages)
        {
            this.Invoke(new Action(() =>
            {
                try
                {
                    // Only load if this group is currently selected
                    if (selectedGroup?.GroupId != groupId) return;

                    Console.WriteLine($"Group chat history received for group {groupId}: {messages.Count} messages");

                    // Sort messages by timestamp to ensure correct order
                    var orderedMessages = messages.OrderBy(m => m.SentAt).ToList();

                    messagesFlowPanel.Controls.Clear();
                    messagesFlowPanel.SuspendLayout();
                    Panel lastWrapper = null;

                    foreach (var message in orderedMessages)
                    {
                        bool isFromMe = message.SenderUsername == currentUser.Username;
                        
                        if (message.MessageType == "file" && message.Content.StartsWith("file:"))
                        {
                            var parts = message.Content.Substring(5).Split('|');
                            if (parts.Length == 2)
                            {
                                var fileName = parts[0];
                                var fileUrl = parts[1];
                                if (IsImage(fileName))
                                {
                                    AddImageBubble(message.SenderUsername, fileUrl, message.SentAt, isFromMe, message.IsDelivered, message.IsRead, message.Id);
                                }
                                else
                                {
                                    AddFileBubble(message.SenderUsername, fileName, fileUrl, message.SentAt, isFromMe, message.Id, message.IsDelivered, message.IsRead);
                                }
                            }
                        }
                        else
                        {
                            AddMessageBubble(message.SenderUsername, message.Content, message.SentAt, isFromMe, message.IsDelivered, message.IsRead, message.Id, message.MessageType, message.IsEdited, message.EditedAt, message.IsPinned, message.PinnedAt, message.PinnedBy);
                        }

                        // Keep reference to the last added wrapper to scroll into view later
                        if (messagesFlowPanel.Controls.Count > 0)
                        {
                            lastWrapper = (Panel)messagesFlowPanel.Controls[messagesFlowPanel.Controls.Count - 1];
                            
                            // Set reactions on the message bubble if any exist
                            if (message.Reactions != null && message.Reactions.Count > 0)
                            {
                                foreach (Control control in lastWrapper.Controls)
                                {
                                    if (control is MessageBubble bubble)
                                    {
                                        bubble.Reactions = message.Reactions;
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    messagesFlowPanel.ResumeLayout();

                    // Ensure latest message is visible
                    if (lastWrapper != null)
                    {
                        messagesFlowPanel.ScrollControlIntoView(lastWrapper);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error handling group chat history: {ex.Message}");
                }
            }));
        }

        // ==================== PINNED MESSAGES EVENT HANDLERS ====================

        // Event handler for pinned messages received
        private void OnPinnedMessagesReceived(List<ChatMessage> messages)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<List<ChatMessage>>(OnPinnedMessagesReceived), messages);
                return;
            }

            var chatTitle = selectedContact ?? "Unknown";
            ShowPinnedMessagesForm(chatTitle, messages);
        }

        // Event handler for group pinned messages received
        private void OnGroupPinnedMessagesReceived(int groupId, List<ChatMessage> messages)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<int, List<ChatMessage>>(OnGroupPinnedMessagesReceived), groupId, messages);
                return;
            }

            var chatTitle = selectedGroup?.Name ?? "Unknown Group";
            ShowPinnedMessagesForm(chatTitle, messages);
        }

        // Show the pinned messages form
        private void ShowPinnedMessagesForm(string chatTitle, List<ChatMessage> messages)
        {
            var pinnedForm = new PinnedMessagesForm(this, chatTitle, messages);
            pinnedForm.MessageSelected += (sender, messageId) =>
            {
                // Scroll to the selected message
                ScrollToMessage(messageId);
            };
            pinnedForm.ShowDialog(this);
        }

        // Scroll to a specific message in the chat
        private void ScrollToMessage(int messageId)
        {
            try
            {
                // Find the message bubble with the specified ID
                var targetBubble = FindMessageBubble(messageId);
                if (targetBubble != null)
                {
                    // Scroll to the message
                    messagesFlowPanel.AutoScrollPosition = new Point(0, targetBubble.Top - 50);
                    
                    // Temporarily highlight the message
                    HighlightMessage(targetBubble);
                }
                else
                {
                    MessageBox.Show("Message not found in current chat view.", "Message Not Found", 
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error scrolling to message: {ex.Message}");
                MessageBox.Show("Failed to scroll to message.", "Error", 
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Find a message bubble by message ID
        private MessageBubble FindMessageBubble(int messageId)
        {
            foreach (Control control in messagesFlowPanel.Controls)
            {
                if (control is Panel wrapper)
                {
                    foreach (Control innerControl in wrapper.Controls)
                    {
                        if (innerControl is MessageBubble bubble && bubble.MessageId == messageId)
                        {
                            return bubble;
                        }
                    }
                }
            }
            return null;
        }

        // Highlight a message temporarily
        private void HighlightMessage(MessageBubble bubble)
        {
            var originalBackColor = bubble.BackColor;
            var highlightColor = Color.FromArgb(255, 255, 200); // Light yellow
            
            // Apply highlight
            bubble.BackColor = highlightColor;
            
            // Create timer to remove highlight after 2 seconds
            var timer = new Timer();
            timer.Interval = 2000;
            timer.Tick += (s, e) =>
            {
                bubble.BackColor = originalBackColor;
                timer.Stop();
                timer.Dispose();
            };
            timer.Start();
        }
    }
}

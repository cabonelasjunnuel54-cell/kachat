using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SigmaChat
{
    public partial class PinnedMessagesForm : Form
    {
        private Dashboard parentDashboard;
        private string chatTitle;
        private List<ChatMessage> pinnedMessages;
        
        // Event to notify parent when a message is selected
        public event EventHandler<int> MessageSelected;
        
        public PinnedMessagesForm(Dashboard parent, string title, List<ChatMessage> messages)
        {
            parentDashboard = parent;
            chatTitle = title;
            pinnedMessages = messages ?? new List<ChatMessage>();
            
            InitializeComponent();
            SetupForm();
            LoadPinnedMessages();
        }
        
        private void InitializeComponent()
        {
            this.SuspendLayout();
            
            // Form properties
            this.Text = $"Pinned Messages - {chatTitle}";
            this.Size = new Size(500, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(248, 248, 248);
            this.Font = new Font("Segoe UI", 9F);
            
            // Header panel
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.FromArgb(162, 170, 219),
                Padding = new Padding(20, 15, 20, 15)
            };
            
            var titleLabel = new Label
            {
                Text = $"📌 Pinned Messages",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 10)
            };
            
            var subtitleLabel = new Label
            {
                Text = chatTitle,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(230, 230, 230),
                AutoSize = true,
                Location = new Point(20, 35)
            };
            
            headerPanel.Controls.AddRange(new Control[] { titleLabel, subtitleLabel });
            this.Controls.Add(headerPanel);
            
            // Messages list panel
            var messagesPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                AutoScroll = true,
                BackColor = Color.White
            };
            
            messagesFlowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(5)
            };
            
            messagesPanel.Controls.Add(messagesFlowPanel);
            this.Controls.Add(messagesPanel);
            
            // Footer panel with close button
            var footerPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = Color.FromArgb(240, 240, 240),
                Padding = new Padding(20, 15, 20, 15)
            };
            
            var closeButton = new Button
            {
                Text = "Close",
                Size = new Size(100, 30),
                Anchor = AnchorStyles.Right,
                Location = new Point(footerPanel.Width - 120, 15),
                BackColor = Color.FromArgb(162, 170, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F)
            };
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.Click += (s, e) => this.Close();
            
            footerPanel.Controls.Add(closeButton);
            this.Controls.Add(footerPanel);
            
            this.ResumeLayout(false);
        }
        
        private FlowLayoutPanel messagesFlowPanel;
        
        private void SetupForm()
        {
            // Set icon if available
            try
            {
                this.Icon = parentDashboard?.Icon;
            }
            catch { /* Ignore icon errors */ }
        }
        
        private void LoadPinnedMessages()
        {
            messagesFlowPanel.Controls.Clear();
            
            if (pinnedMessages.Count == 0)
            {
                var emptyLabel = new Label
                {
                    Text = "No pinned messages found",
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = Color.Gray,
                    TextAlign = ContentAlignment.MiddleCenter,
                    AutoSize = false,
                    Size = new Size(450, 100),
                    Margin = new Padding(10)
                };
                messagesFlowPanel.Controls.Add(emptyLabel);
                return;
            }
            
            foreach (var message in pinnedMessages.OrderByDescending(m => m.PinnedAt))
            {
                var messagePanel = CreateMessagePanel(message);
                messagesFlowPanel.Controls.Add(messagePanel);
            }
        }
        
        private Panel CreateMessagePanel(ChatMessage message)
        {
            var panel = new Panel
            {
                Width = messagesFlowPanel.Width - 30,
                AutoSize = true,
                Margin = new Padding(5),
                Padding = new Padding(15),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None,
                Cursor = Cursors.Hand
            };
            
            // Add border effect
            panel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(200, 200, 200), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
                }
            };
            
            // Header with sender and pin info
            var headerLabel = new Label
            {
                Text = $"📌 Pinned by {message.PinnedBy} • {FormatDateTime(message.PinnedAt)}",
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(100, 100, 100),
                AutoSize = true,
                Location = new Point(0, 0)
            };
            
            // Sender info
            var senderLabel = new Label
            {
                Text = message.SenderUsername,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 50, 50),
                AutoSize = true,
                Location = new Point(0, 20)
            };
            
            // Message content
            var contentLabel = new Label
            {
                Text = TruncateMessage(message.Content, 200),
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(70, 70, 70),
                AutoSize = false,
                Size = new Size(panel.Width - 30, 0),
                Location = new Point(0, 45),
                MaximumSize = new Size(panel.Width - 30, 100)
            };
            contentLabel.AutoSize = true;
            
            // Timestamp
            var timestampLabel = new Label
            {
                Text = FormatDateTime(message.SentAt),
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.Gray,
                AutoSize = true
            };
            
            // Position timestamp after content
            timestampLabel.Location = new Point(0, contentLabel.Bottom + 5);
            
            // Click to scroll indicator
            var scrollHintLabel = new Label
            {
                Text = "Click to view in chat →",
                Font = new Font("Segoe UI", 8F, FontStyle.Italic),
                ForeColor = Color.FromArgb(162, 170, 219),
                AutoSize = true
            };
            scrollHintLabel.Location = new Point(panel.Width - scrollHintLabel.Width - 15, timestampLabel.Top);
            
            panel.Controls.AddRange(new Control[] { 
                headerLabel, senderLabel, contentLabel, timestampLabel, scrollHintLabel 
            });
            
            // Calculate panel height
            int panelHeight = Math.Max(timestampLabel.Bottom, scrollHintLabel.Bottom) + 15;
            panel.Height = panelHeight;
            
            // Add click event to entire panel
            var messageId = message.Id;
            EventHandler clickHandler = (s, e) => {
                MessageSelected?.Invoke(this, messageId);
                this.Close();
            };
            
            panel.Click += clickHandler;
            headerLabel.Click += clickHandler;
            senderLabel.Click += clickHandler;
            contentLabel.Click += clickHandler;
            timestampLabel.Click += clickHandler;
            scrollHintLabel.Click += clickHandler;
            
            // Hover effects
            panel.MouseEnter += (s, e) => {
                panel.BackColor = Color.FromArgb(245, 248, 255);
                scrollHintLabel.ForeColor = Color.FromArgb(100, 130, 200);
            };
            
            panel.MouseLeave += (s, e) => {
                panel.BackColor = Color.White;
                scrollHintLabel.ForeColor = Color.FromArgb(162, 170, 219);
            };
            
            return panel;
        }
        
        private string TruncateMessage(string message, int maxLength)
        {
            if (string.IsNullOrEmpty(message) || message.Length <= maxLength)
                return message;
            
            return message.Substring(0, maxLength - 3) + "...";
        }
        
        private string FormatDateTime(DateTime? dateTime)
        {
            if (!dateTime.HasValue) return "Unknown";
            
            var dt = dateTime.Value;
            var now = DateTime.Now;
            var diff = now - dt;
            
            if (diff.TotalMinutes < 1)
                return "Just now";
            if (diff.TotalMinutes < 60)
                return $"{(int)diff.TotalMinutes}m ago";
            if (diff.TotalHours < 24)
                return $"{(int)diff.TotalHours}h ago";
            if (diff.TotalDays < 7)
                return $"{(int)diff.TotalDays}d ago";
            
            return dt.ToString("MMM dd, yyyy HH:mm");
        }
    }
} 
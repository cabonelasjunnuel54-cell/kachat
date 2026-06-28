using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

namespace SigmaChat
{
    public class MessageBubble : Control
    {
        private const int CornerRadius = 12;
        private const int PaddingHorizontal = 12;
        private const int PaddingVertical = 8;

        // Events for edit, delete, and pin actions
        public event EventHandler<MessageEditEventArgs> EditRequested;
        public event EventHandler<MessageDeleteEventArgs> DeleteRequested;
        public event EventHandler<MessagePinEventArgs> PinRequested;
        public event EventHandler<MessagePinEventArgs> UnpinRequested;

        // ToolTip component for showing pin information
        private ToolTip _toolTip;

        public MessageBubble()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = new Font("Segoe UI", 10);
            ForeColor = Color.Black;
            AutoSize = true;
            
            // Initialize tooltip component
            _toolTip = new ToolTip();
            
            // Add context menu
            SetupContextMenu();
        }

        // -------------------------------------------------------------
        private Image _bubbleImage;
        [Browsable(true)]
        public Image BubbleImage
        {
            get => _bubbleImage;
            set
            {
                _bubbleImage = value;
                BubbleText = _bubbleImage != null ? string.Empty : BubbleText;
                InvalidateMeasure();
            }
        }

        private string _bubbleText = "";
        [Browsable(true)]
        public string BubbleText
        {
            get => _bubbleText;
            set { _bubbleText = value ?? string.Empty; InvalidateMeasure(); }
        }

        private bool _isMine = false;
        [Browsable(true)]
        public bool IsMine
        {
            get => _isMine;
            set { _isMine = value; SetupContextMenu(); Invalidate(); }
        }

        private bool _isRead = false;
        [Browsable(true)]
        public bool IsRead
        {
            get => _isRead;
            set { _isRead = value; Invalidate(); }
        }

        private bool _isDelivered = false;
        [Browsable(true)]
        public bool IsDelivered
        {
            get => _isDelivered;
            set { _isDelivered = value; Invalidate(); }
        }

        private DateTime _timestamp = DateTime.Now;
        [Browsable(true)]
        public DateTime Timestamp
        {
            get => _timestamp;
            set { _timestamp = value; Invalidate(); }
        }

        private bool _isEdited = false;
        [Browsable(true)]
        public bool IsEdited
        {
            get => _isEdited;
            set { _isEdited = value; InvalidateMeasure(); }
        }

        private DateTime? _editedAt;
        [Browsable(true)]
        public DateTime? EditedAt
        {
            get => _editedAt;
            set { _editedAt = value; Invalidate(); }
        }

        private int _messageId;
        [Browsable(true)]
        public int MessageId
        {
            get => _messageId;
            set { _messageId = value; SetupContextMenu(); }
        }

        private string _messageType = "private";
        [Browsable(true)]
        public string MessageType
        {
            get => _messageType;
            set { _messageType = value; SetupContextMenu(); }
        }

        private string _senderUsername = "";
        [Browsable(true)]
        public string SenderUsername
        {
            get => _senderUsername;
            set { _senderUsername = value; }
        }

        private Dictionary<string, List<string>> _reactions = new Dictionary<string, List<string>>();
        [Browsable(false)]
        public Dictionary<string, List<string>> Reactions
        {
            get => _reactions;
            set { _reactions = value ?? new Dictionary<string, List<string>>(); InvalidateMeasure(); }
        }

        private bool _isPinned = false;
        [Browsable(true)]
        public bool IsPinned
        {
            get => _isPinned;
            set { _isPinned = value; SetupContextMenu(); InvalidateMeasure(); UpdatePinTooltip(); Invalidate(); }
        }

        private DateTime? _pinnedAt;
        [Browsable(true)]
        public DateTime? PinnedAt
        {
            get => _pinnedAt;
            set { _pinnedAt = value; Invalidate(); UpdatePinTooltip(); }
        }

        private string _pinnedBy = "";
        [Browsable(true)]
        public string PinnedBy
        {
            get => _pinnedBy;
            set { _pinnedBy = value; Invalidate(); UpdatePinTooltip(); }
        }

        // Available reaction emojis
        private static readonly string[] AvailableReactions = { "👍", "❤️", "😂", "😮", "😢" };

        // Events for reactions
        public event EventHandler<ReactionEventArgs> ReactionAdded;
        public event EventHandler<ReactionEventArgs> ReactionRemoved;

        // Theme support
        private bool _isDarkMode = false;
        [Browsable(true)]
        public bool IsDarkMode
        {
            get => _isDarkMode;
            set { _isDarkMode = value; Invalidate(); }
        }

        // -------------------------------------------------------------
        private void SetupContextMenu()
        {
            var contextMenu = new ContextMenuStrip();

            // Add reaction option (for all messages)
            var reactionItem = new ToolStripMenuItem("Add Reaction");
            var reactionSubmenu = new ToolStripMenuItem[AvailableReactions.Length];
            
            for (int i = 0; i < AvailableReactions.Length; i++)
            {
                string emoji = AvailableReactions[i];
                reactionSubmenu[i] = new ToolStripMenuItem(emoji);
                reactionSubmenu[i].Click += (s, e) => OnReactionClicked(emoji);
                reactionItem.DropDownItems.Add(reactionSubmenu[i]);
            }
            contextMenu.Items.Add(reactionItem);

            // Pin/Unpin option (for all messages except deleted ones)
            if (_messageId > 0 && _messageType != "deleted")
            {
                contextMenu.Items.Add(new ToolStripSeparator());
                
                if (_isPinned)
                {
                    var unpinItem = new ToolStripMenuItem("Unpin Message");
                    unpinItem.Click += (s, e) => OnUnpinRequested();
                    contextMenu.Items.Add(unpinItem);
                }
                else
                {
                    var pinItem = new ToolStripMenuItem("Pin Message");
                    pinItem.Click += (s, e) => OnPinRequested();
                    contextMenu.Items.Add(pinItem);
                }
            }

            // Edit and delete options (only for own messages)
            if (_isMine && _messageId > 0 && _messageType != "deleted")
            {
                contextMenu.Items.Add(new ToolStripSeparator());
                
                // Edit option (only for text messages)
                if (_messageType == "private" || _messageType == "group")
                {
                    var editItem = new ToolStripMenuItem("Edit");
                    editItem.Click += (s, e) => OnEditRequested();
                    contextMenu.Items.Add(editItem);
                }

                // Delete option (for all messages)
                var deleteItem = new ToolStripMenuItem("Delete");
                deleteItem.Click += (s, e) => OnDeleteRequested();
                contextMenu.Items.Add(deleteItem);
            }

            this.ContextMenuStrip = contextMenu;
        }

        private void OnEditRequested()
        {
            EditRequested?.Invoke(this, new MessageEditEventArgs(_messageId, _bubbleText));
        }

        private void OnDeleteRequested()
        {
            var result = MessageBox.Show("Are you sure you want to delete this message?", "Delete Message", 
                                       MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            
            if (result == DialogResult.Yes)
            {
                DeleteRequested?.Invoke(this, new MessageDeleteEventArgs(_messageId));
            }
        }

        private void OnPinRequested()
        {
            PinRequested?.Invoke(this, new MessagePinEventArgs(_messageId));
        }

        private void OnUnpinRequested()
        {
            UnpinRequested?.Invoke(this, new MessagePinEventArgs(_messageId));
        }

        private void OnReactionClicked(string emoji)
        {
            if (_messageId <= 0) return;

            // Check if current user already reacted with this emoji
            string currentUser = GetCurrentUsername(); // We'll need to get this from somewhere
            if (currentUser == null) return;

            if (_reactions.ContainsKey(emoji) && _reactions[emoji].Contains(currentUser))
            {
                // Remove reaction
                ReactionRemoved?.Invoke(this, new ReactionEventArgs(_messageId, emoji, currentUser));
            }
            else
            {
                // Add reaction
                ReactionAdded?.Invoke(this, new ReactionEventArgs(_messageId, emoji, currentUser));
            }
        }

        private string GetCurrentUsername()
        {
            // This will be set by the parent form/dashboard
            return this.Tag as string ?? "Unknown";
        }

        public void AddReaction(string emoji, string username)
        {
            if (!_reactions.ContainsKey(emoji))
            {
                _reactions[emoji] = new List<string>();
            }
            
            if (!_reactions[emoji].Contains(username))
            {
                _reactions[emoji].Add(username);
                InvalidateMeasure();
            }
        }

        public void RemoveReaction(string emoji, string username)
        {
            if (_reactions.ContainsKey(emoji))
            {
                _reactions[emoji].Remove(username);
                if (_reactions[emoji].Count == 0)
                {
                    _reactions.Remove(emoji);
                }
                InvalidateMeasure();
            }
        }

        private Size GetReactionsSize()
        {
            if (_reactions.Count == 0) return Size.Empty;

            using (var g = CreateGraphics())
            {
                int totalWidth = 0;
                int maxHeight = 0;
                
                foreach (var reaction in _reactions)
                {
                    if (reaction.Value.Count > 0)
                    {
                        string text = $"{reaction.Key} {reaction.Value.Count}";
                        var size = TextRenderer.MeasureText(text, Font);
                        totalWidth += size.Width + 8; // 8 pixels padding between reactions
                        maxHeight = Math.Max(maxHeight, size.Height);
                    }
                }
                
                return new Size(totalWidth, maxHeight + 4); // 4 pixels top/bottom padding
            }
        }

        private string GetStatusIndicator()
        {
            if (_isRead)
                return "✓✓"; // Double checkmark for read 
            else if (_isDelivered)
                return "✓";  // Single checkmark for delivered
            else
                return "•";  // Bullet point for sent but not delivered
        }

        public void InvalidateMeasure()
        {
            // Use MaximumSize if set, otherwise fall back to parent width or default
            int maxWidth = MaximumSize.Width > 0 ? MaximumSize.Width : (Parent?.Width ?? 400);
            Size = GetPreferredSize(new Size(maxWidth, int.MaxValue));
            Invalidate();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int contentWidth;
            int contentHeight;

            if (_bubbleImage != null && _messageType != "deleted")
            {
                // Size for image
                contentWidth = Math.Min(_bubbleImage.Width, 250); // Max width 250px
                contentHeight = (int)((float)contentWidth / _bubbleImage.Width * _bubbleImage.Height);
            }
            else
            {
                // Calculate available width for text, respecting MaximumSize and padding
                int maxTextWidth = proposedSize.Width - PaddingHorizontal * 2;
                
                // Apply MaximumSize constraint if set
                if (MaximumSize.Width > 0)
                {
                    maxTextWidth = Math.Min(maxTextWidth, MaximumSize.Width - PaddingHorizontal * 2);
                }
                
                // Ensure minimum width for "Deleted message" text
                int minWidth = _messageType == "deleted" ? 120 : 50; // Increased minimum for better readability
                maxTextWidth = Math.Max(maxTextWidth, minWidth);

                // Measure main text with proper wrapping constraints
                var textSize = TextRenderer.MeasureText(_bubbleText, Font,
                                                        new Size(maxTextWidth, int.MaxValue),
                                                        TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                
                // Add a small buffer to account for TextRenderer measurement inaccuracies
                // This helps prevent text cutoff issues
                textSize.Width += 2;
                textSize.Height += 1;
                
                // Handle edge case where a single word is longer than maxTextWidth
                if (textSize.Width > maxTextWidth && !string.IsNullOrWhiteSpace(_bubbleText))
                {
                    // Allow bubble to grow slightly wider for very long words, but cap it
                    int maxAllowedWidth = MaximumSize.Width > 0 ? MaximumSize.Width - PaddingHorizontal * 2 : maxTextWidth + 100;
                    var singleWordSize = TextRenderer.MeasureText(_bubbleText, Font, 
                                                                new Size(maxAllowedWidth, int.MaxValue),
                                                                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                    if (singleWordSize.Width <= maxAllowedWidth)
                    {
                        textSize = singleWordSize;
                        textSize.Width += 2; // Add buffer here too
                        textSize.Height += 1;
                        maxTextWidth = singleWordSize.Width;
                    }
                }
                
                contentWidth = Math.Max(textSize.Width, minWidth);
                contentHeight = textSize.Height;
            }

            // Measure timestamp string with edited indicator (except for welcome messages)
            int finalWidth;
            int finalHeight;
            
            if (_messageType == "welcome")
            {
                // No timestamp for welcome messages
                finalWidth = contentWidth + PaddingHorizontal * 2;
                finalHeight = contentHeight + PaddingVertical * 2;
            }
            else
            {
                // Calculate reactions size
                var reactionsSize = GetReactionsSize();
                int reactionsHeight = reactionsSize.Height > 0 ? reactionsSize.Height + 4 : 0; // 4 pixels spacing

                // Only show timestamp if no reactions are present
                int timestampHeight = 0;
                int timestampWidth = 0;
                
                if (reactionsHeight == 0) // No reactions, show timestamp
                {
                    string timeStr = _timestamp.ToString("hh:mm tt");
                    string status = _isMine ? GetStatusIndicator() : string.Empty;
                    string editedIndicator = _isEdited ? " • edited" : "";
                    string timestampText = $"{timeStr}{editedIndicator}".Trim();
                    
                    // Measure timestamp and status separately for better accuracy
                    var timestampSize = TextRenderer.MeasureText(timestampText, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
                    
                    int statusWidth = 0;
                    if (!string.IsNullOrEmpty(status))
                    {
                        using (var statusFont = new Font("Segoe UI", Font.Size, FontStyle.Regular))
                        using (var g = CreateGraphics())
                        {
                            var statusSize = g.MeasureString(status, statusFont);
                            statusWidth = (int)statusSize.Width + 5; // 5 pixels spacing
                        }
                    }
                    
                    timestampHeight = timestampSize.Height + 5;
                    timestampWidth = timestampSize.Width + statusWidth;
                }

                finalWidth = Math.Max(contentWidth, Math.Max(timestampWidth, reactionsSize.Width)) + PaddingHorizontal * 2;
                finalHeight = contentHeight + PaddingVertical * 2 + timestampHeight + reactionsHeight;
                
                // Handle constrained width for non-welcome messages
                if (MaximumSize.Width > 0 && finalWidth > MaximumSize.Width)
                {
                    finalWidth = MaximumSize.Width;
                    
                    // If we had to constrain the width, re-measure text to ensure it fits
                    if (_bubbleImage == null || _messageType == "deleted")
                    {
                        int constrainedTextWidth = finalWidth - PaddingHorizontal * 2;
                        var constrainedTextSize = TextRenderer.MeasureText(_bubbleText, Font,
                                                                new Size(constrainedTextWidth, int.MaxValue),
                                                                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                        
                        // Add buffer for measurement accuracy
                        constrainedTextSize.Height += 1;
                        
                        // Recalculate height with constrained width
                        finalHeight = constrainedTextSize.Height + PaddingVertical * 2 + timestampHeight + reactionsHeight;
                    }
                }
            }
            
            // Handle constrained width for welcome messages separately
            if (_messageType == "welcome" && MaximumSize.Width > 0 && finalWidth > MaximumSize.Width)
            {
                finalWidth = MaximumSize.Width;
                
                // If we had to constrain the width, re-measure text to ensure it fits
                if (_bubbleImage == null || _messageType == "deleted")
                {
                    int constrainedTextWidth = finalWidth - PaddingHorizontal * 2;
                    var constrainedTextSize = TextRenderer.MeasureText(_bubbleText, Font,
                                                            new Size(constrainedTextWidth, int.MaxValue),
                                                            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                    
                    // Add buffer for measurement accuracy
                    constrainedTextSize.Height += 1;
                    
                    // Recalculate height with constrained width (no timestamp)
                    finalHeight = constrainedTextSize.Height + PaddingVertical * 2;
                }
            }
            
            if (MaximumSize.Height > 0)
            {
                finalHeight = Math.Min(finalHeight, MaximumSize.Height);
            }

            return new Size(finalWidth, finalHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Color back, border;
            
            if (_isDarkMode)
            {
                // Dark mode colors
                back = _isMine ? Color.FromArgb(127, 140, 170) : Color.FromArgb(51, 52, 70); // #7F8CAA : #333446
                border = _isMine ? Color.FromArgb(184, 207, 206) : Color.FromArgb(127, 140, 170); // #B8CFCE : #7F8CAA
                
                // Special styling for deleted messages in dark mode
                if (_messageType == "deleted")
                {
                    back = Color.FromArgb(70, 70, 70);
                    border = Color.FromArgb(100, 100, 100);
                }

                // Special styling for pinned messages in dark mode
                if (_isPinned)
                {
                    back = _isMine ? Color.FromArgb(144, 157, 177) : Color.FromArgb(68, 69, 87); // Slightly lighter variants
                    border = Color.FromArgb(255, 193, 7); // Keep gold border for pinned messages
                }
            }
            else
            {
                // Light mode colors (original)
                back = _isMine ? Color.FromArgb(220, 235, 255) : Color.White;
                border = _isMine ? Color.FromArgb(180, 200, 230) : Color.FromArgb(210, 210, 210);

                // Special styling for deleted messages
                if (_messageType == "deleted")
                {
                    back = Color.FromArgb(245, 245, 245);
                    border = Color.FromArgb(200, 200, 200);
                }

                // Special styling for pinned messages
                if (_isPinned)
                {
                    back = _isMine ? Color.FromArgb(255, 248, 220) : Color.FromArgb(255, 252, 240); // Light yellow/gold tint
                    border = Color.FromArgb(255, 193, 7); // Gold border for pinned messages
                }
            }

            // Calculate bottom reserved area based on whether we have reactions or timestamp (except for welcome messages)
            int bottomReserve = 0;
            
            if (_messageType != "welcome")
            {
                var reactionsSize = GetReactionsSize();
                bool hasReactions = reactionsSize.Height > 0;
                
                if (hasReactions)
                {
                    bottomReserve = reactionsSize.Height + 8; // 4 pixels spacing + 4 pixels bottom margin
                }
                else
                {
                    // Reserve space for timestamp
                    string timeStr = _timestamp.ToString("hh:mm tt");
                    string status = _isMine ? GetStatusIndicator() : string.Empty;
                    string editedIndicator = _isEdited ? " • edited" : "";
                    string timestampText = $"{timeStr}{editedIndicator}".Trim();
                    
                    var timestampSize = TextRenderer.MeasureText(timestampText, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
                    
                    int statusHeight = 0;
                    if (!string.IsNullOrEmpty(status))
                    {
                        using (var statusFont = new Font("Segoe UI", Font.Size, FontStyle.Regular))
                        using (var g = CreateGraphics())
                        {
                            var statusSize = g.MeasureString(status, statusFont);
                            statusHeight = (int)statusSize.Height;
                        }
                    }
                    
                    bottomReserve = Math.Max(timestampSize.Height, statusHeight) + 4;
                }
            }

            var contentRect = new Rectangle(0, 0, Width - 1, Height - 1 - bottomReserve);

            // Draw bubble background and content
            using (GraphicsPath path = GetRoundedRectPath(contentRect, CornerRadius))
            {
                // Background
                using (SolidBrush brush = new SolidBrush(back))
                {
                    e.Graphics.FillPath(brush, path);
                }

                // For deleted messages, always show text even if there was an image before
                if (_bubbleImage != null && _messageType != "deleted")
                {
                    // Set clip only for images to keep them within rounded corners
                    e.Graphics.SetClip(path);
                    
                    // Draw image, scaled to fit
                    var imageRect = new Rectangle(PaddingHorizontal, PaddingVertical, contentRect.Width - PaddingHorizontal * 2, contentRect.Height - PaddingVertical * 2);
                    e.Graphics.DrawImage(_bubbleImage, imageRect);
                    
                    e.Graphics.ResetClip();
                }
                else
                {
                    // Draw main text WITHOUT clipping to avoid text cutoff
                    // Calculate text rectangle exactly the same way as in GetPreferredSize
                    int availableTextWidth = contentRect.Width - PaddingHorizontal * 2;
                    int availableTextHeight = contentRect.Height - PaddingVertical * 2;
                    
                    // Apply MaximumSize constraint if set (same logic as in GetPreferredSize)
                    if (MaximumSize.Width > 0)
                    {
                        availableTextWidth = Math.Min(availableTextWidth, MaximumSize.Width - PaddingHorizontal * 2);
                    }
                    
                    var textRect = new Rectangle(PaddingHorizontal, PaddingVertical, 
                                               availableTextWidth, availableTextHeight);
                    
                    Color textColor;
                    if (_messageType == "deleted")
                    {
                        textColor = _isDarkMode ? Color.FromArgb(150, 150, 150) : Color.Gray;
                    }
                    else
                    {
                        textColor = _isDarkMode ? Color.White : ForeColor;
                    }
                    
                    // Use the same text formatting flags as in measurement for consistency
                    TextRenderer.DrawText(e.Graphics, _bubbleText, Font, textRect, textColor, 
                                        TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                }

                // Border (draw after text to ensure border is visible)
                using (Pen pen = new Pen(border))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }

            // Draw pin indicator for pinned messages
            if (_isPinned)
            {
                DrawPinIndicator(e.Graphics);
            }

            // Draw timestamp and status for non-welcome messages
            if (_messageType != "welcome")
            {
                var reactionsSize = GetReactionsSize();
                bool hasReactions = reactionsSize.Height > 0;
                
                // Only draw timestamp if no reactions are present
                if (!hasReactions)
                {
                    string timeStr = _timestamp.ToString("hh:mm tt");
                    string status = _isMine ? GetStatusIndicator() : string.Empty;
                    string editedIndicator = _isEdited ? " • edited" : "";
                    string timestampText = $"{timeStr}{editedIndicator}".Trim();

                    using (var timestampBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
                    using (var statusBrush = new SolidBrush(Color.FromArgb(100, 0, 100, 0))) // Slightly green for status
                    using (var statusFont = new Font("Segoe UI", Font.Size, FontStyle.Regular)) // Use Segoe UI for better Unicode support
                    {
                        var timestampSize = e.Graphics.MeasureString(timestampText, Font);
                        var statusSize = string.IsNullOrEmpty(status) ? SizeF.Empty : e.Graphics.MeasureString(status, statusFont);
                        
                        int x = _isMine ? PaddingHorizontal : Width - (int)(timestampSize.Width + statusSize.Width + 5) - PaddingHorizontal;
                        int y = Height - (int)Math.Max(timestampSize.Height, statusSize.Height) - PaddingVertical;

                        // Draw timestamp
                        e.Graphics.DrawString(timestampText, Font, timestampBrush, x, y);
                        
                        // Draw status indicator with better font
                        if (!string.IsNullOrEmpty(status))
                        {
                            int statusX = x + (int)timestampSize.Width + 5;
                            e.Graphics.DrawString(status, statusFont, statusBrush, statusX, y);
                        }
                    }
                }
                
                // Draw reactions
                DrawReactions(e.Graphics);
            }
        }

        private GraphicsPath GetRoundedRectPath(Rectangle rect, int radius)
        {
            int diameter = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(rect.Left, rect.Top, diameter, diameter, 180, 90);
            path.AddLine(rect.Left + radius, rect.Top, rect.Right - radius, rect.Top);
            path.AddArc(rect.Right - diameter, rect.Top, diameter, diameter, 270, 90);
            path.AddLine(rect.Right, rect.Top + radius, rect.Right, rect.Bottom - radius);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddLine(rect.Right - radius, rect.Bottom, rect.Left + radius, rect.Bottom);
            path.AddArc(rect.Left, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.AddLine(rect.Left, rect.Bottom - radius, rect.Left, rect.Top + radius);
            path.CloseFigure();
            return path;
        }

        private void DrawReactions(Graphics g)
        {
            var reactionsSize = GetReactionsSize();
            if (reactionsSize.IsEmpty) return;

            int x = 10; // Assuming a default x position for reactions
            int y = Height - reactionsSize.Height - 10; // Assuming a default y position for reactions

            // Draw reactions
            foreach (var reaction in _reactions)
            {
                if (reaction.Value.Count > 0)
                {
                    string text = $"{reaction.Key} {reaction.Value.Count}";
                    var size = TextRenderer.MeasureText(text, Font);
                    var reactionRect = new Rectangle(x, y, size.Width, size.Height);
                    TextRenderer.DrawText(g, text, Font, reactionRect, ForeColor, TextFormatFlags.NoPadding);
                    x += size.Width + 8; // 8 pixels padding between reactions
                }
            }
        }

        private void DrawPinIndicator(Graphics g)
        {
            // Draw a pin icon in the top-right corner
            int pinSize = 16;
            int margin = 8;
            int x = Width - pinSize - margin;
            int y = margin;

            // Use a simple pin emoji or draw a custom pin shape
            using (var pinBrush = new SolidBrush(Color.FromArgb(255, 193, 7))) // Gold color
            using (var pinFont = new Font("Segoe UI Emoji", 12, FontStyle.Regular))
            {
                // Draw pin emoji
                g.DrawString("📌", pinFont, pinBrush, x, y);
            }

            // Set up tooltip for pin information
            UpdatePinTooltip();
        }

        private void UpdatePinTooltip()
        {
            if (_toolTip == null) return; // Tooltip not initialized yet

            if (_isPinned && !string.IsNullOrEmpty(_pinnedBy) && _pinnedAt.HasValue)
            {
                string tooltip = $"Pinned by {_pinnedBy} on {_pinnedAt.Value:MMM dd, HH:mm}";
                _toolTip.SetToolTip(this, tooltip);
            }
            else
            {
                _toolTip.SetToolTip(this, null); // Remove tooltip
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toolTip?.Dispose();
            }
            base.Dispose(disposing);
        }

        // Debug method to help diagnose text fitting issues
        public void DebugTextMeasurement()
        {
            if (string.IsNullOrEmpty(_bubbleText)) return;
            
            int maxWidth = MaximumSize.Width > 0 ? MaximumSize.Width : (Parent?.Width ?? 400);
            int maxTextWidth = maxWidth - PaddingHorizontal * 2;
            
            var textSize = TextRenderer.MeasureText(_bubbleText, Font,
                                                  new Size(maxTextWidth, int.MaxValue),
                                                  TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            
            System.Console.WriteLine($"Debug MessageBubble - Text: '{_bubbleText}'");
            System.Console.WriteLine($"  MaxWidth: {maxWidth}, MaxTextWidth: {maxTextWidth}");
            System.Console.WriteLine($"  Measured Size: {textSize.Width}x{textSize.Height}");
            System.Console.WriteLine($"  Bubble Size: {Width}x{Height}");
            System.Console.WriteLine($"  MaximumSize: {MaximumSize.Width}x{MaximumSize.Height}");
        }
    }

    // Event args for message edit
    public class MessageEditEventArgs : EventArgs
    {
        public int MessageId { get; }
        public string CurrentContent { get; }

        public MessageEditEventArgs(int messageId, string currentContent)
        {
            MessageId = messageId;
            CurrentContent = currentContent;
        }
    }

    // Event args for message delete
    public class MessageDeleteEventArgs : EventArgs
    {
        public int MessageId { get; }

        public MessageDeleteEventArgs(int messageId)
        {
            MessageId = messageId;
        }
    }

    // Event args for message reactions
    public class ReactionEventArgs : EventArgs
    {
        public int MessageId { get; }
        public string Emoji { get; }
        public string Username { get; }

        public ReactionEventArgs(int messageId, string emoji, string username)
        {
            MessageId = messageId;
            Emoji = emoji;
            Username = username;
        }
    }

    // Event args for message pin/unpin
    public class MessagePinEventArgs : EventArgs
    {
        public int MessageId { get; }

        public MessagePinEventArgs(int messageId)
        {
            MessageId = messageId;
        }
    }
} 
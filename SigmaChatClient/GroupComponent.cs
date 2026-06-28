using System;
using System.Drawing;
using System.Windows.Forms;

namespace SigmaChat
{
    public partial class GroupComponent : UserControl
    {
        private GroupInfo _groupInfo;
        private bool _isSelected = false;
        private readonly Color _normalBackColor = Color.FromArgb(255, 242, 224);
        private readonly Color _selectedBackColor = Color.FromArgb(162, 170, 219);
        private readonly Color _hoverBackColor = Color.FromArgb(245, 235, 215);

        public event EventHandler GroupSelected;
        public event EventHandler GroupDoubleClicked;

        public GroupInfo GroupInfo
        {
            get => _groupInfo;
            set
            {
                _groupInfo = value;
                UpdateDisplay();
            }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                UpdateSelection();
            }
        }

        public GroupComponent()
        {
            InitializeComponent();
            SetupComponent();
        }

        public GroupComponent(GroupInfo groupInfo)
        {
            InitializeComponent();
            SetupComponent();
            GroupInfo = groupInfo;
        }

        private void SetupComponent()
        {
            this.Size = new Size(280, 70);
            this.Margin = new Padding(0, 2, 0, 2);
            this.Padding = new Padding(8);
            this.BackColor = _normalBackColor;
            this.Cursor = Cursors.Hand;

            CreateControls();
            SetupEventHandlers();
        }

        private void CreateControls()
        {
            // Group Icon/Avatar (placeholder circle)
            pictureBoxGroupIcon = new PictureBox
            {
                Size = new Size(45, 45),
                Location = new Point(8, 12),
                BackColor = Color.FromArgb(100, 150, 200),
                BorderStyle = BorderStyle.None,
                SizeMode = PictureBoxSizeMode.CenterImage
            };
            
            // Make it circular
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddEllipse(0, 0, pictureBoxGroupIcon.Width, pictureBoxGroupIcon.Height);
            pictureBoxGroupIcon.Region = new Region(path);
            
            this.Controls.Add(pictureBoxGroupIcon);

            // Group Name Label
            labelGroupName = new Label
            {
                Location = new Point(62, 8),
                Size = new Size(180, 20),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 70, 70),
                BackColor = Color.Transparent,
                AutoEllipsis = true
            };
            this.Controls.Add(labelGroupName);

            // Member Count and Admin Status
            labelMemberInfo = new Label
            {
                Location = new Point(62, 26),
                Size = new Size(180, 16),
                Font = new Font("Segoe UI", 8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 100, 100),
                BackColor = Color.Transparent,
                AutoEllipsis = true
            };
            this.Controls.Add(labelMemberInfo);

            // Last Message Preview
            labelLastMessage = new Label
            {
                Location = new Point(62, 42),
                Size = new Size(180, 16),
                Font = new Font("Segoe UI", 8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(120, 120, 120),
                BackColor = Color.Transparent,
                AutoEllipsis = true
            };
            this.Controls.Add(labelLastMessage);

            // Admin Crown Icon (shown if user is admin)
            labelAdminIcon = new Label
            {
                Location = new Point(245, 8),
                Size = new Size(20, 20),
                Font = new Font("Segoe UI", 12F, FontStyle.Regular),
                ForeColor = Color.FromArgb(255, 165, 0), // Gold color
                BackColor = Color.Transparent,
                Text = "👑",
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            this.Controls.Add(labelAdminIcon);

            // Private Group Icon
            labelPrivateIcon = new Label
            {
                Location = new Point(245, 30),
                Size = new Size(20, 20),
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                ForeColor = Color.FromArgb(150, 150, 150),
                BackColor = Color.Transparent,
                Text = "🔒",
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            this.Controls.Add(labelPrivateIcon);
        }

        private void SetupEventHandlers()
        {
            // Mouse events for the main control
            this.MouseEnter += GroupComponent_MouseEnter;
            this.MouseLeave += GroupComponent_MouseLeave;
            this.Click += GroupComponent_Click;
            this.DoubleClick += GroupComponent_DoubleClick;

            // Add mouse events to all child controls so they bubble up
            foreach (Control control in this.Controls)
            {
                control.MouseEnter += GroupComponent_MouseEnter;
                control.MouseLeave += GroupComponent_MouseLeave;
                control.Click += GroupComponent_Click;
                control.DoubleClick += GroupComponent_DoubleClick;
            }
        }

        private void UpdateDisplay()
        {
            if (_groupInfo == null) return;

            // Update group name
            labelGroupName.Text = _groupInfo.Name;

            // Update member info
            var memberText = $"{_groupInfo.MemberCount} member{(_groupInfo.MemberCount != 1 ? "s" : "")}";
            if (_groupInfo.IsAdmin)
            {
                memberText += " • Admin";
            }
            labelMemberInfo.Text = memberText;

            // Update last message
            if (!string.IsNullOrEmpty(_groupInfo.LastMessage))
            {
                var timeAgo = GetTimeAgo(_groupInfo.LastMessageAt ?? DateTime.Now);
                labelLastMessage.Text = $"{_groupInfo.LastMessage} • {timeAgo}";
            }
            else
            {
                labelLastMessage.Text = "No messages yet";
            }

            // Show/hide admin crown
            labelAdminIcon.Visible = _groupInfo.IsAdmin;

            // Show/hide private icon
            labelPrivateIcon.Visible = _groupInfo.IsPrivate;

            // Update group icon background color based on group name hash
            var hashCode = _groupInfo.Name.GetHashCode();
            var colors = new[]
            {
                Color.FromArgb(100, 150, 200), // Blue
                Color.FromArgb(150, 100, 200), // Purple
                Color.FromArgb(200, 100, 150), // Pink
                Color.FromArgb(100, 200, 150), // Green
                Color.FromArgb(200, 150, 100), // Orange
                Color.FromArgb(150, 200, 100), // Lime
            };
            pictureBoxGroupIcon.BackColor = colors[Math.Abs(hashCode) % colors.Length];

            // Add group name initial as text
            var initial = !string.IsNullOrEmpty(_groupInfo.Name) ? _groupInfo.Name[0].ToString().ToUpper() : "G";
            pictureBoxGroupIcon.Image?.Dispose();
            pictureBoxGroupIcon.Image = CreateTextImage(initial, pictureBoxGroupIcon.Size, Color.White, new Font("Segoe UI", 16F, FontStyle.Bold));
        }

        private Image CreateTextImage(string text, Size size, Color textColor, Font font)
        {
            var bitmap = new Bitmap(size.Width, size.Height);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

                var stringFormat = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };

                using (var brush = new SolidBrush(textColor))
                {
                    graphics.DrawString(text, font, brush, new RectangleF(0, 0, size.Width, size.Height), stringFormat);
                }
            }
            return bitmap;
        }

        private void UpdateSelection()
        {
            if (_isSelected)
            {
                this.BackColor = _selectedBackColor;
                labelGroupName.ForeColor = Color.White;
                labelMemberInfo.ForeColor = Color.FromArgb(220, 220, 220);
                labelLastMessage.ForeColor = Color.FromArgb(200, 200, 200);
            }
            else
            {
                this.BackColor = _normalBackColor;
                labelGroupName.ForeColor = Color.FromArgb(70, 70, 70);
                labelMemberInfo.ForeColor = Color.FromArgb(100, 100, 100);
                labelLastMessage.ForeColor = Color.FromArgb(120, 120, 120);
            }
        }

        private void GroupComponent_MouseEnter(object sender, EventArgs e)
        {
            if (!_isSelected)
            {
                this.BackColor = _hoverBackColor;
            }
        }

        private void GroupComponent_MouseLeave(object sender, EventArgs e)
        {
            if (!_isSelected)
            {
                this.BackColor = _normalBackColor;
            }
        }

        private void GroupComponent_Click(object sender, EventArgs e)
        {
            GroupSelected?.Invoke(this, EventArgs.Empty);
        }

        private void GroupComponent_DoubleClick(object sender, EventArgs e)
        {
            GroupDoubleClicked?.Invoke(this, EventArgs.Empty);
        }

        private string GetTimeAgo(DateTime dateTime)
        {
            var timeSpan = DateTime.Now - dateTime;

            if (timeSpan.TotalMinutes < 1)
                return "now";
            if (timeSpan.TotalMinutes < 60)
                return $"{(int)timeSpan.TotalMinutes}m";
            if (timeSpan.TotalHours < 24)
                return $"{(int)timeSpan.TotalHours}h";
            if (timeSpan.TotalDays < 30)
                return $"{(int)timeSpan.TotalDays}d";
            if (timeSpan.TotalDays < 365)
                return dateTime.ToString("MMM d");
            
            return dateTime.ToString("MMM d, yyyy");
        }

        public void UpdateLastMessage(string message, DateTime? timestamp)
        {
            if (_groupInfo != null)
            {
                _groupInfo.LastMessage = message;
                _groupInfo.LastMessageAt = timestamp;
                
                if (!string.IsNullOrEmpty(message) && timestamp.HasValue)
                {
                    var timeAgo = GetTimeAgo(timestamp.Value);
                    labelLastMessage.Text = $"{message} • {timeAgo}";
                }
                else
                {
                    labelLastMessage.Text = "No messages yet";
                }
            }
        }

        public void UpdateMemberCount(int newCount)
        {
            if (_groupInfo != null)
            {
                _groupInfo.MemberCount = newCount;
                var memberText = $"{newCount} member{(newCount != 1 ? "s" : "")}";
                if (_groupInfo.IsAdmin)
                {
                    memberText += " • Admin";
                }
                labelMemberInfo.Text = memberText;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                pictureBoxGroupIcon?.Image?.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Controls Declaration
        private PictureBox pictureBoxGroupIcon;
        private Label labelGroupName;
        private Label labelMemberInfo;
        private Label labelLastMessage;
        private Label labelAdminIcon;
        private Label labelPrivateIcon;
        #endregion
    }
} 
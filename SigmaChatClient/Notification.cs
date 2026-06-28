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
    public partial class Notification : Form
    {
        private Timer autoCloseTimer;
        private Dashboard parentDashboard;
        private string senderUsername;
        private bool isGroupNotification;
        
        public Notification(string username, string message, Dashboard parent = null, bool isGroup = false)
        {
            InitializeComponent();
            this.parentDashboard = parent;
            this.senderUsername = username;
            this.isGroupNotification = isGroup;
            
            // Set the content
            this.username.Text = username;
            this.message.Text = TruncateMessage(message, 50);
            
            // Setup form properties
            SetupNotificationForm();
            
            // Setup auto-close timer
            SetupAutoCloseTimer();
            
            // Setup events
            SetupEvents();
        }
        
        private void SetupNotificationForm()
        {
            // Form properties for a modern notification
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            
            // Position at bottom-right of screen
            var workingArea = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(
                workingArea.Right - this.Width - 10,
                workingArea.Bottom - this.Height - 10
            );
            
            // Add subtle shadow effect
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.FromArgb(248, 248, 248);
            
            // Add border
            this.Paint += NotificationForm_Paint;
            
            // Animate the notification sliding in
            AnimateSlideIn();
        }
        
        private void SetupAutoCloseTimer()
        {
            autoCloseTimer = new Timer();
            autoCloseTimer.Interval = 4000; // 4 seconds
            autoCloseTimer.Tick += AutoCloseTimer_Tick;
            autoCloseTimer.Start();
        }
        
        private void SetupEvents()
        {
            // Click anywhere on the form to open chat
            this.Click += NotificationForm_Click;
            this.username.Click += NotificationForm_Click;
            this.message.Click += NotificationForm_Click;
            
            // Hover effects
            this.MouseEnter += NotificationForm_MouseEnter;
            this.MouseLeave += NotificationForm_MouseLeave;
        }
        
        private void NotificationForm_Paint(object sender, PaintEventArgs e)
        {
            // Draw border
            using (var pen = new Pen(Color.FromArgb(162, 170, 219), 2))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
            }
        }
        
        private void AnimateSlideIn()
        {
            var workingArea = Screen.PrimaryScreen.WorkingArea;
            var targetLocation = new Point(
                workingArea.Right - this.Width - 10,
                workingArea.Bottom - this.Height - 10
            );
            
            // Start from off-screen right
            this.Location = new Point(workingArea.Right, targetLocation.Y);
            
            var slideTimer = new Timer();
            slideTimer.Interval = 20;
            var steps = 0;
            var totalSteps = 15;
            
            slideTimer.Tick += (s, e) =>
            {
                steps++;
                var progress = (double)steps / totalSteps;
                
                // Ease-out animation
                progress = 1 - Math.Pow(1 - progress, 3);
                
                var currentX = (int)(workingArea.Right - (progress * (this.Width + 10)));
                this.Location = new Point(currentX, targetLocation.Y);
                
                if (steps >= totalSteps)
                {
                    this.Location = targetLocation;
                    slideTimer.Stop();
                    slideTimer.Dispose();
                }
            };
            
            slideTimer.Start();
        }
        
        private void AnimateSlideOut(Action onComplete = null)
        {
            var workingArea = Screen.PrimaryScreen.WorkingArea;
            var startLocation = this.Location;
            
            var slideTimer = new Timer();
            slideTimer.Interval = 20;
            var steps = 0;
            var totalSteps = 10;
            
            slideTimer.Tick += (s, e) =>
            {
                steps++;
                var progress = (double)steps / totalSteps;
                
                // Ease-in animation
                progress = Math.Pow(progress, 2);
                
                var currentX = (int)(startLocation.X + (progress * (this.Width + 20)));
                this.Location = new Point(currentX, startLocation.Y);
                
                if (steps >= totalSteps)
                {
                    slideTimer.Stop();
                    slideTimer.Dispose();
                    onComplete?.Invoke();
                }
            };
            
            slideTimer.Start();
        }
        
        private void AutoCloseTimer_Tick(object sender, EventArgs e)
        {
            autoCloseTimer.Stop();
            CloseNotification();
        }
        
        private void NotificationForm_Click(object sender, EventArgs e)
        {
            // Focus on the chat with this user/group
            if (parentDashboard != null && !string.IsNullOrEmpty(senderUsername))
            {
                if (isGroupNotification)
                {
                    // Select the group
                    parentDashboard.SelectGroupFromNotification(senderUsername);
                }
                else
                {
                    // Select the contact
                    parentDashboard.SelectContactFromNotification(senderUsername);
                }
                
                parentDashboard.Focus();
                parentDashboard.BringToFront();
                
                // Restore window if minimized
                if (parentDashboard.WindowState == FormWindowState.Minimized)
                {
                    parentDashboard.WindowState = FormWindowState.Normal;
                }
            }
            
            CloseNotification();
        }
        
        private void NotificationForm_MouseEnter(object sender, EventArgs e)
        {
            // Pause auto-close when hovering
            autoCloseTimer.Stop();
            this.BackColor = Color.FromArgb(240, 240, 245);
            this.Cursor = Cursors.Hand;
        }
        
        private void NotificationForm_MouseLeave(object sender, EventArgs e)
        {
            // Resume auto-close when not hovering
            autoCloseTimer.Start();
            this.BackColor = Color.FromArgb(248, 248, 248);
            this.Cursor = Cursors.Default;
        }
        
        private void CloseNotification()
        {
            AnimateSlideOut(() =>
            {
                if (!this.IsDisposed)
                {
                    this.Close();
                }
            });
        }
        
        private string TruncateMessage(string message, int maxLength)
        {
            if (string.IsNullOrEmpty(message) || message.Length <= maxLength)
                return message;
            
            return message.Substring(0, maxLength - 3) + "...";
        }
    }
}

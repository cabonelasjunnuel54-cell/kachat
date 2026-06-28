namespace SigmaChat
{
    partial class Dashboard
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Dashboard));
            this.panelSidebar = new System.Windows.Forms.Panel();
            this.buttonNewChat = new System.Windows.Forms.Button();
            this.textBoxSearch = new System.Windows.Forms.TextBox();
            this.labelContactsHeader = new System.Windows.Forms.Label();
            this.listBoxContacts = new System.Windows.Forms.ListBox();
            this.panelUserInfo = new System.Windows.Forms.Panel();
            this.buttonThemeToggle = new System.Windows.Forms.Button();
            this.buttonLogout = new System.Windows.Forms.Button();
            this.labelUserStatus = new System.Windows.Forms.Label();
            this.labelUserName = new System.Windows.Forms.Label();
            this.pictureBoxAvatar = new System.Windows.Forms.PictureBox();
            this.panelMain = new System.Windows.Forms.Panel();
            this.panelChatHeader = new System.Windows.Forms.Panel();
            this.buttonChatMenu = new System.Windows.Forms.Button();
            this.labelChatStatus = new System.Windows.Forms.Label();
            this.labelChatName = new System.Windows.Forms.Label();
            this.pictureBoxChatAvatar = new System.Windows.Forms.PictureBox();
            this.panelMessageInput = new System.Windows.Forms.Panel();
            this.buttonAttach = new System.Windows.Forms.Button();
            this.buttonSend = new System.Windows.Forms.Button();
            this.textBoxMessage = new System.Windows.Forms.TextBox();
            this.panelChatArea = new System.Windows.Forms.Panel();
            this.panelSidebar.SuspendLayout();
            this.panelUserInfo.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxAvatar)).BeginInit();
            this.panelMain.SuspendLayout();
            this.panelChatHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxChatAvatar)).BeginInit();
            this.panelMessageInput.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelSidebar
            // 
            this.panelSidebar.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(34)))), ((int)(((byte)(77)))));
            this.panelSidebar.Controls.Add(this.buttonNewChat);
            this.panelSidebar.Controls.Add(this.textBoxSearch);
            this.panelSidebar.Controls.Add(this.labelContactsHeader);
            this.panelSidebar.Controls.Add(this.listBoxContacts);
            this.panelSidebar.Controls.Add(this.panelUserInfo);
            this.panelSidebar.Dock = System.Windows.Forms.DockStyle.Left;
            this.panelSidebar.Location = new System.Drawing.Point(0, 0);
            this.panelSidebar.Name = "panelSidebar";
            this.panelSidebar.Size = new System.Drawing.Size(300, 700);
            this.panelSidebar.TabIndex = 0;
            // 
            // buttonNewChat
            // 
            this.buttonNewChat.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonNewChat.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(93)))), ((int)(((byte)(14)))), ((int)(((byte)(65)))));
            this.buttonNewChat.FlatAppearance.BorderSize = 0;
            this.buttonNewChat.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonNewChat.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonNewChat.ForeColor = System.Drawing.Color.White;
            this.buttonNewChat.Location = new System.Drawing.Point(220, 130);
            this.buttonNewChat.Name = "buttonNewChat";
            this.buttonNewChat.Size = new System.Drawing.Size(70, 25);
            this.buttonNewChat.TabIndex = 4;
            this.buttonNewChat.Text = "🔍 Search";
            this.buttonNewChat.UseVisualStyleBackColor = false;
            this.buttonNewChat.Click += new System.EventHandler(this.buttonNewChat_Click);
            this.buttonNewChat.MouseEnter += new System.EventHandler(this.buttonNewChat_MouseEnter);
            this.buttonNewChat.MouseLeave += new System.EventHandler(this.buttonNewChat_MouseLeave);
            // 
            // textBoxSearch
            // 
            this.textBoxSearch.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxSearch.BackColor = System.Drawing.Color.White;
            this.textBoxSearch.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBoxSearch.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.textBoxSearch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(100)))), ((int)(((byte)(100)))));
            this.textBoxSearch.Location = new System.Drawing.Point(15, 130);
            this.textBoxSearch.Name = "textBoxSearch";
            this.textBoxSearch.Size = new System.Drawing.Size(195, 25);
            this.textBoxSearch.TabIndex = 3;
            this.textBoxSearch.Text = "Search chats...";
            this.textBoxSearch.TextChanged += new System.EventHandler(this.textBoxSearch_TextChanged);
            this.textBoxSearch.Enter += new System.EventHandler(this.textBoxSearch_Enter);
            this.textBoxSearch.Leave += new System.EventHandler(this.textBoxSearch_Leave);
            // 
            // labelContactsHeader
            // 
            this.labelContactsHeader.AutoSize = true;
            this.labelContactsHeader.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelContactsHeader.ForeColor = System.Drawing.Color.White;
            this.labelContactsHeader.Location = new System.Drawing.Point(15, 95);
            this.labelContactsHeader.Name = "labelContactsHeader";
            this.labelContactsHeader.Size = new System.Drawing.Size(60, 25);
            this.labelContactsHeader.TabIndex = 2;
            this.labelContactsHeader.Text = "Chats";
            // 
            // listBoxContacts
            // 
            this.listBoxContacts.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.listBoxContacts.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(242)))), ((int)(((byte)(224)))));
            this.listBoxContacts.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.listBoxContacts.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.listBoxContacts.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.listBoxContacts.ItemHeight = 20;
            this.listBoxContacts.Location = new System.Drawing.Point(10, 200);
            this.listBoxContacts.Name = "listBoxContacts";
            this.listBoxContacts.Size = new System.Drawing.Size(280, 480);
            this.listBoxContacts.TabIndex = 1;
            this.listBoxContacts.SelectedIndexChanged += new System.EventHandler(this.listBoxContacts_SelectedIndexChanged);
            // 
            // panelUserInfo
            // 
            this.panelUserInfo.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(21)))), ((int)(((byte)(62)))));
            this.panelUserInfo.Controls.Add(this.buttonThemeToggle);
            this.panelUserInfo.Controls.Add(this.buttonLogout);
            this.panelUserInfo.Controls.Add(this.labelUserStatus);
            this.panelUserInfo.Controls.Add(this.labelUserName);
            this.panelUserInfo.Controls.Add(this.pictureBoxAvatar);
            this.panelUserInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelUserInfo.Location = new System.Drawing.Point(0, 0);
            this.panelUserInfo.Name = "panelUserInfo";
            this.panelUserInfo.Size = new System.Drawing.Size(300, 80);
            this.panelUserInfo.TabIndex = 0;
            // 
            // buttonThemeToggle
            // 
            this.buttonThemeToggle.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonThemeToggle.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(93)))), ((int)(((byte)(14)))), ((int)(((byte)(65)))));
            this.buttonThemeToggle.FlatAppearance.BorderSize = 0;
            this.buttonThemeToggle.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonThemeToggle.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonThemeToggle.ForeColor = System.Drawing.Color.White;
            this.buttonThemeToggle.Location = new System.Drawing.Point(235, 15);
            this.buttonThemeToggle.Name = "buttonThemeToggle";
            this.buttonThemeToggle.Size = new System.Drawing.Size(55, 25);
            this.buttonThemeToggle.TabIndex = 3;
            this.buttonThemeToggle.Text = "🌙";
            this.buttonThemeToggle.UseVisualStyleBackColor = false;
            this.buttonThemeToggle.Click += new System.EventHandler(this.buttonThemeToggle_Click);
            this.buttonThemeToggle.MouseEnter += new System.EventHandler(this.buttonThemeToggle_MouseEnter);
            this.buttonThemeToggle.MouseLeave += new System.EventHandler(this.buttonThemeToggle_MouseLeave);
            // 
            // buttonLogout
            // 
            this.buttonLogout.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonLogout.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(93)))), ((int)(((byte)(14)))), ((int)(((byte)(65)))));
            this.buttonLogout.FlatAppearance.BorderSize = 0;
            this.buttonLogout.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonLogout.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonLogout.ForeColor = System.Drawing.Color.White;
            this.buttonLogout.Location = new System.Drawing.Point(235, 45);
            this.buttonLogout.Name = "buttonLogout";
            this.buttonLogout.Size = new System.Drawing.Size(55, 25);
            this.buttonLogout.TabIndex = 4;
            this.buttonLogout.Text = "Logout";
            this.buttonLogout.UseVisualStyleBackColor = false;
            this.buttonLogout.Click += new System.EventHandler(this.buttonLogout_Click);
            this.buttonLogout.MouseEnter += new System.EventHandler(this.buttonLogout_MouseEnter);
            this.buttonLogout.MouseLeave += new System.EventHandler(this.buttonLogout_MouseLeave);
            // 
            // labelUserStatus
            // 
            this.labelUserStatus.AutoSize = true;
            this.labelUserStatus.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelUserStatus.ForeColor = System.Drawing.Color.White;
            this.labelUserStatus.Location = new System.Drawing.Point(70, 45);
            this.labelUserStatus.Name = "labelUserStatus";
            this.labelUserStatus.Size = new System.Drawing.Size(42, 15);
            this.labelUserStatus.TabIndex = 2;
            this.labelUserStatus.Text = "Online";
            // 
            // labelUserName
            // 
            this.labelUserName.AutoSize = true;
            this.labelUserName.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelUserName.ForeColor = System.Drawing.Color.White;
            this.labelUserName.Location = new System.Drawing.Point(70, 20);
            this.labelUserName.Name = "labelUserName";
            this.labelUserName.Size = new System.Drawing.Size(87, 21);
            this.labelUserName.TabIndex = 1;
            this.labelUserName.Text = "Username";
            // 
            // pictureBoxAvatar
            // 
            this.pictureBoxAvatar.BackColor = System.Drawing.Color.Transparent;
            this.pictureBoxAvatar.Image = global::SigmaChat.Properties.Resources.profile_picture;
            this.pictureBoxAvatar.Location = new System.Drawing.Point(15, 15);
            this.pictureBoxAvatar.Name = "pictureBoxAvatar";
            this.pictureBoxAvatar.Size = new System.Drawing.Size(50, 50);
            this.pictureBoxAvatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
            this.pictureBoxAvatar.TabIndex = 0;
            this.pictureBoxAvatar.TabStop = false;
            // 
            // panelMain
            // 
            this.panelMain.BackColor = System.Drawing.Color.White;
            this.panelMain.Controls.Add(this.panelChatHeader);
            this.panelMain.Controls.Add(this.panelMessageInput);
            this.panelMain.Controls.Add(this.panelChatArea);
            this.panelMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelMain.Location = new System.Drawing.Point(300, 0);
            this.panelMain.Name = "panelMain";
            this.panelMain.Size = new System.Drawing.Size(900, 700);
            this.panelMain.TabIndex = 1;
            // 
            // panelChatHeader
            // 
            this.panelChatHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(32)))), ((int)(((byte)(78)))));
            this.panelChatHeader.Controls.Add(this.buttonChatMenu);
            this.panelChatHeader.Controls.Add(this.labelChatStatus);
            this.panelChatHeader.Controls.Add(this.labelChatName);
            this.panelChatHeader.Controls.Add(this.pictureBoxChatAvatar);
            this.panelChatHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelChatHeader.Location = new System.Drawing.Point(0, 0);
            this.panelChatHeader.Name = "panelChatHeader";
            this.panelChatHeader.Size = new System.Drawing.Size(900, 70);
            this.panelChatHeader.TabIndex = 0;
            // 
            // buttonChatMenu
            // 
            this.buttonChatMenu.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonChatMenu.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(21)))), ((int)(((byte)(62)))));
            this.buttonChatMenu.FlatAppearance.BorderSize = 0;
            this.buttonChatMenu.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonChatMenu.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonChatMenu.ForeColor = System.Drawing.Color.White;
            this.buttonChatMenu.Location = new System.Drawing.Point(840, 20);
            this.buttonChatMenu.Name = "buttonChatMenu";
            this.buttonChatMenu.Size = new System.Drawing.Size(40, 30);
            this.buttonChatMenu.TabIndex = 3;
            this.buttonChatMenu.Text = "⋮";
            this.buttonChatMenu.UseVisualStyleBackColor = false;
            this.buttonChatMenu.Click += new System.EventHandler(this.buttonChatMenu_Click);
            this.buttonChatMenu.MouseEnter += new System.EventHandler(this.buttonChatMenu_MouseEnter);
            this.buttonChatMenu.MouseLeave += new System.EventHandler(this.buttonChatMenu_MouseLeave);
            // 
            // labelChatStatus
            // 
            this.labelChatStatus.AutoSize = true;
            this.labelChatStatus.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelChatStatus.ForeColor = System.Drawing.Color.White;
            this.labelChatStatus.Location = new System.Drawing.Point(70, 45);
            this.labelChatStatus.Name = "labelChatStatus";
            this.labelChatStatus.Size = new System.Drawing.Size(159, 15);
            this.labelChatStatus.TabIndex = 2;
            this.labelChatStatus.Text = "Start chatting with someone!";
            // 
            // labelChatName
            // 
            this.labelChatName.AutoSize = true;
            this.labelChatName.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelChatName.ForeColor = System.Drawing.Color.White;
            this.labelChatName.Location = new System.Drawing.Point(70, 15);
            this.labelChatName.Name = "labelChatName";
            this.labelChatName.Size = new System.Drawing.Size(217, 25);
            this.labelChatName.TabIndex = 1;
            this.labelChatName.Text = "Welcome to SigmaChat";
            // 
            // pictureBoxChatAvatar
            // 
            this.pictureBoxChatAvatar.BackColor = System.Drawing.Color.Transparent;
            this.pictureBoxChatAvatar.Image = global::SigmaChat.Properties.Resources.profile_picture;
            this.pictureBoxChatAvatar.Location = new System.Drawing.Point(15, 10);
            this.pictureBoxChatAvatar.Name = "pictureBoxChatAvatar";
            this.pictureBoxChatAvatar.Size = new System.Drawing.Size(50, 50);
            this.pictureBoxChatAvatar.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
            this.pictureBoxChatAvatar.TabIndex = 0;
            this.pictureBoxChatAvatar.TabStop = false;
            // 
            // panelMessageInput
            // 
            this.panelMessageInput.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(242)))), ((int)(((byte)(224)))));
            this.panelMessageInput.Controls.Add(this.buttonAttach);
            this.panelMessageInput.Controls.Add(this.buttonSend);
            this.panelMessageInput.Controls.Add(this.textBoxMessage);
            this.panelMessageInput.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelMessageInput.Location = new System.Drawing.Point(0, 620);
            this.panelMessageInput.Name = "panelMessageInput";
            this.panelMessageInput.Size = new System.Drawing.Size(900, 80);
            this.panelMessageInput.TabIndex = 2;
            // 
            // buttonAttach
            // 
            this.buttonAttach.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(201)))), ((int)(((byte)(238)))));
            this.buttonAttach.FlatAppearance.BorderSize = 0;
            this.buttonAttach.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonAttach.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonAttach.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.buttonAttach.Location = new System.Drawing.Point(20, 20);
            this.buttonAttach.Name = "buttonAttach";
            this.buttonAttach.Size = new System.Drawing.Size(35, 40);
            this.buttonAttach.TabIndex = 2;
            this.buttonAttach.Text = "📎";
            this.buttonAttach.UseVisualStyleBackColor = false;
            this.buttonAttach.Click += new System.EventHandler(this.buttonAttach_Click);
            this.buttonAttach.MouseEnter += new System.EventHandler(this.buttonAttach_MouseEnter);
            this.buttonAttach.MouseLeave += new System.EventHandler(this.buttonAttach_MouseLeave);
            // 
            // buttonSend
            // 
            this.buttonSend.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonSend.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(162)))), ((int)(((byte)(170)))), ((int)(((byte)(219)))));
            this.buttonSend.FlatAppearance.BorderSize = 0;
            this.buttonSend.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonSend.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonSend.ForeColor = System.Drawing.Color.White;
            this.buttonSend.Location = new System.Drawing.Point(795, 20);
            this.buttonSend.Name = "buttonSend";
            this.buttonSend.Size = new System.Drawing.Size(80, 40);
            this.buttonSend.TabIndex = 1;
            this.buttonSend.Text = "Send";
            this.buttonSend.UseVisualStyleBackColor = false;
            this.buttonSend.Click += new System.EventHandler(this.buttonSend_Click);
            this.buttonSend.MouseEnter += new System.EventHandler(this.buttonSend_MouseEnter);
            this.buttonSend.MouseLeave += new System.EventHandler(this.buttonSend_MouseLeave);
            // 
            // textBoxMessage
            // 
            this.textBoxMessage.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxMessage.BackColor = System.Drawing.Color.White;
            this.textBoxMessage.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.textBoxMessage.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.textBoxMessage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.textBoxMessage.Location = new System.Drawing.Point(60, 20);
            this.textBoxMessage.Multiline = true;
            this.textBoxMessage.Name = "textBoxMessage";
            this.textBoxMessage.Size = new System.Drawing.Size(720, 40);
            this.textBoxMessage.TabIndex = 0;
            this.textBoxMessage.Text = "Type a message...";
            this.textBoxMessage.Enter += new System.EventHandler(this.textBoxMessage_Enter);
            this.textBoxMessage.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.textBoxMessage_KeyPress);
            this.textBoxMessage.Leave += new System.EventHandler(this.textBoxMessage_Leave);
            // 
            // panelChatArea
            // 
            this.panelChatArea.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelChatArea.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(248)))), ((int)(((byte)(248)))), ((int)(((byte)(248)))));
            this.panelChatArea.Location = new System.Drawing.Point(0, 75);
            this.panelChatArea.Name = "panelChatArea";
            this.panelChatArea.Size = new System.Drawing.Size(900, 540);
            this.panelChatArea.TabIndex = 1;
            // 
            // Dashboard
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(1200, 700);
            this.Controls.Add(this.panelMain);
            this.Controls.Add(this.panelSidebar);
            this.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MinimumSize = new System.Drawing.Size(1000, 600);
            this.Name = "Dashboard";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Kachat - Dashboard";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.Dashboard_FormClosed);
            this.panelSidebar.ResumeLayout(false);
            this.panelSidebar.PerformLayout();
            this.panelUserInfo.ResumeLayout(false);
            this.panelUserInfo.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxAvatar)).EndInit();
            this.panelMain.ResumeLayout(false);
            this.panelChatHeader.ResumeLayout(false);
            this.panelChatHeader.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxChatAvatar)).EndInit();
            this.panelMessageInput.ResumeLayout(false);
            this.panelMessageInput.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelSidebar;
        private System.Windows.Forms.Panel panelUserInfo;
        private System.Windows.Forms.PictureBox pictureBoxAvatar;
        private System.Windows.Forms.Label labelUserName;
        private System.Windows.Forms.Label labelUserStatus;
        private System.Windows.Forms.Button buttonLogout;
        private System.Windows.Forms.Button buttonThemeToggle;
        private System.Windows.Forms.Label labelContactsHeader;
        private System.Windows.Forms.TextBox textBoxSearch;
        private System.Windows.Forms.Button buttonNewChat;
        private System.Windows.Forms.ListBox listBoxContacts;
        private System.Windows.Forms.Panel panelMain;
        private System.Windows.Forms.Panel panelChatHeader;
        private System.Windows.Forms.Label labelChatName;
        private System.Windows.Forms.Label labelChatStatus;
        private System.Windows.Forms.PictureBox pictureBoxChatAvatar;
        private System.Windows.Forms.Button buttonChatMenu;
        private System.Windows.Forms.Panel panelChatArea;
        private System.Windows.Forms.Panel panelMessageInput;
        private System.Windows.Forms.TextBox textBoxMessage;
        private System.Windows.Forms.Button buttonSend;
        private System.Windows.Forms.Button buttonAttach;
    }
}
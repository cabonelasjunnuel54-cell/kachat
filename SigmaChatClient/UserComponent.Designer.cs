namespace SigmaChat
{
    partial class UserComponent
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.username = new System.Windows.Forms.Label();
            this.lastmessage = new System.Windows.Forms.Label();
            this.statusIcon = new System.Windows.Forms.PictureBox();
            this.pictureBox1 = new System.Windows.Forms.PictureBox();
            ((System.ComponentModel.ISupportInitialize)(this.statusIcon)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).BeginInit();
            this.SuspendLayout();
            // 
            // username
            // 
            this.username.Font = new System.Drawing.Font("Microsoft Sans Serif", 11.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.username.Location = new System.Drawing.Point(53, 7);
            this.username.Name = "username";
            this.username.Size = new System.Drawing.Size(223, 25);
            this.username.TabIndex = 1;
            this.username.Text = "Pedro";
            this.username.Click += new System.EventHandler(this.username_Click);
            // 
            // lastmessage
            // 
            this.lastmessage.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lastmessage.Location = new System.Drawing.Point(52, 24);
            this.lastmessage.Name = "lastmessage";
            this.lastmessage.Size = new System.Drawing.Size(149, 20);
            this.lastmessage.TabIndex = 2;
            this.lastmessage.Text = "last message";
            // 
            // statusIcon
            // 
            this.statusIcon.Image = global::SigmaChat.Properties.Resources.online;
            this.statusIcon.Location = new System.Drawing.Point(34, 33);
            this.statusIcon.Name = "statusIcon";
            this.statusIcon.Size = new System.Drawing.Size(10, 10);
            this.statusIcon.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
            this.statusIcon.TabIndex = 3;
            this.statusIcon.TabStop = false;
            // 
            // pictureBox1
            // 
            this.pictureBox1.Image = global::SigmaChat.Properties.Resources.profile_picture;
            this.pictureBox1.Location = new System.Drawing.Point(3, 3);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new System.Drawing.Size(40, 40);
            this.pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
            this.pictureBox1.TabIndex = 0;
            this.pictureBox1.TabStop = false;
            // 
            // UserComponent
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.PeachPuff;
            this.Controls.Add(this.statusIcon);
            this.Controls.Add(this.lastmessage);
            this.Controls.Add(this.username);
            this.Controls.Add(this.pictureBox1);
            this.Name = "UserComponent";
            this.Size = new System.Drawing.Size(267, 47);
            ((System.ComponentModel.ISupportInitialize)(this.statusIcon)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.PictureBox pictureBox1;
        private System.Windows.Forms.Label username;
        private System.Windows.Forms.Label lastmessage;
        private System.Windows.Forms.PictureBox statusIcon;
    }
}

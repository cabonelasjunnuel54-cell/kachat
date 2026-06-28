using System;
using System.Drawing;
using System.Windows.Forms;

namespace SigmaChat
{
    public partial class MessageEditDialog : Form
    {
        public string EditedContent { get; private set; }

        private TextBox textBoxMessage;
        private Button buttonOK;
        private Button buttonCancel;

        public MessageEditDialog(string currentContent)
        {
            InitializeComponent(currentContent);
        }

        private void InitializeComponent(string currentContent)
        {
            this.Text = "Edit Message";
            this.Size = new Size(400, 200);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            // Message text box
            textBoxMessage = new TextBox
            {
                Location = new Point(12, 12),
                Size = new Size(360, 80),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Text = currentContent,
                Font = new Font("Segoe UI", 10)
            };
            this.Controls.Add(textBoxMessage);

            // OK button
            buttonOK = new Button
            {
                Location = new Point(217, 110),
                Size = new Size(75, 30),
                Text = "OK",
                DialogResult = DialogResult.OK,
                BackColor = Color.FromArgb(162, 170, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            buttonOK.FlatAppearance.BorderSize = 0;
            buttonOK.Click += ButtonOK_Click;
            this.Controls.Add(buttonOK);

            // Cancel button
            buttonCancel = new Button
            {
                Location = new Point(308, 110),
                Size = new Size(75, 30),
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                BackColor = Color.FromArgb(200, 200, 200),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9)
            };
            buttonCancel.FlatAppearance.BorderSize = 0;
            this.Controls.Add(buttonCancel);

            // Set default buttons
            this.AcceptButton = buttonOK;
            this.CancelButton = buttonCancel;

            // Focus on text box and select all text
            textBoxMessage.Focus();
            textBoxMessage.SelectAll();
        }

        private void ButtonOK_Click(object sender, EventArgs e)
        {
            EditedContent = textBoxMessage.Text.Trim();
            
            if (string.IsNullOrWhiteSpace(EditedContent))
            {
                MessageBox.Show("Message cannot be empty.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
} 
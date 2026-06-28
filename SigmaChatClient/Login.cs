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
    public partial class Login : Form
    {
        public Login()
        {
            InitializeComponent();
            this.AcceptButton = buttonLogin; // Allow Enter key to trigger login
            this.FormClosed += Login_FormClosed;
        }

        private void Login_FormClosed(object sender, FormClosedEventArgs e)
        {
            // If the login form is closed and no signup forms are open, exit the application
            bool signUpFormExists = false;
            foreach (Form form in Application.OpenForms)
            {
                if (form is SignUp)
                {
                    signUpFormExists = true;
                    break;
                }
            }
            
            if (!signUpFormExists)
            {
                Application.Exit();
            }
        }

        private async void buttonLogin_Click(object sender, EventArgs e)
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(textBoxUsername.Text))
            {
                MessageBox.Show("Please enter your username or email.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxUsername.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(textBoxPassword.Text))
            {
                MessageBox.Show("Please enter your password.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxPassword.Focus();
                return;
            }

            // Disable the login button to prevent multiple attempts
            buttonLogin.Enabled = false;
            buttonLogin.Text = "Signing In...";

            try
            {
                // Authenticate with server via REST API
                var apiClient = ApiClientProvider.Instance;
                var authResponse = await apiClient.LoginAsync(textBoxUsername.Text.Trim(), textBoxPassword.Text);
                
                if (authResponse.Success && authResponse.User != null)
                {
                    apiClient.SetToken(authResponse.Token);
                    // Convert UserDto to UserInfo for dashboard
                    UserInfo userInfo = new UserInfo
                    {
                        Id = authResponse.User.Id,
                        Username = authResponse.User.Username,
                        Email = authResponse.User.Email,
                        CreatedAt = authResponse.User.CreatedAt,
                        LastLogin = authResponse.User.LastLogin,
                        IsOnline = authResponse.User.IsOnline
                    };
                    
                    // Clear the password field for security
                    textBoxPassword.Clear();
                    
                    // Open main chat dashboard and hide this form
                    Dashboard dashboardForm = new Dashboard(userInfo);
                    dashboardForm.Show();
                    this.Hide();
                }
                else
                {
                    MessageBox.Show(authResponse.Message ?? "Invalid username/email or password. Please try again.", 
                                  "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    textBoxPassword.Clear();
                    textBoxPassword.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred during login: {ex.Message}", 
                              "Login Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Re-enable the login button
                buttonLogin.Enabled = true;
                buttonLogin.Text = "Sign In";
            }
        }

        private void buttonLogin_MouseEnter(object sender, EventArgs e)
        {
            buttonLogin.BackColor = Color.FromArgb(93, 14, 65); // Darker lavender on hover (#898AC4)
        }

        private void buttonLogin_MouseLeave(object sender, EventArgs e)
        {
            buttonLogin.BackColor = Color.FromArgb(93, 14, 65); // Original lavender (#A2AADB)
        }

        private void linkForgotPassword_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            MessageBox.Show("Password reset functionality would be implemented here.\n\nThis would typically open a password reset form or send a reset email.", 
                          "Forgot Password", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void linkSignUp_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // Open signup form and hide this one
            SignUp signUpForm = new SignUp();
            signUpForm.Show();
            this.Hide();
        }

        private void textBoxPassword_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Allow Enter key to trigger login
            if (e.KeyChar == (char)Keys.Enter)
            {
                buttonLogin_Click(sender, e);
                e.Handled = true;
            }
        }
    }
}

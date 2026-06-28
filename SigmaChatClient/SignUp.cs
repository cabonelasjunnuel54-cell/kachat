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
    public partial class SignUp : Form
    {
        public SignUp()
        {
            InitializeComponent();
            this.AcceptButton = buttonSignUp; // Allow Enter key to trigger signup
            this.FormClosed += SignUp_FormClosed;
        }

        private void SignUp_FormClosed(object sender, FormClosedEventArgs e)
        {
            // If the signup form is closed without going back to login, show the login form
            bool loginFormExists = false;
            foreach (Form form in Application.OpenForms)
            {
                if (form is Login)
                {
                    loginFormExists = true;
                    form.Show(); // Make sure login form is visible
                    break;
                }
            }
            
            // If no login form exists, create one to prevent the app from appearing stuck
            if (!loginFormExists)
            {
                Login loginForm = new Login();
                loginForm.Show();
            }
        }

        private async void buttonSignUp_Click(object sender, EventArgs e)
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(textBoxUsername.Text))
            {
                MessageBox.Show("Please enter a username.", "Sign Up", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxUsername.Focus();
                return;
            }

            if (textBoxUsername.Text.Length < 3)
            {
                MessageBox.Show("Username must be at least 3 characters long.", "Sign Up", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxUsername.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(textBoxEmail.Text))
            {
                MessageBox.Show("Please enter your email address.", "Sign Up", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxEmail.Focus();
                return;
            }

            if (!IsValidEmail(textBoxEmail.Text))
            {
                MessageBox.Show("Please enter a valid email address.", "Sign Up", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxEmail.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(textBoxPassword.Text))
            {
                MessageBox.Show("Please enter a password.", "Sign Up", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxPassword.Focus();
                return;
            }

            if (textBoxPassword.Text.Length < 6)
            {
                MessageBox.Show("Password must be at least 6 characters long.", "Sign Up", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxPassword.Focus();
                return;
            }

            if (textBoxPassword.Text != textBoxConfirmPassword.Text)
            {
                MessageBox.Show("Passwords do not match.", "Sign Up", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxConfirmPassword.Focus();
                return;
            }

            if (!checkBoxTerms.Checked)
            {
                MessageBox.Show("Please accept the Terms of Service to continue.", "Sign Up", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Disable the signup button to prevent multiple attempts
            buttonSignUp.Enabled = false;
            buttonSignUp.Text = "Creating Account...";

            try
            {
                // Register user via REST API
                var apiClient = ApiClientProvider.Instance;
                var authResponse = await apiClient.RegisterAsync(
                    textBoxUsername.Text.Trim(), 
                    textBoxEmail.Text.Trim(), 
                    textBoxPassword.Text);

                if (authResponse.Success)
                {
                    MessageBox.Show($"Account created successfully for {textBoxUsername.Text}!\n\nEmail: {textBoxEmail.Text}\n\nYou can now sign in with your credentials.", 
                                  "Registration Successful", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Clear all fields for security
                    textBoxUsername.Clear();
                    textBoxEmail.Clear();
                    textBoxPassword.Clear();
                    textBoxConfirmPassword.Clear();
                    checkBoxTerms.Checked = false;

                    // Find and show the existing login form, or create new one if needed
                    foreach (Form form in Application.OpenForms)
                    {
                        if (form is Login)
                        {
                            form.Show();
                            this.Close();
                            return;
                        }
                    }
                    
                    // If no login form found, create a new one
                    Login loginForm = new Login();
                    loginForm.Show();
                    this.Close();
                }
                else
                {
                    MessageBox.Show(authResponse.Message ?? "Registration failed. Username or email may already be in use. Please try with different credentials.", 
                                  "Registration Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    textBoxUsername.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred during registration: {ex.Message}", 
                              "Registration Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Re-enable the signup button
                buttonSignUp.Enabled = true;
                buttonSignUp.Text = "Create Account";
            }
        }

        private void buttonSignUp_MouseEnter(object sender, EventArgs e)
        {
            buttonSignUp.BackColor = Color.FromArgb(93, 14, 65); // Darker lavender on hover (#898AC4)
        }

        private void buttonSignUp_MouseLeave(object sender, EventArgs e)
        {
            buttonSignUp.BackColor = Color.FromArgb(93, 14, 65); // Original lavender (#A2AADB)
        }

        private void linkLogin_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // Find and show the existing login form, or create new one if needed
            foreach (Form form in Application.OpenForms)
            {
                if (form is Login)
                {
                    form.Show();
                    this.Close();
                    return;
                }
            }
            
            // If no login form found, create a new one
            Login loginForm = new Login();
            loginForm.Show();
            this.Close();
        }

        private void linkTerms_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            MessageBox.Show("Terms of Service:\n\n1. Use SigmaChat respectfully\n2. No spam or inappropriate content\n3. Respect other users' privacy\n4. Follow community guidelines.", 
                          "Terms of Service", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void textBoxConfirmPassword_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Allow Enter key to trigger signup
            if (e.KeyChar == (char)Keys.Enter)
            {
                buttonSignUp_Click(sender, e);
                e.Handled = true;
            }
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email && email.Contains("@") && email.Contains(".");
            }
            catch
            {
                return false;
            }
        }
    }
} 
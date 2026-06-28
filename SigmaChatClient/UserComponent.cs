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
    public partial class UserComponent : UserControl
    {
        // Public API --------------------------------------------------------

        /// <summary>
        /// Gets or sets the displayed username.
        /// </summary>
        [Browsable(true)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public string Username
        {
            get => username.Text;
            set => username.Text = value;
        }

        /// <summary>
        /// Gets or sets the last message preview text.
        /// </summary>
        [Browsable(true)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public string LastMessage
        {
            get => lastmessage.Text;
            set => lastmessage.Text = value;
        }

        /// <summary>
        /// Sets the online/offline indicator.
        /// </summary>
        [Browsable(true)]
        public bool IsOnline
        {
            get => _isOnline;
            set
            {
                _isOnline = value;
                statusIcon.Image = _isOnline ? Properties.Resources.online : Properties.Resources.offline;
            }
        }

        private bool _isOnline = false;

        /// <summary>
        /// Gets or sets the user avatar shown on the component.
        /// </summary>
        [Browsable(true)]
        public Image Avatar
        {
            get => pictureBox1.Image;
            set => pictureBox1.Image = value;
        }

        /// <summary>
        /// Occurs when the control is clicked (anywhere inside it).
        /// </summary>
        public event EventHandler UserClicked;

        private void OnUserClicked(object sender, EventArgs e)
        {
            UserClicked?.Invoke(this, e);
        }

        // Wire the click handlers to all child controls so a click anywhere selects the user.
        private void AttachClickHandlers()
        {
            foreach (Control ctl in this.Controls)
            {
                ctl.Click += OnUserClicked;
            }
            this.Click += OnUserClicked;
        }

        private bool _isSelected = false;

        /// <summary>
        /// Gets or sets whether this tile is currently selected in the UI.
        /// </summary>
        [Browsable(false)]
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                UpdateSelectionVisual();
            }
        }

        private void UpdateSelectionVisual()
        {
            this.BackColor = _isSelected ? Color.FromArgb(192, 201, 238) /*BlanchedAlmond*/ : Color.PeachPuff;
        }

        // Constructor -------------------------------------------------------
        public UserComponent()
        {
            InitializeComponent();
            AttachClickHandlers();
            UpdateSelectionVisual();
        }

        private void username_Click(object sender, EventArgs e)
        {

        }
    }
}

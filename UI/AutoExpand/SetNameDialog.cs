using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ClipX2.TextEngine.Expansion;

namespace ClipX2.UI
{
    /// <summary>Auto-Expand: the name of a new set, or a set's new name (none empty, none twice).</summary>
    public partial class SetNameDialog : Form
    {
        public SetNameDialog(string title, string name, Func<string, bool> taken)
        {
            InitializeComponent();
            Text = title;
            textBoxName.Text = name ?? "";
            buttonOK.Click += (s, e) =>
            {
                string n = SetName;
                if (n.Length == 0) labelMessage.Text = "Please give the set a name.";
                else if (taken(n)) labelMessage.Text = "There is already a set of that name.";
                else { DialogResult = DialogResult.OK; Close(); }
            };
            textBoxName.TextChanged += (s, e) => labelMessage.Text = "";
        }

        public string SetName => textBoxName.Text.Trim();
    }
}

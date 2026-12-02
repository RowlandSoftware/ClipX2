using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ClipX2.TextEngine.Expansion;

namespace ClipX2.UI
{
    /// <summary>A date and time format of the user's own, shown as it comes out now.</summary>
    public partial class DateFormatDialog : Form
    {
        public DateFormatDialog(string format = null)
        {
            InitializeComponent();
            if (!string.IsNullOrEmpty(format)) textBoxFormat.Text = format;
            textBoxFormat.TextChanged += (s, e) => ShowPreview();
            ShowPreview();
        }

        public string Format => textBoxFormat.Text;

        private void ShowPreview()
        {
            string f = textBoxFormat.Text;
            bool ok = Expander.IsDateFormat(f);
            string shown = ok ? Expander.ResolvePlaceholders("{" + f + "}", DateTime.Now) : "";
            ok = ok && shown != "{" + f + "}";
            labelPreview.Text = ok ? shown : "(not a date or time format)";
            labelPreview.ForeColor = ok ? System.Drawing.SystemColors.ControlText : System.Drawing.Color.Firebrick;
            buttonOK.Enabled = ok;
        }
    }
}

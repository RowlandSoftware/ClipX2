using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ClipX2.TextEngine.Expansion;

namespace ClipX2.UI
{
    /// <summary>A replacement over several lines (/addr), with the Date/Time button.</summary>
    public partial class ReplacementEditorDialog : Form
    {
        public ReplacementEditorDialog(string abbreviation, string replacement)
        {
            InitializeComponent();
            labelTitle.Text = string.IsNullOrEmpty(abbreviation) ? "&Replacement:" : $"&Replacement for {abbreviation.Replace("&", "&&")}:";
            textBoxReplacement.Text = (replacement ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n");
            TextBoxKeys.Attach(textBoxReplacement);
            buttonDateTime.Click += (s, e) => DateTimeMenu.Show(buttonDateTime, this, placeholder =>
            {
                textBoxReplacement.SelectedText = placeholder;
                textBoxReplacement.Focus();
            });
        }

        /// <summary>The replacement, its lines ending in \n.</summary>
        public string Replacement => textBoxReplacement.Text.Replace("\r\n", "\n");
    }
}

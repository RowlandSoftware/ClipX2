using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ClipX2.TextEngine.Expansion;

namespace ClipX2.UI
{
    /// <summary>
    /// Auto-Expand: an entry's other forms (/syn + s → synergies). A row for each family of
    /// endings, with the suffix to type and the word it gives: a list of the words the family's
    /// rules make, real ones first, or anything typed. Custom rows take any suffix and any text.
    /// </summary>
    public partial class ExpansionFormsDialog : Form
    {
        private sealed class Row
        {
            public WordEndings.Family Family; // null for a custom row
            public CheckBox Use;
            public TextBox Suffix;
            public ComboBox Choice;           // a family's words
            public TextBox Text;              // a custom row's text
            public Label Real;
            public Button Remove;
            public List<(string Rule, string Result, bool IsWord)> Candidates = new List<(string, string, bool)>();
            public bool Existed;
            public string Value => Family != null ? Choice.Text.Trim() : Text.Text.Trim();
        }

        private const int RowHeight = 34;
        private readonly ExpansionEntry _entry;
        private readonly Func<string, bool> _isWord;
        private readonly Func<string, bool> _taken;
        private readonly List<Row> _rows = new List<Row>();

        /// <param name="entry">The entry (a copy: its Forms are replaced on OK).</param>
        /// <param name="isWord">Whether a word is in the spelling dictionary, or null if it isn't loaded.</param>
        /// <param name="taken">Whether another entry of the set already has an abbreviation.</param>
        public ExpansionFormsDialog(ExpansionEntry entry, Func<string, bool> isWord, Func<string, bool> taken)
        {
            InitializeComponent();
            _entry = entry;
            _isWord = isWord;
            _taken = taken ?? (_ => false);
            labelEntry.Text = $"{entry.Abbreviation} → {FirstLine(entry.Replacement)}";
            if (isWord == null) labelIntro.Text += " (The spelling dictionary isn't loaded yet, so the lists aren't sorted.)";

            panelRows.SuspendLayout();
            foreach (WordEndings.Family family in WordEndings.Families)
                AddRow(family, entry.Forms.FirstOrDefault(f => f.Family == family.Id));
            foreach (ExpansionForm custom in entry.Forms.Where(f => string.IsNullOrEmpty(f.Family) || WordEndings.Find(f.Family) == null))
                AddRow(null, custom);
            panelRows.ResumeLayout();

            buttonAddCustom.Click += (s, e) =>
            {
                Row r = AddRow(null, null);
                r.Use.Checked = true;
                panelRows.ScrollControlIntoView(r.Text);
                r.Suffix.Focus();
            };
            buttonOK.Click += (s, e) => { if (Save()) { DialogResult = DialogResult.OK; Close(); } };
            buttonHelp.Click += (s, e) => WebLinks.OpenHelp(AutoExpandRunner.HelpTag, "forms", this); // the help page's Forms section
            HelpRequested += (s, e) => { WebLinks.OpenHelp(AutoExpandRunner.HelpTag, "forms", this); e.Handled = true; };
        }

        private static string FirstLine(string s)
        {
            s ??= "";
            int n = s.IndexOf('\n');
            return n < 0 ? s : s.Substring(0, n).TrimEnd('\r') + " …";
        }

        private Row AddRow(WordEndings.Family family, ExpansionForm form)
        {
            int y = 6 + _rows.Count * RowHeight + panelRows.AutoScrollPosition.Y;
            var r = new Row { Family = family, Existed = form != null };
            r.Use = new CheckBox { Text = family?.Name ?? "Custom", AutoSize = false, Bounds = new Rectangle(6, y + 2, 160, 24), Checked = form?.Enabled ?? false };
            r.Suffix = new TextBox { Bounds = new Rectangle(168, y + 1, 50, 25), MaxLength = 10, Text = form?.Suffix ?? family?.Id ?? "" };
            r.Suffix.KeyPress += (s, e) =>
            {
                if (char.IsControl(e.KeyChar) || char.IsLetterOrDigit(e.KeyChar)) return;
                e.Handled = true;
                labelMessage.Text = "A suffix is letters and digits only.";
            };
            r.Suffix.TextChanged += (s, e) => { labelMessage.Text = ""; if (r.Suffix.Focused) r.Use.Checked = r.Suffix.Text.Length > 0; };
            panelRows.Controls.Add(r.Use);
            panelRows.Controls.Add(r.Suffix);
            toolTip.SetToolTip(r.Suffix, "Typed after the abbreviation: " + _entry.Abbreviation + "…");

            if (family != null)
            {
                r.Candidates = WordEndings.Candidates(FirstLine(_entry.Replacement), family, _isWord);
                r.Choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Bounds = new Rectangle(232, y + 1, 290, 25) };
                foreach (var c in r.Candidates) r.Choice.Items.Add(c.Result);
                r.Choice.Text = form?.Replacement ?? r.Candidates.FirstOrDefault(c => c.IsWord).Result ?? ""; // only a real word to start with: the rest are in the list
                r.Real = new Label { Bounds = new Rectangle(528, y + 4, 24, 20), ForeColor = Color.ForestGreen };
                void ShowReal()
                {
                    bool real = r.Candidates.Any(c => c.IsWord && c.Result == r.Choice.Text.Trim());
                    r.Real.Text = real ? "✓" : "";
                }
                r.Choice.TextChanged += (s, e) => { ShowReal(); if (r.Choice.Focused) r.Use.Checked = r.Choice.Text.Trim().Length > 0; };
                r.Choice.SelectedIndexChanged += (s, e) => { ShowReal(); r.Use.Checked = true; };
                ShowReal();
                toolTip.SetToolTip(r.Real, "In the spelling dictionary");
                toolTip.SetToolTip(r.Use, string.Join(", ", family.Rules.Select(WordEndings.Describe)));
                panelRows.Controls.Add(r.Choice);
                panelRows.Controls.Add(r.Real);
            }
            else
            {
                r.Text = new TextBox { Bounds = new Rectangle(232, y + 1, 290, 25), Text = form?.Replacement ?? "" };
                r.Text.TextChanged += (s, e) => { if (r.Text.Focused) r.Use.Checked = r.Text.Text.Trim().Length > 0; };
                r.Remove = new Button { Text = "×", Bounds = new Rectangle(528, y, 28, 27), FlatStyle = FlatStyle.System };
                toolTip.SetToolTip(r.Remove, "Remove this custom form");
                r.Remove.Click += (s, e) => RemoveRow(r);
                panelRows.Controls.Add(r.Text);
                panelRows.Controls.Add(r.Remove);
            }
            _rows.Add(r);
            return r;
        }

        private void RemoveRow(Row r)
        {
            foreach (Control c in new Control[] { r.Use, r.Suffix, r.Choice, r.Text, r.Real, r.Remove })
                if (c != null) { panelRows.Controls.Remove(c); c.Dispose(); }
            _rows.Remove(r);
            // close up the rows below
            panelRows.SuspendLayout();
            for (int k = 0; k < _rows.Count; k++)
            {
                int y = 6 + k * RowHeight + panelRows.AutoScrollPosition.Y;
                Row x = _rows[k];
                x.Use.Top = y + 2; x.Suffix.Top = y + 1;
                if (x.Choice != null) x.Choice.Top = y + 1;
                if (x.Text != null) x.Text.Top = y + 1;
                if (x.Real != null) x.Real.Top = y + 4;
                if (x.Remove != null) x.Remove.Top = y;
            }
            panelRows.ResumeLayout();
        }

        /// <summary>The ticked rows (and unticked ones the entry had) as its forms; false, with a message, if one can't be.</summary>
        private bool Save()
        {
            var forms = new List<ExpansionForm>();
            var suffixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Row r in _rows)
            {
                string suffix = r.Suffix.Text.Trim(), value = r.Value;
                if (r.Use.Checked)
                {
                    string name = r.Family?.Name ?? "Custom";
                    if (suffix.Length == 0) return Fail(r.Suffix, $"{name}: please type a suffix.");
                    if (value.Length == 0) return Fail((Control)r.Choice ?? r.Text, $"{name}: please give the word it expands to.");
                    string abbreviation = _entry.Abbreviation + suffix;
                    if (!Expander.IsValidAbbreviation(abbreviation)) return Fail(r.Suffix, $"{name}: {abbreviation} isn't a possible abbreviation.");
                    if (!suffixes.Add(suffix)) return Fail(r.Suffix, $"{name}: another form already uses the suffix “{suffix}”.");
                    if (_taken(abbreviation)) return Fail(r.Suffix, $"{name}: {abbreviation} is already an abbreviation in this set.");
                }
                else if (!r.Existed || suffix.Length == 0 || value.Length == 0) continue;

                string rule = r.Candidates.FirstOrDefault(c => c.Result == value).Rule;
                forms.Add(new ExpansionForm { Enabled = r.Use.Checked, Family = r.Family?.Id ?? "", Suffix = suffix, Rule = rule, Replacement = value });
            }
            _entry.Forms = forms;
            return true;
        }

        private bool Fail(Control at, string message)
        {
            labelMessage.Text = message;
            panelRows.ScrollControlIntoView(at);
            at.Focus();
            return false;
        }

        /// <summary>The forms chosen (after OK).</summary>
        public List<ExpansionForm> Forms => _entry.Forms;
    }
}

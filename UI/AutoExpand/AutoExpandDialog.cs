using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ClipX2.TextEngine.Expansion;

namespace ClipX2.UI
{
    /// <summary>
    /// Auto-Expand's sets (Settings, General: Auto-Expand…): the always-on set and the named
    /// ones, each a grid of abbreviations and what they expand to, with Smart replace, the
    /// Date/Time placeholders and other forms (Forms…). Works on a copy of the settings: OK and
    /// Run now hand it back (<see cref="Settings"/>); Run now also asks for the text to be
    /// expanded with the set shown (<see cref="RunNow"/>, <see cref="RunSet"/>).
    /// </summary>
    public partial class AutoExpandDialog : Form
    {
        private const string FormsLabel = "Forms…";
        private readonly AutoExpandSettings _settings;
        private readonly Func<string, bool> _isWord;
        private ExpansionSet _current;
        private Image _trash;
        private static readonly Bitmap NoImage = new Bitmap(1, 1);
        private bool _loading;
        /// <summary>Where the cursor was in the replacement last edited (the Date/Time button goes there).</summary>
        private (int Row, int Caret) _lastCaret = (-1, -1);

        /// <param name="settings">A copy of the settings to edit.</param>
        /// <param name="isWord">The spelling dictionary's check (for Forms…), or null if it isn't loaded.</param>
        public AutoExpandDialog(AutoExpandSettings settings, Func<string, bool> isWord)
        {
            InitializeComponent();
            _settings = settings;
            _isWord = isWord;

            FillSets(_settings.Find(_settings.LastSet));
            comboSet.SelectedIndexChanged += (s, e) => { if (!_loading) ShowSet(SelectedSet()); };
            checkBoxSmart.Click += (s, e) => SetSmartForAll(checkBoxSmart.CheckState != CheckState.Checked);
            buttonNewSet.Click += (s, e) => NewSet();
            buttonRename.Click += (s, e) => RenameSet();
            buttonDelete.Click += (s, e) => DeleteSet();
            buttonDateTime.Click += (s, e) => DateTimeMenu.Show(buttonDateTime, this, InsertPlaceholder);

            grid.DefaultValuesNeeded += (s, e) =>
            {
                e.Row.Cells[colEnabled.Index].Value = true;
                e.Row.Cells[colSmart.Index].Value = _current?.SmartReplace ?? true;
                e.Row.Cells[colForms.Index].Value = FormsLabel;
            };
            grid.CurrentCellDirtyStateChanged += (s, e) => // a tick counts at once, not when the cell is left
            {
                if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            grid.RowsRemoved += (s, e) => { if (!_loading) ShowSmartForAll(); };
            grid.EditingControlShowing += Grid_EditingControlShowing;
            grid.CellValidating += Grid_CellValidating;
            grid.CellFormatting += Grid_CellFormatting;
            grid.CellContentClick += Grid_CellContentClick;
            // the bin at the end of each row: deletes it (Cancel still brings it back)
            _trash = SvgIcons.Get("Trash", 16) ?? new Bitmap(16, 16);
            colDelete.Image = _trash;
            colDelete.DefaultCellStyle.NullValue = null;
            grid.CellClick += (s, e) => { if (e.RowIndex >= 0 && e.ColumnIndex == colDelete.Index) DeleteRow(e.RowIndex); };
            grid.CellMouseEnter += (s, e) => { if (e.ColumnIndex == colDelete.Index && e.RowIndex >= 0 && !grid.Rows[e.RowIndex].IsNewRow) grid.Cursor = Cursors.Hand; };
            grid.CellMouseLeave += (s, e) => grid.Cursor = Cursors.Default;
            grid.CellValueChanged += (s, e) =>
            {
                if (_loading) return;
                labelMessage.Text = "";
                if (e.ColumnIndex == colSmart.Index) ShowSmartForAll();
            };
            grid.ColumnWidthChanged += (s, e) => PlaceDateTimeButton();
            grid.Resize += (s, e) => PlaceDateTimeButton();
            Shown += (s, e) => PlaceDateTimeButton();

            buttonOK.Click += (s, e) => Finish(run: false);
            buttonRunNow.Click += (s, e) => Finish(run: true);
            buttonHelp.Click += (s, e) => WebLinks.OpenHelp(AutoExpandRunner.HelpTag, this);
            HelpRequested += (s, e) => { WebLinks.OpenHelp(AutoExpandRunner.HelpTag, this); e.Handled = true; };
        }

        /// <summary>The settings as edited (after OK or Run now).</summary>
        public AutoExpandSettings Settings => _settings;

        /// <summary>Run now was clicked: expand the text with <see cref="RunSet"/>.</summary>
        public bool RunNow { get; private set; }

        /// <summary>The named set to run with the always-on one, or null for the always-on set alone.</summary>
        public ExpansionSet RunSet => _current == _settings.Always ? null : _current;

        /************ Sets ************/

        private void FillSets(ExpansionSet select)
        {
            _loading = true;
            comboSet.Items.Clear();
            comboSet.Items.Add(AutoExpandSettings.AlwaysName);
            foreach (ExpansionSet set in _settings.Sets) comboSet.Items.Add(set.Name);
            int at = select == null ? 0 : _settings.Sets.IndexOf(select) + 1;
            comboSet.SelectedIndex = Math.Max(0, at);
            _loading = false;
            ShowSet(SelectedSet());
        }

        private ExpansionSet SelectedSet() => comboSet.SelectedIndex <= 0 ? _settings.Always : _settings.Sets[comboSet.SelectedIndex - 1];

        private void ShowSet(ExpansionSet set)
        {
            if (_current != null && set != _current) SaveGrid();
            _current = set;
            _loading = true;
            bool named = set != _settings.Always;
            buttonRename.Enabled = buttonDelete.Enabled = named;
            toolTip.SetToolTip(buttonRunNow, named
                ? $"Save, close and expand the text in ClipX (the selection, or all) with “{set.Name}” and the always-on set"
                : "Save, close and expand the text in ClipX (the selection, or all) with the always-on set alone");
            grid.Rows.Clear();
            foreach (ExpansionEntry e in set.Entries)
            {
                int i = grid.Rows.Add(e.Enabled, e.Abbreviation, e.Replacement, null, set.IsSmart(e), FormsText(e));
                grid.Rows[i].Tag = e.Clone();
                MarkMultiLine(grid.Rows[i]);
            }
            _loading = false;
            _lastCaret = (-1, -1);
            labelMessage.Text = "";
            ShowSmartForAll();
        }

        private void NewSet()
        {
            if (!EndEditing()) return;
            using var dialog = new SetNameDialog("New set", "", Taken);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveGrid();
            var set = new ExpansionSet { Name = dialog.SetName, SmartReplace = _current?.SmartReplace ?? true };
            _settings.Sets.Add(set);
            _current = null; // just saved
            FillSets(set);
            grid.Focus();
        }

        private void RenameSet()
        {
            if (_current == _settings.Always) return;
            using var dialog = new SetNameDialog("Rename set", _current.Name, n => !n.Equals(_current.Name, StringComparison.CurrentCultureIgnoreCase) && Taken(n));
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SaveGrid();
            _current.Name = dialog.SetName;
            ExpansionSet keep = _current;
            _current = null;
            FillSets(keep);
        }

        private void DeleteSet()
        {
            if (_current == _settings.Always) return;
            if (MessageBox.Show(this, $"Delete the set “{_current.Name}” and its {_current.Entries.Count} abbreviation(s)?\n\nPowerButtons that run it will run the always-on set alone.",
                    "Auto-Expand", MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
            _settings.Sets.Remove(_current);
            if (_settings.LastSet == _current.Id) _settings.LastSet = null;
            _current = null; // gone: nothing to save
            FillSets(null);
        }

        private bool Taken(string name) =>
            name.Equals(AutoExpandSettings.AlwaysName, StringComparison.CurrentCultureIgnoreCase)
            || _settings.Sets.Any(x => x.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase));

        /************ The grid ************/

        private static string FormsText(ExpansionEntry e)
        {
            int n = e.Forms?.Count(f => f.Enabled) ?? 0;
            return n == 0 ? FormsLabel : $"Forms ({n})";
        }

        /// <summary>A replacement over several lines is edited only in the larger box (…): its cell shows ⏎ for the line ends.</summary>
        private void MarkMultiLine(DataGridViewRow row)
        {
            string text = row.Cells[colReplacement.Index].Value as string ?? "";
            bool multi = text.IndexOf('\n') >= 0;
            row.Cells[colReplacement.Index].ReadOnly = multi;
            row.Cells[colReplacement.Index].ToolTipText = multi ? "Several lines: click … to edit" : "";
        }

        /// <summary>The entry a row shows, brought up to date with its cells (forms made by a rule follow a new replacement).</summary>
        private ExpansionEntry RowToEntry(DataGridViewRow row)
        {
            var e = row.Tag as ExpansionEntry ?? new ExpansionEntry();
            row.Tag = e;
            e.Enabled = row.Cells[colEnabled.Index].Value is bool b ? b : true;
            e.Abbreviation = ((row.Cells[colAbbreviation.Index].Value as string) ?? "").Trim();
            e.SmartReplace = row.Cells[colSmart.Index].Value is bool smart ? smart : _current?.SmartReplace ?? true;
            string replacement = (row.Cells[colReplacement.Index].Value as string) ?? "";
            if (replacement != e.Replacement)
            {
                string word = FirstLine(replacement);
                foreach (ExpansionForm f in e.Forms.Where(f => f.Rule != null))
                    f.Replacement = WordEndings.Apply(word, f.Rule) ?? f.Replacement;
            }
            e.Replacement = replacement;
            return e;
        }

        private static string FirstLine(string s)
        {
            int n = (s ?? "").IndexOf('\n');
            return n < 0 ? (s ?? "").Trim() : s.Substring(0, n).Trim();
        }

        /// <summary>Smart replace (all): every row ticked or unticked, and new rows to match.</summary>
        private void SetSmartForAll(bool smart)
        {
            if (_current == null) return;
            EndEditing();
            _loading = true;
            foreach (DataGridViewRow r in grid.Rows)
                if (!r.IsNewRow) r.Cells[colSmart.Index].Value = smart;
            _loading = false;
            _current.SmartReplace = smart;
            ShowSmartForAll();
        }

        /// <summary>The (all) box: ticked, unticked, or shaded when the rows differ; new rows follow the rows when they agree.</summary>
        private void ShowSmartForAll()
        {
            var values = grid.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow).Select(r => r.Cells[colSmart.Index].Value is bool b ? b : true).Distinct().ToList();
            if (values.Count == 1 && _current != null) _current.SmartReplace = values[0];
            checkBoxSmart.CheckState = values.Count > 1 ? CheckState.Indeterminate
                : (values.Count == 1 ? values[0] : _current?.SmartReplace ?? true) ? CheckState.Checked : CheckState.Unchecked;
        }

        /// <summary>The grid back into the set shown (blank rows left out).</summary>
        private void SaveGrid()
        {
            if (_current == null) return;
            grid.EndEdit();
            _current.Entries = grid.Rows.Cast<DataGridViewRow>()
                .Where(r => !r.IsNewRow)
                .Select(RowToEntry)
                .Where(e => e.Abbreviation.Length > 0 || e.Replacement.Length > 0)
                .ToList();
        }

        private bool EndEditing()
        {
            if (!grid.IsCurrentCellInEditMode) return true;
            return grid.EndEdit();
        }

        private void Grid_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (!(e.Control is TextBox box)) return;
            box.KeyPress -= Abbreviation_KeyPress;
            box.Leave -= Replacement_Leave;
            box.Multiline = false;
            if (grid.CurrentCell.ColumnIndex == colAbbreviation.Index) box.KeyPress += Abbreviation_KeyPress;
            else if (grid.CurrentCell.ColumnIndex == colReplacement.Index) box.Leave += Replacement_Leave;
        }

        /// <summary>Only letters and digits, perhaps after one introducing character (/ \ ; # = ~).</summary>
        private void Abbreviation_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar)) return;
            var box = (TextBox)sender;
            string after = box.Text.Remove(box.SelectionStart, box.SelectionLength).Insert(box.SelectionStart, e.KeyChar.ToString());
            bool ok = true;
            for (int k = 0; k < after.Length && ok; k++) ok = Expander.IsAllowed(after[k], k);
            if (ok) return;
            e.Handled = true;
            System.Media.SystemSounds.Beep.Play();
            labelMessage.Text = Expander.Introducers.IndexOf(e.KeyChar) >= 0
                ? $"“{e.KeyChar}” can only start an abbreviation."
                : $"An abbreviation is letters and digits only (perhaps after one of {string.Join(" ", Expander.Introducers.ToCharArray())}): “{e.KeyChar}” would end it.";
        }

        private void Replacement_Leave(object sender, EventArgs e)
        {
            if (grid.CurrentCell != null) _lastCaret = (grid.CurrentCell.RowIndex, ((TextBox)sender).SelectionStart);
        }

        private void Grid_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (e.ColumnIndex != colAbbreviation.Index) return;
            string value = (e.FormattedValue as string ?? "").Trim();
            if (value.Length == 0 || Expander.IsValidAbbreviation(value)) return;
            labelMessage.Text = $"“{value}” can't be an abbreviation: letters and digits only, perhaps after one of {string.Join(" ", Expander.Introducers.ToCharArray())}.";
            e.Cancel = true;
        }

        private void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex == colDelete.Index && e.RowIndex >= 0)
            {
                e.Value = grid.Rows[e.RowIndex].IsNewRow ? NoImage : _trash; // no bin on the row for new entries
                e.FormattingApplied = true;
                return;
            }
            if (e.ColumnIndex == colReplacement.Index && e.Value is string s && s.IndexOf('\n') >= 0)
            {
                e.Value = s.Replace("\r", "").Replace("\n", " ⏎ ");
                e.FormattingApplied = true;
            }
        }

        private void Grid_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (e.ColumnIndex == colEdit.Index) EditReplacement(e.RowIndex);
            else if (e.ColumnIndex == colForms.Index) EditForms(e.RowIndex);
        }

        /// <summary>Deletes a row (not the one for new entries); the set changes only on OK or Run now.</summary>
        private void DeleteRow(int index)
        {
            if (index < 0 || index >= grid.Rows.Count || grid.Rows[index].IsNewRow) return;
            if (grid.IsCurrentCellInEditMode && grid.CurrentCell.RowIndex == index) grid.CancelEdit();
            else if (!EndEditing()) return;
            grid.Rows.RemoveAt(index);
            if (_lastCaret.Row == index) _lastCaret = (-1, -1);
            else if (_lastCaret.Row > index) _lastCaret = (_lastCaret.Row - 1, _lastCaret.Caret);
            labelMessage.Text = "";
        }

        /// <summary>The row to work on: a new one if the click was on the row for new entries.</summary>
        private DataGridViewRow RealRow(int index)
        {
            if (index < 0 || index >= grid.Rows.Count) return null;
            if (!grid.Rows[index].IsNewRow) return grid.Rows[index];
            grid.EndEdit();
            int i = grid.Rows.Add(true, "", "", null, _current?.SmartReplace ?? true, FormsLabel);
            return grid.Rows[i];
        }

        private void EditReplacement(int index)
        {
            if (!EndEditing()) return;
            DataGridViewRow row = RealRow(index);
            if (row == null) return;
            using var dialog = new ReplacementEditorDialog(row.Cells[colAbbreviation.Index].Value as string, row.Cells[colReplacement.Index].Value as string);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            row.Cells[colReplacement.Index].Value = dialog.Replacement;
            MarkMultiLine(row);
        }

        private void EditForms(int index)
        {
            if (!EndEditing()) return;
            if (index < 0 || index >= grid.Rows.Count || grid.Rows[index].IsNewRow) { labelMessage.Text = "Type the abbreviation and its replacement first."; return; }
            DataGridViewRow row = grid.Rows[index];
            ExpansionEntry entry = RowToEntry(row);
            if (!Expander.IsValidAbbreviation(entry.Abbreviation) || FirstLine(entry.Replacement).Length == 0)
            {
                labelMessage.Text = "Type the abbreviation and its replacement first.";
                return;
            }
            bool smart = entry.SmartReplace ?? _current.SmartReplace;
            var others = new HashSet<string>(smart ? StringComparer.CurrentCultureIgnoreCase : StringComparer.Ordinal);
            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r == row || r.IsNewRow) continue;
                ExpansionEntry other = RowToEntry(r);
                others.Add(other.Abbreviation);
                foreach (ExpansionForm f in other.Forms) others.Add(other.Abbreviation + f.Suffix);
            }
            using var dialog = new ExpansionFormsDialog(entry.Clone(), _isWord, others.Contains);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            entry.Forms = dialog.Forms;
            row.Cells[colForms.Index].Value = FormsText(entry);
        }

        /************ Date/Time ************/

        /// <summary>The Date/Time button over the Replacement column.</summary>
        private void PlaceDateTimeButton()
        {
            Rectangle column = grid.GetColumnDisplayRectangle(colReplacement.Index, false);
            if (column.Width > 0) buttonDateTime.Left = grid.Left + column.Left;
        }

        /// <summary>A placeholder into the replacement being edited (where the cursor was), or the current row's (at its end).</summary>
        private void InsertPlaceholder(string placeholder)
        {
            int index = grid.CurrentCell?.RowIndex ?? grid.Rows.Count - 1;
            DataGridViewRow row = RealRow(index);
            if (row == null) return;
            DataGridViewCell cell = row.Cells[colReplacement.Index];
            string text = cell.Value as string ?? "";
            if (cell.ReadOnly) // several lines: the larger box
            {
                EditReplacement(row.Index);
                return;
            }
            int caret = _lastCaret.Row == row.Index && _lastCaret.Caret >= 0 && _lastCaret.Caret <= text.Length ? _lastCaret.Caret : text.Length;
            cell.Value = text.Insert(caret, placeholder);
            grid.CurrentCell = cell;
            grid.Focus();
            if (grid.BeginEdit(false) && grid.EditingControl is TextBox box)
            {
                box.SelectionStart = caret + placeholder.Length;
                box.SelectionLength = 0;
            }
            _lastCaret = (row.Index, caret + placeholder.Length);
        }

        /************ OK and Run now ************/

        private void Finish(bool run)
        {
            if (!EndEditing()) return;
            SaveGrid();
            if (!Check(_current)) return;
            foreach (ExpansionSet set in _settings.Sets.Prepend(_settings.Always))
                if (set != _current && !Check(set, show: true)) return;
            RunNow = run;
            if (run) _settings.LastSet = RunSet?.Id;
            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>
        /// Each abbreviation (and form) once, each with a replacement; false, with a message and
        /// the set and row shown, if not.
        /// </summary>
        private bool Check(ExpansionSet set, bool show = false)
        {
            // the same twice; or, in any case, twice where both are found in any case (Smart, or starting with / etc.)
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            var loose = new Dictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
            for (int k = 0; k < set.Entries.Count; k++)
            {
                ExpansionEntry e = set.Entries[k];
                string problem = null;
                if (!Expander.IsValidAbbreviation(e.Abbreviation)) problem = e.Abbreviation.Length == 0 ? $"Row {k + 1} has no abbreviation." : $"“{e.Abbreviation}” can't be an abbreviation.";
                else if (e.Replacement.Length == 0) problem = $"{e.Abbreviation} has no replacement.";
                else
                {
                    foreach (string a in new[] { e.Abbreviation }.Concat(e.Forms.Where(f => f.Enabled).Select(f => e.Abbreviation + f.Suffix)))
                    {
                        bool anyCase = Expander.FoundInAnyCase(a, set.IsSmart(e));
                        if (seen.TryGetValue(a, out int first) || (anyCase && loose.TryGetValue(a, out first)))
                        {
                            problem = first == k ? $"{a} is there twice in {e.Abbreviation}'s forms." : $"{a} is there twice (rows {first + 1} and {k + 1}).";
                            break;
                        }
                        seen[a] = k;
                        if (anyCase) loose[a] = k;
                    }
                }
                if (problem == null) continue;
                if (show || set != _current)
                {
                    _current = null; // already saved
                    FillSets(set == _settings.Always ? null : set);
                }
                labelMessage.Text = (set == _settings.Always ? "" : $"{set.Name}: ") + problem;
                if (k < grid.Rows.Count) { grid.CurrentCell = grid.Rows[k].Cells[colAbbreviation.Index]; grid.Focus(); }
                return false;
            }
            return true;
        }
    }
}

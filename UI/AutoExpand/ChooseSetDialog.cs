using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ClipX2.TextEngine.Expansion;

namespace ClipX2.UI
{
    /// <summary>Auto-Expand in a PowerButton set to Ask: which named set to run (or none: the always-on set alone).</summary>
    public partial class ChooseSetDialog : Form
    {
        private readonly List<ExpansionSet> _sets;

        public ChooseSetDialog(AutoExpandSettings settings)
        {
            InitializeComponent();
            _sets = settings.Sets.ToList();
            comboSet.Items.Add("(None: the always-on set only)");
            foreach (ExpansionSet set in _sets) comboSet.Items.Add(set.Name);
            int last = _sets.FindIndex(x => x.Id == settings.LastSet);
            comboSet.SelectedIndex = last + 1;
        }

        /// <summary>The set chosen, or null for none.</summary>
        public ExpansionSet Chosen => comboSet.SelectedIndex > 0 ? _sets[comboSet.SelectedIndex - 1] : null;
    }
}

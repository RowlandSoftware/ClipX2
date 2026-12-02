using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ClipX2.TextEngine.Expansion;

namespace ClipX2.UI
{
    /// <summary>
    /// The Date/Time button's menu: formats shown as they come out today; the one chosen goes in
    /// as a placeholder ({d MMM yyyy}), filled in each time the abbreviation expands.
    /// </summary>
    internal static class DateTimeMenu
    {
        private static readonly string[] DateFormats =
        {
            "d MMM yyyy", "d MMMM yyyy", "dddd d MMMM yyyy", "dd/MM/yyyy", "dd-MM-yyyy", "dd.MM.yyyy", "yyyy-MM-dd",
            "MMMM d, yyyy", "MM/dd/yyyy", "d",
        };
        private static readonly string[] TimeFormats = { "HH:mm", "h:mm tt", "HH:mm:ss" };
        private static readonly string[] BothFormats = { "d MMM yyyy HH:mm", "yyyy-MM-dd HH:mm", "g" };

        public static void Show(Control button, IWin32Window owner, Action<string> insert)
        {
            DateTime now = DateTime.Now;
            var menu = new ContextMenuStrip();
            void Add(ToolStripItemCollection items, string format)
            {
                string shown = now.ToString(format, CultureInfo.CurrentCulture);
                var item = new ToolStripMenuItem(shown.Replace("&", "&&")) { ShortcutKeyDisplayString = "{" + format + "}" };
                item.Click += (s, e) => insert("{" + format + "}");
                items.Add(item);
            }
            var date = new ToolStripMenuItem("&Date");
            foreach (string f in DateFormats) Add(date.DropDownItems, f);
            var time = new ToolStripMenuItem("&Time");
            foreach (string f in TimeFormats) Add(time.DropDownItems, f);
            var both = new ToolStripMenuItem("Date &and time");
            foreach (string f in BothFormats) Add(both.DropDownItems, f);
            var custom = new ToolStripMenuItem("&Custom format…");
            custom.Click += (s, e) =>
            {
                using var dialog = new DateFormatDialog();
                if (dialog.ShowDialog(owner) == DialogResult.OK) insert("{" + dialog.Format + "}");
            };
            menu.Items.AddRange(new ToolStripItem[] { date, time, both, new ToolStripSeparator(), custom });
            menu.Closed += (s, e) => button.BeginInvoke(new Action(menu.Dispose));
            menu.Show(button, new System.Drawing.Point(0, button.Height));
        }
    }
}

using System;
using System.Drawing;
using System.Windows.Forms;

namespace ClipX2.UI
{
    /// <summary>
    /// After a paste or drop in rich text mode: a small chip under what went in, "Keep formatting"
    /// (what was done) or "Text only". It never takes the focus from the text, and goes at the next
    /// key or click in the text, or when the text scrolls (no time limit: Andrew, 21 Dec).
    /// </summary>
    public partial class PasteOptionsChip : Form
    {
        /// <summary>Text only was chosen.</summary>
        public event EventHandler TextOnly;

        public PasteOptionsChip()
        {
            InitializeComponent();
            buttonKeep.Image = SvgIcons.Get("PasteKeep", 18);    // icons/PasteKeep.svg
            buttonTextOnly.Image = SvgIcons.Get("PasteText", 18); // icons/PasteText.svg
            buttonKeep.Click += (s, e) => Close();
            buttonTextOnly.Click += (s, e) => TextOnly?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Shown at <paramref name="screen"/>, over <paramref name="owner"/>, without taking the focus.</summary>
        public void ShowNear(Form owner, Point screen)
        {
            Location = screen;
            Show(owner);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x00000080, CS_DROPSHADOW = 0x00020000;
                CreateParams p = base.CreateParams;
                p.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                p.ClassStyle |= CS_DROPSHADOW;
                return p;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.DrawRectangle(SystemPens.ControlDark, 0, 0, Width - 1, Height - 1); // a thin edge
        }

    }
}

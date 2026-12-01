using System.Drawing;
using System.Windows.Forms;

namespace ClipX2.UI
{
    /// <summary>
    /// A toolbar label that shows its text as it is: an ampersand is an ampersand ("Name &amp;
    /// Address"), not the mark of an access key, as it is on ordinary toolbar items. For text
    /// that comes from the user, such as PowerButton names in the status bar.
    /// </summary>
    internal class PlainToolStripLabel : ToolStripLabel
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            ToolStripRenderer renderer = Owner?.Renderer;
            if (renderer == null) { base.OnPaint(e); return; }
            renderer.DrawLabelBackground(new ToolStripItemRenderEventArgs(e.Graphics, this));
            Rectangle area = new Rectangle(Padding.Left, Padding.Top, Width - Padding.Horizontal, Height - Padding.Vertical);
            var text = new ToolStripItemTextRenderEventArgs(e.Graphics, this, Text, area, ForeColor, Font, TextAlign);
            text.TextFormat |= TextFormatFlags.NoPrefix;
            renderer.DrawItemText(text);
        }
    }
}

using System;
using System.Windows.Forms;

namespace ClipX2
{
    static class Program
    {
        /// <summary>
        /// The main entry point. The format picker comes first, before the main window is made
        /// (that takes most of the start-up time): the main window is built while the picker is on
        /// screen, and a click on it in the meantime waits until then. Closing the picker with its
        /// cross ends ClipX. With nothing on the clipboard there's no picker: the main window opens
        /// in rich text mode.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Visual styles, text rendering, default font and DPI mode (set in ClipX2.csproj)
            ApplicationConfiguration.Initialize();

            Form1.ClipboardOffer offer = Form1.ReadClipboardOffer();
            Form1 main = null;
            if (offer != null)
            {
                using FormatChoiceDialog picker = offer.Picker();
                picker.StartPosition = FormStartPosition.CenterScreen;
                picker.Shown += (s, e) => picker.BeginInvoke(new Action(() =>
                {
                    picker.Update(); // drawn in full before the main window takes the next second or so
                    main = new Form1();
                }));
                if (picker.ShowDialog() != DialogResult.OK)
                {
                    main?.Dispose();
                    return; // cancelled: nothing else opens
                }
                main ??= new Form1();
                main.StartWith(offer, picker.Selected);
                main.Shown += (s, e) => main.Activate(); // in front, as the picker was
            }
            else
            {
                main = new Form1();
                main.StartWith(null, FormatChoiceDialog.Choice.None);
            }
            Application.Run(main);
        }
    }
}

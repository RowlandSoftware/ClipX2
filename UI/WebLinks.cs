using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace ClipX2.UI
{
    /// <summary>
    /// Opens web pages (the About box's web site, Help pages, links in panels) in the user's
    /// default browser. Only http and https addresses are opened. If Windows can't open one, the
    /// user is told, with the address so it can be copied.
    /// </summary>
    internal static class WebLinks
    {
        /// <summary>Where ClipX's help lives on the web.</summary>
        public const string HelpSite = "https://rowlandsoftware.com/ClipX2/";

        /// <summary>The Help button's page: the contents of the help.</summary>
        public const string HelpIndex = HelpSite + "help_index.php";

        /// <summary>The help page for a tool, by its tag (soSMA → help.php?id=soSMA).</summary>
        public static string HelpFor(string tag) => HelpSite + "help.php?id=" + Uri.EscapeDataString(tag);

        /// <summary>Opens the help for a tool, or the help's contents if <paramref name="tag"/> is empty.</summary>
        public static bool OpenHelp(string tag, IWin32Window owner = null) =>
            Open(string.IsNullOrEmpty(tag) ? HelpIndex : HelpFor(tag), owner);

        /// <summary>Opens a section of a tool's help page: help.php?id=pbEXP#forms.</summary>
        public static bool OpenHelp(string tag, string section, IWin32Window owner) =>
            Open(HelpFor(tag) + (string.IsNullOrEmpty(section) ? "" : "#" + Uri.EscapeDataString(section)), owner);

        /// <summary>Opens <paramref name="url"/> in the default browser. False if it couldn't be.</summary>
        public static bool Open(string url, IWin32Window owner = null)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return false;
            try
            {
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                return true;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException)
            {
                MessageBox.Show(owner, $"Your web browser couldn't be opened ({ex.Message}).\n\nThe address is:\n{uri.AbsoluteUri}",
                    "ClipX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }
    }
}

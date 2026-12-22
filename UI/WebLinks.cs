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

        /// <summary>
        /// The Rowland Software contact form, with ClipX (by its name in the form's list) and this
        /// version (as the About box shows it) chosen on it, and the operating system, which the
        /// form shows and sends only with a bug report. As RS NiceMail's.
        /// </summary>
        public static string Contact
        {
            get
            {
                Version v = typeof(WebLinks).Assembly.GetName().Version ?? new Version(2, 0, 0);
                return "https://rowlandsoftware.com/contact/contactform.php?program=" + Uri.EscapeDataString("Clipboard Text Toolbox")
                    + $"&version={v.Major}.{v.Minor}.{v.Build}&os=" + Uri.EscapeDataString(OperatingSystemText);
            }
        }

        /// <summary>As Windows' own "ver" gives it: "Microsoft Windows [Version 10.0.26300.10251]".</summary>
        private static string OperatingSystemText
        {
            get
            {
                Version os = Environment.OSVersion.Version;
                int update = os.Revision;
                try
                {
                    // The last part, which says which monthly update it has, is only in the registry
                    if (Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "UBR", null) is int ubr)
                        update = ubr;
                }
                catch (Exception ex) when (ex is System.Security.SecurityException || ex is System.IO.IOException || ex is UnauthorizedAccessException)
                {
                    // Without it, then
                }
                return $"Microsoft Windows [Version {os.Major}.{os.Minor}.{os.Build}.{Math.Max(0, update)}]";
            }
        }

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

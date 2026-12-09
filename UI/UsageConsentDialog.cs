using System.Windows.Forms;

namespace ClipX2.UI
{
    /// <summary>
    /// The first-run question: share anonymous usage counts? Yes or No; closing it counts as No.
    /// Changed later in Settings, General.
    /// </summary>
    public partial class UsageConsentDialog : Form
    {
        public UsageConsentDialog()
        {
            InitializeComponent();
            linkPrivacy.LinkClicked += (s, e) => WebLinks.Open(UsageUploader.PrivacyPage, this);
        }

        /// <summary>Whether the user agreed.</summary>
        public bool Agreed => DialogResult == DialogResult.Yes;
    }
}

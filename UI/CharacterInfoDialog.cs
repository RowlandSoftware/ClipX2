using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ClipX2.UI
{
    /// <summary>
    /// Ctrl+/ (ClipX 1's Ctrl+?): the character at the cursor. Its line and column, the Unicode
    /// code point, name (Windows' own list, as Character Map's: in Windows' language; none beyond
    /// U+FFFF, e.g. emoji) and category, its code in the ANSI code page ("–" if it has none) and
    /// its UTF-8 bytes. The values can be selected and copied.
    /// </summary>
    public partial class CharacterInfoDialog : Form
    {
        public CharacterInfoDialog(string text, int position, Font font)
        {
            InitializeComponent();
            Fill(text, position, font);
            ActiveControl = buttonOK; // nothing highlighted to start with
        }

        /// <summary>The character (one, or a surrogate pair) at <paramref name="position"/>, or null at the end of the text.</summary>
        public static string CharacterAt(string text, int position)
        {
            if (text == null || position < 0 || position >= text.Length) return null;
            if (char.IsHighSurrogate(text[position]) && position + 1 < text.Length && char.IsLowSurrogate(text[position + 1]))
                return text.Substring(position, 2);
            if (char.IsLowSurrogate(text[position]) && position > 0 && char.IsHighSurrogate(text[position - 1]))
                return text.Substring(position - 1, 2); // the cursor in the middle of a pair
            return text[position].ToString();
        }

        private void Fill(string text, int position, Font font)
        {
            string ch = CharacterAt(text, position);
            int codePoint = char.ConvertToUtf32(ch, 0);

            // Line and column, counted from 1 (a column is a character, as the editor counts them)
            int lineStart = position == 0 ? 0 : text.LastIndexOf('\n', position - 1) + 1;
            int line = 1 + text.Take(position).Count(c => c == '\n');
            textPosition.Text = $"Line {line}, column {position - lineStart + 1}";

            textUnicode.Text = $"U+{codePoint:X4} (decimal {codePoint})";
            textName.Text = NameOf(codePoint);
            textCategory.Text = CategoryOf(ch);

            Encoding ansi = AnsiEncoding(out int codePage);
            labelAnsi.Text = codePage > 0 ? $"ANSI ({codePage}):" : "ANSI:";
            byte[] ansiBytes = null;
            try { ansiBytes = ansi?.GetBytes(ch); } catch (EncoderFallbackException) { /* not in the code page */ }
            textAnsi.Text = ansiBytes != null && ansiBytes.Length == 1
                ? $"{ansiBytes[0]} (hex {ansiBytes[0]:X2})"
                : "–"; // no single ANSI code (ClipX 1 showed a wrong one)
            textUtf8.Text = string.Join(" ", Encoding.UTF8.GetBytes(ch).Select(b => b.ToString("X2")));

            // The character large, in the text's font; invisible ones described
            if (codePoint > 0xFFFF || CharUnicodeInfo.GetUnicodeCategory(ch, 0) == UnicodeCategory.OtherSymbol && codePoint >= 0x2600)
                labelGlyph.Font = new Font("Segoe UI Emoji", 36f); // emoji and symbols: text fonts don't have them
            else if (font != null) labelGlyph.Font = new Font(font.FontFamily, 36f, FontStyle.Regular);
            labelGlyph.Text = Visible(ch, codePoint);
            if (labelGlyph.Text.Length > 2) labelGlyph.Font = new Font("Segoe UI", 12f);
        }

        /// <summary>What the large box shows: the character, or a short name for one that shows nothing.</summary>
        private static string Visible(string ch, int codePoint) => codePoint switch
        {
            0x09 => "Tab",
            0x0A or 0x0D => "Line end",
            0x20 => "Space",
            0xA0 => "No-break space",
            0x200B => "Zero width",
            _ when char.IsControl(ch, 0) => "Control",
            _ when CharUnicodeInfo.GetUnicodeCategory(ch, 0) == UnicodeCategory.Format => "Format",
            _ when char.IsWhiteSpace(ch, 0) => "Space",
            _ => ch,
        };

        [DllImport("getuname.dll", CharSet = CharSet.Unicode)]
        private static extern int GetUName(ushort character, StringBuilder name);

        /// <summary>
        /// The character's name from Windows (getuname.dll, which Character Map uses), or a note
        /// when Windows has none (beyond U+FFFF, or the library missing).
        /// </summary>
        public static string NameOf(int codePoint)
        {
            if (codePoint > 0xFFFF) return "(not in Windows' list of names)";
            try
            {
                var name = new StringBuilder(256);
                int length = GetUName((ushort)codePoint, name);
                string s = length > 0 ? name.ToString().Trim() : "";
                return s.Length > 0 ? s : "(no name)";
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                return "(names not available on this computer)";
            }
        }

        /// <summary>The Unicode general category in words: "Lowercase letter", "Dash punctuation"…</summary>
        public static string CategoryOf(string ch)
        {
            UnicodeCategory c = CharUnicodeInfo.GetUnicodeCategory(ch, 0);
            string words = Regex.Replace(c.ToString(), "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();
            return char.ToUpperInvariant(words[0]) + words.Substring(1);
        }

        /// <summary>Windows' ANSI code page for the user's language (1252 in western Europe), or null.</summary>
        private static Encoding AnsiEncoding(out int codePage)
        {
            codePage = CultureInfo.CurrentCulture.TextInfo.ANSICodePage;
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); // the code pages beyond Unicode's, in .NET
                return Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException)
            {
                codePage = 0;
                return null;
            }
        }
    }
}

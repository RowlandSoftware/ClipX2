namespace ClipX2.UI
{
    /// <summary>
    /// The sizes the Favourites buttons can be (Settings, Display page). A button is its icon plus
    /// 2 pixels each side; Very small has two rows of buttons. Stored as the icon's size in pixels
    /// (<see cref="DisplaySettings.FavouritesIcon"/>).
    /// </summary>
    public static class FavouriteSizes
    {
        public sealed class Choice
        {
            public string Name { get; }
            /// <summary>The icon's size in pixels.</summary>
            public int Icon { get; }
            /// <summary>Rows of buttons (two rows fit the Favourites page only at 20 pixels).</summary>
            public int Rows { get; }
            public Choice(string name, int icon, int rows) { Name = name; Icon = icon; Rows = rows; }

            /// <summary>A button's side: the icon plus its border.</summary>
            public int Button => Icon + ButtonBorder;
            /// <summary>How many buttons fit.</summary>
            public int Fits => Width / Button * Rows;
            public override string ToString() => $"{Name}: {Fits} buttons";
        }

        public const int ButtonBorder = 4;
        /// <summary>The room for buttons on the Favourites page (its toolbar, less the toolbar's padding).</summary>
        public const int Width = 229;
        public const int LargeIcon = 40;

        public static readonly Choice[] All =
        {
            new Choice("Large", LargeIcon, 1), // 5 buttons
            new Choice("Medium", 32, 1),       // 6
            new Choice("Small", 24, 1),        // 8
            new Choice("Very small", 20, 2),   // 18, two rows of 9
        };

        /// <summary>The size with this icon size; Large if none has it.</summary>
        public static Choice For(int icon)
        {
            foreach (Choice s in All) if (s.Icon == icon) return s;
            return All[0];
        }
    }
}

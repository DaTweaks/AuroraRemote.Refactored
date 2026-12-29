using System.Collections.Generic;
using AuroraRemote.Core;

namespace AuroraRemote
{
    internal readonly record struct DisplayColumn(int Position, byte Value, int PixelCount);
    internal readonly record struct DisplayIcon(int Start, int End, bool Visible);

    internal sealed class DisplayLayout
    {
        public IReadOnlyList<DisplayColumn> Columns { get; }
        public IReadOnlyList<DisplayIcon> Icons { get; }

        private DisplayLayout(List<DisplayColumn> columns, List<DisplayIcon> icons)
        {
            Columns = columns;
            Icons = icons;
        }

        private static readonly Dictionary<int, (int Start, int End)> IconRanges = new()
        {
            [89] = (0, 60),
            [95] = (60, 125),
            [99] = (125, 160),
            [101] = (160, 200),
            [103] = (200, 240),
            [113] = (240, 315),
            [119] = (315, 410),
            [129] = (410, 480),
            [137] = (480, 525),
            [143] = (525, 600),
            [145] = (600, 623),
            [147] = (623, 666),
            [149] = (666, 700),
            [153] = (700, 775),
            [155] = (775, 835),
            [161] = (835, 875),
            [167] = (875, 920)
        };

        internal static DisplayLayout Decode(DisplayUpdate update)
        {
            var columns = new List<DisplayColumn>();
            var icons = new List<DisplayIcon>();

            for (int i = 0; i < update.Data.Length; i++)
            {
                int position = update.StartAddress + i;
                byte value = update.Data.Span[i];

                bool hasIcon = IconRanges.TryGetValue(position, out var range);

                columns.Add(new(position, value, hasIcon ? 7 : 8));

                if (hasIcon)
                    icons.Add(new(range.Start, range.End, (value & 0x80) != 0));
            }

            return new DisplayLayout(columns, icons);
        }
    }
}

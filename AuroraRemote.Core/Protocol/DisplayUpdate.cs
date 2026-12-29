using System.Collections;

namespace AuroraRemote.Core
{
    public readonly record struct DisplayColumn(int Position, byte Value, int PixelCount);
    public readonly record struct DisplayIcon(int Start, int End, bool Visible);

    public sealed class DisplayUpdate
    {
        public IReadOnlyList<DisplayColumn> Columns { get; }
        public IReadOnlyList<DisplayIcon> Icons { get; }

        private DisplayUpdate(List<DisplayColumn> columns, List<DisplayIcon> icons)
        {
            Columns = columns;
            Icons = icons;
        }

        internal static DisplayUpdate Decode(byte[] frame)
        {
            var columns = new List<DisplayColumn>();
            var icons = new List<DisplayIcon>();
            for (int row = 0; row < frame[2]; row++)
            {
                int position = frame[1] + row;
                byte value = frame[row + 3];
                int start = -1;
                int end = -1;

                switch (position)
                {
                    case 89:
                        start = 0; end = 60; break;
                    case 95:
                        start = 60; end = 125; break;
                    case 99:
                        start = 125; end = 160; break;
                    case 101:
                        start = 160; end = 200; break;
                    case 103:
                        start = 200; end = 240; break;
                    case 113:
                        start = 240; end = 315; break;
                    case 119:
                        start = 315; end = 410; break;
                    case 129:
                        start = 410; end = 480; break;
                    case 137:
                        start = 480; end = 525; break;
                    case 143:
                        start = 525; end = 600; break;
                    case 145:
                        start = 600; end = 623; break;
                    case 147:
                        start = 623; end = 666; break;
                    case 149:
                        start = 666; end = 700; break;
                    case 153:
                        start = 700; end = 775; break;
                    case 155:
                        start = 775; end = 835; break;
                    case 161:
                        start = 835; end = 875; break;
                    case 167:
                        start = 875; end = 920; break;
                }

                columns.Add(new(position, value, start >= 0 ? 7 : 8));
                if (start >= 0) icons.Add(new(start, end, (value & 0x80) != 0));
            }
            return new DisplayUpdate(columns, icons);
        }
    }
}

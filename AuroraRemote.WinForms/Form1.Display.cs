using System;
using System.Drawing;
using System.Windows.Forms;
using AuroraRemote.Core;

namespace AuroraRemote
{
    public partial class Form1
    {
        private void UpdateDisplay(DisplayUpdate frame)
        {
            var update = DisplayLayout.Decode(frame);
            Bitmap newDisplayPicture = new Bitmap(DisplayPictureBox.Image);
            using Graphics displayPicture = Graphics.FromImage(newDisplayPicture);
            foreach (var column in update.Columns)
            {
                for (int b = 0; b < column.PixelCount; b++)
                {
                    var brush = (column.Value & (1 << b)) != 0 ? Brushes.Green : Brushes.White;
                    var pixel = Display.GetPixelPosition(column.Position, b);
                    displayPicture.FillRectangle(brush, pixel.X, pixel.Y, Display.Dot, Display.Dot);
                }
            }
            foreach (var icon in update.Icons)
            {
                for (int aw = icon.Start; aw < icon.End; aw++)
                {
                    for (int ah = 0; ah < 8; ah++)
                    {
                        for (int b = 0; b < 8; b++)
                        {
                            bool on = icon.Visible && (AuroraIcons.topIcons[aw, ah] & (1 << b)) != 0;
                            displayPicture.FillRectangle(on ? Brushes.Green : Brushes.White, aw + 8, b + ah * 8, 1, 1);
                        }
                    }
                }
            }
            DisplayPictureBox.Image = newDisplayPicture;
        }
        private void DisplayClear()
        {
            Bitmap displayPicture = new Bitmap(Display.Width, Display.Height);
            Graphics displayBackGround = Graphics.FromImage(displayPicture);

            displayBackGround.FillRectangle(Brushes.Gray, 0, 0, Display.Width, Display.Height);
            displayBackGround.FillRectangle(Brushes.White, 0, 0, Display.Width, 65);

            for (int h = 66; h < Display.Height + 1; h += (Display.Dot + 1))
            {
                for (int w = 1; w < Display.Width; w += (Display.Dot + 1))
                {
                    displayBackGround.FillRectangle(Brushes.White, w, h, Display.Dot, Display.Dot);
                }
            }
            DisplayPictureBox.Image = displayPicture;
        }
    }
}

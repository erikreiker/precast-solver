// Ribbon button images drawn in code (no image files to ship): a rounded tile with the button's initials.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PrecastSolver.Revit
{
    internal static class RibbonIcons
    {
        static readonly Brush Tile = Freeze(new SolidColorBrush(Color.FromRgb(0x2F, 0x5D, 0x8A)));

        public static ImageSource Make(string initials, int size)
        {
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                double r = size / 6.0;
                dc.DrawRoundedRectangle(Tile, null, new Rect(0.5, 0.5, size - 1, size - 1), r, r);
                var text = new FormattedText(initials, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Condensed),
                    size * (initials.Length > 2 ? 0.34 : 0.44), Brushes.White, 1.0);
                dc.DrawText(text, new System.Windows.Point((size - text.Width) / 2, (size - text.Height) / 2));
            }
            var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Freeze();
            return bmp;
        }

        static Brush Freeze(Brush b) { b.Freeze(); return b; }
    }
}

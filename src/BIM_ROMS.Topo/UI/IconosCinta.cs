using System.Globalization;
using Brushes = System.Windows.Media.Brushes;
using DrawingVisual = System.Windows.Media.DrawingVisual;
using FontFamily = System.Windows.Media.FontFamily;
using FormattedText = System.Windows.Media.FormattedText;
using ImageSource = System.Windows.Media.ImageSource;
using PixelFormats = System.Windows.Media.PixelFormats;
using RenderTargetBitmap = System.Windows.Media.Imaging.RenderTargetBitmap;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using Typeface = System.Windows.Media.Typeface;
using WColor = System.Windows.Media.Color;

namespace VialPeru.Plugin.UI
{
    /// <summary>Iconos de cinta generados: cuadrado redondeado del color del módulo con texto blanco centrado.</summary>
    public static class IconosCinta
    {
        public static ImageSource Crear(System.Drawing.Color c, string texto, int px)
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                var fondo = new SolidColorBrush(WColor.FromRgb(c.R, c.G, c.B));
                dc.DrawRoundedRectangle(fondo, null, new System.Windows.Rect(0, 0, px, px), px * 0.22, px * 0.22);
                double tam = px * (texto.Length > 2 ? 0.36 : texto.Length > 1 ? 0.48 : 0.62);
                var ft = new FormattedText(texto, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Segoe UI"), System.Windows.FontStyles.Normal, System.Windows.FontWeights.Bold, System.Windows.FontStretches.Normal),
                    tam, Brushes.White, 1.0);
                dc.DrawText(ft, new System.Windows.Point((px - ft.Width) / 2, (px - ft.Height) / 2));
            }
            var bmp = new RenderTargetBitmap(px, px, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(dv);
            bmp.Freeze();
            return bmp;
        }
    }
}

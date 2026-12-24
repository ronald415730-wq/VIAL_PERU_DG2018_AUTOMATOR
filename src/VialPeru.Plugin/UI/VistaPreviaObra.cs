// =====================================================================================
//  Vista previa en vivo de una obra (canal, gavión, dique, muro): rellenos por material,
//  contornos, geotextil/acero, cotas, niveles y etiquetas. Rueda = zoom, arrastrar = mover,
//  doble clic = encuadrar.
// =====================================================================================
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using VialPeru.Normativa.Obras;

namespace VialPeru.Plugin.UI
{
    public sealed class VistaPreviaObra : Control
    {
        DibujoObra _d;
        float _zoom = 1f; PointF _pan; Point? _arrastre;

        public bool MostrarEtiquetas { get; set; } = true;

        public VistaPreviaObra()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(24, 30, 42);
            MouseWheel += (s, e) => { _zoom = Math.Max(0.2f, Math.Min(20f, _zoom * (e.Delta > 0 ? 1.15f : 1 / 1.15f))); Invalidate(); };
            MouseDown += (s, e) => { _arrastre = e.Location; Focus(); };
            MouseUp += (s, e) => _arrastre = null;
            MouseMove += (s, e) => { if (_arrastre is Point a) { _pan.X += e.X - a.X; _pan.Y += e.Y - a.Y; _arrastre = e.Location; Invalidate(); } };
            DoubleClick += (s, e) => { _zoom = 1; _pan = PointF.Empty; Invalidate(); };
        }

        public void Mostrar(DibujoObra d) { _d = d; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            if (_d == null || _d.Elementos.Count == 0)
            {
                TextRenderer.DrawText(g, "Sin vista previa", Font, ClientRectangle, Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            var (x0, y0, x1, y1) = _d.Limites();
            foreach (var c in _d.Cotas) { x0 = Math.Min(x0, Math.Min(c.A.X, c.B.X) - 0.6); x1 = Math.Max(x1, Math.Max(c.A.X, c.B.X) + 0.6); y0 = Math.Min(y0, Math.Min(c.A.Y, c.B.Y) - 0.8); }
            double w = Math.Max(1e-3, x1 - x0), h = Math.Max(1e-3, y1 - y0);
            float m = 24;
            float esc = (float)Math.Min((Width - 2 * m) / w, (Height - 2 * m - 18) / h) * _zoom;
            float ox = (float)(Width / 2f - (x0 + w / 2) * esc) + _pan.X, oy = (float)(Height / 2f + (y0 + h / 2) * esc) + _pan.Y;
            PointF T(P2 p) => new PointF(ox + (float)p.X * esc, oy - (float)p.Y * esc);

            // rellenos
            foreach (var el in _d.Elementos.Where(x => x.Cerrado && x.Puntos.Count >= 3))
            {
                var st = Materiales.De(el.Material);
                var pts = el.Puntos.Select(T).ToArray();
                int alfa = el.Material == Material.Agua ? 110 : 235;
                using (var b = new SolidBrush(Color.FromArgb(alfa, st.R, st.G, st.B))) g.FillPolygon(b, pts);
                if (el.Material == Material.Enrocado || el.Material == Material.EnrocadoUna || el.Material == Material.Gavion || el.Material == Material.ColchonReno)
                    using (var hb = new HatchBrush(HatchStyle.DiagonalCross, Color.FromArgb(70, 40, 30, 20), Color.Transparent)) g.FillPolygon(hb, pts);
                else if (el.Material == Material.Grava || el.Material == Material.RellenoFiltrante || el.Material == Material.Solado || el.Material == Material.Arena)
                    using (var hb = new HatchBrush(HatchStyle.DottedGrid, Color.FromArgb(90, 60, 50, 30), Color.Transparent)) g.FillPolygon(hb, pts);
                else if (el.Material == Material.RellenoCompactado || el.Material == Material.Terreno)
                    using (var hb = new HatchBrush(HatchStyle.WideUpwardDiagonal, Color.FromArgb(50, 80, 50, 20), Color.Transparent)) g.FillPolygon(hb, pts);
            }
            // contornos y líneas
            foreach (var el in _d.Elementos)
            {
                var st = Materiales.De(el.Material);
                var pts = el.Puntos.Select(T).ToArray();
                if (pts.Length < 2) continue;
                bool linea = !el.Cerrado || st.Grosor > 0;
                var col = linea ? Color.FromArgb(st.R, st.G, st.B) : Color.FromArgb(230, 235, 240);
                if (el.Material == Material.Agua) col = Color.FromArgb(120, 190, 255);
                using var pen = new Pen(col, st.Grosor > 0 ? 2.4f : el.Material == Material.Terreno ? 1.6f : 1.1f);
                if (el.Discontinua) pen.DashStyle = DashStyle.Dash;
                if (el.Cerrado) g.DrawPolygon(pen, pts); else g.DrawLines(pen, pts);
            }
            using var fTxt = new Font("Segoe UI", 7.5f);
            // cotas
            using (var pc = new Pen(Color.FromArgb(110, 231, 183), 1f))
                foreach (var c in _d.Cotas)
                {
                    var a = T(c.A); var b = T(c.B);
                    float dx = b.X - a.X, dy = b.Y - a.Y, L = (float)Math.Sqrt(dx * dx + dy * dy); if (L < 1) continue;
                    float nx = dy / L, ny = -dx / L;
                    float des = Math.Abs(c.Desfase) < 1e-6 ? -12 : (float)(c.Desfase * esc);
                    var a2 = new PointF(a.X + nx * des, a.Y + ny * des); var b2 = new PointF(b.X + nx * des, b.Y + ny * des);
                    g.DrawLine(pc, a, a2); g.DrawLine(pc, b, b2); g.DrawLine(pc, a2, b2);
                    g.FillEllipse(Brushes.MediumAquamarine, a2.X - 2, a2.Y - 2, 4, 4); g.FillEllipse(Brushes.MediumAquamarine, b2.X - 2, b2.Y - 2, 4, 4);
                    var mid = new PointF((a2.X + b2.X) / 2, (a2.Y + b2.Y) / 2);
                    TextRenderer.DrawText(g, c.Texto ?? c.Valor.ToString("0.00"), fTxt, new Point((int)mid.X + 3, (int)mid.Y - 14), Color.FromArgb(167, 243, 208));
                }
            // niveles
            foreach (var n in _d.Niveles)
            {
                var p = T(n.Punto);
                var tri = new[] { p, new PointF(p.X - 5, p.Y - 8), new PointF(p.X + 5, p.Y - 8) };
                using (var b = new SolidBrush(n.Agua ? Color.FromArgb(96, 165, 250) : Color.FromArgb(250, 204, 21))) g.FillPolygon(b, tri);
                TextRenderer.DrawText(g, n.Texto, fTxt, new Point((int)p.X + 7, (int)p.Y - 20), n.Agua ? Color.FromArgb(147, 197, 253) : Color.FromArgb(253, 224, 71));
            }
            // etiquetas
            if (MostrarEtiquetas)
                using (var pl = new Pen(Color.FromArgb(180, 203, 213, 225), 1f))
                    foreach (var t in _d.Etiquetas)
                    {
                        var a = T(t.Punto); var b = T(t.Texto);
                        g.DrawLine(pl, a, b); g.FillEllipse(Brushes.White, a.X - 2, a.Y - 2, 4, 4);
                        TextRenderer.DrawText(g, t.Contenido, fTxt, new Point((int)b.X + 2, (int)b.Y - 14), Color.FromArgb(226, 232, 240));
                    }
            // título y estado
            int bad = _d.Verificaciones.Count(v => v.Estado == Estado.Falla), warn = _d.Verificaciones.Count(v => v.Estado == Estado.Advertencia);
            string est = _d.Verificaciones.Count == 0 ? "" : bad > 0 ? $"   ✖ {bad} verificación(es) no cumplen" : warn > 0 ? $"   ⚠ {warn} aviso(s)" : "   ✔ todas las verificaciones cumplen";
            using var fT = new Font("Segoe UI Semibold", 8.5f);
            TextRenderer.DrawText(g, _d.Titulo + est, fT, new Point(8, Height - 20), bad > 0 ? Color.FromArgb(252, 165, 165) : Color.FromArgb(203, 213, 225));
            TextRenderer.DrawText(g, "rueda: zoom · arrastrar: mover · doble clic: encuadrar", fTxt, new Point(8, 6), Color.FromArgb(100, 116, 139));
        }
    }
}

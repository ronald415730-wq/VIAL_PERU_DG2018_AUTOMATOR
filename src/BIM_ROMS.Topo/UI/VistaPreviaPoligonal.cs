// =====================================================================================
//  Vista previa en vivo de una poligonal con un EstiloPoligonal (GDI+).
//  Usa la misma geometría que el dibujo en AutoCAD (VialPeru.Normativa.DisenoAnotacion).
//  También dibuja la comparación medida / compensada de la libreta de campo.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using VialPeru.Normativa;

namespace VialPeru.Plugin.UI
{
    public sealed class VistaPreviaPoligonal : Control
    {
        public EstiloPoligonal Estilo { get; set; }
        public IList<(double X, double Y)> Puntos { get; set; } = DisenoAnotacion.Muestra();
        public bool Cerrado { get; set; } = true;
        public bool Achurar { get; set; } = true;
        public bool FondoOscuro { get; set; }
        /// <summary>Modo compensación: recorrido medido (abierto, con error) y poligonal compensada.</summary>
        public IList<(double X, double Y)> Medido { get; set; }
        public IList<(double X, double Y)> Compensado { get; set; }
        public string Leyenda { get; set; } = "";

        private double _k, _ox, _oy;

        public VistaPreviaPoligonal()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Color.White;
        }

        private Color Tinta => FondoOscuro ? Color.FromArgb(235, 235, 235) : Color.FromArgb(30, 41, 59);

        private Color C(string texto, int alfa = 255)
        {
            var t = Tinta;
            var (r, g, b) = ColorBR.Leer(texto).Rgb(((byte)t.R, (byte)t.G, (byte)t.B));
            if (!FondoOscuro && r > 235 && g > 235 && b > 235) { r = 30; g = 41; b = 59; }   // blanco (7) sobre papel
            return Color.FromArgb(Math.Max(0, Math.Min(255, alfa)), r, g, b);
        }

        private PointF W(double x, double y) => new PointF((float)(_ox + x * _k), (float)(_oy - y * _k));
        private PointF W((double X, double Y) p) => W(p.X, p.Y);

        private void Encuadrar(IEnumerable<(double X, double Y)> pts, Rectangle r)
        {
            var l = pts.ToList();
            double x0 = l.Min(q => q.X), x1 = l.Max(q => q.X), y0 = l.Min(q => q.Y), y1 = l.Max(q => q.Y);
            double m = Math.Max(x1 - x0, y1 - y0) * 0.18; if (m <= 0) m = 1;
            x0 -= m; x1 += m; y0 -= m; y1 += m;
            _k = Math.Min(r.Width / (x1 - x0), r.Height / (y1 - y0));
            _ox = r.Left + (r.Width - (x1 - x0) * _k) / 2 - x0 * _k;
            _oy = r.Top + (r.Height - (y1 - y0) * _k) / 2 + y1 * _k;
        }

        private static string FamiliaPantalla(string fuente)
        {
            var (shx, ttf, _) = CatalogoEstilo.DatosFuente(fuente);
            return string.IsNullOrEmpty(shx) ? ttf : "Arial";
        }

        private void Texto(Graphics g, string s, (double X, double Y) p, double h, string fuente, string color, double rotRad = 0)
        {
            if (string.IsNullOrEmpty(s) || h <= 0) return;
            float px = (float)Math.Max(5, Math.Min(60, h * _k * 1.35));
            using (var f = new Font(FamiliaPantalla(fuente), px, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(C(color)))
            {
                var st = g.Save();
                var pt = W(p);
                g.TranslateTransform(pt.X, pt.Y);
                g.RotateTransform((float)(-rotRad * 180 / Math.PI));
                var sz = g.MeasureString(s, f);
                g.DrawString(s, f, b, -sz.Width / 2, -sz.Height / 2);
                g.Restore(st);
            }
        }

        private static DashStyle Trazo(string tipo)
        {
            switch ((tipo ?? "").ToUpperInvariant())
            {
                case "DASHED": case "HIDDEN": case "ACAD_ISO02W100": return DashStyle.Dash;
                case "CENTER": case "DASHDOT": return DashStyle.DashDot;
                case "PHANTOM": case "BORDER": case "DIVIDE": return DashStyle.DashDotDot;
                case "DOT": return DashStyle.Dot;
                default: return DashStyle.Solid;
            }
        }

        private static float Ancho(int grosor) => grosor <= 0 ? 1f : Math.Max(1f, grosor / 22f);

        private Brush Relleno(string patron, string color, int transparencia)
        {
            int alfa = (int)Math.Round(255 * (1 - Math.Max(0, Math.Min(90, transparencia)) / 100.0));
            var c = C(color, alfa);
            string p = (patron ?? "SOLID").ToUpperInvariant();
            if (p == "SOLID") return new SolidBrush(c);
            HatchStyle hs;
            switch (p)
            {
                case "ANSI31": hs = HatchStyle.ForwardDiagonal; break;
                case "ANSI32": hs = HatchStyle.WideUpwardDiagonal; break;
                case "ANSI37": hs = HatchStyle.DiagonalCross; break;
                case "NET": case "CROSS": hs = HatchStyle.Cross; break;
                case "DOTS": hs = HatchStyle.Percent10; break;
                case "AR-SAND": hs = HatchStyle.Percent20; break;
                case "GRAVEL": hs = HatchStyle.DottedDiamond; break;
                case "HONEY": hs = HatchStyle.Weave; break;
                case "EARTH": hs = HatchStyle.Horizontal; break;
                case "SQUARE": hs = HatchStyle.LargeGrid; break;
                default: hs = HatchStyle.BackwardDiagonal; break;
            }
            return new HatchBrush(hs, C(color, Math.Max(alfa, 160)), Color.Transparent);
        }

        protected override void OnPaint(PaintEventArgs pe)
        {
            var g = pe.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(FondoOscuro ? Color.FromArgb(33, 40, 48) : Color.White);
            var r = new Rectangle(10, 10, Width - 20, Height - 40);
            if (r.Width < 40 || r.Height < 40) return;
            try
            {
                if (Compensado != null && Compensado.Count >= 3) PintarCompensacion(g, r);
                else if (Estilo != null && Puntos != null && Puntos.Count >= 2) PintarEstilo(g, r);
            }
            catch (Exception ex)
            {
                TextRenderer.DrawText(g, "Vista previa no disponible: " + ex.Message, Font, r, Color.IndianRed);
            }
            using (var f = new Font("Segoe UI", 8.5f))
                TextRenderer.DrawText(g, Leyenda, f, new Rectangle(8, Height - 26, Width - 16, 22), FondoOscuro ? Color.Silver : Color.FromArgb(100, 116, 139),
                                      TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void PintarEstilo(Graphics g, Rectangle rect)
        {
            var e = Estilo;
            var d = new DisenoAnotacion(Puntos, Cerrado);
            Encuadrar(d.P, rect);
            var pts = d.P.Select(W).ToArray();

            // Achurado
            if (Achurar && d.Cerrado && e.Achurado.Ver)
                using (var b = Relleno(e.Achurado.Patron, e.Achurado.Color, e.Achurado.Transparencia)) g.FillPolygon(b, pts);

            // Sectores de ángulo (debajo de la línea)
            var a = e.Angulo;
            if (a.Ver && a.VerSector)
                foreach (var v in d.Vertices.Where(x => x.TieneAngulo))
                    using (var b = Relleno(a.PatronSector, a.ColorSector, a.TransparenciaSector))
                    {
                        float rr = (float)(a.Radio * _k);
                        var c = W(v.P);
                        if (rr < 1) continue;
                        g.FillPie(b, c.X - rr, c.Y - rr, 2 * rr, 2 * rr, (float)(-(v.SectorInicio + v.SectorBarrido) * 180 / Math.PI), (float)(v.SectorBarrido * 180 / Math.PI));
                    }

            // Polilínea
            var colLinea = e.Linea.AplicarFormato ? e.Linea.Color : "7";
            using (var pen = new Pen(C(colLinea), e.Linea.AplicarFormato ? Ancho(e.Linea.Grosor) : 1.6f) { DashStyle = e.Linea.AplicarFormato ? Trazo(e.Linea.TipoLinea) : DashStyle.Solid })
            {
                if (d.Cerrado) g.DrawPolygon(pen, pts); else g.DrawLines(pen, pts);
            }

            // Arcos y textos de ángulo
            if (a.Ver)
                foreach (var v in d.Vertices.Where(x => x.TieneAngulo))
                {
                    var c = W(v.P);
                    float rr = (float)(a.Radio * _k);
                    if (a.VerArco && rr >= 1)
                        using (var pen = new Pen(C(a.ColorArco), Ancho(a.GrosorArco)) { DashStyle = Trazo(a.TipoLineaArco) })
                            g.DrawArc(pen, c.X - rr, c.Y - rr, 2 * rr, 2 * rr, (float)(-(v.SectorInicio + v.SectorBarrido) * 180 / Math.PI), (float)(v.SectorBarrido * 180 / Math.PI));
                    if (a.VerTexto)
                    {
                        double dt = a.Radio + a.Altura * 1.2;
                        Texto(g, e.TextoAngulo(v.Angulo), (v.P.X + dt * Math.Cos(v.Bisectriz), v.P.Y + dt * Math.Sin(v.Bisectriz)), a.Altura, a.Fuente, a.ColorTexto);
                    }
                }

            // Tramos
            var t = e.Tramo;
            double signo = t.Posicion == PosicionTexto.Exterior ? 1 : -1;
            foreach (var lado in d.Lados)
            {
                var lineas = new List<string>();
                if (t.VerDistancia) lineas.Add(e.TextoDistancia(lado.Longitud));
                if (t.VerRumbo) lineas.Add(Topografia.Rumbo(lado.Azimut, Math.Max(0, a.DecimalesSeg), string.IsNullOrWhiteSpace(t.LetraOeste) ? "W" : t.LetraOeste.Trim()));
                if (t.VerAzimut) lineas.Add("Az " + Topografia.GMS(lado.Azimut, Math.Max(0, a.DecimalesSeg)));
                for (int k = 0; k < lineas.Count; k++)
                    Texto(g, lineas[k], lado.Desplazado(signo * (t.Separacion * t.Altura + k * t.Altura * 1.5)), t.Altura, t.Fuente, t.ColorTexto, lado.RotacionLegible);
            }

            // Vértices
            var ev = e.Vertice;
            for (int i = 0; i < d.Vertices.Length; i++)
            {
                var v = d.Vertices[i];
                var c = W(v.P);
                float rr = (float)Math.Max(2, ev.Radio * _k);
                if (ev.VerCirculo)
                {
                    if (ev.Relleno) using (var b = new SolidBrush(C(ev.ColorCirculo))) g.FillEllipse(b, c.X - rr, c.Y - rr, 2 * rr, 2 * rr);
                    using (var pen = new Pen(C(ev.ColorCirculo), 1.2f)) g.DrawEllipse(pen, c.X - rr, c.Y - rr, 2 * rr, 2 * rr);
                }
                double dist = Math.Max(0, ev.Radio) + ev.Altura * 1.1;
                var pos = (v.P.X - dist * Math.Cos(v.Bisectriz), v.P.Y - dist * Math.Sin(v.Bisectriz));
                if (ev.VerNombre) Texto(g, e.NombreVertice(i), pos, ev.Altura, ev.Fuente, ev.ColorTexto);
                if (ev.VerCoordenadas)
                {
                    int dc = Math.Max(0, Math.Min(6, ev.DecimalesCoord));
                    double hc = ev.Altura * 0.55, y0 = pos.Item2 - (ev.VerNombre ? ev.Altura * 0.9 : 0);
                    Texto(g, "E " + v.P.X.ToString("F" + dc), (pos.Item1, y0 - hc * 0.2), hc, ev.Fuente, ev.ColorTexto);
                    Texto(g, "N " + v.P.Y.ToString("F" + dc), (pos.Item1, y0 - hc * 1.6), hc, ev.Fuente, ev.ColorTexto);
                }
            }

            // Resumen
            var rs = e.Resumen;
            if (rs.Ver)
            {
                var l = new List<string>();
                int da = Math.Max(0, Math.Min(6, rs.DecimalesArea));
                if (rs.VerNombre) l.Add("POLÍGONO 1");
                if (d.Cerrado)
                {
                    if (rs.VerArea) l.Add($"ÁREA = {d.Area.ToString("N" + da)} m²");
                    if (rs.VerHectareas) l.Add($"ÁREA = {(d.Area / 10000).ToString("N4")} ha");
                    if (rs.VerPerimetro) l.Add($"PERÍMETRO = {d.Perimetro.ToString("N" + Math.Max(0, t.Decimales))} m");
                }
                else if (rs.VerPerimetro || rs.VerArea) l.Add($"LONGITUD = {d.Perimetro:N2} m");
                if (l.Count > 0)
                {
                    float px = (float)Math.Max(6, Math.Min(40, rs.Altura * _k * 1.35));
                    using (var f = new Font(FamiliaPantalla(rs.Fuente), px, GraphicsUnit.Pixel))
                    {
                        string s = string.Join("\n", l);
                        var sz = g.MeasureString(s, f);
                        var c = W(d.Centro);
                        var caja = new RectangleF(c.X - sz.Width / 2, c.Y - sz.Height / 2, sz.Width, sz.Height);
                        if (rs.Fondo) using (var b = new SolidBrush(FondoOscuro ? Color.FromArgb(33, 40, 48) : Color.White)) g.FillRectangle(b, RectangleF.Inflate(caja, 4, 3));
                        if (rs.Marco) using (var pen = new Pen(C(rs.ColorMarco), 1.2f)) g.DrawRectangle(pen, caja.X - 6, caja.Y - 5, caja.Width + 12, caja.Height + 10);
                        using (var b = new SolidBrush(C(rs.Color)))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                            g.DrawString(s, f, b, caja, sf);
                    }
                }
            }
        }

        private void PintarCompensacion(Graphics g, Rectangle rect)
        {
            var todos = Compensado.Concat(Medido ?? new List<(double, double)>()).ToList();
            Encuadrar(todos, rect);
            var comp = Compensado.Select(W).ToArray();
            using (var b = new SolidBrush(Color.FromArgb(40, 16, 185, 129))) g.FillPolygon(b, comp);
            using (var pen = new Pen(Color.FromArgb(16, 150, 110), 2f)) g.DrawPolygon(pen, comp);
            if (Medido != null && Medido.Count >= 2)
            {
                var med = Medido.Select(W).ToArray();
                using (var pen = new Pen(Color.FromArgb(220, 38, 38), 1.4f) { DashStyle = DashStyle.Dash }) g.DrawLines(pen, med);
                using (var pen = new Pen(Color.FromArgb(245, 158, 11), 2f) { EndCap = LineCap.ArrowAnchor })
                    g.DrawLine(pen, med[med.Length - 1], med[0]);
            }
            using (var f = new Font("Segoe UI", 8f))
                for (int i = 0; i < comp.Length; i++)
                {
                    g.FillEllipse(Brushes.SeaGreen, comp[i].X - 3, comp[i].Y - 3, 6, 6);
                    g.DrawString((i + 1).ToString(), f, FondoOscuro ? Brushes.White : Brushes.Black, comp[i].X + 4, comp[i].Y - 14);
                }
        }
    }
}

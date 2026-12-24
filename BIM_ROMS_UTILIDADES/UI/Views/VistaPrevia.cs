// =====================================================================================
//  Dibujo WPF de la vista previa en vivo y de las miniaturas de las 4 galerías × 12 diseños.
//  Usa el mismo núcleo (DisenoLamina, Escalas, Catalogos, MapaPeru) que el dibujo en AutoCAD,
//  así lo que se ve aquí es lo que queda en la lámina.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using BimRomsSanea.Enlamine.Core;
using WPoint = System.Windows.Point;

namespace BimRomsSanea.Enlamine.UI
{
    public static class VistaPrevia
    {
        /// <summary>Color de un índice ACI (inyectable: dentro de AutoCAD se usa la paleta oficial).</summary>
        public static Func<short, Color> Aci = a =>
        {
            switch (a)
            {
                case 1: return Colors.Red; case 2: return Colors.Yellow; case 3: return Color.FromRgb(0, 200, 0); case 4: return Colors.Cyan;
                case 5: return Colors.Blue; case 6: return Colors.Magenta; case 7: return Colors.Black; case 8: return Color.FromRgb(128, 128, 128);
                case 9: return Color.FromRgb(192, 192, 192); case 254: return Color.FromRgb(230, 230, 230); case 255: return Colors.White;
                default: return Color.FromRgb((byte)(a * 37 % 256), (byte)(a * 91 % 256), (byte)(a * 53 % 256));
            }
        };

        public static Brush Hex(string h) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(h));
        static Brush B(Color c, double op = 1) => new SolidColorBrush(Color.FromArgb((byte)(255 * op), c.R, c.G, c.B));

        // ------------------------------------------------------------------ miniaturas
        static Border Tarjeta(UIElement contenido, string titulo, int id)
        {
            var sp = new StackPanel { Width = 122 };
            sp.Children.Add(new Border { Background = Brushes.White, Height = 86, Child = contenido, CornerRadius = new CornerRadius(3) });
            sp.Children.Add(new TextBlock { Text = $"{id:00} · {titulo}", Foreground = Brushes.WhiteSmoke, FontSize = 10.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
            return new Border { Child = sp, Margin = new Thickness(3), Padding = new Thickness(3), Tag = id, ToolTip = titulo };
        }

        public static Border Membrete(EstiloMembrete e)
        {
            var c = new Canvas { Width = 116, Height = 82 };
            Rect(c, 2, 2, 112, 78, null, Brushes.Black, e.MarcoDoble ? 1.6 : 1);
            double cx = 82;
            double[] fr = { 0.30, 0.07, 0.20, 0.13, 0.30 }; double y = 4;
            for (int i = 0; i < fr.Length; i++)
            {
                double h = 74 * fr[i];
                Rect(c, cx, y, 30, h, null, Hex(e.Hex1), 0.6);
                if (e.RellenoCabeceras || i == 4) Rect(c, cx, y, 30, Math.Min(4, h), Hex(i == 4 && e.FranjaSuperiorTitulo ? e.Hex1 : e.Hex2), null, 0);
                y += h;
            }
            if (e.LogoCirculo) c.Children.Add(Pos(new Ellipse { Width = 6, Height = 6, Fill = Hex(e.Hex2) }, cx + 2, 60));
            // lote de ejemplo en la zona de dibujo
            var lote = new Polygon { Points = new PointCollection { new WPoint(15, 60), new WPoint(40, 18), new WPoint(70, 30), new WPoint(62, 66) }, Stroke = Brushes.Black, Fill = Hex(e.Hex2), StrokeThickness = 0.8, Opacity = 0.5 };
            c.Children.Add(lote);
            return Tarjeta(c, e.Nombre, e.Id);
        }

        public static Border Norte(EstiloNorte n)
        {
            var c = new Canvas { Width = 116, Height = 82 };
            var g = new Canvas { Width = 70, Height = 70 };
            DibujarNorte(g, n.Id, 35, 35, 30, 0);
            c.Children.Add(Pos(g, 23, 6));
            return Tarjeta(c, n.Nombre, n.Id);
        }

        /// <summary>Glifo de norte (miniatura y vista previa). r = mitad del alto, rot en grados (antihorario).</summary>
        public static void DibujarNorte(Canvas c, int id, double x, double y, double r, double rotGrados)
        {
            var grupo = new Canvas();
            Brush neg = Brushes.Black, ac = id == 10 ? Hex("#0891B2") : id == 4 || id == 9 ? Brushes.Red : id == 8 ? Hex("#EAB308") : Brushes.Black;
            Polygon Tri(params double[] p) { var pg = new Polygon { Fill = neg, Stroke = neg, StrokeThickness = 0.5 }; for (int i = 0; i < p.Length; i += 2) pg.Points.Add(new WPoint(x + p[i] * r, y - p[i + 1] * r)); return pg; }
            void Circ(double rr) => grupo.Children.Add(Pos(new Ellipse { Width = 2 * rr * r, Height = 2 * rr * r, Stroke = id == 10 ? ac : neg, StrokeThickness = 1 }, x - rr * r, y - rr * r));
            if (id == 5 || id == 6 || id == 7 || id == 10 || id == 12) Circ(id == 12 ? 0.76 : 0.62);
            if (id == 12 || id == 7) Circ(id == 12 ? 0.68 : 0.56);
            if (id == 2 || id == 3 || id == 12)
            {
                int puntas = id == 2 ? 4 : 8;
                for (int k = 0; k < puntas; k++)
                {
                    double a = Math.PI / 2 + k * 2 * Math.PI / puntas, rr = (k % 2 == 0 || puntas == 4) ? 0.7 : 0.5, ri = 0.14;
                    var t = Tri(0, 0, Math.Cos(a) * rr, Math.Sin(a) * rr, Math.Cos(a + Math.PI / puntas) * ri, Math.Sin(a + Math.PI / puntas) * ri);
                    if (id == 12) t.Fill = t.Stroke = Hex("#1D4ED8");
                    grupo.Children.Add(t);
                }
            }
            else
            {
                var t = id == 6 ? Tri(0, 0.84, -0.32, -0.36, 0.32, -0.36) : id == 11 ? Tri(0, 0.6, -0.16, -0.3, 0.16, -0.3) : Tri(0, 0.72, -0.24, -0.7, 0, -0.5);
                if (id == 10 || id == 8) t.Fill = t.Stroke = ac;
                grupo.Children.Add(t);
                if (id != 6 && id != 11) { var t2 = Tri(0, 0.72, 0.24, -0.7, 0, -0.5); t2.Fill = id == 4 ? Brushes.Red : Brushes.White; grupo.Children.Add(t2); }
                if (id == 9) grupo.Children.Add(new Line { X1 = x, Y1 = y + 0.7 * r, X2 = x - 0.2 * r, Y2 = y - 0.7 * r, Stroke = Brushes.Red, StrokeThickness = 1 });
            }
            var tn = new TextBlock { Text = id == 9 ? "NC" : "N", FontFamily = new FontFamily("Arial Black"), FontSize = Math.Max(6, r * 0.32), Foreground = id == 10 ? ac : neg };
            grupo.Children.Add(Pos(tn, x - r * 0.12, y - r * 1.02));
            grupo.RenderTransform = new RotateTransform(-rotGrados, x, y);
            c.Children.Add(grupo);
        }

        public static Border Ubicacion(EstiloUbicacion u)
        {
            var c = new Canvas { Width = 116, Height = 82, Background = u.Id == 11 ? Hex("#1F2937") : Brushes.White };
            var deps = MapaPeru.Departamentos.ToList();
            if (deps.Count > 0)
            {
                var tf = Ajuste(deps.SelectMany(d => d.Anillos.SelectMany(a => a)).ToList(), 3, 3, 110, 76, true);
                foreach (var d in deps)
                    foreach (var a in d.Anillos)
                    {
                        bool res = d.Nombre == "LAMBAYEQUE";
                        var pg = new Polygon { Stroke = Hex(u.Id == 11 ? "#9CA3AF" : "#374151"), StrokeThickness = 0.4, Fill = res ? Hex(u.HexResalte) : Hex(u.HexRelleno) };
                        foreach (var p in a.Where((q, i) => i % 3 == 0)) pg.Points.Add(tf(p));
                        c.Children.Add(pg);
                    }
            }
            if (u.ViewportSecundario) Rect(c, 4, 54, 28, 24, null, Brushes.Black, 1);
            return Tarjeta(c, u.Nombre, u.Id);
        }

        public static Border Diseno(DisenoEtiqueta d)
        {
            var c = new Canvas { Width = 116, Height = 82 };
            var pts = new[] { new WPoint(14, 66), new WPoint(30, 14), new WPoint(98, 22), new WPoint(92, 70) };
            var pg = new Polygon { Points = new PointCollection(pts), Stroke = Hex(d.HexLinea), StrokeThickness = 1.4 };
            if (d.Relleno) pg.Fill = new SolidColorBrush(((SolidColorBrush)Hex(d.HexRelleno)).Color) { Opacity = 1 - d.Transparencia / 100.0 + 0.15 };
            c.Children.Add(pg);
            Etiqueta(c, "25.437", 56, 10, Hex(d.HexTextos), Hex(d.HexMascara), 8, d.Textos.Contains(7));
            Etiqueta(c, "31.205", 96, 40, Hex(d.HexTextos), Hex(d.HexMascara), 8, d.Textos.Contains(7), -84);
            c.Children.Add(Pos(new Ellipse { Width = 22, Height = 22, Stroke = Hex(d.HexNumeros), StrokeThickness = 1.4, Fill = Brushes.White }, 47, 32));
            c.Children.Add(Pos(new TextBlock { Text = "01", FontFamily = new FontFamily("Arial Black"), FontSize = 9, Foreground = Hex(d.HexNumeros) }, 51, 36));
            return Tarjeta(c, d.Nombre, d.Id);
        }

        static void Etiqueta(Canvas c, string s, double x, double y, Brush fg, Brush fondo, double fs, bool mascara, double rot = 0)
        {
            var tb = new TextBlock { Text = s, FontSize = fs, Foreground = fg, Background = mascara ? fondo : null, Padding = new Thickness(1, 0, 1, 0) };
            tb.RenderTransform = new RotateTransform(rot);
            c.Children.Add(Pos(tb, x - fs * 1.4, y));
        }

        // ------------------------------------------------------------------ vista previa completa
        /// <summary>Dibuja la lámina completa (mm de papel) en el lienzo.</summary>
        public static string Lamina(Canvas cv, OpcionesEnlamine o, IList<Metricas> lotes)
        {
            cv.Children.Clear();
            Metricas m = null;
            if (lotes != null && lotes.Count > 0)
            {
                var todos = lotes.SelectMany(l => l.Vertices).ToList();
                m = lotes.Count == 1 ? lotes[0] : new Metricas { Vertices = todos, Ajuste = Geometria.RectanguloMinimo(todos), Centroide = Geometria.Centroide(Geometria.EnvolventeConvexa(todos)), Area = lotes.Sum(l => l.Area), Perimetro = lotes.Sum(l => l.Perimetro) };
            }
            var ejemplo = m == null;
            if (ejemplo) m = Geometria.Analizar(new[] { new P2(0, 0), new P2(62, 8), new P2(70, 41), new P2(12, 36) });

            FormatoIso f; Escalas.Ajuste aj;
            if (o.Formato == "AUTO") (f, aj) = Escalas.FormatoOptimo(m.Ajuste, o.Margen, o.EscalaFija > 0 ? o.EscalaFija : 5000);
            else { f = FormatoIso.Crear(o.Formato, o.Orient); var z0 = f.ZonaDibujo; aj = Escalas.Elegir(m.Ajuste, z0.x1 - z0.x0, z0.y1 - z0.y0, o.Margen, o.GirarVista); }
            if (o.EscalaFija > 0) aj.Escala = o.EscalaFija;
            cv.Width = f.Ancho; cv.Height = f.Alto;
            WPoint P(double x, double y) => new WPoint(x, f.Alto - y);
            var est = Catalogos.Membrete(o.Membrete);
            double hB = DisenoLamina.AlturaBase(f);

            cv.Children.Add(new Rectangle { Width = f.Ancho, Height = f.Alto, Fill = Brushes.White });
            RectP(cv, f, f.MarcoX0, f.MarcoY0, f.MarcoX1, f.MarcoY1, null, Brushes.Black, est.MarcoDoble ? 2.2 : 1.4);
            var z = DisenoLamina.Zonas(f);
            foreach (var k in new[] { DisenoLamina.Ubicacion, DisenoLamina.Escala, DisenoLamina.Cuadro, DisenoLamina.Leyenda, DisenoLamina.Rotulo })
            {
                var cz = z[k]; RectP(cv, f, cz.X0, cz.Y0, cz.X1, cz.Y1, null, Hex(est.Hex1), 0.8);
                double hb = Math.Min(hB * 2, cz.Alto * 0.9);
                if (est.RellenoCabeceras || k == DisenoLamina.Rotulo && est.FranjaSuperiorTitulo) RectP(cv, f, cz.X0, cz.Y1 - hb, cz.X1, cz.Y1, Hex(est.Hex1), null, 0);
                string tit = k == DisenoLamina.Ubicacion ? "PLANO DE UBICACIÓN" : k == DisenoLamina.Escala ? "ESC. 1/" + aj.Escala : k == DisenoLamina.Cuadro ? "CUADRO RESUMEN" : k == DisenoLamina.Leyenda ? "LEYENDA" : Autor.Marca + " | " + Autor.Empresa;
                Texto(cv, tit, P(cz.X0 + 2, cz.Y1 - hb * 0.15), hB * 0.9, est.RellenoCabeceras || k == DisenoLamina.Rotulo && est.FranjaSuperiorTitulo ? Brushes.White : Hex(est.Hex1), true);
            }
            // cuadro resumen
            var cc = z[DisenoLamina.Cuadro]; var cam = DisenoLamina.CamposCuadro;
            var vals = new[] { Fmt.N3(m.Area), Fmt.N3(m.AreaHa), Fmt.N3(m.Perimetro), m.NumVertices.ToString(), Fmt.N3(m.Centroide.X), Fmt.N3(m.Centroide.Y), $"{o.Datos.Datum} / {o.Datos.ZonaUtm}S", ProyeccionUtm.EsteValido(m.Centroide.X) ? Fmt.N6(ProyeccionUtm.FactorEscala(m.Centroide.X, m.Centroide.Y, o.Datos.ZonaUtm)) : "1.000000" };
            double fila = (cc.Alto - Math.Min(hB * 2, cc.Alto * 0.9)) / cam.Length;
            for (int i = 0; i < cam.Length; i++)
            {
                double yy = cc.Y1 - Math.Min(hB * 2, cc.Alto * 0.9) - i * fila;
                Texto(cv, cam[i].etiqueta + ":  " + vals[i], P(cc.X0 + 2, yy - fila * 0.2), Math.Min(hB * 0.75, fila * 0.55), Brushes.Black, false);
            }
            // rótulo
            var cr = z[DisenoLamina.Rotulo]; var d = o.Datos;
            string[] lineas = { d.Proyecto, "PROPIETARIO: " + d.Propietario, "UBICACIÓN: " + (string.IsNullOrWhiteSpace(d.Ubicacion) ? string.Join(" - ", new[] { d.Distrito, d.Provincia, d.Departamento }.Where(s => !string.IsNullOrWhiteSpace(s))) : d.Ubicacion), d.Plano, $"ESCALA 1/{aj.Escala}   FECHA {d.Fecha}", $"LÁMINA {d.Lamina} · {d.LaminaXdeY}", d.Profesional, d.Cip + " · " + Autor.Dni };
            for (int i = 0; i < lineas.Length; i++) Texto(cv, lineas[i], P(cr.X0 + 2, cr.Y1 - cr.Alto * (0.16 + i * 0.1)), hB * (i == 0 ? 1.1 : 0.8), i == 0 ? Brushes.Black : Brushes.DimGray, i == 0 || i == 5);
            // ubicación (mapa)
            var cu = z[DisenoLamina.Ubicacion].Reducir(2); var eu = Catalogos.Ubicacion(o.Ubicacion);
            var deps = MapaPeru.Departamentos.ToList();
            if (deps.Count > 0)
            {
                var tf = Ajuste(deps.SelectMany(x => x.Anillos.SelectMany(a => a)).ToList(), cu.X0, f.Alto - cu.Y1 + hB * 2.2, cu.Ancho, cu.Alto - hB * 2.4, true);
                foreach (var dp in deps) foreach (var a in dp.Anillos)
                {
                    bool res = MapaPeru.SinTildes(dp.Nombre) == MapaPeru.SinTildes(d.Departamento);
                    var pg = new Polygon { Stroke = Brushes.DimGray, StrokeThickness = 0.3, Fill = res ? Hex(eu.HexResalte) : Hex(eu.HexRelleno) };
                    foreach (var p in a.Where((q, i) => i % 2 == 0)) pg.Points.Add(tf(p));
                    cv.Children.Add(pg);
                }
            }
            // ventana + lote girado a escala
            var zd = z[DisenoLamina.Dibujo];
            RectP(cv, f, zd.X0, zd.Y0, zd.X1, zd.Y1, null, Brushes.LightGray, 0.5);
            double s = 1000.0 / aj.Escala;
            var cen = new P2((zd.X0 + zd.X1) / 2, (zd.Y0 + zd.Y1) / 2);
            Func<P2, P2> mp = q => (q - m.Ajuste.Centro).Rotar(aj.Twist) * s + cen;
            var dis = Catalogos.Diseno(o.DisenoEtiquetas);
            IEnumerable<Metricas> lista = lotes != null && lotes.Count > 0 ? lotes : new[] { m };
            int nl = 1;
            foreach (var lt in lista)
            {
                var pg = new Polygon { Stroke = Hex(dis.HexLinea), StrokeThickness = 1.2 };
                foreach (var v in lt.Vertices) { var q = mp(v); pg.Points.Add(P(q.X, q.Y)); }
                if (o.RellenoLotes) pg.Fill = B(Aci(o.AciRelleno), Math.Max(0.08, 1 - o.TransparenciaRelleno / 100.0));
                cv.Children.Add(pg);
                if (o.Textos.Contains(2) || o.Textos.Contains(5) || o.Textos.Contains(7) || o.Textos.Contains(1) || o.Textos.Contains(12))
                    for (int i = 0; i < lt.Vertices.Count; i++)
                    {
                        var a = mp(lt.Vertices[i]); var b = mp(lt.Vertices[(i + 1) % lt.Vertices.Count]);
                        double L = lt.Vertices[i].Dist(lt.Vertices[(i + 1) % lt.Vertices.Count]);
                        double ang = Math.Atan2(b.Y - a.Y, b.X - a.X); double leg = Geometria.AnguloLegible(ang);
                        bool horizontal = o.Textos.Contains(1) || o.Textos.Contains(12);
                        var tb = new TextBlock { Text = Fmt.N3(L), FontSize = hB * 0.9, Foreground = B(Aci(o.AciTextos)), Background = o.Textos.Contains(7) ? B(Aci(o.AciMascara)) : null };
                        tb.RenderTransform = new RotateTransform(horizontal ? 0 : -leg * 180 / Math.PI);
                        var mid = (a + b) * 0.5; cv.Children.Add(Pos(tb, mid.X - hB * 2, f.Alto - mid.Y - hB * 1.2));
                    }
                if (o.Textos.Contains(4))
                {
                    var c0 = mp(lt.Centroide); double r = hB * 2.2;
                    cv.Children.Add(Pos(new Ellipse { Width = 2 * r, Height = 2 * r, Stroke = B(Aci(o.AciNumeros)), StrokeThickness = 1, Fill = Brushes.White }, c0.X - r, f.Alto - c0.Y - r));
                    Texto(cv, (o.PrefijoLote + nl.ToString("00")).Replace("LT-", ""), P(c0.X - r * 0.55, c0.Y + r * 0.5), hB * 1.3, B(Aci(o.AciNumeros)), true, "Arial Black");
                }
                nl++;
            }
            if (o.Grilla)
            {
                double esp = o.GrillaEspaciamiento > 0 ? o.GrillaEspaciamiento : Escalas.EspaciamientoGrilla(Math.Min(zd.Ancho, zd.Alto) / s);
                double paso = esp * s, cruz = hB * 1.2;
                for (double gx = zd.X0 + paso / 2; gx < zd.X1; gx += paso)
                    for (double gy = zd.Y0 + paso / 2; gy < zd.Y1; gy += paso)
                        if (o.GrillaCruces) { cv.Children.Add(new Line { X1 = gx - cruz, X2 = gx + cruz, Y1 = f.Alto - gy, Y2 = f.Alto - gy, Stroke = Brushes.Gray, StrokeThickness = 0.3 }); cv.Children.Add(new Line { X1 = gx, X2 = gx, Y1 = f.Alto - gy - cruz, Y2 = f.Alto - gy + cruz, Stroke = Brushes.Gray, StrokeThickness = 0.3 }); }
                if (!o.GrillaCruces)
                {
                    for (double gx = zd.X0 + paso / 2; gx < zd.X1; gx += paso) cv.Children.Add(new Line { X1 = gx, X2 = gx, Y1 = f.Alto - zd.Y0, Y2 = f.Alto - zd.Y1, Stroke = Brushes.LightGray, StrokeThickness = 0.3 });
                    for (double gy = zd.Y0 + paso / 2; gy < zd.Y1; gy += paso) cv.Children.Add(new Line { X1 = zd.X0, X2 = zd.X1, Y1 = f.Alto - gy, Y2 = f.Alto - gy, Stroke = Brushes.LightGray, StrokeThickness = 0.3 });
                }
            }
            double tam = Math.Min(zd.Ancho, zd.Alto) * 0.11;
            DibujarNorte(cv, o.Norte, zd.X1 - tam * 0.75, f.Alto - (zd.Y1 - tam * 0.75), tam / 2, aj.Twist * 180 / Math.PI);
            return $"{f} · {aj}" + (aj.Cabe ? "" : " · ¡NO CABE! elija otro formato o escala") + (ejemplo ? " · (lote de ejemplo: seleccione sus poligonales)" : $" · {lista.Count()} lote(s), área total {Fmt.N3(m.Area)} m²");
        }

        // ------------------------------------------------------------------ utilidades
        static Func<P2, WPoint> Ajuste(List<P2> pts, double x0, double y0, double w, double h, bool lonLat)
        {
            double minX = pts.Min(p => p.X), maxX = pts.Max(p => p.X), minY = pts.Min(p => p.Y), maxY = pts.Max(p => p.Y);
            double cl = lonLat ? Math.Cos((minY + maxY) / 2 * Math.PI / 180) : 1;
            double s = Math.Min(w / ((maxX - minX) * cl), h / (maxY - minY));
            double ox = x0 + (w - (maxX - minX) * cl * s) / 2, oy = y0 + (h - (maxY - minY) * s) / 2;
            return p => new WPoint(ox + (p.X - minX) * cl * s, oy + (maxY - p.Y) * s);
        }
        static T Pos<T>(T e, double x, double y) where T : UIElement { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); return e; }
        static void Rect(Canvas c, double x, double y, double w, double h, Brush fill, Brush stroke, double th) =>
            c.Children.Add(Pos(new Rectangle { Width = Math.Max(0, w), Height = Math.Max(0, h), Fill = fill, Stroke = stroke, StrokeThickness = th }, x, y));
        static void RectP(Canvas c, FormatoIso f, double x0, double y0, double x1, double y1, Brush fill, Brush stroke, double th) =>
            Rect(c, x0, f.Alto - y1, x1 - x0, y1 - y0, fill, stroke, th);
        static void Texto(Canvas c, string s, WPoint p, double h, Brush b, bool negrita, string fuente = "Arial") =>
            c.Children.Add(Pos(new TextBlock { Text = s ?? "", FontSize = Math.Max(1, h * 1.3), Foreground = b, FontFamily = new FontFamily(fuente), FontWeight = negrita ? FontWeights.Bold : FontWeights.Normal }, p.X, p.Y));
    }
}

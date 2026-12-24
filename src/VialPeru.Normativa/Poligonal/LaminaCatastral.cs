// =====================================================================================
//  Lámina catastral automática (sin AutoCAD, con pruebas):
//   · rectángulo de área mínima y giro de mejor ajuste de la vista (traído de Enlamine)
//   · formato automático A3 / A2 / A1 y escala normalizada
//   · escala gráfica
//   · mapa del Perú (INEI simplificado): departamento, provincia, distrito y ubigeo del predio
//   · 4 símbolos de norte: flecha, estrella, mono de Nasca y colibrí de Nasca
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace VialPeru.Normativa.Poligonal
{
    /// <summary>Rectángulo orientado: centro, lado largo, lado corto y ángulo del lado largo (grados, -90 a 90).</summary>
    public sealed class RectanguloOrientado
    {
        public double Cx, Cy, Largo, Corto, Angulo;
    }

    public static class LaminaCatastral
    {
        public static readonly string[] Formatos = { "A3", "A2", "A1" };

        // -----------------------------------------------------------------
        //  Hoja y ventana perimétrica (mm). Debe coincidir con modPlanoPerimetrico.
        // -----------------------------------------------------------------
        public static (double W, double H) Hoja(string formato)
        {
            switch ((formato ?? "").ToUpperInvariant().Replace("ISO", "").Trim())
            {
                case "A1": return (841, 594);
                case "A2": return (594, 420);
                default: return (420, 297);
            }
        }

        /// <summary>Tamaño del viewport perimétrico: hoja menos márgenes (10), columna derecha (125) y aire (8), en mm de A3 escalados.</summary>
        public static (double Ancho, double Alto) VentanaPerimetrica(string formato)
        {
            var (w, h) = Hoja(formato);
            double f = w / 420.0;
            return (w - 161 * f, h - 36 * f);
        }

        // -----------------------------------------------------------------
        //  Rectángulo de área mínima (calibres rotatorios sobre la envolvente convexa)
        // -----------------------------------------------------------------
        public static List<(double X, double Y)> Envolvente(IEnumerable<(double X, double Y)> entrada)
        {
            var p = entrada.Distinct().OrderBy(q => q.X).ThenBy(q => q.Y).ToList();
            if (p.Count < 3) return p;
            double Cruz((double X, double Y) o, (double X, double Y) a, (double X, double Y) b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
            var h = new List<(double X, double Y)>();
            foreach (var q in p) { while (h.Count >= 2 && Cruz(h[h.Count - 2], h[h.Count - 1], q) <= 0) h.RemoveAt(h.Count - 1); h.Add(q); }
            int inf = h.Count + 1;
            for (int i = p.Count - 2; i >= 0; i--) { var q = p[i]; while (h.Count >= inf && Cruz(h[h.Count - 2], h[h.Count - 1], q) <= 0) h.RemoveAt(h.Count - 1); h.Add(q); }
            h.RemoveAt(h.Count - 1);
            return h;
        }

        public static RectanguloOrientado RectanguloMinimo(IEnumerable<(double X, double Y)> pts)
        {
            var h = Envolvente(pts);
            if (h.Count == 0) return new RectanguloOrientado();
            if (h.Count < 3)
            {
                var a = h[0]; var b = h[h.Count - 1];
                return Normalizar(new RectanguloOrientado { Cx = (a.X + b.X) / 2, Cy = (a.Y + b.Y) / 2, Largo = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y)), Angulo = Math.Atan2(b.Y - a.Y, b.X - a.X) * 180 / Math.PI });
            }
            RectanguloOrientado mejor = null; double areaMin = double.MaxValue;
            for (int i = 0; i < h.Count; i++)
            {
                var e = (X: h[(i + 1) % h.Count].X - h[i].X, Y: h[(i + 1) % h.Count].Y - h[i].Y);
                double l = Math.Sqrt(e.X * e.X + e.Y * e.Y);
                if (l < 1e-12) continue;
                double c = e.X / l, s = e.Y / l;
                double u0 = double.MaxValue, u1 = double.MinValue, v0 = double.MaxValue, v1 = double.MinValue;
                foreach (var q in h)
                {
                    double dx = q.X - h[0].X, dy = q.Y - h[0].Y, u = dx * c + dy * s, v = -dx * s + dy * c;
                    u0 = Math.Min(u0, u); u1 = Math.Max(u1, u); v0 = Math.Min(v0, v); v1 = Math.Max(v1, v);
                }
                double area = (u1 - u0) * (v1 - v0);
                if (area < areaMin - 1e-9)
                {
                    areaMin = area;
                    double um = (u0 + u1) / 2, vm = (v0 + v1) / 2;
                    mejor = new RectanguloOrientado { Cx = h[0].X + um * c - vm * s, Cy = h[0].Y + um * s + vm * c, Largo = u1 - u0, Corto = v1 - v0, Angulo = Math.Atan2(s, c) * 180 / Math.PI };
                }
            }
            return Normalizar(mejor);
        }

        private static RectanguloOrientado Normalizar(RectanguloOrientado r)
        {
            if (r.Corto > r.Largo) { (r.Largo, r.Corto) = (r.Corto, r.Largo); r.Angulo += 90; }
            r.Angulo = Plegar90(r.Angulo);
            return r;
        }

        /// <summary>Lleva un ángulo de dirección (sin sentido) al intervalo (-90, 90].</summary>
        public static double Plegar90(double g)
        {
            g %= 180.0;
            if (g > 90 + 1e-9) g -= 180;
            if (g <= -90 + 1e-9) g += 180;
            return g;
        }

        /// <summary>
        /// Giro de la vista (grados, antihorario, como TwistAngle) que deja el lado largo del predio
        /// paralelo al lado largo de la ventana. Lados casi alineados (menos de 0.5°) no se giran.
        /// </summary>
        public static double GiroOptimo(IList<(double X, double Y)> p, bool ventanaHorizontal = true)
        {
            var r = RectanguloMinimo(p);
            double g = -r.Angulo + (ventanaHorizontal ? 0 : 90);
            g = Plegar90(g);
            if (Math.Abs(g) < 0.5) g = 0;
            return Math.Round(g, 4);
        }

        /// <summary>
        /// Giro de mejor ajuste para una ventana de <paramref name="anchoMm"/> × <paramref name="altoMm"/>:
        /// compara alinear el lado largo con el ancho o con el alto de la ventana (y no girar) y elige
        /// el que da la escala más grande. Si la diferencia es menor de 3 %, gana el giro más pequeño,
        /// para que el norte quede lo más vertical posible.
        /// </summary>
        public static double GiroOptimo(IList<(double X, double Y)> p, double anchoMm, double altoMm)
        {
            var r = RectanguloMinimo(p);
            var cand = new[] { 0.0, Plegar90(-r.Angulo), Plegar90(-r.Angulo + 90) }
                .Select(g => Math.Abs(g) < 0.5 ? 0 : Math.Round(g, 4)).Distinct().ToList();
            double Ocupa(double g) { var (w, h) = PlanoPerimetrico.TamanoGirado(p, g); return Math.Max(w / anchoMm, h / altoMm); }
            double mejor = cand.Min(Ocupa);
            return cand.Where(g => Ocupa(g) <= mejor * 1.03).OrderBy(g => Math.Abs(g)).First();
        }

        /// <summary>
        /// Formato más pequeño (A3, A2, A1) en el que el predio entra con una escala no mayor que
        /// <paramref name="escalaMaxima"/>. Si en ninguno entra, A1 con su escala ajustada.
        /// </summary>
        public static (string Formato, int Escala) FormatoAuto(IList<(double X, double Y)> p, double giro, int escalaMaxima = 1000, double ocupacion = 0.70)
        {
            var (w, h) = PlanoPerimetrico.TamanoGirado(p, giro);
            foreach (var f in Formatos)
            {
                var (vw, vh) = VentanaPerimetrica(f);
                int e = PlanoPerimetrico.EscalaAjustada(w, h, vw, vh, ocupacion);
                if (e <= escalaMaxima) return (f, e);
            }
            var (aw, ah) = VentanaPerimetrica("A1");
            return ("A1", PlanoPerimetrico.EscalaAjustada(w, h, aw, ah, ocupacion));
        }

        // -----------------------------------------------------------------
        //  Escala gráfica
        // -----------------------------------------------------------------
        /// <summary>Longitud total (m) y número de divisiones de una escala gráfica de unos <paramref name="mmDeseados"/> mm.</summary>
        public static (double TotalM, int Divisiones) BarraEscala(int escala, double mmDeseados = 60)
        {
            double m = mmDeseados * escala / 1000.0;
            double p = Math.Pow(10, Math.Floor(Math.Log10(m)));
            double[] pasos = { 1, 2, 2.5, 5, 10 };
            double total = p;
            foreach (var k in pasos) if (k * p <= m) total = k * p;
            int div = (total / p) % 5 == 0 || (total / p) == 10 ? 5 : (total / p) % 2 == 0 ? 4 : 5;
            return (total, div);
        }

        // -----------------------------------------------------------------
        //  Puntos dentro de polígono (para rótulos del lote)
        // -----------------------------------------------------------------
        public static bool Contiene(IList<(double X, double Y)> poly, double x, double y)
        {
            bool dentro = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                var a = poly[i]; var b = poly[j];
                if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) dentro = !dentro;
            }
            return dentro;
        }
    }

    // =====================================================================
    //  Mapa del Perú (límites INEI simplificados)
    // =====================================================================
    public sealed class Ambito
    {
        public char Nivel;               // D = departamento, P = provincia, T = distrito
        public string Codigo, Nombre, Padre;
        public List<List<(double X, double Y)>> Anillos = new List<List<(double X, double Y)>>();   // lon/lat grados
        public (double X0, double Y0, double X1, double Y1) Caja;
        public bool Contiene(double lon, double lat) =>
            lon >= Caja.X0 && lon <= Caja.X1 && lat >= Caja.Y0 && lat <= Caja.Y1 && Anillos.Any(a => LaminaCatastral.Contiene(a, lon, lat));
        public override string ToString() => Nombre;
    }

    public static class MapaPeru
    {
        public const string Recurso = "VialPeru.Normativa.peru_limites.txt.gz";
        private static List<Ambito> _todos;
        private static readonly object _cerrojo = new object();

        public static List<Ambito> Todos
        {
            get
            {
                lock (_cerrojo)
                {
                    if (_todos != null) return _todos;
                    using (var s = typeof(MapaPeru).Assembly.GetManifestResourceStream(Recurso))
                        _todos = s == null ? new List<Ambito>() : Leer(s);
                    return _todos;
                }
            }
        }

        /// <summary>Formato compacto (gzip): F|nivel|código|nombre|padre y P|lon lat lon lat ...</summary>
        public static List<Ambito> Leer(Stream gz)
        {
            var r = new List<Ambito>(); Ambito act = null;
            using (var z = new GZipStream(gz, CompressionMode.Decompress))
            using (var sr = new StreamReader(z, Encoding.UTF8))
            {
                string l;
                while ((l = sr.ReadLine()) != null)
                {
                    if (l.StartsWith("F|"))
                    {
                        var p = l.Split('|');
                        act = new Ambito { Nivel = p[1][0], Codigo = p[2], Nombre = p[3], Padre = p.Length > 4 ? p[4] : "" };
                        r.Add(act);
                    }
                    else if (l.StartsWith("P|") && act != null)
                    {
                        var v = l.Substring(2).Split(' ');
                        var anillo = new List<(double X, double Y)>(v.Length / 2);
                        for (int i = 0; i + 1 < v.Length; i += 2)
                            anillo.Add((double.Parse(v[i], CultureInfo.InvariantCulture), double.Parse(v[i + 1], CultureInfo.InvariantCulture)));
                        act.Anillos.Add(anillo);
                    }
                }
            }
            foreach (var a in r)
            {
                var pts = a.Anillos.SelectMany(x => x).ToList();
                if (pts.Count > 0) a.Caja = (pts.Min(p => p.X), pts.Min(p => p.Y), pts.Max(p => p.X), pts.Max(p => p.Y));
            }
            return r;
        }

        /// <summary>Departamento, provincia y distrito que contienen el punto (grados). El código del distrito es su ubigeo.</summary>
        public static (Ambito Dep, Ambito Prov, Ambito Dist) Localizar(double lon, double lat)
        {
            var todos = Todos;
            var dist = todos.FirstOrDefault(a => a.Nivel == 'T' && a.Contiene(lon, lat));
            Ambito prov = null, dep = null;
            if (dist != null)
            {
                prov = todos.FirstOrDefault(a => a.Nivel == 'P' && a.Codigo == dist.Padre);
                dep = todos.FirstOrDefault(a => a.Nivel == 'D' && dist.Codigo.StartsWith(a.Codigo));
            }
            prov ??= todos.FirstOrDefault(a => a.Nivel == 'P' && a.Contiene(lon, lat));
            dep ??= todos.FirstOrDefault(a => a.Nivel == 'D' && a.Contiene(lon, lat));
            return (dep, prov, dist);
        }

        public static IEnumerable<Ambito> Hijos(Ambito padre) =>
            padre == null ? Todos.Where(a => a.Nivel == 'D')
            : padre.Nivel == 'D' ? Todos.Where(a => a.Nivel == 'P' && a.Codigo.StartsWith(padre.Codigo))
            : Todos.Where(a => a.Nivel == 'T' && a.Padre == padre.Codigo);
    }

    // =====================================================================
    //  Símbolos de norte (coordenadas en una caja de 1 × 1 centrada; el norte hacia +Y)
    // =====================================================================
    public sealed class FormaNorte
    {
        public List<List<(double X, double Y)>> Rellenos = new List<List<(double X, double Y)>>();
        public List<List<(double X, double Y)>> Lineas = new List<List<(double X, double Y)>>();
        public (double X, double Y) PosN = (0, 0.62);
    }

    public static class Nortes
    {
        public static readonly string[] Nombres = { "Flecha", "Estrella", "Mono de Nasca", "Colibrí de Nasca" };

        private static List<(double X, double Y)> Circulo(double cx, double cy, double r, int n = 36, double a0 = 0, double a1 = 2 * Math.PI)
        {
            var l = new List<(double X, double Y)>();
            for (int i = 0; i <= n; i++) { double t = a0 + (a1 - a0) * i / n; l.Add((cx + r * Math.Cos(t), cy + r * Math.Sin(t))); }
            return l;
        }

        private static List<(double X, double Y)> Espiral(double cx, double cy, double r0, double vueltas, int n = 60, double a0 = 0)
        {
            var l = new List<(double X, double Y)>();
            for (int i = 0; i <= n; i++) { double t = (double)i / n, a = a0 + t * vueltas * 2 * Math.PI, r = r0 * (1 - t * 0.92); l.Add((cx + r * Math.Cos(a), cy + r * Math.Sin(a))); }
            return l;
        }

        public static FormaNorte Forma(int estilo)
        {
            var f = new FormaNorte();
            switch (estilo)
            {
                case 1: // Estrella de 8 puntas (rosa de los vientos), mitades alternas rellenas
                    for (int k = 0; k < 8; k++)
                    {
                        double a = Math.PI / 2 + k * Math.PI / 4, largo = k % 2 == 0 ? 0.5 : 0.3, ancho = k % 2 == 0 ? 0.09 : 0.06;
                        var punta = (Math.Cos(a) * largo, Math.Sin(a) * largo);
                        var izq = (Math.Cos(a + Math.PI / 2) * ancho, Math.Sin(a + Math.PI / 2) * ancho);
                        var der = (Math.Cos(a - Math.PI / 2) * ancho, Math.Sin(a - Math.PI / 2) * ancho);
                        f.Rellenos.Add(new List<(double, double)> { (0, 0), punta, izq });
                        f.Lineas.Add(new List<(double, double)> { (0, 0), punta, der, (0, 0) });
                    }
                    f.Lineas.Add(Circulo(0, 0, 0.2));
                    f.PosN = (0, 0.6);
                    break;

                case 2: // Mono de Nasca: cola en espiral, cuerpo, brazos; la flecha sale de la cabeza
                    f.Lineas.Add(new List<(double, double)> { (0, -0.5), (0, 0.5) });                     // eje
                    f.Rellenos.Add(new List<(double, double)> { (0, 0.5), (-0.07, 0.3), (0, 0.34) });      // punta
                    f.Lineas.Add(new List<(double, double)> { (0, 0.5), (0.07, 0.3), (0, 0.34) });
                    f.Lineas.Add(Circulo(0, 0.2, 0.06));                                                    // cabeza
                    f.Lineas.Add(new List<(double, double)> { (-0.1, 0.12), (-0.1, -0.12), (0.1, -0.12), (0.1, 0.12), (-0.1, 0.12) }); // cuerpo
                    f.Lineas.Add(new List<(double, double)> { (-0.1, 0.08), (-0.24, 0.16), (-0.27, 0.24), (-0.22, 0.26) });   // brazo izq.
                    f.Lineas.Add(new List<(double, double)> { (0.1, 0.08), (0.24, 0.16), (0.27, 0.24), (0.22, 0.26) });       // brazo der.
                    f.Lineas.Add(new List<(double, double)> { (-0.06, -0.12), (-0.14, -0.26), (-0.2, -0.28) });               // piernas
                    f.Lineas.Add(new List<(double, double)> { (0.06, -0.12), (0.14, -0.26), (0.2, -0.28) });
                    var cola = new List<(double, double)> { (0, -0.12) };
                    cola.AddRange(Espiral(0, -0.32, 0.17, 2.2, 80, Math.PI / 2));
                    f.Lineas.Add(cola);
                    f.PosN = (0, 0.6);
                    break;

                case 3: // Colibrí de Nasca: el pico es la flecha; alas abiertas y cola en abanico
                    f.Rellenos.Add(new List<(double, double)> { (0, 0.5), (-0.03, 0.26), (0.03, 0.26) });                      // pico
                    f.Lineas.Add(Circulo(0, 0.2, 0.06));                                                                       // cabeza
                    f.Lineas.Add(new List<(double, double)> { (-0.05, 0.15), (-0.06, -0.18), (0, -0.24), (0.06, -0.18), (0.05, 0.15) }); // cuerpo
                    foreach (int s in new[] { -1, 1 })
                    {
                        f.Lineas.Add(new List<(double, double)> { (0.05 * s, 0.08), (0.5 * s, 0.22), (0.46 * s, 0.14), (0.5 * s, 0.1), (0.44 * s, 0.03), (0.47 * s, -0.01), (0.06 * s, -0.04) });
                        f.Lineas.Add(new List<(double, double)> { (0.15 * s, 0.1), (0.36 * s, 0.15) });
                        f.Lineas.Add(new List<(double, double)> { (0.15 * s, 0.05), (0.34 * s, 0.06) });
                    }
                    for (int k = -2; k <= 2; k++)
                        f.Lineas.Add(new List<(double, double)> { (0, -0.24), (k * 0.06, -0.5) });                              // cola
                    f.PosN = (0, 0.62);
                    break;

                default: // Flecha: media punta rellena, media en contorno, sobre un círculo
                    f.Rellenos.Add(new List<(double, double)> { (0, 0.5), (-0.16, -0.32), (0, -0.16) });
                    f.Lineas.Add(new List<(double, double)> { (0, 0.5), (0.16, -0.32), (0, -0.16), (0, 0.5) });
                    f.Lineas.Add(Circulo(0, 0, 0.27));
                    f.PosN = (0, 0.64);
                    break;
            }
            return f;
        }
    }
}

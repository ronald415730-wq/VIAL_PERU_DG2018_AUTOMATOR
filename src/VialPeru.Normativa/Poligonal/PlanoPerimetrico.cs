// =====================================================================================
//  Plano perimétrico A3-A2-A1: geometría pura (sin AutoCAD) para la grilla de coordenadas,
//  la escala ajustada al polígono, los formatos de rótulo y las filas del cuadro técnico.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VialPeru.Normativa.Poligonal
{
    /// <summary>Segmento de la grilla ya transformado a coordenadas del papel (mm).</summary>
    public sealed class LineaGrilla
    {
        /// <summary>true = línea de Este constante (vertical sin rotación); false = Norte constante.</summary>
        public bool EsEste { get; set; }
        public double Valor { get; set; }
        public double X1 { get; set; }
        public double Y1 { get; set; }
        public double X2 { get; set; }
        public double Y2 { get; set; }
        /// <summary>Ángulo de la línea en el papel (radianes).</summary>
        public double Angulo => Math.Atan2(Y2 - Y1, X2 - X1);
    }

    public static class PlanoPerimetrico
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Escalas normalizadas que ofrece la ventana.</summary>
        public static readonly int[] Escalas =
        {
            50, 75, 100, 125, 150, 200, 250, 300, 400, 500, 600, 750, 1000, 1250, 1500, 2000, 2500, 3000,
            4000, 5000, 7500, 10000, 15000, 20000, 25000, 50000,
        };

        /// <summary>Formatos del rótulo de la grilla (índice guardado en la configuración).</summary>
        public static readonly string[] FormatosRotulo =
        {
            "NORTE: 8660050 · ESTE: 280050",
            "N: 8660050 · E: 280050",
            "N 8 660 050 · E 280 050",
            "8660050 · 280050",
            "N=8660050.00 · E=280050.00",
        };

        /// <summary>Intervalo "redondo" de la grilla para que entren unas 5 líneas en <paramref name="anchoMm"/> a la escala dada.</summary>
        public static double IntervaloAuto(int escala, double anchoMm, int lineasObjetivo = 5)
        {
            double anchoTerreno = anchoMm * escala / 1000.0;
            double bruto = anchoTerreno / Math.Max(1, lineasObjetivo);
            double[] pasos = { 1, 2, 2.5, 5 };
            double p10 = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(bruto, 1e-6))));
            foreach (double k in pasos.Concat(new[] { 10.0 }))
                if (k * p10 >= bruto * 0.85) return k * p10;
            return 10 * p10;
        }

        /// <summary>Primera escala normalizada con la que el rectángulo (en m) entra en la ventana (mm) con un margen.</summary>
        public static int EscalaAjustada(double anchoM, double altoM, double ventanaAnchoMm, double ventanaAltoMm, double margen = 0.80)
        {
            if (anchoM <= 0 && altoM <= 0) return Escalas[0];
            double necesaria = Math.Max(anchoM / (ventanaAnchoMm * margen), altoM / (ventanaAltoMm * margen)) * 1000.0;
            foreach (int e in Escalas) if (e >= necesaria) return e;
            return (int)(Math.Ceiling(necesaria / 1000.0) * 1000);
        }

        /// <summary>Ancho y alto (m) del polígono una vez girado el ángulo de vista (grados, antihorario).</summary>
        public static (double Ancho, double Alto) TamanoGirado(IList<(double X, double Y)> p, double giroGrados)
        {
            double a = giroGrados * Math.PI / 180.0, c = Math.Cos(a), s = Math.Sin(a);
            double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue;
            foreach (var q in p)
            {
                double x = q.X * c - q.Y * s, y = q.X * s + q.Y * c;
                x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
            }
            return (x1 - x0, y1 - y0);
        }

        /// <summary>Modelo (E, N) → papel (mm) para una ventana con centro de vista, escala 1:<paramref name="escala"/> y giro.</summary>
        public static (double X, double Y) APapel((double X, double Y) m, (double X, double Y) centroVista, (double X, double Y) centroVentana,
                                                  int escala, double giroGrados)
        {
            double k = 1000.0 / escala, a = giroGrados * Math.PI / 180.0;
            double dx = (m.X - centroVista.X) * k, dy = (m.Y - centroVista.Y) * k;
            return (centroVentana.X + dx * Math.Cos(a) - dy * Math.Sin(a), centroVentana.Y + dx * Math.Sin(a) + dy * Math.Cos(a));
        }

        /// <summary>Papel (mm) → modelo (E, N): inversa de <see cref="APapel"/>.</summary>
        public static (double X, double Y) AModelo((double X, double Y) papel, (double X, double Y) centroVista, (double X, double Y) centroVentana,
                                                   int escala, double giroGrados)
        {
            double k = escala / 1000.0, a = -giroGrados * Math.PI / 180.0;
            double dx = papel.X - centroVentana.X, dy = papel.Y - centroVentana.Y;
            return (centroVista.X + (dx * Math.Cos(a) - dy * Math.Sin(a)) * k, centroVista.Y + (dx * Math.Sin(a) + dy * Math.Cos(a)) * k);
        }

        /// <summary>Recorta el segmento al rectángulo (Liang-Barsky). Devuelve false si queda fuera.</summary>
        public static bool Recortar(ref double x1, ref double y1, ref double x2, ref double y2, double xmin, double ymin, double xmax, double ymax)
        {
            double dx = x2 - x1, dy = y2 - y1, t0 = 0, t1 = 1;
            double[] p = { -dx, dx, -dy, dy };
            double[] q = { x1 - xmin, xmax - x1, y1 - ymin, ymax - y1 };
            for (int i = 0; i < 4; i++)
            {
                if (Math.Abs(p[i]) < 1e-12) { if (q[i] < 0) return false; continue; }
                double t = q[i] / p[i];
                if (p[i] < 0) { if (t > t1) return false; if (t > t0) t0 = t; }
                else { if (t < t0) return false; if (t < t1) t1 = t; }
            }
            double nx1 = x1 + t0 * dx, ny1 = y1 + t0 * dy, nx2 = x1 + t1 * dx, ny2 = y1 + t1 * dy;
            x1 = nx1; y1 = ny1; x2 = nx2; y2 = ny2;
            return (Math.Abs(x2 - x1) + Math.Abs(y2 - y1)) > 1e-6;
        }

        /// <summary>
        /// Líneas de la grilla UTM dentro de una ventana rectangular del papel (centro, ancho, alto en mm).
        /// Cada línea va de borde a borde de la ventana, ya girada y recortada.
        /// </summary>
        public static List<LineaGrilla> Grilla((double X, double Y) centroVista, (double X, double Y) centroVentana, double anchoMm, double altoMm,
                                               int escala, double giroGrados, double pasoE, double pasoN)
        {
            var r = new List<LineaGrilla>();
            if (pasoE <= 0 || pasoN <= 0) return r;
            double xmin = centroVentana.X - anchoMm / 2, xmax = centroVentana.X + anchoMm / 2;
            double ymin = centroVentana.Y - altoMm / 2, ymax = centroVentana.Y + altoMm / 2;
            // Rango del modelo visible: esquinas de la ventana llevadas al modelo
            var esq = new[] { (xmin, ymin), (xmax, ymin), (xmax, ymax), (xmin, ymax) }
                .Select(c => AModelo(c, centroVista, centroVentana, escala, giroGrados)).ToList();
            double e0 = esq.Min(c => c.X), e1 = esq.Max(c => c.X), n0 = esq.Min(c => c.Y), n1 = esq.Max(c => c.Y);
            if ((e1 - e0) / pasoE > 400 || (n1 - n0) / pasoN > 400) return r;   // protección: intervalo demasiado pequeño

            void Agregar(bool esEste, double v, (double X, double Y) a, (double X, double Y) b)
            {
                var pa = APapel(a, centroVista, centroVentana, escala, giroGrados);
                var pb = APapel(b, centroVista, centroVentana, escala, giroGrados);
                double x1 = pa.X, y1 = pa.Y, x2 = pb.X, y2 = pb.Y;
                if (Recortar(ref x1, ref y1, ref x2, ref y2, xmin, ymin, xmax, ymax))
                    r.Add(new LineaGrilla { EsEste = esEste, Valor = v, X1 = x1, Y1 = y1, X2 = x2, Y2 = y2 });
            }
            for (double e = Math.Ceiling(e0 / pasoE) * pasoE; e <= e1 + 1e-9; e += pasoE) Agregar(true, e, (e, n0), (e, n1));
            for (double n = Math.Ceiling(n0 / pasoN) * pasoN; n <= n1 + 1e-9; n += pasoN) Agregar(false, n, (e0, n), (e1, n));
            return r;
        }

        /// <summary>Texto del rótulo de una línea de la grilla según el formato elegido.</summary>
        public static string Rotulo(bool esEste, double valor, int formato)
        {
            string v0 = valor.ToString("F0", Inv);
            switch (formato)
            {
                case 1: return (esEste ? "E: " : "N: ") + v0;
                case 2: return (esEste ? "E " : "N ") + valor.ToString("#,0", new NumberFormatInfo { NumberGroupSeparator = " " });
                case 3: return v0;
                case 4: return (esEste ? "E=" : "N=") + valor.ToString("F2", Inv);
                default: return (esEste ? "ESTE: " : "NORTE: ") + v0;
            }
        }

        /// <summary>Formato del cuadro técnico: 0 = área y perímetro en el pie, 1 = fila de totales + texto, 2 = simple + texto.</summary>
        public enum FormatoCuadro { PieEnCuadro = 0, ConTotales = 1, Simple = 2 }

        /// <summary>Filas VÉRTICE · LADO · DIST. · ÁNG. INT. · ESTE · NORTE de un polígono cerrado.</summary>
        public static List<string[]> FilasCuadro(IList<(double X, double Y)> p, IList<string> nombres, IList<double> angulos,
                                                 int decDist = 2, int decCoord = 4)
        {
            var filas = new List<string[]>();
            int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                filas.Add(new[]
                {
                    nombres[i], nombres[i] + "-" + nombres[j],
                    Topografia.Distancia(p[i], p[j]).ToString("F" + decDist, Inv),
                    double.IsNaN(angulos[i]) ? "" : Topografia.GMS(angulos[i]),
                    p[i].X.ToString("F" + decCoord, Inv), p[i].Y.ToString("F" + decCoord, Inv),
                });
            }
            return filas;
        }

        /// <summary>Fila TOTAL: suma de distancias y de ángulos internos.</summary>
        public static string[] FilaTotales(IList<(double X, double Y)> p, IList<double> angulos, int decDist = 2)
        {
            double per = Topografia.Perimetro(p, true);
            double sum = angulos.Where(a => !double.IsNaN(a)).Sum();
            return new[] { "TOTAL", "", per.ToString("F" + decDist, Inv), Topografia.GMS(sum), "", "" };
        }

        /// <summary>Nombres de vértices: A, B, C… (AA, AB… después de Z) o 1, 2, 3… con prefijo.</summary>
        public static string[] NombresVertices(int n, bool letras, string prefijo = "")
        {
            var r = new string[n];
            for (int i = 0; i < n; i++)
            {
                if (!letras) { r[i] = prefijo + (i + 1).ToString(Inv); continue; }
                string s = ""; int k = i;
                do { s = (char)('A' + k % 26) + s; k = k / 26 - 1; } while (k >= 0);
                r[i] = prefijo + s;
            }
            return r;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace VialPeru.Normativa
{
    /// <summary>
    /// Cálculos topográficos puros (sin AutoCAD), probados con pruebas unitarias:
    /// azimut, rumbo, grados-minutos-segundos, área, perímetro, ángulos internos,
    /// compensación Bowditch y conversión UTM ↔ geográficas WGS84.
    /// Convención: X = Este, Y = Norte. Azimut en grados sexagesimales desde el norte, horario.
    /// </summary>
    public static class Topografia
    {
        // =====================================================================
        //  Ángulos
        // =====================================================================
        public static double Normalizar360(double g) { g %= 360.0; return g < 0 ? g + 360.0 : g; }

        /// <summary>Azimut (0-360°) del vector (dx = ΔEste, dy = ΔNorte).</summary>
        public static double Azimut(double dx, double dy)
            => Math.Abs(dx) < 1e-12 && Math.Abs(dy) < 1e-12 ? 0 : Normalizar360(Math.Atan2(dx, dy) * 180.0 / Math.PI);

        public static double Azimut((double X, double Y) a, (double X, double Y) b) => Azimut(b.X - a.X, b.Y - a.Y);

        public static double Distancia((double X, double Y) a, (double X, double Y) b)
            => Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));

        /// <summary>Descompone grados decimales en (grados, minutos, segundos) con acarreo correcto al redondear.</summary>
        public static (int G, int M, double S) AGMS(double grados, int decimalesSeg = 0)
        {
            double abs = Math.Abs(grados);
            double totalSeg = Math.Round(abs * 3600.0, decimalesSeg, MidpointRounding.AwayFromZero);
            int g = (int)Math.Floor(totalSeg / 3600.0 + 1e-12);
            double resto = totalSeg - g * 3600.0;
            int m = (int)Math.Floor(resto / 60.0 + 1e-12);
            double s = Math.Round(resto - m * 60.0, decimalesSeg, MidpointRounding.AwayFromZero);
            if (s >= 60) { s -= 60; m++; }
            if (m >= 60) { m -= 60; g++; }
            return (g, m, s);
        }

        /// <summary>Texto en grados-minutos-segundos: 45°30'15" (con decimales de segundo opcionales).</summary>
        public static string GMS(double grados, int decimalesSeg = 0)
        {
            var (g, m, s) = AGMS(grados, decimalesSeg);
            string fmt = decimalesSeg > 0 ? "00." + new string('0', decimalesSeg) : "00";
            return (grados < 0 ? "-" : "") + $"{g}°{m:00}'{s.ToString(fmt, CultureInfo.InvariantCulture)}\"";
        }

        /// <summary>Rumbo a partir del azimut: N 45°30'15" E. <paramref name="oeste"/> = "W" u "O".</summary>
        public static string Rumbo(double azimut, int decimalesSeg = 0, string oeste = "W")
        {
            double az = Normalizar360(azimut);
            // Redondeo previo para que 89°59'59.6" no quede como N 90°00'00" E con cuadrante equivocado
            az = Normalizar360(Math.Round(az * 3600.0, decimalesSeg) / 3600.0);
            if (az == 0) return "N 0°00'00\" E";
            if (az < 90) return $"N {GMS(az, decimalesSeg)} E";
            if (az == 90) return "E";
            if (az < 180) return $"S {GMS(180 - az, decimalesSeg)} E";
            if (az == 180) return "S 0°00'00\" E";
            if (az < 270) return $"S {GMS(az - 180, decimalesSeg)} {oeste}";
            if (az == 270) return oeste;
            return $"N {GMS(360 - az, decimalesSeg)} {oeste}";
        }

        /// <summary>
        /// Lee un ángulo: 45.5 · 45°30'15" · 45d30'15" · 45 30 15 · 45-30-15 · 45:30:15.
        /// Si el texto es un rumbo (N 45°30' E, S45d W, N45.5O) devuelve el AZIMUT equivalente.
        /// </summary>
        public static double LeerAngulo(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) throw new FormatException("Ángulo vacío.");
            string t = texto.Trim().ToUpperInvariant().Replace(',', '.');
            var mr = Regex.Match(t, @"^([NS])\s*(.*?)\s*([EOW])$");
            if (mr.Success)
            {
                double a = LeerGMS(mr.Groups[2].Value);
                if (a < 0 || a > 90) throw new FormatException("El ángulo de un rumbo debe estar entre 0 y 90°: " + texto);
                bool norte = mr.Groups[1].Value == "N", este = mr.Groups[3].Value == "E";
                return norte ? (este ? a : Normalizar360(360 - a)) : (este ? 180 - a : 180 + a);
            }
            return LeerGMS(t);
        }

        private static double LeerGMS(string t)
        {
            t = t.Trim();
            bool neg = t.StartsWith("-", StringComparison.Ordinal) && Regex.IsMatch(t, @"^-\d");
            if (neg) t = t.Substring(1);
            var partes = Regex.Split(t, @"[^0-9.]+").Where(p => p.Length > 0).ToArray();
            if (partes.Length == 0 || partes.Length > 3) throw new FormatException("Ángulo no válido: " + t);
            double v = 0;
            for (int i = 0; i < partes.Length; i++)
            {
                if (!double.TryParse(partes[i], NumberStyles.Float, CultureInfo.InvariantCulture, out double x))
                    throw new FormatException("Ángulo no válido: " + t);
                if (i > 0 && x >= 60) throw new FormatException("Minutos y segundos deben ser menores que 60: " + t);
                v += x / Math.Pow(60, i);
            }
            return neg ? -v : v;
        }

        // =====================================================================
        //  Polígonos
        // =====================================================================
        /// <summary>Área con signo (positiva si los vértices van en sentido antihorario).</summary>
        public static double AreaConSigno(IList<(double X, double Y)> p)
        {
            double s = 0;
            for (int i = 0; i < p.Count; i++)
            {
                var a = p[i]; var b = p[(i + 1) % p.Count];
                s += a.X * b.Y - b.X * a.Y;
            }
            return s / 2.0;
        }

        public static double Area(IList<(double X, double Y)> p) => Math.Abs(AreaConSigno(p));

        public static double Perimetro(IList<(double X, double Y)> p, bool cerrado)
        {
            double s = 0;
            int n = cerrado ? p.Count : p.Count - 1;
            for (int i = 0; i < n; i++) s += Distancia(p[i], p[(i + 1) % p.Count]);
            return s;
        }

        /// <summary>Centro de gravedad del polígono (si el área es nula, el promedio de los vértices).</summary>
        public static (double X, double Y) Centroide(IList<(double X, double Y)> p)
        {
            double a = AreaConSigno(p);
            if (Math.Abs(a) < 1e-12) return (p.Average(q => q.X), p.Average(q => q.Y));
            double cx = 0, cy = 0;
            for (int i = 0; i < p.Count; i++)
            {
                var u = p[i]; var v = p[(i + 1) % p.Count];
                double f = u.X * v.Y - v.X * u.Y;
                cx += (u.X + v.X) * f; cy += (u.Y + v.Y) * f;
            }
            return (cx / (6 * a), cy / (6 * a));
        }

        /// <summary>
        /// Ángulo (0-360°) en el vértice <paramref name="v"/> medido desde la dirección v→sig
        /// girando en sentido antihorario hasta v→ant. En un polígono antihorario es el ÁNGULO INTERNO.
        /// </summary>
        public static double AnguloAntihorario((double X, double Y) ant, (double X, double Y) v, (double X, double Y) sig)
        {
            double a1 = Math.Atan2(sig.Y - v.Y, sig.X - v.X), a2 = Math.Atan2(ant.Y - v.Y, ant.X - v.X);
            return Normalizar360((a2 - a1) * 180.0 / Math.PI);
        }

        /// <summary>Ángulos internos de un polígono cerrado (suman (n-2)·180°), en el orden de los vértices.</summary>
        public static double[] AngulosInternos(IList<(double X, double Y)> p)
        {
            int n = p.Count;
            bool antihorario = AreaConSigno(p) > 0;
            var r = new double[n];
            for (int i = 0; i < n; i++)
            {
                var ant = p[(i - 1 + n) % n]; var sig = p[(i + 1) % n];
                double a = AnguloAntihorario(ant, p[i], sig);
                r[i] = antihorario ? a : 360 - a;
            }
            return r;
        }

        // =====================================================================
        //  Compensación de poligonal - método de Bowditch (brújula)
        // =====================================================================
        public sealed class ResultadoBowditch
        {
            public (double X, double Y)[] Compensados { get; set; }
            public (double dX, double dY)[] Correcciones { get; set; }
            public double ErrorX { get; set; }
            public double ErrorY { get; set; }
            public double ErrorLineal { get; set; }
            public double Longitud { get; set; }
            /// <summary>Denominador de la precisión relativa 1/N (infinito si el cierre es perfecto).</summary>
            public double Precision { get; set; }
        }

        /// <summary>
        /// Compensa una poligonal medida. <paramref name="medidos"/> empieza en un punto fijo; el último
        /// vértice debería coincidir con <paramref name="cierre"/> (para poligonal cerrada, el punto inicial).
        /// El error se reparte proporcional a la distancia acumulada.
        /// </summary>
        public static ResultadoBowditch Bowditch(IList<(double X, double Y)> medidos, (double X, double Y) cierre)
        {
            if (medidos == null || medidos.Count < 3) throw new ArgumentException("La poligonal necesita al menos 3 vértices.");
            int n = medidos.Count;
            double ex = medidos[n - 1].X - cierre.X, ey = medidos[n - 1].Y - cierre.Y;
            var acum = new double[n];
            for (int i = 1; i < n; i++) acum[i] = acum[i - 1] + Distancia(medidos[i - 1], medidos[i]);
            double L = acum[n - 1];
            if (L <= 0) throw new ArgumentException("La poligonal no tiene longitud.");
            var comp = new (double X, double Y)[n];
            var corr = new (double dX, double dY)[n];
            for (int i = 0; i < n; i++)
            {
                double f = acum[i] / L;
                corr[i] = (-ex * f, -ey * f);
                comp[i] = (medidos[i].X + corr[i].dX, medidos[i].Y + corr[i].dY);
            }
            double el = Math.Sqrt(ex * ex + ey * ey);
            return new ResultadoBowditch
            {
                Compensados = comp, Correcciones = corr, ErrorX = ex, ErrorY = ey, ErrorLineal = el,
                Longitud = L, Precision = el < 1e-9 ? double.PositiveInfinity : L / el,
            };
        }

        // =====================================================================
        //  UTM ↔ geográficas (WGS84), fórmulas de Snyder / USGS (precisión < 1 mm en la zona)
        // =====================================================================
        private const double A = 6378137.0, F = 1 / 298.257223563, K0 = 0.9996;
        private static readonly double E2 = F * (2 - F), Ep2 = E2 / (1 - E2);

        /// <summary>Convierte coordenadas UTM a latitud y longitud en grados decimales (WGS84).</summary>
        public static (double Lat, double Lon) UtmAGeo(double este, double norte, int zona, bool sur)
        {
            if (zona < 1 || zona > 60) throw new ArgumentOutOfRangeException(nameof(zona));
            double x = este - 500000.0, y = sur ? norte - 10000000.0 : norte;
            double lon0 = (zona - 1) * 6 - 180 + 3;
            double m = y / K0;
            double mu = m / (A * (1 - E2 / 4 - 3 * E2 * E2 / 64 - 5 * E2 * E2 * E2 / 256));
            double e1 = (1 - Math.Sqrt(1 - E2)) / (1 + Math.Sqrt(1 - E2));
            double fi1 = mu + (3 * e1 / 2 - 27 * Math.Pow(e1, 3) / 32) * Math.Sin(2 * mu)
                       + (21 * e1 * e1 / 16 - 55 * Math.Pow(e1, 4) / 32) * Math.Sin(4 * mu)
                       + (151 * Math.Pow(e1, 3) / 96) * Math.Sin(6 * mu)
                       + (1097 * Math.Pow(e1, 4) / 512) * Math.Sin(8 * mu);
            double s = Math.Sin(fi1), c = Math.Cos(fi1), t = Math.Tan(fi1);
            double n1 = A / Math.Sqrt(1 - E2 * s * s);
            double t1 = t * t, c1 = Ep2 * c * c;
            double r1 = A * (1 - E2) / Math.Pow(1 - E2 * s * s, 1.5);
            double d = x / (n1 * K0);
            double lat = fi1 - (n1 * t / r1) * (d * d / 2 - (5 + 3 * t1 + 10 * c1 - 4 * c1 * c1 - 9 * Ep2) * Math.Pow(d, 4) / 24
                       + (61 + 90 * t1 + 298 * c1 + 45 * t1 * t1 - 252 * Ep2 - 3 * c1 * c1) * Math.Pow(d, 6) / 720);
            double lon = (d - (1 + 2 * t1 + c1) * Math.Pow(d, 3) / 6
                       + (5 - 2 * c1 + 28 * t1 - 3 * c1 * c1 + 8 * Ep2 + 24 * t1 * t1) * Math.Pow(d, 5) / 120) / c;
            return (lat * 180 / Math.PI, lon0 + lon * 180 / Math.PI);
        }

        /// <summary>Convierte latitud y longitud (WGS84) a UTM en la zona indicada.</summary>
        public static (double Este, double Norte) GeoAUtm(double lat, double lon, int zona, bool sur)
        {
            double lon0 = (zona - 1) * 6 - 180 + 3;
            double fi = lat * Math.PI / 180, l = (lon - lon0) * Math.PI / 180;
            double s = Math.Sin(fi), c = Math.Cos(fi), t = Math.Tan(fi);
            double n = A / Math.Sqrt(1 - E2 * s * s);
            double t2 = t * t, c2 = Ep2 * c * c, a = c * l;
            double m = A * ((1 - E2 / 4 - 3 * E2 * E2 / 64 - 5 * Math.Pow(E2, 3) / 256) * fi
                     - (3 * E2 / 8 + 3 * E2 * E2 / 32 + 45 * Math.Pow(E2, 3) / 1024) * Math.Sin(2 * fi)
                     + (15 * E2 * E2 / 256 + 45 * Math.Pow(E2, 3) / 1024) * Math.Sin(4 * fi)
                     - (35 * Math.Pow(E2, 3) / 3072) * Math.Sin(6 * fi));
            double este = K0 * n * (a + (1 - t2 + c2) * Math.Pow(a, 3) / 6
                        + (5 - 18 * t2 + t2 * t2 + 72 * c2 - 58 * Ep2) * Math.Pow(a, 5) / 120) + 500000.0;
            double norte = K0 * (m + n * t * (a * a / 2 + (5 - t2 + 9 * c2 + 4 * c2 * c2) * Math.Pow(a, 4) / 24
                         + (61 - 58 * t2 + t2 * t2 + 600 * c2 - 330 * Ep2) * Math.Pow(a, 6) / 720));
            if (sur) norte += 10000000.0;
            return (este, norte);
        }

        /// <summary>Punto cardinal (NORTE, SUR, ESTE, OESTE) hacia donde mira un lado según su normal exterior.</summary>
        public static string Orientacion(double azimutNormalExterior)
        {
            double a = Normalizar360(azimutNormalExterior);
            if (a >= 315 || a < 45) return "NORTE";
            if (a < 135) return "ESTE";
            if (a < 225) return "SUR";
            return "OESTE";
        }
    }
}

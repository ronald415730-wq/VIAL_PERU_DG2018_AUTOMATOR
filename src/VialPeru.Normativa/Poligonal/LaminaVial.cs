// BIM_ROMS · Láminas de planta a lo largo de un eje vial (carreteras, canales, caminos).
// Divide el eje en tramos que entran en el viewport de la lámina, cada uno girado según la
// dirección de la cuerda del tramo, con sus progresivas y líneas de corte.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VialPeru.Normativa.Poligonal
{
    /// <summary>Eje como polilínea densificada con su progresiva acumulada.</summary>
    public sealed class EjeVial
    {
        public IReadOnlyList<(double X, double Y)> P { get; }
        public IReadOnlyList<double> S { get; }
        /// <summary>Progresiva del primer punto (m). Ej.: 1250 = 1+250.</summary>
        public double PkInicial { get; set; }
        public double Longitud => S[S.Count - 1];

        public EjeVial(IEnumerable<(double X, double Y)> puntos, double pkInicial = 0)
        {
            var p = new List<(double X, double Y)>();
            foreach (var q in puntos)
                if (p.Count == 0 || Math.Abs(q.X - p[p.Count - 1].X) + Math.Abs(q.Y - p[p.Count - 1].Y) > 1e-9) p.Add(q);
            if (p.Count < 2) throw new ArgumentException("El eje necesita al menos dos puntos distintos.");
            var s = new List<double> { 0 };
            for (int i = 1; i < p.Count; i++) s.Add(s[i - 1] + Math.Sqrt(Math.Pow(p[i].X - p[i - 1].X, 2) + Math.Pow(p[i].Y - p[i - 1].Y, 2)));
            P = p; S = s; PkInicial = pkInicial;
        }

        private int Tramo(double s)
        {
            int lo = 0, hi = S.Count - 2;
            while (lo < hi) { int m = (lo + hi + 1) / 2; if (S[m] <= s) lo = m; else hi = m - 1; }
            return lo;
        }

        /// <summary>Punto a la distancia <paramref name="s"/> desde el inicio (se limita al eje).</summary>
        public (double X, double Y) Punto(double s)
        {
            s = Math.Max(0, Math.Min(Longitud, s));
            int i = Tramo(s);
            double L = S[i + 1] - S[i], t = L > 0 ? (s - S[i]) / L : 0;
            return (P[i].X + t * (P[i + 1].X - P[i].X), P[i].Y + t * (P[i + 1].Y - P[i].Y));
        }

        /// <summary>Dirección del eje (radianes, desde el Este, antihorario) en <paramref name="s"/>.</summary>
        public double Direccion(double s)
        {
            s = Math.Max(0, Math.Min(Longitud, s));
            int i = Tramo(s);
            if (i < S.Count - 2 && Math.Abs(S[i + 1] - s) < 1e-9) i++;
            return Math.Atan2(P[i + 1].Y - P[i].Y, P[i + 1].X - P[i].X);
        }

        /// <summary>Puntos del eje entre s0 y s1 (incluye los extremos).</summary>
        public List<(double X, double Y)> Entre(double s0, double s1)
        {
            var r = new List<(double X, double Y)> { Punto(s0) };
            for (int i = 0; i < P.Count; i++) if (S[i] > s0 && S[i] < s1) r.Add(P[i]);
            r.Add(Punto(s1));
            return r;
        }
    }

    /// <summary>Un tramo del eje que va en una lámina.</summary>
    public sealed class TramoVial
    {
        public int Numero { get; set; }
        /// <summary>Distancias desde el inicio del eje (m).</summary>
        public double S0 { get; set; }
        public double S1 { get; set; }
        /// <summary>Centro de la vista (coordenadas del modelo).</summary>
        public double Cx { get; set; }
        public double Cy { get; set; }
        /// <summary>Giro de la vista (grados, como TwistAngle): deja el tramo horizontal, avanzando de izquierda a derecha.</summary>
        public double Giro { get; set; }
    }

    public static class LaminaVial
    {
        /// <summary>Viewport de la lámina vial (mm): ancho completo y una banda inferior de 50 mm (A3) para ubicación, datos y membrete.</summary>
        public static (double Ancho, double Alto) Ventana(string formato)
        {
            var (w, h) = LaminaCatastral.Hoja(formato);
            double f = w / 420.0;
            return (w - 28 * f, h - 78 * f);
        }

        /// <summary>
        /// Divide el eje en tramos que entran en una ventana de <paramref name="anchoMm"/> × <paramref name="altoMm"/>
        /// a la escala 1/<paramref name="escala"/>. Cada tramo usa como máximo el <paramref name="ocupacionX"/> del ancho
        /// y el eje no pasa del <paramref name="ocupacionY"/> del alto (así queda franja a ambos lados).
        /// </summary>
        public static List<TramoVial> Tramos(EjeVial eje, double anchoMm, double altoMm, int escala,
                                             double ocupacionX = 0.94, double ocupacionY = 0.70, bool equilibrar = true)
        {
            double k = escala / 1000.0, Wm = anchoMm * k * ocupacionX, Hm = altoMm * k * ocupacionY;
            var r = Partir(eje, Wm, Hm);
            if (!equilibrar || r.Count < 2) return r;
            // Repartir la longitud para que la última lámina no quede casi vacía
            double objetivo = eje.Longitud / r.Count;
            for (double holgura = 1.005; holgura <= 1.10; holgura += 0.02)
            {
                var e = Partir(eje, Math.Min(Wm, objetivo * holgura), Hm);
                if (e.Count == r.Count) return e;
            }
            return r;
        }

        private static List<TramoVial> Partir(EjeVial eje, double Wm, double Hm)
        {
            var r = new List<TramoVial>();
            double s0 = 0, L = eje.Longitud;
            while (s0 < L - 1e-6)
            {
                double largo = Math.Min(Wm, L - s0), minimo = Math.Max(Wm * 0.05, 1e-3);
                TramoVial t = null;
                while (true)
                {
                    t = Ajustar(eje, s0, s0 + largo, Wm, Hm, out bool entra);
                    if (entra || largo <= minimo) break;
                    largo *= 0.85;
                }
                t.Numero = r.Count + 1;
                r.Add(t);
                s0 = t.S1;
            }
            return r;
        }

        private static TramoVial Ajustar(EjeVial eje, double s0, double s1, double Wm, double Hm, out bool entra)
        {
            var a = eje.Punto(s0); var b = eje.Punto(s1);
            double ang = Math.Atan2(b.Y - a.Y, b.X - a.X), co = Math.Cos(-ang), si = Math.Sin(-ang);
            var pts = eje.Entre(s0, s1);
            var rot = pts.Select(q => (X: q.X * co - q.Y * si, Y: q.X * si + q.Y * co)).ToList();
            double x0 = rot.Min(q => q.X), x1 = rot.Max(q => q.X), y0 = rot.Min(q => q.Y), y1 = rot.Max(q => q.Y);
            entra = x1 - x0 <= Wm + 1e-6 && y1 - y0 <= Hm + 1e-6;
            double cxr = (x0 + x1) / 2, cyr = (y0 + y1) / 2;
            // Volver al sistema del modelo
            double cx = cxr * Math.Cos(ang) - cyr * Math.Sin(ang), cy = cxr * Math.Sin(ang) + cyr * Math.Cos(ang);
            return new TramoVial { S0 = s0, S1 = s1, Cx = cx, Cy = cy, Giro = Math.Round(-ang * 180 / Math.PI, 6) };
        }

        /// <summary>Giro (grados) de la lámina que contiene la distancia <paramref name="s"/>.</summary>
        public static double GiroEn(IList<TramoVial> tramos, double s)
        {
            foreach (var t in tramos) if (s <= t.S1 + 1e-9) return t.Giro;
            return tramos.Count > 0 ? tramos[tramos.Count - 1].Giro : 0;
        }

        /// <summary>
        /// Rotación (radianes, en el modelo) para que un texto se lea de izquierda a derecha en una lámina
        /// girada <paramref name="giroGrados"/>. <paramref name="invertido"/> indica que se giró 180°.
        /// </summary>
        public static double Legible(double rotModelo, double giroGrados, out bool invertido)
        {
            // Como el "texto legible" de AutoCAD: ángulo en el papel entre -80° y 100°
            // (los verticales se leen de abajo hacia arriba)
            double g = (rotModelo * 180 / Math.PI + giroGrados) % 360;
            if (g <= -180) g += 360; if (g > 180) g -= 360;
            invertido = g <= -80 + 1e-9 || g > 100 + 1e-9;
            return invertido ? rotModelo + Math.PI : rotModelo;
        }

        /// <summary>Progresiva en formato peruano: 1250.4 → "1+250" (o "1+250.40" con decimales).</summary>
        public static string Progresiva(double pk, int decimales = 0)
        {
            double v = Math.Round(pk, decimales);
            string signo = v < 0 ? "-" : ""; v = Math.Abs(v);
            int km = (int)Math.Floor(v / 1000 + 1e-9);
            double m = v - km * 1000;
            string fm = decimales > 0 ? "000." + new string('0', decimales) : "000";
            return signo + km.ToString(CultureInfo.InvariantCulture) + "+" + m.ToString(fm, CultureInfo.InvariantCulture);
        }

        /// <summary>Distancias (desde el inicio del eje) donde la progresiva es múltiplo de <paramref name="paso"/>.</summary>
        public static List<double> Marcas(EjeVial eje, double paso)
        {
            var r = new List<double>();
            if (paso <= 0) return r;
            double pk = Math.Ceiling(eje.PkInicial / paso - 1e-9) * paso;
            for (; pk - eje.PkInicial <= eje.Longitud + 1e-6; pk += paso) r.Add(pk - eje.PkInicial);
            return r;
        }
    }
}

using System;
using System.Collections.Generic;

namespace VialPeru.Normativa
{
    /// <summary>Utilidades geométricas puras (sin AutoCAD), probadas con pruebas unitarias.</summary>
    public static class Geometria
    {
        /// <summary>
        /// Distancia media al vecino más cercano de una nube de puntos, usando una rejilla
        /// espacial (rápido aun con decenas de miles de puntos). Se usa para fijar la
        /// longitud máxima de triángulo del TIN.
        /// </summary>
        public static double DistanciaMediaVecino(IList<(double X, double Y)> pts)
        {
            if (pts == null || pts.Count < 2) return 0;
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            foreach (var p in pts) { minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y); maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y); }
            double area = Math.Max((maxX - minX) * (maxY - minY), 1e-9);
            double celda = Math.Max(Math.Sqrt(area / pts.Count) * 2.0, 1e-6);
            var rejilla = new Dictionary<(long, long), List<int>>();
            (long, long) Clave(double x, double y) => ((long)Math.Floor((x - minX) / celda), (long)Math.Floor((y - minY) / celda));
            for (int i = 0; i < pts.Count; i++)
            {
                var k = Clave(pts[i].X, pts[i].Y);
                if (!rejilla.TryGetValue(k, out var l)) rejilla[k] = l = new List<int>();
                l.Add(i);
            }
            double suma = 0; int n = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                var (cx, cy) = Clave(pts[i].X, pts[i].Y);
                double mejor = double.MaxValue;
                for (int r = 1; r <= 64 && mejor == double.MaxValue; r++)   // amplía el anillo hasta hallar un vecino
                    for (long gx = cx - r; gx <= cx + r; gx++)
                        for (long gy = cy - r; gy <= cy + r; gy++)
                            if (rejilla.TryGetValue((gx, gy), out var l))
                                foreach (int j in l)
                                {
                                    if (j == i) continue;
                                    double dx = pts[j].X - pts[i].X, dy = pts[j].Y - pts[i].Y, d = dx * dx + dy * dy;
                                    if (d > 0 && d < mejor) mejor = d;
                                }
                if (mejor < double.MaxValue) { suma += Math.Sqrt(mejor); n++; }
            }
            return n == 0 ? 0 : suma / n;
        }

        /// <summary>Pendiente (%) entre dos puntos (progresiva, cota).</summary>
        public static double Pendiente(double est1, double z1, double est2, double z2) => (z2 - z1) / (est2 - est1) * 100.0;
    }
}

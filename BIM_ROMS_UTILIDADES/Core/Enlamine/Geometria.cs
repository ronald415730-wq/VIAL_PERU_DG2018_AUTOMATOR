// =====================================================================================
//  Geometría 2D pura (sin AutoCAD): centroide, área, perímetro, vértices únicos,
//  envolvente convexa y rectángulo de mínima área orientado (best-fit) por calibres rotatorios.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;

namespace BimRomsSanea.Enlamine.Core
{
    public struct P2
    {
        public double X, Y;
        public P2(double x, double y) { X = x; Y = y; }
        public static P2 operator +(P2 a, P2 b) => new P2(a.X + b.X, a.Y + b.Y);
        public static P2 operator -(P2 a, P2 b) => new P2(a.X - b.X, a.Y - b.Y);
        public static P2 operator *(P2 a, double k) => new P2(a.X * k, a.Y * k);
        public double Largo => Math.Sqrt(X * X + Y * Y);
        public double Dist(P2 o) => (this - o).Largo;
        public P2 Rotar(double ang) { double c = Math.Cos(ang), s = Math.Sin(ang); return new P2(X * c - Y * s, X * s + Y * c); }
        public override string ToString() => Fmt.N3(X) + ", " + Fmt.N3(Y);
    }

    /// <summary>Resultado del análisis de un lote / polígono.</summary>
    public class Metricas
    {
        public double Area, Perimetro;
        public P2 Centroide;
        public List<P2> Vertices = new List<P2>();
        public RectanguloOrientado Ajuste;
        public double AreaHa => Area / 10000.0;
        public int NumVertices => Vertices.Count;
    }

    /// <summary>Rectángulo orientado: centro, ancho (lado largo), alto y ángulo del lado largo (rad).</summary>
    public class RectanguloOrientado
    {
        public P2 Centro;
        public double Ancho, Alto, Angulo;
        public double Area => Ancho * Alto;
        public P2[] Esquinas()
        {
            var u = new P2(Math.Cos(Angulo), Math.Sin(Angulo)); var v = new P2(-u.Y, u.X);
            double a = Ancho / 2, b = Alto / 2;
            return new[] { Centro - u * a - v * b, Centro + u * a - v * b, Centro + u * a + v * b, Centro - u * a + v * b };
        }
    }

    public static class Geometria
    {
        /// <summary>Tolerancia de vértices únicos del módulo (m).</summary>
        public const double TolVertice = 0.001;

        /// <summary>Quita vértices repetidos (consecutivos y el cierre) con tolerancia ≤ 0.001.</summary>
        public static List<P2> VerticesUnicos(IEnumerable<P2> pts, double tol = TolVertice)
        {
            var r = new List<P2>();
            foreach (var p in pts)
                if (r.Count == 0 || r[r.Count - 1].Dist(p) > tol) r.Add(p);
            while (r.Count > 2 && r[0].Dist(r[r.Count - 1]) <= tol) r.RemoveAt(r.Count - 1);
            // Repetidos no consecutivos (polilíneas que se tocan a sí mismas): se conserva la primera aparición
            var u = new List<P2>();
            foreach (var p in r) if (!u.Any(q => q.Dist(p) <= tol)) u.Add(p);
            return u.Count >= 3 ? r : u;
        }

        /// <summary>Área con signo (fórmula del polígono / Gauss). Positiva = antihorario.</summary>
        public static double AreaConSigno(IList<P2> p)
        {
            double s = 0;
            for (int i = 0, n = p.Count; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; s += a.X * b.Y - b.X * a.Y; }
            return s / 2;
        }

        public static double Perimetro(IList<P2> p, bool cerrado = true)
        {
            double s = 0; int n = p.Count;
            for (int i = 0; i < n - (cerrado ? 0 : 1); i++) s += p[i].Dist(p[(i + 1) % n]);
            return s;
        }

        /// <summary>Centroide de área (si el área es nula, promedio de vértices). Coordenadas relativas para no perder precisión en UTM.</summary>
        public static P2 Centroide(IList<P2> p)
        {
            if (p.Count == 0) return new P2();
            var o = p[0];
            double a = 0, cx = 0, cy = 0;
            for (int i = 0, n = p.Count; i < n; i++)
            {
                var s = p[i] - o; var t = p[(i + 1) % n] - o;
                double k = s.X * t.Y - t.X * s.Y;
                a += k; cx += (s.X + t.X) * k; cy += (s.Y + t.Y) * k;
            }
            if (Math.Abs(a) < 1e-12) return new P2(p.Average(q => q.X), p.Average(q => q.Y));
            return new P2(o.X + cx / (3 * a), o.Y + cy / (3 * a));
        }

        /// <summary>Envolvente convexa (cadena monótona de Andrew), antihoraria.</summary>
        public static List<P2> EnvolventeConvexa(IEnumerable<P2> entrada)
        {
            var p = entrada.OrderBy(q => q.X).ThenBy(q => q.Y).ToList();
            if (p.Count < 3) return p;
            double Cruz(P2 o, P2 a, P2 b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
            var h = new P2[2 * p.Count]; int k = 0;
            for (int i = 0; i < p.Count; i++) { while (k >= 2 && Cruz(h[k - 2], h[k - 1], p[i]) <= 0) k--; h[k++] = p[i]; }
            for (int i = p.Count - 2, t = k + 1; i >= 0; i--) { while (k >= t && Cruz(h[k - 2], h[k - 1], p[i]) <= 0) k--; h[k++] = p[i]; }
            return h.Take(k - 1).ToList();
        }

        /// <summary>
        /// Rectángulo de mínima área que contiene los puntos (calibres rotatorios sobre la envolvente).
        /// El resultado tiene Ancho ≥ Alto y el ángulo del lado largo normalizado a (-90°, 90°].
        /// </summary>
        public static RectanguloOrientado RectanguloMinimo(IEnumerable<P2> pts)
        {
            var h = EnvolventeConvexa(pts);
            if (h.Count == 0) return new RectanguloOrientado();
            if (h.Count < 3)
            {
                var a = h[0]; var b = h[h.Count - 1];
                return Normalizar(new RectanguloOrientado { Centro = (a + b) * 0.5, Ancho = a.Dist(b), Alto = 0, Angulo = Math.Atan2(b.Y - a.Y, b.X - a.X) });
            }
            RectanguloOrientado mejor = null;
            for (int i = 0; i < h.Count; i++)
            {
                var e = h[(i + 1) % h.Count] - h[i];
                if (e.Largo < 1e-12) continue;
                double ang = Math.Atan2(e.Y, e.X);
                double minU = double.MaxValue, maxU = double.MinValue, minV = double.MaxValue, maxV = double.MinValue;
                foreach (var q in h)
                {
                    var r = (q - h[0]).Rotar(-ang);
                    minU = Math.Min(minU, r.X); maxU = Math.Max(maxU, r.X); minV = Math.Min(minV, r.Y); maxV = Math.Max(maxV, r.Y);
                }
                double area = (maxU - minU) * (maxV - minV);
                if (mejor == null || area < mejor.Area - 1e-9)
                {
                    var c = new P2((minU + maxU) / 2, (minV + maxV) / 2).Rotar(ang) + h[0];
                    mejor = new RectanguloOrientado { Centro = c, Ancho = maxU - minU, Alto = maxV - minV, Angulo = ang };
                }
            }
            return Normalizar(mejor);
        }

        static RectanguloOrientado Normalizar(RectanguloOrientado r)
        {
            if (r.Alto > r.Ancho) { (r.Ancho, r.Alto) = (r.Alto, r.Ancho); r.Angulo += Math.PI / 2; }
            while (r.Angulo > Math.PI / 2 + 1e-12) r.Angulo -= Math.PI;
            while (r.Angulo <= -Math.PI / 2 + 1e-12) r.Angulo += Math.PI;
            return r;
        }

        /// <summary>Análisis completo de un polígono cerrado.</summary>
        public static Metricas Analizar(IEnumerable<P2> pts)
        {
            var v = VerticesUnicos(pts);
            return new Metricas
            {
                Vertices = v,
                Area = Math.Abs(AreaConSigno(v)),
                Perimetro = Perimetro(v),
                Centroide = Centroide(v),
                Ajuste = RectanguloMinimo(v)
            };
        }

        /// <summary>Punto en polígono (par-impar).</summary>
        public static bool Contiene(IList<P2> poly, P2 p)
        {
            bool dentro = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                var a = poly[i]; var b = poly[j];
                if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) dentro = !dentro;
            }
            return dentro;
        }

        /// <summary>Ángulo legible: lleva cualquier ángulo a (-90°, 90°] para que el texto nunca quede de cabeza.</summary>
        public static double AnguloLegible(double ang)
        {
            ang %= 2 * Math.PI; if (ang < 0) ang += 2 * Math.PI;
            if (ang > Math.PI / 2 + 1e-9 && ang <= 3 * Math.PI / 2 + 1e-9) ang -= Math.PI;
            if (ang > Math.PI) ang -= 2 * Math.PI;
            return ang;
        }

        /// <summary>¿El polígono va en sentido antihorario?</summary>
        public static bool Antihorario(IList<P2> p) => AreaConSigno(p) > 0;
    }
}

// =====================================================================================
//  Memoria de cálculo de un predio (polígono cerrado en coordenadas UTM WGS84).
//  Todo sin AutoCAD y con pruebas unitarias:
//   · coordenadas UTM y geográficas de cada vértice
//   · ángulos internos y su comprobación Σ = (n−2)·180°
//   · azimut, rumbo, distancia UTM, proyecciones ΔE/ΔN y cierre ΣΔE = ΣΔN = 0
//   · área por el método de Gauss (productos cruzados) y perímetro
//   · centroide, factor de escala UTM k, factor de elevación y factor combinado
//   · distancias topográficas (terreno) = distancia UTM / factor combinado, y área topográfica
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;

namespace VialPeru.Normativa.Poligonal
{
    public sealed class FilaVertice
    {
        public string Vertice = "", Lado = "";
        public double Este, Norte, Latitud, Longitud, AnguloInterno, Azimut, DistanciaUtm, DistanciaTopo, DeltaE, DeltaN, ProductoXiYj, ProductoXjYi, FactorEscala;
    }

    public sealed class MemoriaCalculo
    {
        public List<FilaVertice> Filas = new List<FilaVertice>();
        public int Zona; public bool Sur;
        public double SumaAngulos, SumaTeorica, ErrorAngular;
        public double SumaDeltaE, SumaDeltaN, ErrorCierreLineal, PrecisionRelativa;
        public double SumaXiYj, SumaXjYi, AreaUtm, AreaTopo, PerimetroUtm, PerimetroTopo;
        public double CentroE, CentroN, CentroLat, CentroLon;
        public double Altitud, RadioTerrestre, FactorEscalaMedio, FactorElevacion, FactorCombinado;
        public bool Antihorario;

        private const double A = 6378137.0, F = 1 / 298.257223563, K0 = 0.9996;
        private static readonly double E2 = F * (2 - F);

        /// <summary>Radio medio de curvatura √(M·N) a la latitud dada (m).</summary>
        public static double RadioMedio(double latGrados)
        {
            double s = Math.Sin(latGrados * Math.PI / 180), w = 1 - E2 * s * s;
            double m = A * (1 - E2) / Math.Pow(w, 1.5), n = A / Math.Sqrt(w);
            return Math.Sqrt(m * n);
        }

        /// <summary>Factor de escala UTM puntual: k = k0·(1 + x²/2R² + x⁴/24R⁴), x = (E − 500 000)/k0.</summary>
        public static double FactorEscalaUtm(double este, double latGrados)
        {
            double r = RadioMedio(latGrados), x = (este - 500000.0) / K0, q = x * x / (r * r);
            return K0 * (1 + q / 2 + q * q / 24);
        }

        public static MemoriaCalculo Calcular(IList<(double X, double Y)> p, IList<string> nombres, int zona, bool sur, double altitud)
        {
            int n = p.Count;
            if (n < 3) throw new ArgumentException("Se necesitan al menos 3 vértices.");
            var m = new MemoriaCalculo { Zona = zona, Sur = sur, Altitud = altitud, Antihorario = Topografia.AreaConSigno(p) > 0 };
            var ang = Topografia.AngulosInternos(p);
            var c = Topografia.Centroide(p);
            m.CentroE = c.X; m.CentroN = c.Y;
            (m.CentroLat, m.CentroLon) = Topografia.UtmAGeo(c.X, c.Y, zona, sur);
            m.RadioTerrestre = RadioMedio(m.CentroLat);
            m.FactorElevacion = m.RadioTerrestre / (m.RadioTerrestre + altitud);

            string Nom(int i) => nombres != null && i < nombres.Count && !string.IsNullOrWhiteSpace(nombres[i]) ? nombres[i] : "V" + (i + 1);
            for (int i = 0; i < n; i++)
            {
                var a = p[i]; var b = p[(i + 1) % n];
                var (lat, lon) = Topografia.UtmAGeo(a.X, a.Y, zona, sur);
                var (latB, _) = Topografia.UtmAGeo(b.X, b.Y, zona, sur);
                // factor de escala del lado por la regla de Simpson (extremos y punto medio)
                double kA = FactorEscalaUtm(a.X, lat), kB = FactorEscalaUtm(b.X, latB), kM = FactorEscalaUtm((a.X + b.X) / 2, (lat + latB) / 2);
                double kLado = (kA + 4 * kM + kB) / 6;
                double d = Topografia.Distancia(a, b);
                m.Filas.Add(new FilaVertice
                {
                    Vertice = Nom(i), Lado = Nom(i) + " - " + Nom((i + 1) % n),
                    Este = a.X, Norte = a.Y, Latitud = lat, Longitud = lon, AnguloInterno = ang[i],
                    Azimut = Topografia.Azimut(a, b), DistanciaUtm = d, DistanciaTopo = d / (kLado * m.FactorElevacion),
                    DeltaE = b.X - a.X, DeltaN = b.Y - a.Y, ProductoXiYj = a.X * b.Y, ProductoXjYi = b.X * a.Y, FactorEscala = kLado,
                });
            }
            m.SumaAngulos = ang.Sum(); m.SumaTeorica = (n - 2) * 180.0; m.ErrorAngular = m.SumaAngulos - m.SumaTeorica;
            m.SumaDeltaE = m.Filas.Sum(f => f.DeltaE); m.SumaDeltaN = m.Filas.Sum(f => f.DeltaN);
            m.PerimetroUtm = m.Filas.Sum(f => f.DistanciaUtm); m.PerimetroTopo = m.Filas.Sum(f => f.DistanciaTopo);
            m.ErrorCierreLineal = Math.Sqrt(m.SumaDeltaE * m.SumaDeltaE + m.SumaDeltaN * m.SumaDeltaN);
            m.PrecisionRelativa = m.ErrorCierreLineal < 1e-9 ? double.PositiveInfinity : m.PerimetroUtm / m.ErrorCierreLineal;
            // Gauss con coordenadas reducidas al primer vértice (evita pérdida de precisión con números de 7 cifras)
            m.SumaXiYj = m.Filas.Sum(f => f.ProductoXiYj); m.SumaXjYi = m.Filas.Sum(f => f.ProductoXjYi);
            m.AreaUtm = Topografia.Area(p);
            m.FactorEscalaMedio = m.Filas.Sum(f => f.FactorEscala * f.DistanciaUtm) / m.PerimetroUtm;
            m.FactorCombinado = m.FactorEscalaMedio * m.FactorElevacion;
            m.AreaTopo = m.AreaUtm / (m.FactorCombinado * m.FactorCombinado);
            return m;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace VialPeru.Normativa
{
    /// <summary>Datos de anotación de un vértice: ángulo y su sector (radianes desde el eje X, antihorario).</summary>
    public sealed class AnotacionVertice
    {
        public int Indice { get; set; }
        public (double X, double Y) P { get; set; }
        /// <summary>Ángulo interno en grados (NaN en los extremos de una poligonal abierta).</summary>
        public double Angulo { get; set; }
        /// <summary>Dirección hacia el interior del ángulo (bisectriz).</summary>
        public double Bisectriz { get; set; }
        /// <summary>Inicio y barrido (antihorario) del sector del ángulo interno.</summary>
        public double SectorInicio { get; set; }
        public double SectorBarrido { get; set; }
        public bool TieneAngulo => !double.IsNaN(Angulo);
    }

    /// <summary>Datos de anotación de un lado: punto medio, dirección, rotación legible y normal exterior.</summary>
    public sealed class AnotacionLado
    {
        public int Indice { get; set; }
        public (double X, double Y) A { get; set; }
        public (double X, double Y) B { get; set; }
        public (double X, double Y) Medio => ((A.X + B.X) / 2, (A.Y + B.Y) / 2);
        public double Longitud { get; set; }
        public double Azimut { get; set; }
        /// <summary>Dirección del lado (radianes desde el eje X).</summary>
        public double Direccion { get; set; }
        /// <summary>Rotación para que el texto se lea de izquierda a derecha (−90° &lt; rot ≤ 90°).</summary>
        public double RotacionLegible { get; set; }
        /// <summary>Normal hacia el exterior del polígono (radianes).</summary>
        public double NormalExterior { get; set; }

        /// <summary>Punto a <paramref name="d"/> del punto medio sobre la normal (d &gt; 0 exterior, d &lt; 0 interior).</summary>
        public (double X, double Y) Desplazado(double d) => (Medio.X + d * Math.Cos(NormalExterior), Medio.Y + d * Math.Sin(NormalExterior));
    }

    /// <summary>
    /// Geometría de la anotación de una poligonal, independiente de AutoCAD: la usan el dibujo en AutoCAD
    /// y la vista previa de las ventanas, así ambos coinciden.
    /// </summary>
    public sealed class DisenoAnotacion
    {
        public IList<(double X, double Y)> P { get; }
        public bool Cerrado { get; }
        public bool Antihorario { get; }
        public AnotacionVertice[] Vertices { get; }
        public AnotacionLado[] Lados { get; }
        public double Area { get; }
        public double Perimetro { get; }
        public (double X, double Y) Centro { get; }

        public DisenoAnotacion(IList<(double X, double Y)> p, bool cerrado)
        {
            if (p == null || p.Count < 2) throw new ArgumentException("Se necesitan al menos 2 vértices.");
            P = p.ToList();
            Cerrado = cerrado && p.Count >= 3;
            Antihorario = Cerrado && Topografia.AreaConSigno(P) > 0;
            int n = P.Count;
            Area = Cerrado ? Topografia.Area(P) : 0;
            Perimetro = Topografia.Perimetro(P, Cerrado);
            Centro = Topografia.Centroide(P);

            double[] internos = Cerrado ? Topografia.AngulosInternos(P) : null;
            Vertices = new AnotacionVertice[n];
            for (int i = 0; i < n; i++) Vertices[i] = CalcularVertice(i, internos);

            int tramos = Cerrado ? n : n - 1;
            Lados = new AnotacionLado[tramos];
            for (int k = 0; k < tramos; k++)
            {
                var a = P[k]; var b = P[(k + 1) % n];
                double dir = Math.Atan2(b.Y - a.Y, b.X - a.X);
                double nrm = Cerrado ? (Antihorario ? dir - Math.PI / 2 : dir + Math.PI / 2) : dir + Math.PI / 2;
                Lados[k] = new AnotacionLado
                {
                    Indice = k, A = a, B = b, Longitud = Topografia.Distancia(a, b), Azimut = Topografia.Azimut(a, b),
                    Direccion = dir, RotacionLegible = Legible(dir), NormalExterior = Norm2Pi(nrm),
                };
            }
        }

        private AnotacionVertice CalcularVertice(int i, double[] internos)
        {
            int n = P.Count;
            var v = P[i];
            var r = new AnotacionVertice { Indice = i, P = v, Angulo = double.NaN };
            if (!Cerrado && (i == 0 || i == n - 1))
            {
                var o = i == 0 ? P[1] : P[n - 2];
                r.Bisectriz = Math.Atan2(o.Y - v.Y, o.X - v.X);
                return r;
            }
            var sig = P[(i + 1) % n]; var ant = P[(i - 1 + n) % n];
            double a1 = Math.Atan2(sig.Y - v.Y, sig.X - v.X), a2 = Math.Atan2(ant.Y - v.Y, ant.X - v.X);
            double barrido = Norm2Pi(a2 - a1);     // de v→sig a v→ant, antihorario
            bool desdeSig = Cerrado ? Antihorario : barrido <= Math.PI;
            if (desdeSig) { r.SectorInicio = Norm2Pi(a1); r.SectorBarrido = barrido; }
            else { r.SectorInicio = Norm2Pi(a2); r.SectorBarrido = 2 * Math.PI - barrido; }
            r.Bisectriz = Norm2Pi(r.SectorInicio + r.SectorBarrido / 2);
            r.Angulo = internos != null ? internos[i] : r.SectorBarrido * 180 / Math.PI;
            return r;
        }

        public static double Norm2Pi(double a)
        {
            a %= 2 * Math.PI;
            return a < 0 ? a + 2 * Math.PI : a;
        }

        /// <summary>Rotación legible (en radianes) para un texto alineado con la dirección dada.</summary>
        public static double Legible(double dir)
        {
            double a = Norm2Pi(dir);
            if (a > Math.PI / 2 + 1e-9 && a <= 3 * Math.PI / 2 + 1e-9) a -= Math.PI;
            return a > Math.PI ? a - 2 * Math.PI : a;
        }

        /// <summary>Caja envolvente con margen relativo (para encuadrar la vista previa).</summary>
        public (double MinX, double MinY, double MaxX, double MaxY) Limites(double margen = 0.15)
        {
            double x0 = P.Min(q => q.X), x1 = P.Max(q => q.X), y0 = P.Min(q => q.Y), y1 = P.Max(q => q.Y);
            double m = Math.Max(x1 - x0, y1 - y0) * margen;
            if (m <= 0) m = 1;
            return (x0 - m, y0 - m, x1 + m, y1 + m);
        }

        /// <summary>Polígono de muestra para las vistas previas (pentágono irregular antihorario, en metros).</summary>
        public static List<(double X, double Y)> Muestra() => new List<(double X, double Y)>
        {
            (0, 0), (42.5, -3.2), (55.8, 24.6), (31.4, 41.9), (-6.3, 27.7),
        };
    }
}

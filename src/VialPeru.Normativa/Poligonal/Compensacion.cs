using System;
using System.Collections.Generic;
using System.Linq;

namespace VialPeru.Normativa
{
    /// <summary>Método de compensación de una poligonal cerrada.</summary>
    public enum MetodoCompensacion
    {
        Bowditch = 1,          // brújula: corrección proporcional a la longitud del lado
        Transito = 2,          // corrección proporcional a |ΔE| y |ΔN|
        Crandall = 3,          // ángulos fijos, corrige solo distancias (condición de mínimos cuadrados sobre las proyecciones)
        MinimosCuadrados = 4,  // ajuste riguroso por ecuaciones de condición (ángulos y distancias con sus pesos)
    }

    /// <summary>Precisión del instrumento para el ajuste por mínimos cuadrados.</summary>
    public sealed class PrecisionInstrumento
    {
        /// <summary>Desviación estándar angular en segundos (5" por defecto).</summary>
        public double SigmaAnguloSeg { get; set; } = 5;
        /// <summary>Parte constante de la distancia en mm (3 mm por defecto).</summary>
        public double SigmaDistanciaMm { get; set; } = 3;
        /// <summary>Parte proporcional de la distancia en ppm (2 ppm por defecto).</summary>
        public double SigmaDistanciaPpm { get; set; } = 2;
    }

    /// <summary>
    /// Libreta de campo de una poligonal CERRADA: ángulo interno medido en cada vértice y distancia de cada lado.
    /// El lado i va del vértice i al i+1 (el último vuelve al primero). Ángulos en grados decimales.
    /// Sentido = +1 si los vértices van en sentido antihorario (interior a la izquierda), −1 si horario.
    /// </summary>
    public sealed class ObservacionesPoligonal
    {
        public double[] Angulos { get; set; }
        public double[] Distancias { get; set; }
        /// <summary>Azimut del primer lado (V1 → V2), grados.</summary>
        public double AzimutInicial { get; set; }
        public double EsteInicial { get; set; }
        public double NorteInicial { get; set; }
        public int Sentido { get; set; } = 1;

        public int N => Angulos?.Length ?? 0;
        public double SumaTeorica => (N - 2) * 180.0;

        public void Validar()
        {
            if (Angulos == null || Distancias == null) throw new ArgumentException("Faltan ángulos o distancias.");
            if (Angulos.Length != Distancias.Length) throw new ArgumentException("Debe haber un ángulo por vértice y una distancia por lado.");
            if (Angulos.Length < 3) throw new ArgumentException("Una poligonal cerrada necesita al menos 3 vértices.");
            if (Sentido != 1 && Sentido != -1) throw new ArgumentException("Sentido debe ser +1 (antihorario) o −1 (horario).");
            for (int i = 0; i < N; i++)
            {
                if (double.IsNaN(Angulos[i]) || Angulos[i] <= 0 || Angulos[i] >= 360) throw new ArgumentException($"Ángulo del vértice {i + 1} fuera de rango (0-360°).");
                if (double.IsNaN(Distancias[i]) || Distancias[i] <= 0) throw new ArgumentException($"Distancia del lado {i + 1} debe ser mayor que cero.");
            }
        }

        /// <summary>
        /// Observaciones "perfectas" de un polígono dibujado (cierre cero): útil para comprobar y para la vista previa.
        /// </summary>
        public static ObservacionesPoligonal DesdeCoordenadas(IList<(double X, double Y)> p)
        {
            if (p == null || p.Count < 3) throw new ArgumentException("Se necesitan al menos 3 vértices.");
            int n = p.Count;
            int s = Topografia.AreaConSigno(p) >= 0 ? 1 : -1;
            var o = new ObservacionesPoligonal
            {
                Angulos = new double[n], Distancias = new double[n], Sentido = s,
                AzimutInicial = Topografia.Azimut(p[0], p[1]), EsteInicial = p[0].X, NorteInicial = p[0].Y,
            };
            double[] internos = Topografia.AngulosInternos(p);   // ya devuelve el ángulo interno con cualquier sentido
            for (int i = 0; i < n; i++)
            {
                o.Angulos[i] = internos[i];
                o.Distancias[i] = Topografia.Distancia(p[i], p[(i + 1) % n]);
            }
            return o;
        }

        /// <summary>
        /// Poligonal MEDIDA trazada abierta que vuelve cerca del inicio (p. ej. con TRAZAPOL): n+1 puntos para n lados.
        /// El último punto es la llegada medida; el error de cierre lineal se conserva y el angular resulta nulo
        /// (las direcciones se obtienen de los propios lados).
        /// </summary>
        public static ObservacionesPoligonal DesdeMedicion(IList<(double X, double Y)> p)
        {
            if (p == null || p.Count < 4) throw new ArgumentException("Se necesitan al menos 4 puntos (3 lados y la llegada).");
            int n = p.Count - 1;
            var az = new double[n]; var d = new double[n];
            for (int i = 0; i < n; i++) { az[i] = Topografia.Azimut(p[i], p[i + 1]); d[i] = Topografia.Distancia(p[i], p[i + 1]); }
            // Sentido por el área del polígono formado por los puntos de estación
            var est = p.Take(n).ToList();
            int s = Topografia.AreaConSigno(est) >= 0 ? 1 : -1;
            var a = new double[n];
            for (int i = 0; i < n; i++)
            {
                double azAnt = az[(i - 1 + n) % n];
                // Az(i) = Az(i-1) + 180 + s·α(i)  →  α(i) = s·(Az(i) − Az(i-1) − 180)
                a[i] = Topografia.Normalizar360(s * (az[i] - azAnt - 180.0));
            }
            return new ObservacionesPoligonal { Angulos = a, Distancias = d, AzimutInicial = az[0], EsteInicial = p[0].X, NorteInicial = p[0].Y, Sentido = s };
        }
    }

    /// <summary>Resultado completo de la compensación, lado por lado y vértice por vértice.</summary>
    public sealed class ResultadoCompensacion
    {
        public MetodoCompensacion Metodo { get; set; }
        public int N { get; set; }
        public double[] AngulosMedidos { get; set; }
        public double[] AngulosCompensados { get; set; }
        /// <summary>Corrección angular de cada vértice en segundos.</summary>
        public double[] CorreccionAngularSeg { get; set; }
        public double[] Azimuts { get; set; }
        public double[] Distancias { get; set; }
        public double[] DistanciasCompensadas { get; set; }
        public double[] ProyeccionE { get; set; }
        public double[] ProyeccionN { get; set; }
        public double[] CorreccionE { get; set; }
        public double[] CorreccionN { get; set; }
        public double[] Este { get; set; }
        public double[] Norte { get; set; }
        public double SumaAngulos { get; set; }
        public double SumaTeorica { get; set; }
        /// <summary>Error angular de cierre en grados (medido − teórico).</summary>
        public double ErrorAngular { get; set; }
        public double ErrorE { get; set; }
        public double ErrorN { get; set; }
        public double ErrorLineal { get; set; }
        public double Perimetro { get; set; }
        /// <summary>Precisión 1:N (∞ si el cierre es exacto).</summary>
        public double Precision { get; set; }
        public double SigmaCero { get; set; }
        public int Iteraciones { get; set; }
        public double Area { get; set; }

        public double ErrorAngularSeg => ErrorAngular * 3600.0;
        public string TextoPrecision => double.IsInfinity(Precision) ? "1/∞ (cierre exacto)" : "1/" + Math.Round(Precision).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        /// <summary>Tolerancia angular típica k·√n (k en segundos, 10" por defecto para estación total).</summary>
        public double ToleranciaAngularSeg(double k = 10) => k * Math.Sqrt(N);
        public bool CumpleAngular(double k = 10) => Math.Abs(ErrorAngularSeg) <= ToleranciaAngularSeg(k) + 1e-9;
        public bool CumpleLineal(double precisionMinima) => double.IsInfinity(Precision) || Precision >= precisionMinima;
    }

    /// <summary>
    /// Compensación de poligonales cerradas: Bowditch, Tránsito, Crandall y mínimos cuadrados.
    /// Misma formulación que la suite VBA BIM_ROMS_TOPOGRAFIA_POLIGONA (modGeometria), con pruebas unitarias.
    /// </summary>
    public static class Compensacion
    {
        private const double Rad = Math.PI / 180.0;

        public static string Nombre(MetodoCompensacion m)
        {
            switch (m)
            {
                case MetodoCompensacion.Transito: return "Tránsito";
                case MetodoCompensacion.Crandall: return "Crandall";
                case MetodoCompensacion.MinimosCuadrados: return "Mínimos cuadrados";
                default: return "Bowditch (brújula)";
            }
        }

        public static ResultadoCompensacion Calcular(ObservacionesPoligonal o, MetodoCompensacion metodo, PrecisionInstrumento precision = null)
        {
            if (o == null) throw new ArgumentNullException(nameof(o));
            o.Validar();
            int n = o.N, s = o.Sentido;
            var r = new ResultadoCompensacion
            {
                Metodo = metodo, N = n,
                AngulosMedidos = (double[])o.Angulos.Clone(), AngulosCompensados = new double[n], CorreccionAngularSeg = new double[n],
                Azimuts = new double[n], Distancias = (double[])o.Distancias.Clone(), DistanciasCompensadas = (double[])o.Distancias.Clone(),
                ProyeccionE = new double[n], ProyeccionN = new double[n], CorreccionE = new double[n], CorreccionN = new double[n],
                Este = new double[n], Norte = new double[n],
                SumaAngulos = o.Angulos.Sum(), SumaTeorica = o.SumaTeorica, Perimetro = o.Distancias.Sum(),
            };
            r.ErrorAngular = r.SumaAngulos - r.SumaTeorica;

            // 1) Compensación angular por partes iguales
            for (int i = 0; i < n; i++)
            {
                r.AngulosCompensados[i] = r.AngulosMedidos[i] - r.ErrorAngular / n;
                r.CorreccionAngularSeg[i] = -r.ErrorAngular / n * 3600.0;
            }

            // 2) Azimuts y proyecciones
            CalcularAzimuts(o.AzimutInicial, r.AngulosCompensados, s, r.Azimuts);
            double sumAbsE = 0, sumAbsN = 0, sEN = 0, sEE = 0, sNN = 0;
            for (int i = 0; i < n; i++)
            {
                r.ProyeccionE[i] = r.Distancias[i] * Math.Sin(r.Azimuts[i] * Rad);
                r.ProyeccionN[i] = r.Distancias[i] * Math.Cos(r.Azimuts[i] * Rad);
                r.ErrorE += r.ProyeccionE[i]; r.ErrorN += r.ProyeccionN[i];
                sumAbsE += Math.Abs(r.ProyeccionE[i]); sumAbsN += Math.Abs(r.ProyeccionN[i]);
                double L = r.Distancias[i];
                sEN += r.ProyeccionE[i] * r.ProyeccionN[i] / L;
                sEE += r.ProyeccionE[i] * r.ProyeccionE[i] / L;
                sNN += r.ProyeccionN[i] * r.ProyeccionN[i] / L;
            }
            r.ErrorLineal = Math.Sqrt(r.ErrorE * r.ErrorE + r.ErrorN * r.ErrorN);
            r.Precision = r.ErrorLineal > 1e-9 ? r.Perimetro / r.ErrorLineal : double.PositiveInfinity;

            // 3) Correcciones lineales
            double det = sEN * sEN - sEE * sNN, cA = 0, cB = 0;
            bool crandallOk = metodo == MetodoCompensacion.Crandall && Math.Abs(det) > 1e-12;
            if (crandallOk)
            {
                cA = (-r.ErrorE * sEN + sEE * r.ErrorN) / det;
                cB = (-r.ErrorN * sEN + sNN * r.ErrorE) / det;
            }
            for (int i = 0; i < n; i++)
            {
                double L = r.Distancias[i], dE = r.ProyeccionE[i], dN = r.ProyeccionN[i];
                switch (metodo)
                {
                    case MetodoCompensacion.Transito:
                        r.CorreccionE[i] = sumAbsE > 0 ? -r.ErrorE * Math.Abs(dE) / sumAbsE : 0;
                        r.CorreccionN[i] = sumAbsN > 0 ? -r.ErrorN * Math.Abs(dN) / sumAbsN : 0;
                        break;
                    case MetodoCompensacion.Crandall when crandallOk:
                        r.CorreccionE[i] = cA * dE * dN / L + cB * dE * dE / L;
                        r.CorreccionN[i] = cA * dN * dN / L + cB * dE * dN / L;
                        break;
                    default:   // Bowditch (y respaldo de Crandall)
                        r.CorreccionE[i] = -r.ErrorE * L / r.Perimetro;
                        r.CorreccionN[i] = -r.ErrorN * L / r.Perimetro;
                        break;
                }
                if (metodo != MetodoCompensacion.MinimosCuadrados)
                {
                    double ce = dE + r.CorreccionE[i], cn = dN + r.CorreccionN[i];
                    r.DistanciasCompensadas[i] = Math.Sqrt(ce * ce + cn * cn);
                }
            }

            if (metodo == MetodoCompensacion.MinimosCuadrados) AjusteMinimosCuadrados(o, r, precision ?? new PrecisionInstrumento());

            // 4) Coordenadas compensadas
            r.Este[0] = o.EsteInicial; r.Norte[0] = o.NorteInicial;
            for (int i = 1; i < n; i++)
            {
                r.Este[i] = r.Este[i - 1] + r.ProyeccionE[i - 1] + r.CorreccionE[i - 1];
                r.Norte[i] = r.Norte[i - 1] + r.ProyeccionN[i - 1] + r.CorreccionN[i - 1];
            }
            var pts = Enumerable.Range(0, n).Select(i => (r.Este[i], r.Norte[i])).ToList();
            r.Area = Topografia.Area(pts);
            return r;
        }

        /// <summary>Cierre residual de las coordenadas compensadas (debe ser ~0): (ΔE, ΔN) del último vértice al primero.</summary>
        public static (double dE, double dN) CierreResidual(ResultadoCompensacion r)
        {
            int k = r.N - 1;
            double e = r.Este[k] + r.ProyeccionE[k] + r.CorreccionE[k] - r.Este[0];
            double nn = r.Norte[k] + r.ProyeccionN[k] + r.CorreccionN[k] - r.Norte[0];
            return (e, nn);
        }

        private static void CalcularAzimuts(double az1, double[] ang, int s, double[] az)
        {
            az[0] = Topografia.Normalizar360(az1);
            for (int i = 1; i < ang.Length; i++) az[i] = Topografia.Normalizar360(az[i - 1] + 180.0 + s * ang[i]);
        }

        /// <summary>
        /// Ajuste por ecuaciones de condición (3 condiciones: suma de ángulos, ΣΔE = 0, ΣΔN = 0).
        /// v = −Q·Bᵀ·(B·Q·Bᵀ)⁻¹·w, iterado hasta que la mayor corrección sea &lt; 0.0001" y 0.0001 mm.
        /// </summary>
        private static void AjusteMinimosCuadrados(ObservacionesPoligonal o, ResultadoCompensacion r, PrecisionInstrumento p)
        {
            int n = o.N, s = o.Sentido, m = 2 * n;
            double sigA = (p.SigmaAnguloSeg > 0 ? p.SigmaAnguloSeg : 5) / 3600.0;
            double mm = p.SigmaDistanciaMm > 0 ? p.SigmaDistanciaMm : 3, ppm = p.SigmaDistanciaPpm >= 0 ? p.SigmaDistanciaPpm : 2;
            var a = (double[])o.Angulos.Clone(); var d = (double[])o.Distancias.Clone();
            var q = new double[m]; var az = new double[n]; var B = new double[3, m];
            for (int i = 0; i < n; i++)
            {
                double sd = (mm + ppm * d[i] / 1000.0) / 1000.0;
                q[i] = sigA * sigA; q[n + i] = sd * sd;
            }
            var w = new double[3];
            for (int it = 1; it <= 25; it++)
            {
                CalcularAzimuts(o.AzimutInicial, a, s, az);
                w[0] = -(n - 2) * 180.0; w[1] = 0; w[2] = 0;
                for (int i = 0; i < n; i++)
                {
                    w[0] += a[i];
                    w[1] += d[i] * Math.Sin(az[i] * Rad);
                    w[2] += d[i] * Math.Cos(az[i] * Rad);
                }
                Array.Clear(B, 0, B.Length);
                double acc2 = 0, acc3 = 0;
                for (int j = n - 1; j >= 0; j--)
                {
                    acc2 += d[j] * Math.Cos(az[j] * Rad);
                    acc3 += d[j] * Math.Sin(az[j] * Rad);
                    B[0, j] = 1;
                    if (j >= 1) { B[1, j] = acc2 * s * Rad; B[2, j] = -acc3 * s * Rad; }
                    B[1, n + j] = Math.Sin(az[j] * Rad);
                    B[2, n + j] = Math.Cos(az[j] * Rad);
                }
                var N = new double[3, 3];
                for (int r1 = 0; r1 < 3; r1++)
                    for (int r2 = 0; r2 < 3; r2++)
                    {
                        double t = 0;
                        for (int j = 0; j < m; j++) t += B[r1, j] * q[j] * B[r2, j];
                        N[r1, r2] = t;
                    }
                var Ni = Invertir3x3(N);
                if (Ni == null) break;
                var k = new double[3];
                for (int r1 = 0; r1 < 3; r1++) k[r1] = Ni[r1, 0] * w[0] + Ni[r1, 1] * w[1] + Ni[r1, 2] * w[2];
                double maxV = 0;
                for (int j = 0; j < m; j++)
                {
                    double v = -q[j] * (B[0, j] * k[0] + B[1, j] * k[1] + B[2, j] * k[2]);
                    if (j < n) { a[j] += v; maxV = Math.Max(maxV, Math.Abs(v) * 3600.0); }
                    else { d[j - n] += v; maxV = Math.Max(maxV, Math.Abs(v) * 1000.0); }
                }
                r.Iteraciones = it;
                if (maxV < 1e-4) break;
            }
            CalcularAzimuts(o.AzimutInicial, a, s, az);
            double vPv = 0;
            for (int i = 0; i < n; i++)
            {
                r.AngulosCompensados[i] = a[i];
                r.CorreccionAngularSeg[i] = (a[i] - r.AngulosMedidos[i]) * 3600.0;
                r.DistanciasCompensadas[i] = d[i];
                r.Azimuts[i] = az[i];
                r.ProyeccionE[i] = r.Distancias[i] * Math.Sin(az[i] * Rad);
                r.ProyeccionN[i] = r.Distancias[i] * Math.Cos(az[i] * Rad);
                r.CorreccionE[i] = (d[i] - r.Distancias[i]) * Math.Sin(az[i] * Rad);
                r.CorreccionN[i] = (d[i] - r.Distancias[i]) * Math.Cos(az[i] * Rad);
                double va = a[i] - r.AngulosMedidos[i], vd = d[i] - r.Distancias[i];
                vPv += va * va / q[i] + vd * vd / q[n + i];
            }
            r.SigmaCero = Math.Sqrt(vPv / 3.0);
        }

        /// <summary>Inversa 3×3 por cofactores (null si es singular).</summary>
        public static double[,] Invertir3x3(double[,] m)
        {
            double det = m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1])
                       - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0])
                       + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
            double esc = 0;
            foreach (double x in m) esc = Math.Max(esc, Math.Abs(x));
            if (esc == 0 || Math.Abs(det) < 1e-30 * esc * esc * esc) return null;
            var r = new double[3, 3];
            r[0, 0] = (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) / det;
            r[0, 1] = (m[0, 2] * m[2, 1] - m[0, 1] * m[2, 2]) / det;
            r[0, 2] = (m[0, 1] * m[1, 2] - m[0, 2] * m[1, 1]) / det;
            r[1, 0] = (m[1, 2] * m[2, 0] - m[1, 0] * m[2, 2]) / det;
            r[1, 1] = (m[0, 0] * m[2, 2] - m[0, 2] * m[2, 0]) / det;
            r[1, 2] = (m[0, 2] * m[1, 0] - m[0, 0] * m[1, 2]) / det;
            r[2, 0] = (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]) / det;
            r[2, 1] = (m[0, 1] * m[2, 0] - m[0, 0] * m[2, 1]) / det;
            r[2, 2] = (m[0, 0] * m[1, 1] - m[0, 1] * m[1, 0]) / det;
            return r;
        }
    }
}

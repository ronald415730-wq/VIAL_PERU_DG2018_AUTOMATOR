// =====================================================================================
//  Proyección UTM / WGS84 (series de Krüger, precisión submilimétrica en la zona).
//  Perú: zonas 17S, 18S y 19S. Factor de escala k (punto) y convergencia de meridianos γ.
// =====================================================================================
using System;

namespace BimRomsSanea.Enlamine.Core
{
    public static class ProyeccionUtm
    {
        const double A = 6378137.0, F = 1 / 298.257223563, K0 = 0.9996, FE = 500000.0, FNSur = 10000000.0;

        /// <summary>Zonas UTM del Perú.</summary>
        public static readonly int[] ZonasPeru = { 17, 18, 19 };

        public static double MeridianoCentral(int zona) => (zona * 6 - 183) * Math.PI / 180.0;

        /// <summary>Geográficas (grados) → UTM (m). Hemisferio sur con falso norte 10 000 000.</summary>
        public static (double E, double N) AUtm(double latGrados, double lonGrados, int zona, bool sur = true)
        {
            double n = F / (2 - F), a1 = A / (1 + n) * (1 + n * n / 4 + Math.Pow(n, 4) / 64);
            double[] alfa = { n / 2 - 2 * n * n / 3 + 5 * n * n * n / 16, 13 * n * n / 48 - 3 * n * n * n / 5, 61 * n * n * n / 240 };
            double phi = latGrados * Math.PI / 180, dl = lonGrados * Math.PI / 180 - MeridianoCentral(zona);
            double e = Math.Sqrt(F * (2 - F));
            double t = Math.Sinh(Atanh(Math.Sin(phi)) - e * Atanh(e * Math.Sin(phi)));
            double xi = Math.Atan2(t, Math.Cos(dl)), eta = Atanh(Math.Sin(dl) / Math.Sqrt(1 + t * t));
            double x = eta, y = xi;
            for (int j = 1; j <= 3; j++) { x += alfa[j - 1] * Math.Cos(2 * j * xi) * Math.Sinh(2 * j * eta); y += alfa[j - 1] * Math.Sin(2 * j * xi) * Math.Cosh(2 * j * eta); }
            return (FE + K0 * a1 * x, (sur ? FNSur : 0) + K0 * a1 * y);
        }

        /// <summary>UTM (m) → geográficas (grados).</summary>
        public static (double Lat, double Lon) AGeograficas(double este, double norte, int zona, bool sur = true)
        {
            double n = F / (2 - F), a1 = A / (1 + n) * (1 + n * n / 4 + Math.Pow(n, 4) / 64);
            double[] beta = { n / 2 - 2 * n * n / 3 + 37 * n * n * n / 96, n * n / 48 + n * n * n / 15, 17 * n * n * n / 480 };
            double[] delta = { 2 * n - 2 * n * n / 3 - 2 * n * n * n, 7 * n * n / 3 - 8 * n * n * n / 5, 56 * n * n * n / 15 };
            double xi = (norte - (sur ? FNSur : 0)) / (K0 * a1), eta = (este - FE) / (K0 * a1);
            double xp = xi, ep = eta;
            for (int j = 1; j <= 3; j++) { xp -= beta[j - 1] * Math.Sin(2 * j * xi) * Math.Cosh(2 * j * eta); ep -= beta[j - 1] * Math.Cos(2 * j * xi) * Math.Sinh(2 * j * eta); }
            double chi = Math.Asin(Math.Sin(xp) / Math.Cosh(ep));
            double phi = chi;
            for (int j = 1; j <= 3; j++) phi += delta[j - 1] * Math.Sin(2 * j * chi);
            double lon = MeridianoCentral(zona) + Math.Atan2(Math.Sinh(ep), Math.Cos(xp));
            return (phi * 180 / Math.PI, lon * 180 / Math.PI);
        }

        /// <summary>Factor de escala puntual k (aproximación de 3er orden, error &lt; 1e-7 en la zona).</summary>
        public static double FactorEscala(double este, double norte, int zona, bool sur = true)
        {
            var (lat, lon) = AGeograficas(este, norte, zona, sur);
            double phi = lat * Math.PI / 180, dl = lon * Math.PI / 180 - MeridianoCentral(zona);
            double e2 = F * (2 - F), ep2 = e2 / (1 - e2), c = Math.Cos(phi), t2 = Math.Pow(Math.Tan(phi), 2), eta2 = ep2 * c * c;
            double l2c2 = dl * dl * c * c;
            return K0 * (1 + l2c2 / 2 * (1 + eta2) + l2c2 * l2c2 / 24 * (5 - 4 * t2 + 14 * eta2 - 28 * t2 * eta2));
        }

        /// <summary>Convergencia de meridianos γ (grados): ángulo entre el Norte de cuadrícula y el Norte geográfico.</summary>
        public static double Convergencia(double este, double norte, int zona, bool sur = true)
        {
            var (lat, lon) = AGeograficas(este, norte, zona, sur);
            double phi = lat * Math.PI / 180, dl = lon * Math.PI / 180 - MeridianoCentral(zona);
            return Math.Atan(Math.Tan(dl) * Math.Sin(phi)) * 180 / Math.PI;
        }

        /// <summary>Zona sugerida por la coordenada Este cuando el dibujo no indica la zona (Perú: 17, 18 o 19).</summary>
        public static bool EsteValido(double este) => este > 160000 && este < 840000;

        static double Atanh(double x) => 0.5 * Math.Log((1 + x) / (1 - x));

        public static string GradosSexagesimales(double g, bool lat)
        {
            string h = lat ? (g < 0 ? "S" : "N") : (g < 0 ? "W" : "E");
            g = Math.Abs(g); int d = (int)g; double mf = (g - d) * 60; int m = (int)mf; double s = (mf - m) * 60;
            if (s >= 59.9995) { s = 0; m++; } if (m == 60) { m = 0; d++; }
            return $"{d}°{m:00}'{s.ToString("00.000", Fmt.Ci)}\" {h}";
        }
    }
}

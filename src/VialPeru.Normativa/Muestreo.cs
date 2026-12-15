using System;
using System.Collections.Generic;
using System.Linq;

namespace VialPeru.Normativa
{
    /// <summary>Generación de progresivas para líneas de muestreo (sin AutoCAD, probado con pruebas unitarias).</summary>
    public static class Muestreo
    {
        /// <summary>
        /// Progresivas regulares con un incremento en tangentes y otro en curvas, más las progresivas
        /// obligatorias (inicio/fin, PC/PT/TS/SC/CS/ST, PCV/PIV/PTV, peralte), dentro de [inicio, fin],
        /// ordenadas y sin duplicados (tolerancia en m).
        /// </summary>
        public static List<double> GenerarProgresivas(double inicio, double fin, double incTangente, double incCurva,
            IEnumerable<(double Ini, double Fin)> tramosEnCurva, IEnumerable<double> obligatorias, double tolerancia = 0.01)
        {
            if (fin <= inicio) throw new ArgumentException("La progresiva final debe ser mayor que la inicial.");
            if (incTangente <= 0 || incCurva <= 0) throw new ArgumentException("Los incrementos deben ser positivos.");
            var curvas = (tramosEnCurva ?? Enumerable.Empty<(double, double)>()).ToList();
            bool EnCurva(double s) => curvas.Any(c => s >= c.Ini - 1e-9 && s < c.Fin - 1e-9);

            var lista = new List<double> { inicio, fin };
            // Progresivas "redondas": múltiplos del incremento vigente en cada tramo (p. ej. 0+020, 0+040…).
            double s = inicio;
            while (s < fin)
            {
                double inc = EnCurva(s) ? incCurva : incTangente;
                double siguiente = Math.Floor(s / inc + 1e-9) * inc + inc;
                // No saltarse el inicio de una curva al ir con el incremento de tangente.
                var proxCurva = curvas.Where(c => c.Ini > s + 1e-9 && c.Ini < siguiente).Select(c => c.Ini).DefaultIfEmpty(double.MaxValue).Min();
                if (proxCurva < siguiente) siguiente = Math.Ceiling(proxCurva / incCurva - 1e-9) * incCurva;
                if (siguiente <= s + 1e-9) siguiente = s + inc;
                if (siguiente < fin) lista.Add(siguiente);
                s = siguiente;
            }
            lista.AddRange((obligatorias ?? Enumerable.Empty<double>()).Where(x => x >= inicio - tolerancia && x <= fin + tolerancia));

            var res = new List<double>();
            foreach (double x in lista.OrderBy(v => v))
                if (res.Count == 0 || x - res[^1] > tolerancia) res.Add(Math.Min(Math.Max(x, inicio), fin));
            return res;
        }

        /// <summary>Formato de progresiva peruano: 1234.5 → "1+234.50".</summary>
        public static string FormatoProgresiva(double est)
        {
            int km = (int)Math.Floor(est / 1000.0 + 1e-9);
            double m = est - km * 1000.0;
            if (m >= 999.995) { km++; m = 0; }
            return $"{km}+{m.ToString("000.00", System.Globalization.CultureInfo.InvariantCulture)}";
        }
    }
}

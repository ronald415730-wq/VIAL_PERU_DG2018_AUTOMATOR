// =====================================================================================
//  Formatos ISO A0–A4, escalas normalizadas y ajuste automático lámina ↔ lote.
//  Convención SANEA: modelo en metros, papel en milímetros (CustomScale = 1000 / E).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;

namespace BimRomsSanea.Enlamine.Core
{
    public enum Orientacion { Horizontal, Vertical }

    /// <summary>Formato ISO 216 (mm) con su zona de dibujo y la columna de información a la derecha.</summary>
    public class FormatoIso
    {
        public string Nombre;           // A0..A4
        public double Ancho, Alto;      // mm, ya orientados
        public Orientacion Orient;
        public double MargenIzq = 25, Margen = 10;   // margen de encuadernación y resto (mm)
        public double AnchoColumna;     // columna derecha (ubicación, escala, cuadro, leyenda, membrete)

        public string Codigo => Nombre + (Orient == Orientacion.Horizontal ? "H" : "V");
        public double MarcoX0 => MargenIzq;
        public double MarcoY0 => Margen;
        public double MarcoX1 => Ancho - Margen;
        public double MarcoY1 => Alto - Margen;
        /// <summary>Zona libre para la ventana gráfica principal (mm de papel).</summary>
        public (double x0, double y0, double x1, double y1) ZonaDibujo =>
            UsaColumna
                ? (MarcoX0 + 2, MarcoY0 + 2, MarcoX1 - AnchoColumna - 2, MarcoY1 - 2)
                : (MarcoX0 + 2, MarcoY0 + AltoFranjaVertical + 2, MarcoX1 - 2, MarcoY1 - 2);
        /// <summary>Horizontal: columna derecha. Vertical: franja inferior.</summary>
        public bool UsaColumna => Orient == Orientacion.Horizontal;
        /// <summary>En vertical la información va en una franja inferior en lugar de la columna.</summary>
        public double AltoFranjaVertical => Math.Round(Alto * 0.27, 0);
        public (double x0, double y0, double x1, double y1) ZonaInfo =>
            UsaColumna
                ? (MarcoX1 - AnchoColumna, MarcoY0, MarcoX1, MarcoY1)
                : (MarcoX0, MarcoY0, MarcoX1, MarcoY0 + AltoFranjaVertical);

        public static readonly string[] Nombres = { "A0", "A1", "A2", "A3", "A4" };

        public static FormatoIso Crear(string nombre, Orientacion o)
        {
            (double w, double h) = nombre switch
            {
                "A0" => (1189.0, 841.0), "A1" => (841.0, 594.0), "A2" => (594.0, 420.0), "A3" => (420.0, 297.0), _ => (297.0, 210.0)
            };
            if (o == Orientacion.Vertical) (w, h) = (h, w);
            double col = nombre switch { "A0" => 230, "A1" => 185, "A2" => 150, "A3" => 115, _ => 88 };
            double mIzq = nombre == "A4" ? 20 : 25, m = nombre == "A4" || nombre == "A3" ? 7 : 10;
            return new FormatoIso { Nombre = nombre, Ancho = w, Alto = h, Orient = o, AnchoColumna = col, MargenIzq = mIzq, Margen = m };
        }

        public override string ToString() => $"{Nombre} {(Orient == Orientacion.Horizontal ? "horizontal" : "vertical")} ({Ancho:0} x {Alto:0} mm)";
    }

    public static class Escalas
    {
        /// <summary>Escalas normalizadas 1/E (de 1/50 a 1/5000 como pide la norma del módulo; hasta 1/50000 para ubicación).</summary>
        public static readonly int[] Normalizadas = { 50, 75, 100, 125, 150, 200, 250, 300, 400, 500, 750, 1000, 1250, 1500, 2000, 2500, 3000, 4000, 5000 };
        public static readonly int[] Ampliadas = Normalizadas.Concat(new[] { 7500, 10000, 15000, 20000, 25000, 50000 }).ToArray();

        /// <summary>Resultado del ajuste: escala, giro de vista (TwistAngle) y si cabe.</summary>
        public class Ajuste
        {
            public int Escala; public double Twist; public bool Cabe; public double Ocupacion;
            public double CustomScale => 1000.0 / Escala;
            public override string ToString() => $"1/{Escala} · giro {Twist * 180 / Math.PI:0.000}° · ocupación {Ocupacion * 100:0.0}%";
        }

        /// <summary>
        /// Elige la menor escala normalizada (la más grande) con la que el rectángulo orientado, más el margen,
        /// cabe en la ventana de wPapel × hPapel mm. Si girar = true se alinea el lado largo con el lado largo de la ventana.
        /// </summary>
        public static Ajuste Elegir(RectanguloOrientado r, double wPapel, double hPapel, double margen = 0.12, bool girar = true, int[] lista = null)
        {
            lista ??= Normalizadas;
            double ancho, alto, twist;
            if (girar)
            {
                // TwistAngle = -ángulo del lado largo; si la ventana es vertical, se gira 90° más.
                bool vpHorizontal = wPapel >= hPapel;
                twist = -r.Angulo + (vpHorizontal ? 0 : Math.PI / 2);
                ancho = vpHorizontal ? r.Ancho : r.Alto; alto = vpHorizontal ? r.Alto : r.Ancho;
            }
            else
            {
                var e = r.Esquinas();
                ancho = e.Max(p => p.X) - e.Min(p => p.X); alto = e.Max(p => p.Y) - e.Min(p => p.Y); twist = 0;
            }
            twist = NormalizarAngulo(twist);
            double f = 1 + Math.Max(0, margen) * 2;
            foreach (int s in lista)
            {
                double wmm = ancho * f * 1000.0 / s, hmm = alto * f * 1000.0 / s;
                if (wmm <= wPapel + 1e-9 && hmm <= hPapel + 1e-9)
                    return new Ajuste { Escala = s, Twist = twist, Cabe = true, Ocupacion = ancho * alto * 1e6 / (s * (double)s) / (wPapel * hPapel) };
            }
            int ult = lista[lista.Length - 1];
            return new Ajuste { Escala = ult, Twist = twist, Cabe = false, Ocupacion = ancho * alto * 1e6 / (ult * (double)ult) / (wPapel * hPapel) };
        }

        /// <summary>Recorre formatos A4..A0 y orientaciones y devuelve el primero donde el lote entra a la escala pedida (o la mejor).</summary>
        public static (FormatoIso formato, Ajuste ajuste) FormatoOptimo(RectanguloOrientado r, double margen, int escalaMaxima = 5000)
        {
            foreach (var n in Enumerable.Reverse(FormatoIso.Nombres))
                foreach (var o in new[] { Orientacion.Horizontal, Orientacion.Vertical })
                {
                    var f = FormatoIso.Crear(n, o); var z = f.ZonaDibujo;
                    var a = Elegir(r, z.x1 - z.x0, z.y1 - z.y0, margen);
                    if (a.Cabe && a.Escala <= escalaMaxima) return (f, a);
                }
            var a0 = FormatoIso.Crear("A0", Orientacion.Horizontal); var z0 = a0.ZonaDibujo;
            return (a0, Elegir(r, z0.x1 - z0.x0, z0.y1 - z0.y0, margen, true, Ampliadas));
        }

        public static double NormalizarAngulo(double a)
        {
            a %= 2 * Math.PI; if (a < 0) a += 2 * Math.PI;
            return a;
        }

        /// <summary>Espaciamiento automático de grilla UTM: un valor "redondo" que deja ~5 a 8 líneas en la ventana.</summary>
        public static double EspaciamientoGrilla(double ladoModelo, int lineasObjetivo = 6)
        {
            double[] redondos = { 1, 2, 2.5, 5 };
            double bruto = ladoModelo / Math.Max(2, lineasObjetivo);
            double p = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(bruto, 1e-6))));
            double mejor = p;
            foreach (var k in redondos.Concat(new double[] { 10 })) if (k * p <= bruto) mejor = k * p;
            return Math.Max(1, mejor);
        }

        /// <summary>Divisiones de la barra de escala gráfica: longitud total redonda (m) que ocupe ~60–80 mm de papel.</summary>
        public static (double totalM, int divisiones) BarraEscala(int escala, double mmDeseados = 70)
        {
            double m = mmDeseados * escala / 1000.0;
            double p = Math.Pow(10, Math.Floor(Math.Log10(m)));
            double total = new[] { 1, 2, 2.5, 5, 10 }.Select(k => k * p).Where(v => v <= m).DefaultIfEmpty(p).Max();
            int div = Math.Abs(total / p - 2.5) < 1e-9 || Math.Abs(total / p - 5) < 1e-9 ? 5 : 4;
            return (total, div);
        }
    }
}

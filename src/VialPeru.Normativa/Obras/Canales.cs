// =====================================================================================
//  CANALES Y REVESTIMIENTOS
//  Secciones: rectangular, trapezoidal, triangular y circular (alcantarilla/tubo).
//  Hidráulica: Manning, tirante normal y crítico (bisección), Froude, energía específica,
//  borde libre recomendado (USBR), sección de máxima eficiencia, chequeo de velocidades.
//  Dibujo: revestimiento con espesor, losa de fondo, uñas de coronación, solado, agua,
//  excavación con talud de corte y sobreancho de trabajo.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace VialPeru.Normativa.Obras
{
    public enum FormaCanal { Rectangular, Trapezoidal, Triangular, Circular }
    public enum Revestimiento { ConcretoSimple, ConcretoArmado, Mamposteria, Geomembrana, SinRevestir }
    public enum ModoTirante { Dato, NormalPorCaudal }

    public sealed class ParametrosCanal : ParametrosObra
    {
        public override string TipoObra => "CANAL";

        [Category("1. Sección"), DisplayName("Forma"), Description("Rectangular, trapezoidal, triangular o circular.")]
        public FormaCanal Forma { get; set; } = FormaCanal.Trapezoidal;
        [Category("1. Sección"), DisplayName("Base / plantilla b (m)")] public double Base { get; set; } = 0.80;
        [Category("1. Sección"), DisplayName("Talud z (H:V)"), Description("Talud de las paredes: horizontal por 1 vertical (trapezoidal y triangular).")]
        public double Talud { get; set; } = 1.0;
        [Category("1. Sección"), DisplayName("Diámetro interior D (m)"), Description("Solo para sección circular.")]
        public double Diametro { get; set; } = 1.00;
        [Category("1. Sección"), DisplayName("Tirante: modo"), Description("Dato: se usa el tirante escrito. NormalPorCaudal: se calcula el tirante normal para el caudal.")]
        public ModoTirante Modo { get; set; } = ModoTirante.NormalPorCaudal;
        [Category("1. Sección"), DisplayName("Tirante y (m)")] public double Tirante { get; set; } = 0.60;
        [Category("1. Sección"), DisplayName("Borde libre automático"), Description("USBR: BL = √(C·y), C según el caudal; mínimo 0.20 m.")]
        public bool BordeLibreAuto { get; set; } = true;
        [Category("1. Sección"), DisplayName("Borde libre BL (m)")] public double BordeLibre { get; set; } = 0.30;

        [Category("2. Hidráulica"), DisplayName("Caudal Q (m³/s)")] public double Caudal { get; set; } = 1.20;
        [Category("2. Hidráulica"), DisplayName("Pendiente S (m/m)")] public double Pendiente { get; set; } = 0.0015;
        [Category("2. Hidráulica"), DisplayName("Rugosidad n (Manning)"), Description("0 = según el revestimiento (concreto 0.014, mampostería 0.025, geomembrana 0.011, tierra 0.025).")]
        public double Manning { get; set; } = 0;

        [Category("3. Revestimiento"), DisplayName("Material")] public Revestimiento Material { get; set; } = Revestimiento.ConcretoSimple;
        [Category("3. Revestimiento"), DisplayName("Espesor paredes e (m)")] public double Espesor { get; set; } = 0.10;
        [Category("3. Revestimiento"), DisplayName("Espesor losa de fondo (m)")] public double EspesorFondo { get; set; } = 0.12;
        [Category("3. Revestimiento"), DisplayName("Uña de coronación: ancho (m)"), Description("Ancho horizontal de la uña en el borde superior (0 = sin uña).")]
        public double AnchoUna { get; set; } = 0.20;
        [Category("3. Revestimiento"), DisplayName("Uña de coronación: alto (m)")] public double AltoUna { get; set; } = 0.15;
        [Category("3. Revestimiento"), DisplayName("Solado e (m)"), Description("0 = sin solado.")] public double Solado { get; set; } = 0.05;
        [Category("3. Revestimiento"), DisplayName("Juntas cada (m)"), Description("Separación de juntas de contracción (para metrados).")]
        public double Juntas { get; set; } = 3.0;

        [Category("4. Excavación"), DisplayName("Dibujar excavación")] public bool Excavacion { get; set; } = true;
        [Category("4. Excavación"), DisplayName("Sobreancho de trabajo (m)")] public double Sobreancho { get; set; } = 0.30;
        [Category("4. Excavación"), DisplayName("Talud de corte (H:V)")] public double TaludCorte { get; set; } = 0.5;
        [Category("4. Excavación"), DisplayName("Altura de terreno sobre la corona (m)")] public double TerrenoSobreCorona { get; set; } = 0.20;

        // --------------------------------------------------------------- hidráulica
        public double N => Manning > 0 ? Manning : Material == Revestimiento.Mamposteria ? 0.025 : Material == Revestimiento.Geomembrana ? 0.011 : Material == Revestimiento.SinRevestir ? 0.025 : 0.014;

        public double ZParedes => Forma == FormaCanal.Rectangular ? 0 : Talud;
        public double BaseEf => Forma == FormaCanal.Triangular ? 0 : Base;

        /// <summary>Área, perímetro mojado y espejo para un tirante.</summary>
        public (double A, double P, double T) Geom(double y)
        {
            if (Forma == FormaCanal.Circular)
            {
                double r = Diametro / 2; y = Math.Max(0, Math.Min(y, Diametro));
                double th = 2 * Math.Acos(1 - y / r);                     // ángulo central mojado
                double A = r * r / 2 * (th - Math.Sin(th));
                double P = r * th;
                double T = 2 * Math.Sqrt(Math.Max(0, y * (Diametro - y)));
                return (A, P, Math.Max(T, 1e-6));
            }
            double z = ZParedes, b = BaseEf;
            return ((b + z * y) * y, b + 2 * y * Math.Sqrt(1 + z * z), b + 2 * z * y);
        }

        public double QManning(double y)
        {
            var (A, P, _) = Geom(y);
            if (A <= 0 || P <= 0) return 0;
            return A * Math.Pow(A / P, 2.0 / 3) * Math.Sqrt(Math.Max(Pendiente, 1e-9)) / N;
        }

        static double Biseccion(Func<double, double> f, double a, double b)
        {
            double fa = f(a);
            for (int i = 0; i < 200; i++)
            {
                double m = (a + b) / 2, fm = f(m);
                if (Math.Abs(fm) < 1e-10 || b - a < 1e-9) return m;
                if (Math.Sign(fm) == Math.Sign(fa)) { a = m; fa = fm; } else b = m;
            }
            return (a + b) / 2;
        }

        double YMax => Forma == FormaCanal.Circular ? Diametro * 0.938 : 20;   // circular: caudal máximo cerca de 0.938 D

        public double TiranteNormal(double q) => q <= 0 ? 0 : QManning(YMax) < q ? double.NaN : Biseccion(y => QManning(y) - q, 1e-6, YMax);

        public double TiranteCritico(double q)
        {
            if (q <= 0) return 0;
            double F(double y) { var (A, _, T) = Geom(y); return q * q * T / (9.81 * A * A * A) - 1; }
            double top = Forma == FormaCanal.Circular ? Diametro * 0.999 : 20;
            return F(top) > 0 ? double.NaN : Biseccion(F, 1e-6, top);
        }

        public static double BordeLibreUsbr(double q, double y)
        {
            // C (pies) de 1.5 (Q≤0.6 m³/s) a 2.5 (Q≥85 m³/s); BL = √(C·y) con y en pies
            double c = q <= 0.6 ? 1.5 : q >= 85 ? 2.5 : 1.5 + (q - 0.6) / (85 - 0.6) * 1.0;
            double blPies = Math.Sqrt(c * y / 0.3048);
            return Math.Max(0.20, Math.Round(blPies * 0.3048 / 0.05, MidpointRounding.AwayFromZero) * 0.05);
        }

        /// <summary>Base de máxima eficiencia hidráulica para el tirante dado.</summary>
        public double BaseOptima(double y) => Forma == FormaCanal.Rectangular ? 2 * y : 2 * y * (Math.Sqrt(1 + Talud * Talud) - Talud);

        public double TiranteDiseno => Modo == ModoTirante.NormalPorCaudal ? TiranteNormal(Caudal) : Tirante;

        // --------------------------------------------------------------- dibujo
        protected override DibujoObra Construir()
        {
            var d = new DibujoObra { Tipo = TipoObra };
            double y = TiranteDiseno;
            bool sinSolucion = double.IsNaN(y);
            if (sinSolucion) y = Forma == FormaCanal.Circular ? Diametro * 0.8 : Math.Max(Tirante, 0.1);
            double bl = BordeLibreAuto ? BordeLibreUsbr(Caudal, y) : BordeLibre;
            var (A, P, T) = Geom(y);
            double V = A > 0 ? Caudal / A : 0, R = P > 0 ? A / P : 0;
            double Fr = A > 0 ? V / Math.Sqrt(9.81 * A / T) : 0;
            double yc = TiranteCritico(Caudal);
            double E = y + V * V / 19.62;
            string mat = Material.ToString();
            d.Titulo = $"DETALLE TÍPICO · CANAL {Forma.ToString().ToUpper()} REVESTIDO ({mat})";

            if (Forma == FormaCanal.Circular) DibujarCircular(d, y);
            else DibujarAbierto(d, y, bl);

            // ------------------------- cálculo
            d.Calculo.Add($"Sección {Forma}: b = {Fmt.N(BaseEf)} m, z = {Fmt.N(ZParedes)}, D = {(Forma == FormaCanal.Circular ? Fmt.N(Diametro) : "–")}");
            d.Calculo.Add($"Q = {Fmt.N(Caudal, 3)} m³/s · S = {Fmt.N(Pendiente, 4)} · n = {Fmt.N(N, 3)}");
            d.Calculo.Add(sinSolucion ? "✖ La sección no conduce el caudal con esa pendiente: aumente b, D o S." : $"Tirante normal yn = {Fmt.N(y, 3)} m · tirante crítico yc = {(double.IsNaN(yc) ? "–" : Fmt.N(yc, 3))} m");
            d.Calculo.Add($"A = {Fmt.N(A, 3)} m² · P = {Fmt.N(P, 3)} m · R = {Fmt.N(R, 3)} m · T = {Fmt.N(T, 3)} m");
            d.Calculo.Add($"V = {Fmt.N(V, 2)} m/s · Fr = {Fmt.N(Fr, 2)} ({(Fr < 0.95 ? "subcrítico" : Fr > 1.05 ? "supercrítico" : "crítico – evitar")}) · E = {Fmt.N(E, 3)} m");
            if (Forma != FormaCanal.Circular)
            {
                d.Calculo.Add($"Borde libre BL = {Fmt.N(bl)} m · altura total H = {Fmt.N(y + bl)} m");
                d.Calculo.Add($"Base de máxima eficiencia para este tirante: b = {Fmt.N(BaseOptima(y))} m");
            }
            double vmax = Material == Revestimiento.ConcretoArmado ? 6.0 : Material == Revestimiento.ConcretoSimple ? 4.5 : Material == Revestimiento.Mamposteria ? 3.0 : Material == Revestimiento.Geomembrana ? 2.5 : 0.8;
            d.Verificaciones.Add(new Verificacion("Vmín", V, 0.6, V >= 0.6, $"Velocidad {Fmt.N(V)} m/s ≥ 0.60 m/s (evita sedimentación)", true));
            d.Verificaciones.Add(new Verificacion("Vmáx", V, vmax, V <= vmax, $"Velocidad {Fmt.N(V)} m/s ≤ {Fmt.N(vmax, 1)} m/s (erosión del {mat})"));
            d.Verificaciones.Add(new Verificacion("Fr", Fr, 1, Fr < 0.8 || Fr > 1.2, $"Froude {Fmt.N(Fr)} alejado de 1 (flujo estable)", true));
            if (Forma == FormaCanal.Circular)
                d.Verificaciones.Add(new Verificacion("y/D", y / Diametro, 0.75, y / Diametro <= 0.75, $"Llenado y/D = {Fmt.N(y / Diametro)} ≤ 0.75"));
            return d;
        }

        void DibujarAbierto(DibujoObra d, double y, double bl)
        {
            double z = ZParedes, b = BaseEf, H = y + bl, e = Espesor, ef = EspesorFondo;
            double T = b + 2 * z * H;
            // superficie interior (contacto con el agua), de la corona izquierda a la derecha
            var interior = new List<P2> { new P2(-T / 2, H), new P2(-b / 2, 0), new P2(b / 2, 0), new P2(T / 2, H) };
            if (Forma == FormaCanal.Triangular) interior = new List<P2> { new P2(-T / 2, H), new P2(0, 0), new P2(T / 2, H) };

            if (Material != Revestimiento.SinRevestir)
            {
                // exterior: desfase hacia afuera (a la derecha del recorrido corona izq → corona der = hacia abajo)
                var ext = Geo2.Desfase(interior, -e);
                // losa de fondo con su propio espesor: bajar los puntos del fondo
                for (int i = 1; i < ext.Count - 1; i++) ext[i] = new P2(ext[i].X, Math.Min(ext[i].Y, -ef));
                // extremos al nivel de la corona
                ext[0] = Geo2.EnY(ext[0], ext[1], H);
                ext[ext.Count - 1] = Geo2.EnY(ext[ext.Count - 2], ext[ext.Count - 1], H);
                var rev = new List<P2>(interior);
                // uña derecha
                var der = new List<P2>();
                if (AnchoUna > 0)
                {
                    der.Add(new P2(T / 2 + AnchoUna + (ext[ext.Count - 1].X - T / 2), H));
                    der.Add(new P2(der[0].X, H - AltoUna));
                    der.Add(Geo2.EnY(ext[ext.Count - 2], ext[ext.Count - 1], H - AltoUna));
                }
                else der.Add(ext[ext.Count - 1]);
                rev.AddRange(der);
                for (int i = ext.Count - 2; i >= 1; i--) rev.Add(ext[i]);
                // uña izquierda
                if (AnchoUna > 0)
                {
                    rev.Add(Geo2.EnY(ext[1], ext[0], H - AltoUna));
                    rev.Add(new P2(ext[0].X - AnchoUna, H - AltoUna));
                    rev.Add(new P2(ext[0].X - AnchoUna, H));
                }
                else rev.Add(ext[0]);
                var matRev = Material == Revestimiento.ConcretoArmado ? Obras.Material.ConcretoArmado : Material == Revestimiento.Mamposteria ? Obras.Material.Mamposteria
                           : Material == Revestimiento.Geomembrana ? Obras.Material.Geomembrana : Obras.Material.ConcretoSimple;
                if (Material == Revestimiento.Geomembrana)
                    d.Agregar(new Elemento("Geomembrana", matRev, interior, false, Materiales.De(matRev).Descripcion) { EsContorno = true });
                else
                    d.Agregar(new Elemento("Revestimiento", matRev, Geo2.Limpiar(rev), true, $"{Materiales.De(matRev).Descripcion}, e = {Fmt.N(e)} m") { EsContorno = true });

                if (Solado > 0 && Material != Revestimiento.Geomembrana)
                {
                    double xs = b / 2 + e + 0.05;
                    if (Forma == FormaCanal.Triangular) xs = e + 0.10;
                    d.Agregar(new Elemento("Solado", Obras.Material.Solado, Geo2.Rectangulo(-xs, -ef - Solado, 2 * xs, Solado), true, $"Solado e = {Fmt.N(Solado)} m"));
                }
                var pAgua = Geo2.Limpiar(new List<P2> { Geo2.EnY(interior[0], interior[1], y) }.Concat(interior.Skip(1).Take(interior.Count - 2)).Concat(new[] { Geo2.EnY(interior[interior.Count - 2], interior[interior.Count - 1], y) }).ToList());
                d.Agregar(new Elemento("Agua", Obras.Material.Agua, pAgua, true, "Lámina de agua"));

                // metrados por metro lineal
                double areaRev = Math.Abs(Geo2.AreaFirmada(rev));
                if (Material == Revestimiento.Geomembrana) d.Metrados.Add(new FilaMetrado("Geomembrana HDPE", Geo2.Longitud(interior, false) * 1.10, "m²", "+10% anclaje y traslapes"));
                else d.Metrados.Add(new FilaMetrado($"Revestimiento {Material}", areaRev, "m³"));
                if (Material == Revestimiento.ConcretoArmado) d.Metrados.Add(new FilaMetrado("Acero de refuerzo (estimado 80 kg/m³)", areaRev * 80, "kg"));
                d.Metrados.Add(new FilaMetrado("Encofrado (caras expuestas)", Material == Revestimiento.ConcretoArmado || Material == Revestimiento.ConcretoSimple ? 2 * H * Math.Sqrt(1 + z * z) : 0, "m²"));
                if (Solado > 0 && Material != Revestimiento.Geomembrana) d.Metrados.Add(new FilaMetrado("Solado", (b + 2 * e + 0.10) * Solado, "m³"));
                if (Juntas > 0) d.Metrados.Add(new FilaMetrado("Junta de contracción (sello asfáltico)", Geo2.Longitud(interior, false) / Juntas, "m"));
            }
            else
            {
                d.Agregar(new Elemento("Canal en tierra", Obras.Material.Excavacion, interior, false, "Canal sin revestir") { EsContorno = true });
                d.Agregar(new Elemento("Agua", Obras.Material.Agua, new List<P2> { Geo2.EnY(interior[0], interior[1], y) }.Concat(interior.Skip(1).Take(interior.Count - 2)).Concat(new[] { Geo2.EnY(interior[interior.Count - 2], interior[interior.Count - 1], y) }).ToList(), true, "Lámina de agua"));
            }

            // excavación
            double xMaxRev = d.Elementos.SelectMany(el => el.Puntos).Max(p => Math.Abs(p.X));
            double yFondo = d.Elementos.SelectMany(el => el.Puntos).Min(p => p.Y);
            if (Excavacion)
            {
                double hT = H + TerrenoSobreCorona;
                double x0 = (Forma == FormaCanal.Triangular ? e : b / 2 + e) + Sobreancho;
                var exc = new List<P2> { new P2(-x0 - TaludCorte * (hT - yFondo) - 1.0, hT), new P2(-x0 - TaludCorte * (hT - yFondo), hT), new P2(-x0, yFondo), new P2(x0, yFondo), new P2(x0 + TaludCorte * (hT - yFondo), hT), new P2(x0 + TaludCorte * (hT - yFondo) + 1.0, hT) };
                d.Agregar(new Elemento("Excavación", Obras.Material.Excavacion, exc, false, $"Excavación, talud {Fmt.N(TaludCorte)}:1") { Discontinua = true });
                double areaExc = Math.Abs(Geo2.AreaFirmada(exc.Skip(1).Take(4).ToList()));
                d.Metrados.Insert(0, new FilaMetrado("Excavación de caja de canal", areaExc, "m³"));
                d.Metrados.Insert(1, new FilaMetrado("Relleno compactado lateral (estimado)", Math.Max(0, areaExc - Math.Abs(Geo2.AreaFirmada(interior.Concat(new[] { interior[0] }).ToList())) - d.Elementos.Where(el => el.Material != Obras.Material.Agua && el.Cerrado).Sum(el => el.Area)), "m³"));
            }

            // cotas y etiquetas
            if (Acotar)
            {
                if (b > 0) d.Cotas.Add(new Cota(new P2(-b / 2, 0), new P2(b / 2, 0), -(EspesorFondo + Solado + 0.35), $"b = {Fmt.N(b)}"));
                d.Cotas.Add(new Cota(new P2(-T / 2, H), new P2(T / 2, H), 0.35, $"T = {Fmt.N(T)}"));
                d.Cotas.Add(new Cota(new P2(xMaxRev + 0.4, 0), new P2(xMaxRev + 0.4, y), 0.0, $"y = {Fmt.N(y)}"));
                d.Cotas.Add(new Cota(new P2(xMaxRev + 0.4, y), new P2(xMaxRev + 0.4, H), 0.0, $"BL = {Fmt.N(bl)}"));
                d.Cotas.Add(new Cota(new P2(xMaxRev + 0.9, 0), new P2(xMaxRev + 0.9, H), 0.0, $"H = {Fmt.N(H)}"));
            }
            d.Niveles.Add(new Nivel(new P2(0, 0), "Fondo " + C(0)));
            d.Niveles.Add(new Nivel(new P2(-b / 2 - z * y * 0.5, y), "N.A. " + C(y), true));
            d.Niveles.Add(new Nivel(new P2(T / 2 + 0.3, H), "Corona " + C(H)));
            if (Etiquetar)
            {
                var rev = d.Elementos.FirstOrDefault(el => el.EsContorno);
                if (rev != null) d.Etiquetas.Add(new Etiqueta(new P2(-T / 2 + z * H * 0.4 - e, H * 0.6), new P2(-T / 2 - 1.6, H + 0.6), rev.Descripcion));
                if (Solado > 0) d.Etiquetas.Add(new Etiqueta(new P2(b / 4, -EspesorFondo - Solado / 2), new P2(b / 2 + 1.2, -EspesorFondo - 0.6), $"Solado e = {Fmt.N(Solado)} m"));
                d.Etiquetas.Add(new Etiqueta(new P2(0, y / 2), new P2(-b / 2 - 1.4, -0.8), $"Q = {Fmt.N(Caudal, 3)} m³/s, S = {Fmt.N(Pendiente, 4)}, n = {Fmt.N(N, 3)}"));
                if (Juntas > 0) d.Etiquetas.Add(new Etiqueta(new P2(b / 4, 0), new P2(b / 2 + 1.2, -1.1), $"Juntas de contracción @ {Fmt.N(Juntas, 1)} m con sello asfáltico"));
            }
        }

        void DibujarCircular(DibujoObra d, double y)
        {
            double r = Diametro / 2, e = Espesor;
            var c = new P2(0, r);
            var inner = Geo2.Circulo(c, r, 64);
            var outer = Geo2.Circulo(c, r + e, 64);
            // anillo como un polígono: exterior + puente + interior invertido
            var anillo = new List<P2>(outer) { outer[0], inner[0] };
            for (int i = inner.Count - 1; i >= 0; i--) anillo.Add(inner[i]);
            anillo.Add(inner[0]);
            var mat = Material == Revestimiento.ConcretoArmado ? Obras.Material.ConcretoArmado : Obras.Material.ConcretoSimple;
            d.Agregar(new Elemento("Tubo / alcantarilla", mat, anillo, true, $"Tubo de concreto Ø{Fmt.N(Diametro)} m, e = {Fmt.N(e)} m") { EsContorno = true });
            // agua: segmento circular hasta y
            double th = Math.Acos(1 - y / r);
            var agua = new List<P2>();
            for (int i = 0; i <= 40; i++) { double a = -Math.PI / 2 - th + 2 * th * i / 40; agua.Add(new P2(r * Math.Cos(a), r + r * Math.Sin(a))); }
            d.Agregar(new Elemento("Agua", Obras.Material.Agua, agua, true, "Lámina de agua"));
            if (Solado > 0)
                d.Agregar(new Elemento("Cama de apoyo", Obras.Material.Arena, new List<P2> { new P2(-r - e - 0.15, -e - 0.10), new P2(r + e + 0.15, -e - 0.10), new P2(r + e + 0.15, r * 0.6), new P2(r * 0.95, r * 0.6), new P2(0, -e), new P2(-r * 0.95, r * 0.6), new P2(-r - e - 0.15, r * 0.6) }, true, "Cama de apoyo de arena compactada e = 0.10 m"));
            if (Acotar) d.Cotas.Add(new Cota(new P2(-r, r), new P2(r, r), r + e + 0.4, $"Ø = {Fmt.N(Diametro)}"));
            d.Niveles.Add(new Nivel(new P2(0, 0), "Fondo " + C(0)));
            d.Niveles.Add(new Nivel(new P2(r + e + 0.3, y), "N.A. " + C(y), true));
            if (Etiquetar) d.Etiquetas.Add(new Etiqueta(new P2(r * 0.7 + e, r * 1.7), new P2(r + 1.4, Diametro + 0.6), d.Elementos[0].Descripcion));
            d.Metrados.Add(new FilaMetrado("Concreto del tubo", Math.PI * ((r + e) * (r + e) - r * r), "m³"));
            d.Metrados.Add(new FilaMetrado("Excavación (zanja b = D + 0.60)", (Diametro + 2 * e + 0.6) * (Diametro + 2 * e + 0.6 + 0.10), "m³"));
        }
    }
}

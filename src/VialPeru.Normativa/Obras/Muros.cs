// =====================================================================================
//  MUROS DE CONTENCIÓN · ciclópeos (gravedad, semigravedad) y armados (voladizo T, L, contrafuertes)
//  Elementos: zapata (punta, talón), pantalla (corona, base, talud frontal), diente (llave),
//  solado, relleno, filtro de grava + geotextil en el trasdós, lloraderos, acero de refuerzo.
//  Estabilidad (Rankine + sismo Seed–Whitman): volteo, deslizamiento, excentricidad, presiones.
//  Diseño simplificado del acero (pantalla, talón y punta) por flexión con Asmín = 0.0018·b·h.
//  Origen (0,0): esquina inferior de la punta (cara expuesta), cota de cimentación.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace VialPeru.Normativa.Obras
{
    public enum TipoMuro { GravedadCiclopeo, SemigravedadCiclopeo, VoladizoT, VoladizoL, Contrafuertes }
    public enum PosicionDiente { BajoPantalla, Talon, Punta }

    public sealed class ListaBarras : StringConverter
    {
        public static readonly (string nombre, double d, double area)[] Barras =
        {
            ("3/8\"", 9.53, 71), ("1/2\"", 12.7, 129), ("5/8\"", 15.88, 199), ("3/4\"", 19.05, 284), ("1\"", 25.4, 510)
        };
        public override bool GetStandardValuesSupported(ITypeDescriptorContext c) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext c) => true;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext c) => new StandardValuesCollection(Barras.Select(b => b.nombre).ToList());
        public static (string nombre, double d, double area) De(string n) => Barras.FirstOrDefault(b => b.nombre == n).nombre == null ? Barras[2] : Barras.First(b => b.nombre == n);
    }

    public sealed class ParametrosMuro : ParametrosObra
    {
        public override string TipoObra => "MURO";

        [Category("1. Tipo y alturas"), DisplayName("Tipo de muro")] public TipoMuro Tipo { get; set; } = TipoMuro.VoladizoT;
        [Category("1. Tipo y alturas"), DisplayName("Altura total H (m)"), Description("Desde la base de la zapata hasta la corona.")]
        public double Altura { get; set; } = 4.00;
        [Category("1. Tipo y alturas"), DisplayName("Altura del relleno (m)"), Description("Sobre la base de la zapata, en el trasdós (0 = igual a H).")]
        public double AlturaRelleno { get; set; } = 0;
        [Category("1. Tipo y alturas"), DisplayName("Desplante Df (m)"), Description("Profundidad del terreno delante del muro, sobre la base de la zapata.")]
        public double Desplante { get; set; } = 1.00;

        [Category("2. Pantalla"), DisplayName("Corona t1 (m)")] public double Corona { get; set; } = 0.25;
        [Category("2. Pantalla"), DisplayName("Base de pantalla t2 (m)")] public double BasePantalla { get; set; } = 0.40;
        [Category("2. Pantalla"), DisplayName("Talud frontal (H:V)"), Description("Inclinación de la cara expuesta (0 = vertical).")]
        public double TaludFrontal { get; set; } = 0.0;

        [Category("3. Zapata"), DisplayName("Ancho de zapata B (m)")] public double AnchoZapata { get; set; } = 2.60;
        [Category("3. Zapata"), DisplayName("Altura de zapata hz (m)")] public double AlturaZapata { get; set; } = 0.45;
        [Category("3. Zapata"), DisplayName("Punta b1 (m)"), Description("Voladizo delantero; el talón es B − b1 − t2.")]
        public double Punta { get; set; } = 0.80;
        [Category("3. Zapata"), DisplayName("Solado e (m)")] public double Solado { get; set; } = 0.10;
        [Category("3. Zapata"), DisplayName("Diente (llave)")] public bool ConDiente { get; set; } = false;
        [Category("3. Zapata"), DisplayName("Diente: ancho (m)")] public double AnchoDiente { get; set; } = 0.40;
        [Category("3. Zapata"), DisplayName("Diente: profundidad (m)")] public double ProfundidadDiente { get; set; } = 0.40;
        [Category("3. Zapata"), DisplayName("Diente: posición")] public PosicionDiente PosDiente { get; set; } = PosicionDiente.BajoPantalla;
        [Category("3. Zapata"), DisplayName("Contrafuertes: separación (m)")] public double SepContrafuerte { get; set; } = 3.00;
        [Category("3. Zapata"), DisplayName("Contrafuertes: espesor (m)")] public double EspContrafuerte { get; set; } = 0.30;

        [Category("4. Suelo y cargas"), DisplayName("γ relleno (kN/m³)")] public double GammaSuelo { get; set; } = 18.0;
        [Category("4. Suelo y cargas"), DisplayName("φ relleno (°)")] public double Phi { get; set; } = 30;
        [Category("4. Suelo y cargas"), DisplayName("Fricción base μ")] public double Mu { get; set; } = 0.50;
        [Category("4. Suelo y cargas"), DisplayName("Sobrecarga q (kPa)")] public double Sobrecarga { get; set; } = 10;
        [Category("4. Suelo y cargas"), DisplayName("Coeficiente sísmico kh"), Description("0 = sin sismo. Seed–Whitman: ΔE = 3/8·kh·γ·H² a 0.6H.")]
        public double Kh { get; set; } = 0.0;
        [Category("4. Suelo y cargas"), DisplayName("Capacidad admisible (kPa)")] public double QAdm { get; set; } = 200;
        [Category("4. Suelo y cargas"), DisplayName("Empuje pasivo delante"), Description("Considerar el pasivo del desplante (por defecto no, conservador).")]
        public bool Pasivo { get; set; } = false;
        [Category("4. Suelo y cargas"), DisplayName("FS volteo mínimo")] public double FsVolteo { get; set; } = 2.0;
        [Category("4. Suelo y cargas"), DisplayName("FS deslizamiento mínimo")] public double FsDesliz { get; set; } = 1.5;

        [Category("5. Concreto y acero"), DisplayName("γ concreto (kN/m³)"), Description("23 ciclópeo, 24 armado.")]
        public double GammaConcreto { get; set; } = 24;
        [Category("5. Concreto y acero"), DisplayName("f'c (kg/cm²)")] public double Fc { get; set; } = 210;
        [Category("5. Concreto y acero"), DisplayName("fy (kg/cm²)")] public double Fy { get; set; } = 4200;
        [Category("5. Concreto y acero"), DisplayName("Recubrimiento pantalla (m)")] public double RecPantalla { get; set; } = 0.05;
        [Category("5. Concreto y acero"), DisplayName("Recubrimiento zapata (m)")] public double RecZapata { get; set; } = 0.075;
        [Category("5. Concreto y acero"), DisplayName("Barra vertical pantalla"), TypeConverter(typeof(ListaBarras))] public string BarraPantalla { get; set; } = "5/8\"";
        [Category("5. Concreto y acero"), DisplayName("Barra horizontal"), TypeConverter(typeof(ListaBarras))] public string BarraHorizontal { get; set; } = "3/8\"";
        [Category("5. Concreto y acero"), DisplayName("Barra zapata"), TypeConverter(typeof(ListaBarras))] public string BarraZapata { get; set; } = "5/8\"";
        [Category("5. Concreto y acero"), DisplayName("Dibujar acero")] public bool DibujarAcero { get; set; } = true;

        [Category("6. Drenaje"), DisplayName("Filtro de grava en trasdós (m)")] public double Filtro { get; set; } = 0.30;
        [Category("6. Drenaje"), DisplayName("Geotextil en el filtro")] public bool ConGeotextil { get; set; } = true;
        [Category("6. Drenaje"), DisplayName("Tipo de geotextil"), TypeConverter(typeof(ListaGeotextiles))] public string Geotextil { get; set; } = "NT 2000";
        [Category("6. Drenaje"), DisplayName("Lloraderos: espaciamiento (m)"), Description("0 = sin lloraderos.")]
        public double Lloraderos { get; set; } = 1.50;
        [Category("6. Drenaje"), DisplayName("Ancho de relleno dibujado (m)")] public double AnchoRelleno { get; set; } = 2.0;

        public bool EsArmado => Tipo == TipoMuro.VoladizoT || Tipo == TipoMuro.VoladizoL || Tipo == TipoMuro.Contrafuertes;
        public double Talon => Math.Max(0, AnchoZapata - Punta - BasePantalla);
        public double Hr => AlturaRelleno > 0 ? Math.Min(AlturaRelleno, Altura) : Altura;

        /// <summary>Modelos de inicio: predimensiona según el tipo y la altura H.</summary>
        public void Predimensionar()
        {
            double H = Math.Max(1.0, Altura);
            double R(double v, double paso = 0.05) => Math.Ceiling(v / paso - 1e-9) * paso;
            switch (Tipo)
            {
                case TipoMuro.GravedadCiclopeo:
                    Corona = Math.Max(0.30, R(H / 12)); TaludFrontal = 0.0; AlturaZapata = R(Math.Max(0.50, H / 8));
                    AnchoZapata = R(0.60 * H); Punta = R(Math.Max(0.20, AlturaZapata / 2)); BasePantalla = R(AnchoZapata - 2 * Punta);
                    GammaConcreto = 23; DibujarAcero = false; break;
                case TipoMuro.SemigravedadCiclopeo:
                    Corona = Math.Max(0.30, R(H / 12)); TaludFrontal = 0.10; AlturaZapata = R(Math.Max(0.50, H / 8));
                    AnchoZapata = R(0.50 * H); Punta = R(Math.Max(0.30, H / 10)); BasePantalla = R(Math.Max(Corona + 0.2, 0.35 * H));
                    GammaConcreto = 23; DibujarAcero = false; break;
                case TipoMuro.VoladizoT:
                    Corona = 0.25; TaludFrontal = 0; BasePantalla = R(Math.Max(0.30, H / 10)); AlturaZapata = R(Math.Max(0.40, H / 10));
                    AnchoZapata = R(Math.Max(1.5, 0.60 * H)); Punta = R(AnchoZapata / 3); GammaConcreto = 24; DibujarAcero = true; break;
                case TipoMuro.VoladizoL:
                    Corona = 0.25; TaludFrontal = 0; BasePantalla = R(Math.Max(0.30, H / 10)); AlturaZapata = R(Math.Max(0.40, H / 10));
                    AnchoZapata = R(Math.Max(1.5, 0.60 * H)); Punta = 0; GammaConcreto = 24; DibujarAcero = true; break;
                case TipoMuro.Contrafuertes:
                    Corona = 0.25; TaludFrontal = 0; BasePantalla = 0.25; AlturaZapata = R(Math.Max(0.45, H / 12));
                    AnchoZapata = R(0.55 * H); Punta = R(AnchoZapata / 4); SepContrafuerte = R(Math.Max(2.5, H / 2.5), 0.25); GammaConcreto = 24; DibujarAcero = true; break;
            }
            if (BasePantalla < Corona) BasePantalla = Corona;
            if (Punta + BasePantalla > AnchoZapata) AnchoZapata = R(Punta + BasePantalla + 0.3);
            AmpliarHastaCumplir();
        }

        /// <summary>
        /// Amplía la zapata de 0.10 en 0.10 m (manteniendo la proporción de la punta) y, si el deslizamiento
        /// sigue sin cumplir, agrega diente, hasta que todas las verificaciones cumplan. Devuelve true si cumple.
        /// </summary>
        public bool AmpliarHastaCumplir(int maxPasos = 80)
        {
            double proporcionPunta = AnchoZapata > 0 ? Punta / AnchoZapata : 0;
            for (int i = 0; i <= maxPasos; i++)
            {
                var v = Generar().Verificaciones;
                if (v.All(x => x.Estado != Estado.Falla)) return true;
                bool soloDeslizamiento = v.Where(x => x.Estado == Estado.Falla).All(x => x.Nombre == "FSd");
                if (soloDeslizamiento && !ConDiente && Tipo != TipoMuro.GravedadCiclopeo) { ConDiente = true; continue; }
                AnchoZapata = Math.Round(AnchoZapata + 0.10, 2);
                if (Tipo != TipoMuro.VoladizoL) Punta = Math.Round(Math.Max(Punta, AnchoZapata * proporcionPunta), 2);
            }
            return false;
        }

        protected override DibujoObra Construir()
        {
            var d = new DibujoObra { Tipo = TipoObra };
            double H = Altura, hz = AlturaZapata, hp = H - hz, B = AnchoZapata, b1 = Punta, t1 = Corona, t2 = Math.Max(BasePantalla, Corona), m1 = TaludFrontal;
            string nombreTipo = Tipo switch
            {
                TipoMuro.GravedadCiclopeo => "DE GRAVEDAD DE CONCRETO CICLÓPEO", TipoMuro.SemigravedadCiclopeo => "DE SEMIGRAVEDAD DE CONCRETO CICLÓPEO",
                TipoMuro.VoladizoT => "EN VOLADIZO DE CONCRETO ARMADO (T INVERTIDA)", TipoMuro.VoladizoL => "EN VOLADIZO DE CONCRETO ARMADO (L)", _ => "CON CONTRAFUERTES DE CONCRETO ARMADO"
            };
            d.Titulo = "DETALLE TÍPICO · MURO DE CONTENCIÓN " + nombreTipo;
            if (hp <= 0 || B <= 0) { d.Calculo.Add("✖ Revise H, hz y B."); return d; }
            var matC = EsArmado ? Material.ConcretoArmado : Material.ConcretoCiclopeo;

            // geometría
            double xf0 = b1, xf1 = b1 + m1 * hp, xb1 = xf1 + t1, xb0 = b1 + t2;   // pantalla: frente abajo/arriba, trasdós arriba/abajo
            var zapata = Geo2.Rectangulo(0, 0, B, hz);
            var pantalla = new List<P2> { new P2(xf0, hz), new P2(xb0, hz), new P2(xb1, H), new P2(xf1, H) };
            d.Agregar(new Elemento("Zapata", matC, zapata, true, $"Zapata {Materiales.De(matC).Descripcion}") { EsContorno = true });
            d.Agregar(new Elemento("Pantalla", matC, pantalla, true, EsArmado ? $"Pantalla de concreto armado f'c={Fc:0} kg/cm²" : "Cuerpo del muro de concreto ciclópeo") { EsContorno = true });
            List<P2> diente = null;
            if (ConDiente)
            {
                double xd = PosDiente == PosicionDiente.Punta ? 0 : PosDiente == PosicionDiente.Talon ? B - AnchoDiente : b1 + (t2 - AnchoDiente) / 2;
                diente = Geo2.Rectangulo(xd, -ProfundidadDiente, AnchoDiente, ProfundidadDiente);
                d.Agregar(new Elemento("Diente", matC, diente, true, $"Diente (llave) {Fmt.N(AnchoDiente)} × {Fmt.N(ProfundidadDiente)} m") { EsContorno = true });
            }
            if (Solado > 0) d.Agregar(new Elemento("Solado", Material.Solado, Geo2.Rectangulo(-0.10, -Solado, B + 0.20, Solado), true, $"Solado e = {Fmt.N(Solado)} m, C:H 1:12"));
            if (Tipo == TipoMuro.Contrafuertes && Talon > 0)
                d.Agregar(new Elemento("Contrafuerte", matC, new List<P2> { new P2(xb0, hz), new P2(B, hz), new P2(xb1, H) }, false, $"Contrafuerte e = {Fmt.N(EspContrafuerte)} m @ {Fmt.N(SepContrafuerte)} m") { Discontinua = true });

            // relleno y drenaje
            double hr = Hr;
            P2 Tras(double y) => Geo2.EnY(new P2(xb0, hz), new P2(xb1, H), y);
            var caraTras = new List<P2> { Tras(hz), Tras(hr) };
            if (Filtro > 0)
            {
                var f = new List<P2> { Tras(hz + 0.15), Tras(hr - 0.30) };
                d.Agregar(new Elemento("Filtro", Material.RellenoFiltrante, Geo2.Franja(f, -Filtro), true, $"Filtro de grava e = {Fmt.N(Filtro)} m"));
                if (ConGeotextil) d.Agregar(new Elemento("Geotextil", Material.Geotextil, Geo2.Desfase(f, -Filtro), false, Geotextiles.Buscar(Geotextil).Descripcion));
            }
            var relleno = new List<P2> { Tras(hz), new P2(B, hz), new P2(B, 0), new P2(B + AnchoRelleno, 0), new P2(B + AnchoRelleno, hr), Tras(hr) };
            d.Agregar(new Elemento("Relleno", Material.RellenoCompactado, relleno, true, "Relleno compactado al 95% P.M. en capas de 0.20 m"));
            if (Desplante > 0)
                d.Agregar(new Elemento("Terreno", Material.Terreno, new List<P2> { new P2(-2.0, Desplante), new P2(Desplante > hz ? xf0 + m1 * (Desplante - hz) : 0, Desplante) }, false, "Terreno natural"));
            if (Lloraderos > 0)
            {
                double yl = Math.Max(Desplante, hz) + 0.30;
                if (yl < H - 0.3)
                    d.Agregar(new Elemento("Lloradero", Material.Tuberia, new List<P2> { new P2(xf0 + m1 * (yl - hz) - 0.10, yl - 0.02), Tras(yl + 0.02) + new P2(Filtro > 0 ? 0.05 : 0, 0) }, false, $"Lloraderos tubo PVC Ø3\" @ {Fmt.N(Lloraderos)} m, pendiente 2%"));
            }

            // estabilidad
            var (Wt, Mr, ea, ev) = Estabilidad(d, pantalla, zapata, diente, hr);

            // acero
            if (EsArmado) Acero(d, hp, hz, t2, xb0, xf0, B, hr);

            // cotas, niveles y etiquetas
            if (Acotar)
            {
                d.Cotas.Add(new Cota(new P2(0, 0), new P2(B, 0), -(Solado + (ConDiente ? ProfundidadDiente : 0) + 0.45), $"B = {Fmt.N(B)}"));
                if (b1 > 0) d.Cotas.Add(new Cota(new P2(0, hz), new P2(b1, hz), -0.0001 - hz - Solado - 0.0, $"b1 = {Fmt.N(b1)}"));
                if (Talon > 0) d.Cotas.Add(new Cota(new P2(xb0, hz), new P2(B, hz), 0.3, $"Talón = {Fmt.N(Talon)}"));
                d.Cotas.Add(new Cota(new P2(xf1, H), new P2(xb1, H), 0.35, $"t1 = {Fmt.N(t1)}"));
                d.Cotas.Add(new Cota(new P2(xf0, hz), new P2(xb0, hz), -0.25, $"t2 = {Fmt.N(t2)}"));
                d.Cotas.Add(new Cota(new P2(-0.6, 0), new P2(-0.6, H), 0, $"H = {Fmt.N(H)}"));
                d.Cotas.Add(new Cota(new P2(-1.1, 0), new P2(-1.1, hz), 0, $"hz = {Fmt.N(hz)}"));
            }
            d.Niveles.Add(new Nivel(new P2(xf1 + t1 / 2, H), "Corona " + C(H)));
            d.Niveles.Add(new Nivel(new P2(-0.3, 0), "Cimentación " + C(0)));
            if (Desplante > 0) d.Niveles.Add(new Nivel(new P2(-1.5, Desplante), "Terreno " + C(Desplante)));
            if (Etiquetar)
            {
                int k = 0;
                foreach (var el in d.Elementos.Where(x => x.Material != Material.Terreno && x.Material != Material.Acero))
                {
                    P2 a = el.Cerrado ? Geo2.Centroide(el.Puntos) : el.Puntos[0] + (el.Puntos[el.Puntos.Count - 1] - el.Puntos[0]) * 0.5;
                    d.Etiquetas.Add(new Etiqueta(a, new P2(B + AnchoRelleno + 0.8, H + 0.6 - k * (AlturaTexto * 2.6 + 0.15)), el.Descripcion));
                    k++;
                }
            }

            // metrados (por metro lineal)
            double vc = d.Elementos.Where(e => e.Material == matC && e.Cerrado).Sum(e => e.Area);
            if (Tipo == TipoMuro.Contrafuertes && SepContrafuerte > 0) vc += 0.5 * Talon * hp * EspContrafuerte / SepContrafuerte;
            d.Metrados.Add(new FilaMetrado(EsArmado ? "Concreto f'c=" + Fc.ToString("0") + " kg/cm²" : "Concreto ciclópeo", vc, "m³"));
            d.Metrados.Add(new FilaMetrado("Encofrado (pantalla 2 caras + zapata)", Math.Sqrt(1 + m1 * m1) * hp + Math.Sqrt(hp * hp + Math.Pow(t2 - t1 - m1 * hp, 2)) + 2 * hz, "m²"));
            if (Solado > 0) d.Metrados.Add(new FilaMetrado("Solado", (B + 0.2) * Solado, "m³"));
            d.Metrados.Add(new FilaMetrado("Excavación para cimentación", (B + 0.6) * Math.Max(Desplante, hz) + (ConDiente ? AnchoDiente * ProfundidadDiente : 0), "m³"));
            d.Metrados.Add(new FilaMetrado("Relleno compactado en trasdós", Math.Max(0, Talon * (hr - hz)) + 0.5 * AnchoRelleno * hr, "m³"));
            if (Filtro > 0) d.Metrados.Add(new FilaMetrado("Filtro de grava", Filtro * Math.Max(0, hr - hz - 0.45), "m³"));
            if (Filtro > 0 && ConGeotextil) d.Metrados.Add(new FilaMetrado($"Geotextil {Geotextil}", Math.Max(0, hr - hz) * 1.15, "m²"));
            if (Lloraderos > 0) d.Metrados.Add(new FilaMetrado("Lloraderos PVC Ø3\"", (t2 + 0.2) / Lloraderos, "m"));
            return d;
        }

        (double W, double Mr, double Ea, double ev) Estabilidad(DibujoObra d, List<P2> pantalla, List<P2> zapata, List<P2> diente, double hr)
        {
            double gc = GammaConcreto, gs = GammaSuelo, H = Altura, B = AnchoZapata, hz = AlturaZapata;
            double ka = Math.Pow(Math.Tan((45 - Phi / 2) * Math.PI / 180), 2), kp = 1 / ka;
            var cargas = new List<(string n, double w, double x)>();
            void Agregar(string n, List<P2> poli, double g) { if (poli == null) return; double a = Math.Abs(Geo2.AreaFirmada(poli)); cargas.Add((n, a * g, Geo2.Centroide(poli).X)); }
            Agregar("Pantalla", pantalla, gc); Agregar("Zapata", zapata, gc); Agregar("Diente", diente, gc);
            // suelo sobre el talón (desde el trasdós hasta el final de la zapata)
            var tras0 = pantalla[1]; var tras1 = pantalla[2];
            P2 T(double y) => Geo2.EnY(tras0, tras1, y);
            if (hr > hz) Agregar("Relleno sobre talón", new List<P2> { T(hz), new P2(B, hz), new P2(B, hr), T(hr) }, gs);
            if (Desplante > hz && Punta > 0) Agregar("Suelo sobre punta", Geo2.Rectangulo(0, hz, Punta, Desplante - hz), gs);
            if (Tipo == TipoMuro.Contrafuertes && SepContrafuerte > 0 && Talon > 0)
                cargas.Add(("Contrafuerte (prorrateado)", 0.5 * Talon * (H - hz) * EspContrafuerte / SepContrafuerte * gc, B - Talon * 2 / 3));
            double qv = Sobrecarga * Talon;   // sobrecarga sobre el talón (estabilizante)
            if (qv > 0) cargas.Add(("Sobrecarga sobre talón", qv, B - Talon / 2));

            double W = cargas.Sum(c => c.w), Mr = cargas.Sum(c => c.w * c.x);
            double Hh = hr;   // altura del empuje en el plano vertical del talón
            double Ea = 0.5 * ka * gs * Hh * Hh, Eq = ka * Sobrecarga * Hh, Es = Kh > 0 ? 3.0 / 8 * Kh * gs * Hh * Hh : 0;
            double Mv = Ea * Hh / 3 + Eq * Hh / 2 + Es * 0.6 * Hh;
            double Ep = Pasivo && Desplante > 0 ? 0.5 * kp * gs * Desplante * Desplante : 0;
            double Fh = Ea + Eq + Es;
            double FSv = Mv > 0 ? (Mr + Ep * Desplante / 3) / Mv : 99, FSd = Fh > 0 ? (W * Mu + Ep) / Fh : 99;
            double xr = W > 0 ? (Mr - Mv) / W : 0, e = B / 2 - xr;
            double qmax, qmin;
            if (Math.Abs(e) <= B / 6) { qmax = W / B * (1 + 6 * Math.Abs(e) / B); qmin = W / B * (1 - 6 * Math.Abs(e) / B); }
            else { double a = 3 * Math.Max(1e-3, B / 2 - Math.Abs(e)); qmax = 2 * W / a; qmin = 0; }

            foreach (var c in cargas) d.Calculo.Add($"  {c.n,-28} W = {Fmt.N(c.w, 2),8} kN/m   x = {Fmt.N(c.x, 3)} m");
            d.Calculo.Insert(0, $"Ka = {Fmt.N(ka, 3)} · Kp = {Fmt.N(kp, 3)} · H = {Fmt.N(H)} m · relleno {Fmt.N(hr)} m · B/H = {Fmt.N(B / H)}");
            d.Calculo.Add($"ΣW = {Fmt.N(W, 1)} kN/m · Mr = {Fmt.N(Mr, 1)} kN·m/m");
            d.Calculo.Add($"Ea = {Fmt.N(Ea, 1)} · Eq = {Fmt.N(Eq, 1)} · Esismo = {Fmt.N(Es, 1)} kN/m · Mv = {Fmt.N(Mv, 1)} kN·m/m" + (Ep > 0 ? $" · Ep = {Fmt.N(Ep, 1)}" : ""));
            d.Calculo.Add($"Resultante a {Fmt.N(xr, 3)} m de la punta · e = {Fmt.N(e, 3)} m · qmáx = {Fmt.N(qmax, 1)} · qmín = {Fmt.N(qmin, 1)} kPa");
            d.Verificaciones.Add(new Verificacion("FSv", FSv, FsVolteo, FSv >= FsVolteo, $"Volteo FS = {Fmt.N(FSv)} ≥ {Fmt.N(FsVolteo)}"));
            d.Verificaciones.Add(new Verificacion("FSd", FSd, FsDesliz, FSd >= FsDesliz, $"Deslizamiento FS = {Fmt.N(FSd)} ≥ {Fmt.N(FsDesliz)}" + (FSd < FsDesliz && !ConDiente ? " → agregue diente" : "")));
            d.Verificaciones.Add(new Verificacion("e", Math.Abs(e), B / 6, Math.Abs(e) <= B / 6, $"Excentricidad |e| = {Fmt.N(Math.Abs(e), 3)} ≤ B/6 = {Fmt.N(B / 6, 3)}"));
            d.Verificaciones.Add(new Verificacion("q", qmax, QAdm, qmax <= QAdm, $"Presión qmáx = {Fmt.N(qmax, 1)} ≤ {Fmt.N(QAdm, 0)} kPa"));
            if (!EsArmado)
            {
                double ratio = (BasePantalla) / Math.Max(0.1, Altura - AlturaZapata);
                d.Verificaciones.Add(new Verificacion("base", ratio, 0.4, ratio >= 0.4, $"Ciclópeo: base del cuerpo / altura = {Fmt.N(ratio)} ≥ 0.40 (sin tracción)", true));
            }
            _qmax = qmax; _qmin = qmin;
            return (W, Mr, Ea, e);
        }

        double _qmax, _qmin;

        /// <summary>As por flexión (cm²/m) para Mu (kN·m/m) y peralte d (m); incluye Asmín 0.0018·b·h.</summary>
        public double AsFlexion(double muKNm, double dM, double hM)
        {
            double fc = Fc * 0.0980665, fy = Fy * 0.0980665;              // MPa
            double mu = muKNm * 1e6, d = dM * 1000, b = 1000;             // N·mm, mm
            double As = 0;
            if (mu > 0 && d > 0)
            {
                double a = d / 5;
                for (int i = 0; i < 30; i++) { As = mu / (0.9 * fy * (d - a / 2)); a = As * fy / (0.85 * fc * b); }
            }
            double asMin = 0.0018 * b * hM * 1000;
            return Math.Max(As, asMin) / 100.0;                           // cm²/m
        }

        static double Separacion(double asCm2, double areaBarraMm2, double max = 0.30)
        {
            if (asCm2 <= 0) return max;
            double s = areaBarraMm2 / 100.0 / asCm2;                        // m
            return Math.Max(0.10, Math.Min(max, Math.Floor(s / 0.025) * 0.025));
        }

        void Acero(DibujoObra d, double hp, double hz, double t2, double xb0, double xf0, double B, double hr)
        {
            double ka = Math.Pow(Math.Tan((45 - Phi / 2) * Math.PI / 180), 2), gs = GammaSuelo;
            var bv = ListaBarras.De(BarraPantalla); var bh = ListaBarras.De(BarraHorizontal); var bz = ListaBarras.De(BarraZapata);
            double hpr = Math.Max(0, hr - hz);
            // pantalla: voladizo con empuje triangular + sobrecarga (contrafuertes: losa entre apoyos, M ≈ p·S²/12)
            double Mu;
            if (Tipo == TipoMuro.Contrafuertes) { double p = ka * gs * hpr + ka * Sobrecarga; Mu = 1.7 * p * SepContrafuerte * SepContrafuerte / 12; }
            else Mu = 1.7 * (ka * gs * Math.Pow(hpr, 3) / 6 + ka * Sobrecarga * hpr * hpr / 2) + (Kh > 0 ? 1.0 * 3.0 / 8 * Kh * gs * hpr * hpr * 0.6 * hpr : 0);
            double dP = t2 - RecPantalla - bv.d / 2000;
            double asP = AsFlexion(Mu, dP, t2), sP = Separacion(asP, bv.area);
            double asH = 0.0020 * 100 * t2 * 100 / 2;                       // cm²/m por cara (0.0020·b·t repartido)
            double sH = Separacion(asH, bh.area, 0.35);
            // talón: carga del relleno + zapata + sobrecarga menos reacción promedio bajo el talón
            double Lt = Talon, Lp = Punta;
            double q(double x) => _qmax + (_qmin - _qmax) * x / B;
            double wT = gs * Math.Max(0, hr - hz) + GammaConcreto * hz + Sobrecarga - (q(B - Lt) + q(B)) / 2;
            double MuT = 1.6 * Math.Max(0, wT) * Lt * Lt / 2;
            double wP = (q(0) + q(Lp)) / 2 - GammaConcreto * hz;
            double MuP = 1.6 * Math.Max(0, wP) * Lp * Lp / 2;
            double dZ = hz - RecZapata - bz.d / 2000;
            double asT = AsFlexion(MuT, dZ, hz), asPu = AsFlexion(MuP, dZ, hz);
            double sT = Separacion(asT, bz.area), sPu = Separacion(asPu, bz.area);
            d.Calculo.Add($"Pantalla: Mu = {Fmt.N(Mu, 1)} kN·m/m · d = {Fmt.N(dP, 3)} m · As = {Fmt.N(asP, 2)} cm²/m → Ø{bv.nombre} @ {Fmt.N(sP)} m");
            d.Calculo.Add($"Horizontal: As = {Fmt.N(asH, 2)} cm²/m por cara → Ø{bh.nombre} @ {Fmt.N(sH)} m");
            if (Lt > 0) d.Calculo.Add($"Talón: Mu = {Fmt.N(MuT, 1)} kN·m/m · As = {Fmt.N(asT, 2)} cm²/m → Ø{bz.nombre} @ {Fmt.N(sT)} m (cara superior)");
            if (Lp > 0) d.Calculo.Add($"Punta: Mu = {Fmt.N(MuP, 1)} kN·m/m · As = {Fmt.N(asPu, 2)} cm²/m → Ø{bz.nombre} @ {Fmt.N(sPu)} m (cara inferior)");
            d.Calculo.Add("ℹ Diseño estructural simplificado (predimensionamiento): verifique corte y longitudes de anclaje en la memoria.");
            // As en cm²/m → m²/m (×1e-4) × longitud (m) × 7850 kg/m³, +10% traslapes y ganchos
            double kgAcero = (asP * hp + 2 * asH * hp + asT * B + asPu * B) * 1e-4 * 7850 * 1.10;
            d.Metrados.Add(new FilaMetrado("Acero de refuerzo (estimado, +10% traslapes)", kgAcero, "kg"));

            if (!DibujarAcero) return;
            double rp = RecPantalla, rz = RecZapata;
            // vertical interior (trasdós) con gancho en la zapata
            var tras0 = new P2(xb0, hz); var trasTop = Geo2.EnY(tras0, new P2(xf0 + TaludFrontal * hp + Corona, hz + hp), hz + hp);
            var vIn = Geo2.Desfase(new List<P2> { tras0, trasTop }, rp);   // hacia la izquierda del recorrido ascendente = hacia el concreto
            d.Agregar(new Elemento("Acero vertical interior", Material.Acero, new List<P2> { Geo2.EnY(vIn[0], vIn[1], hz + hp - rp), Geo2.EnY(vIn[0], vIn[1], rz), new P2(vIn[0].X - 0.40, rz) }, false, $"Ø{bv.nombre} @ {Fmt.N(sP)} m (vertical cara interior)"));
            // vertical exterior (cara expuesta)
            var vEx = new List<P2> { new P2(xf0 + rp, rz), new P2(xf0 + rp + TaludFrontal * (hp - rp), hz + hp - rp) };
            d.Agregar(new Elemento("Acero vertical exterior", Material.Acero, vEx, false, $"Ø{bh.nombre} @ {Fmt.N(sH * 1.5)} m (vertical cara exterior, mínimo)"));
            // zapata: superior (talón) e inferior (punta)
            d.Agregar(new Elemento("Acero zapata superior", Material.Acero, new List<P2> { new P2(rz, hz - rz), new P2(B - rz, hz - rz) }, false, $"Ø{bz.nombre} @ {Fmt.N(sT)} m (zapata, cara superior)"));
            d.Agregar(new Elemento("Acero zapata inferior", Material.Acero, new List<P2> { new P2(rz, rz + 0.10), new P2(rz, rz), new P2(B - rz, rz), new P2(B - rz, rz + 0.10) }, false, $"Ø{bz.nombre} @ {Fmt.N(sPu)} m (zapata, cara inferior)"));
            // horizontales como puntos
            int n = (int)Math.Floor((hp - 2 * rp) / Math.Max(0.15, sH));
            for (int i = 0; i <= n; i++)
            {
                double y = hz + rp + i * sH; if (y > hz + hp - rp) break;
                d.Agregar(new Elemento("Acero horizontal", Material.Acero, Geo2.Circulo(Geo2.EnY(vIn[0], vIn[1], y) + new P2(0.025, 0), 0.012, 8), true, ""));
            }
        }
    }
}

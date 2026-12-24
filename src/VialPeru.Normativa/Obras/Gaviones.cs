// =====================================================================================
//  GAVIONES Y COLCHÓN RENO
//  · Catálogo de cajas (1×1×1, 2×1×1, 1.5×1×1, 2×1×0.5…) y colchones Reno (incluye 5×2×0.50).
//  · Muro de gaviones escalonado: hileras desde la subrasante (base de cimentación) hasta la
//    corona; número de hileras automático por cotas; escalonado exterior, interior o vertical;
//    inclinación del muro; colchón Reno antisocavación al pie; geotextil y relleno filtrante.
//  · Cara expuesta hacia la derecha o la izquierda (sentido).
//  · Estabilidad (Rankine): volteo, deslizamiento, excentricidad y presiones.
//  · Metrados por metro lineal y conteo de cajas para una longitud de muro.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace VialPeru.Normativa.Obras
{
    public enum ModeloGavion { EscalonadoExterior, EscalonadoInterior, Vertical, SoloColchonReno }
    public enum AltoCaja { Uno = 0, Medio = 1 }

    public sealed class TipoCaja
    {
        public string Nombre; public double Largo, Ancho, Alto; public bool Colchon;
        public TipoCaja(string n, double l, double a, double h, bool colchon = false) { Nombre = n; Largo = l; Ancho = a; Alto = h; Colchon = colchon; }
        public double Volumen => Largo * Ancho * Alto;
        public override string ToString() => Nombre;
    }

    public static class CatalogoGaviones
    {
        public static readonly TipoCaja[] Cajas =
        {
            new TipoCaja("Caja 1.0×1.0×1.0", 1.0, 1.0, 1.0), new TipoCaja("Caja 1.5×1.0×1.0", 1.5, 1.0, 1.0),
            new TipoCaja("Caja 2.0×1.0×1.0", 2.0, 1.0, 1.0), new TipoCaja("Caja 3.0×1.0×1.0", 3.0, 1.0, 1.0),
            new TipoCaja("Caja 4.0×1.0×1.0", 4.0, 1.0, 1.0), new TipoCaja("Caja 2.0×1.0×0.5", 2.0, 1.0, 0.5),
            new TipoCaja("Caja 3.0×1.0×0.5", 3.0, 1.0, 0.5), new TipoCaja("Caja 2.0×1.5×1.0", 2.0, 1.5, 1.0),
        };
        public static readonly TipoCaja[] Colchones =
        {
            new TipoCaja("Reno 5.0×2.0×0.50", 5.0, 2.0, 0.50, true), new TipoCaja("Reno 5.0×2.0×0.30", 5.0, 2.0, 0.30, true),
            new TipoCaja("Reno 6.0×2.0×0.30", 6.0, 2.0, 0.30, true), new TipoCaja("Reno 6.0×2.0×0.23", 6.0, 2.0, 0.23, true),
            new TipoCaja("Reno 6.0×2.0×0.17", 6.0, 2.0, 0.17, true), new TipoCaja("Reno 4.0×2.0×0.30", 4.0, 2.0, 0.30, true),
        };
    }

    public sealed class ListaCajas : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext c) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext c) => true;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext c) => new StandardValuesCollection(CatalogoGaviones.Cajas.Select(x => x.Nombre).ToList());
    }

    public sealed class ListaColchones : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext c) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext c) => false;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext c) => new StandardValuesCollection(CatalogoGaviones.Colchones.Select(x => x.Nombre).ToList());
    }

    public sealed class ParametrosGavion : ParametrosObra
    {
        public override string TipoObra => "GAVION";

        [Category("1. Muro"), DisplayName("Modelo"), Description("Escalonado exterior (cara expuesta en gradas), interior (gradas hacia el relleno), vertical o solo colchón Reno.")]
        public ModeloGavion Modelo { get; set; } = ModeloGavion.EscalonadoExterior;
        [Category("1. Muro"), DisplayName("Tipo de caja"), TypeConverter(typeof(ListaCajas))]
        public string Caja { get; set; } = "Caja 2.0×1.0×1.0";
        [Category("1. Muro"), DisplayName("Hileras por cotas (automático)"), Description("Sí: el número de hileras se calcula con la cota de subrasante y la cota de corona.")]
        public bool HilerasPorCotas { get; set; } = true;
        [Category("1. Muro"), DisplayName("Número de hileras"), Description("Solo si no se calcula por cotas.")]
        public int Hileras { get; set; } = 3;
        [Category("1. Muro"), DisplayName("Cajas en la base (ancho)"), Description("Número de cajas (en el ancho) de la hilera inferior; las superiores se reducen según el escalonado.")]
        public int CajasBase { get; set; } = 3;
        [Category("1. Muro"), DisplayName("Reducción por hilera (cajas)"), Description("Cuántas cajas se reducen en cada hilera hacia arriba (mínimo queda 1).")]
        public double ReduccionPorHilera { get; set; } = 0.5;
        [Category("1. Muro"), DisplayName("Inclinación del muro (°)"), Description("Inclinación hacia el relleno, habitual 6°.")]
        public double Inclinacion { get; set; } = 6;

        [Category("2. Cotas"), DisplayName("Cota subrasante / base (m)"), Description("Cota de la base de cimentación (punto de inserción).")]
        public double CotaBase { get => CotaInsercion; set => CotaInsercion = value; }
        [Category("2. Cotas"), DisplayName("Cota de corona (m)")] public double CotaCorona { get; set; } = 103.00;
        [Category("2. Cotas"), DisplayName("Cota del terreno al pie (m)"), Description("Para verificar el desplante (empotramiento) mínimo.")]
        public double CotaTerreno { get; set; } = 100.80;
        [Category("2. Cotas"), DisplayName("Desplante mínimo (m)")] public double DesplanteMinimo { get; set; } = 0.50;

        [Category("3. Colchón Reno"), DisplayName("Colocar colchón antisocavación")] public bool ConColchon { get; set; } = true;
        [Category("3. Colchón Reno"), DisplayName("Tipo de colchón"), TypeConverter(typeof(ListaColchones))]
        public string Colchon { get; set; } = "Reno 5.0×2.0×0.50";
        [Category("3. Colchón Reno"), DisplayName("Longitud del colchón al frente (m)"), Description("Largo del delantal hacia el cauce (por defecto el largo del Reno, 5 m).")]
        public double LargoColchon { get; set; } = 5.0;
        [Category("3. Colchón Reno"), DisplayName("Espesor del colchón (m)"), Description("0 = el del tipo elegido.")]
        public double EspesorColchon { get; set; } = 0;

        [Category("4. Drenaje y relleno"), DisplayName("Geotextil en el trasdós")] public bool ConGeotextil { get; set; } = true;
        [Category("4. Drenaje y relleno"), DisplayName("Tipo de geotextil"), TypeConverter(typeof(ListaGeotextiles))]
        public string Geotextil { get; set; } = "NT 2000";
        [Category("4. Drenaje y relleno"), DisplayName("Relleno filtrante (m)"), Description("Espesor de grava drenante detrás del muro (0 = no).")]
        public double Filtro { get; set; } = 0.30;
        [Category("4. Drenaje y relleno"), DisplayName("Ancho de relleno dibujado (m)")] public double AnchoRelleno { get; set; } = 2.5;

        [Category("5. Estabilidad"), DisplayName("Peso específico piedra (kN/m³)")] public double GammaPiedra { get; set; } = 25.0;
        [Category("5. Estabilidad"), DisplayName("Porosidad del gavión")] public double Porosidad { get; set; } = 0.30;
        [Category("5. Estabilidad"), DisplayName("Peso específico relleno (kN/m³)")] public double GammaRelleno { get; set; } = 18.0;
        [Category("5. Estabilidad"), DisplayName("Ángulo de fricción relleno φ (°)")] public double Phi { get; set; } = 30;
        [Category("5. Estabilidad"), DisplayName("Fricción base μ")] public double Mu { get; set; } = 0.55;
        [Category("5. Estabilidad"), DisplayName("Sobrecarga q (kPa)")] public double Sobrecarga { get; set; } = 10;
        [Category("5. Estabilidad"), DisplayName("Capacidad portante admisible (kPa)")] public double QAdm { get; set; } = 150;

        [Category("6. Planta"), DisplayName("Longitud del muro (m)"), Description("Para el conteo de cajas y metrados totales.")]
        public double LongitudMuro { get; set; } = 20;

        public TipoCaja TipoDeCaja => CatalogoGaviones.Cajas.FirstOrDefault(c => c.Nombre == Caja) ?? CatalogoGaviones.Cajas[2];
        public TipoCaja TipoDeColchon => CatalogoGaviones.Colchones.FirstOrDefault(c => c.Nombre == Colchon) ?? CatalogoGaviones.Colchones[0];
        public double EspColchon => EspesorColchon > 0 ? EspesorColchon : TipoDeColchon.Alto;

        public int NumeroHileras
        {
            get
            {
                if (Modelo == ModeloGavion.SoloColchonReno) return 0;
                if (!HilerasPorCotas) return Math.Max(1, Hileras);
                double h = CotaCorona - CotaBase;
                return Math.Max(1, (int)Math.Ceiling(h / TipoDeCaja.Alto - 1e-6));
            }
        }

        /// <summary>Ancho (m) de cada hilera, de abajo hacia arriba.</summary>
        public List<double> AnchosHileras()
        {
            var r = new List<double>();
            double a = TipoDeCaja.Ancho;
            for (int i = 0; i < NumeroHileras; i++)
            {
                double n = Modelo == ModeloGavion.Vertical ? CajasBase : Math.Max(1, CajasBase - ReduccionPorHilera * i);
                r.Add(Math.Round(n * 2, MidpointRounding.AwayFromZero) / 2 * a);   // en medios de caja
            }
            return r;
        }

        protected override DibujoObra Construir()
        {
            var d = new DibujoObra { Tipo = TipoObra };
            var caja = TipoDeCaja;
            int nH = NumeroHileras;
            var anchos = AnchosHileras();
            double h = caja.Alto, Htot = nH * h;
            d.Titulo = Modelo == ModeloGavion.SoloColchonReno ? "DETALLE TÍPICO · COLCHÓN RENO" : $"DETALLE TÍPICO · MURO DE GAVIONES ({nH} hileras, {caja.Nombre})";

            // cara expuesta en X = 0 hacia la izquierda (el cauce a la izquierda); el relleno a la derecha (+X)
            var cajas = new List<List<P2>>();
            double baseAncho = anchos.Count > 0 ? anchos[0] : 0;
            for (int i = 0; i < nH; i++)
            {
                double w = anchos[i];
                double x0 = Modelo == ModeloGavion.EscalonadoInterior ? 0 : baseAncho - w;   // exterior: gradas en la cara expuesta
                if (Modelo == ModeloGavion.Vertical) x0 = 0;
                // dividir la hilera en cajas del ancho estándar
                double xa = x0; int k = 0;
                while (xa < x0 + w - 1e-6)
                {
                    double wa = Math.Min(caja.Ancho, x0 + w - xa);
                    cajas.Add(Geo2.Rectangulo(xa, i * h, wa, h));
                    xa += wa; k++;
                }
            }
            // inclinación hacia el relleno, girando alrededor del pie exterior
            double inc = Modelo == ModeloGavion.SoloColchonReno ? 0 : -Inclinacion;   // horario = hacia +X (relleno)
            int nCaja = 0;
            foreach (var c in cajas)
            {
                var g = Geo2.Girar(c, new P2(0, 0), inc);
                d.Agregar(new Elemento($"Gavión {++nCaja}", Material.Gavion, g, true, caja.Nombre) { EsContorno = true });
            }

            // colchón reno al frente (hacia -X)
            double ec = EspColchon;
            if (ConColchon || Modelo == ModeloGavion.SoloColchonReno)
            {
                var col = Geo2.Rectangulo(-LargoColchon, -ec, LargoColchon + (Modelo == ModeloGavion.SoloColchonReno ? 0 : Math.Min(baseAncho, 1.0)), ec);
                if (Modelo != ModeloGavion.SoloColchonReno) col = Geo2.Rectangulo(-LargoColchon, -ec, LargoColchon, ec);
                d.Agregar(new Elemento("Colchón Reno", Material.ColchonReno, col, true, $"{TipoDeColchon.Nombre}, e = {Fmt.N(ec)} m, L = {Fmt.N(LargoColchon)} m") { EsContorno = true });
            }

            // trasdós: geotextil y filtro (siguiendo la cara posterior escalonada)
            if (nH > 0)
            {
                var tras = new List<P2>();
                for (int i = 0; i < nH; i++)
                {
                    double w = anchos[i], x0 = Modelo == ModeloGavion.EscalonadoInterior || Modelo == ModeloGavion.Vertical ? 0 : baseAncho - w;
                    tras.Add(new P2(x0 + w, i * h)); tras.Add(new P2(x0 + w, (i + 1) * h));
                }
                tras = Geo2.Limpiar(Geo2.Girar(tras, new P2(0, 0), inc));
                var bajo = new List<P2> { Geo2.Girar(new[] { new P2(0, 0) }, new P2(0, 0), inc)[0] };
                if (ConGeotextil)
                {
                    var geo = new List<P2> { new P2(0, 0) }; geo.AddRange(tras);
                    d.Agregar(new Elemento("Geotextil", Material.Geotextil, geo, false, Geotextiles.Buscar(Geotextil).Descripcion));
                }
                if (Filtro > 0)
                {
                    var f = Geo2.Franja(tras, -Filtro);   // hacia +X (a la derecha del recorrido ascendente)
                    d.Agregar(new Elemento("Relleno filtrante", Material.RellenoFiltrante, f, true, $"Material filtrante e = {Fmt.N(Filtro)} m"));
                }
                // relleno compactado detrás
                var top = tras[tras.Count - 1];
                var rel = new List<P2>(Geo2.Desfase(tras, -Filtro));
                rel.Add(new P2(rel[rel.Count - 1].X + AnchoRelleno, top.Y));
                rel.Add(new P2(rel[rel.Count - 1].X, rel[0].Y));
                d.Agregar(new Elemento("Relleno", Material.RellenoCompactado, rel, true, "Relleno compactado (material de préstamo) al 95% P.M."));
            }

            // terreno natural al pie y niveles
            double yTer = CotaTerreno - CotaBase;
            d.Agregar(new Elemento("Terreno al pie", Material.Terreno, new List<P2> { new P2(-LargoColchon - 1.5, yTer), new P2(0, yTer) }, false, "Terreno natural") { Discontinua = true });
            d.Niveles.Add(new Nivel(new P2(-0.3, 0), "Subrasante " + C(0)));
            if (nH > 0) d.Niveles.Add(new Nivel(Geo2.Girar(new[] { new P2(baseAncho - anchos[nH - 1], Htot) }, new P2(0, 0), inc)[0], "Corona " + C(Htot)));
            d.Niveles.Add(new Nivel(new P2(-LargoColchon - 0.8, yTer), "Terreno " + Fmt.Cota(CotaTerreno)));

            if (Acotar && nH > 0)
            {
                d.Cotas.Add(new Cota(new P2(0, -ec), new P2(baseAncho, -ec), -0.45, $"B = {Fmt.N(baseAncho)}"));
                d.Cotas.Add(new Cota(new P2(-0.6, 0), new P2(-0.6, Htot), 0, $"H = {Fmt.N(Htot)}"));
                if (ConColchon) d.Cotas.Add(new Cota(new P2(-LargoColchon, -ec), new P2(0, -ec), -0.45, $"L = {Fmt.N(LargoColchon)}"));
            }
            if (Etiquetar)
            {
                if (nH > 0) d.Etiquetas.Add(new Etiqueta(new P2(baseAncho / 2, h / 2), new P2(-2.0, Htot + 0.8), $"Gaviones tipo caja {caja.Nombre.Replace("Caja ", "")} m, malla 10x12 cm, alambre Ø2.7 mm galv. + PVC"));
                if (ConColchon) d.Etiquetas.Add(new Etiqueta(new P2(-LargoColchon / 2, -ec / 2), new P2(-LargoColchon / 2 - 1.0, -ec - 1.0), d.Elementos.First(e => e.Material == Material.ColchonReno).Descripcion));
                if (ConGeotextil && nH > 0) d.Etiquetas.Add(new Etiqueta(new P2(baseAncho, h * 0.5), new P2(baseAncho + 2.2, -0.9), Geotextiles.Buscar(Geotextil).Descripcion));
                if (Filtro > 0 && nH > 0) d.Etiquetas.Add(new Etiqueta(new P2(baseAncho + Filtro / 2, h * 1.2), new P2(baseAncho + 2.4, Htot * 0.55), $"Material filtrante e = {Fmt.N(Filtro)} m"));
            }

            // -------------------- estabilidad (por metro lineal)
            if (nH > 0) Estabilidad(d, anchos, h, Htot, baseAncho, inc);

            // -------------------- metrados
            double volGav = anchos.Sum() * h;
            int cajasPorMetroSeccion = cajas.Count;
            d.Metrados.Add(new FilaMetrado("Gaviones caja (relleno de piedra)", volGav, "m³"));
            d.Metrados.Add(new FilaMetrado($"Número de cajas {caja.Nombre} por {Fmt.N(LongitudMuro, 1)} m", Math.Ceiling(cajasPorMetroSeccion * LongitudMuro / caja.Largo), "und"));
            if (ConColchon || Modelo == ModeloGavion.SoloColchonReno)
            {
                d.Metrados.Add(new FilaMetrado("Colchón Reno", LargoColchon * ec, "m³"));
                d.Metrados.Add(new FilaMetrado($"Unidades {TipoDeColchon.Nombre} por {Fmt.N(LongitudMuro, 1)} m", Math.Ceiling(LargoColchon / TipoDeColchon.Largo) * Math.Ceiling(LongitudMuro / TipoDeColchon.Ancho), "und"));
            }
            if (ConGeotextil && nH > 0) d.Metrados.Add(new FilaMetrado($"Geotextil {Geotextil} (+15% traslapes)", (Htot + baseAncho) * 1.15, "m²"));
            if (Filtro > 0 && nH > 0) d.Metrados.Add(new FilaMetrado("Material filtrante", Filtro * Htot, "m³"));
            d.Metrados.Add(new FilaMetrado("Excavación para cimentación", (baseAncho + 0.5) * Math.Max(0, yTer) + (ConColchon ? LargoColchon * ec : 0), "m³"));
            return d;
        }

        void Estabilidad(DibujoObra d, List<double> anchos, double h, double H, double B, double inc)
        {
            double gg = GammaPiedra * (1 - Porosidad);
            double ka = Math.Pow(Math.Tan((45 - Phi / 2) * Math.PI / 180), 2);
            // pesos y brazos respecto del pie (X = 0); se desprecia la pequeña rotación en el brazo (conservador)
            double W = 0, Mr = 0;
            double baseW = anchos[0];
            for (int i = 0; i < anchos.Count; i++)
            {
                double w = anchos[i], x0 = Modelo == ModeloGavion.EscalonadoInterior || Modelo == ModeloGavion.Vertical ? 0 : baseW - w;
                double wi = w * h * gg; double xi = x0 + w / 2 + (i + 0.5) * h * Math.Sin(-inc * Math.PI / 180);
                W += wi; Mr += wi * xi;
            }
            double Ea = 0.5 * ka * GammaRelleno * H * H, Eq = ka * Sobrecarga * H;
            double Mv = Ea * H / 3 + Eq * H / 2;
            double FSv = Mv > 0 ? Mr / Mv : 99, FSd = (Ea + Eq) > 0 ? W * Mu / (Ea + Eq) : 99;
            double xr = W > 0 ? (Mr - Mv) / W : 0, e = B / 2 - xr;
            double qmax = W / B * (1 + 6 * Math.Abs(e) / B), qmin = W / B * (1 - 6 * Math.Abs(e) / B);
            d.Calculo.Add($"Hileras: {anchos.Count} · H = {Fmt.N(H)} m · B = {Fmt.N(B)} m · B/H = {Fmt.N(B / H)}");
            d.Calculo.Add($"γ gavión = {Fmt.N(gg, 1)} kN/m³ · Ka = {Fmt.N(ka, 3)} · W = {Fmt.N(W, 1)} kN/m");
            d.Calculo.Add($"Empuje Ea = {Fmt.N(Ea, 1)} kN/m · por sobrecarga = {Fmt.N(Eq, 1)} kN/m");
            d.Calculo.Add($"Mr = {Fmt.N(Mr, 1)} · Mv = {Fmt.N(Mv, 1)} kN·m/m · e = {Fmt.N(e, 3)} m · qmáx = {Fmt.N(qmax, 1)} · qmín = {Fmt.N(qmin, 1)} kPa");
            d.Verificaciones.Add(new Verificacion("FSv", FSv, 1.5, FSv >= 1.5, $"Volteo FS = {Fmt.N(FSv)} ≥ 1.50"));
            d.Verificaciones.Add(new Verificacion("FSd", FSd, 1.5, FSd >= 1.5, $"Deslizamiento FS = {Fmt.N(FSd)} ≥ 1.50"));
            d.Verificaciones.Add(new Verificacion("e", Math.Abs(e), B / 6, Math.Abs(e) <= B / 6, $"Excentricidad |e| = {Fmt.N(Math.Abs(e), 3)} ≤ B/6 = {Fmt.N(B / 6, 3)}"));
            d.Verificaciones.Add(new Verificacion("q", qmax, QAdm, qmax <= QAdm, $"Presión qmáx = {Fmt.N(qmax, 1)} ≤ {Fmt.N(QAdm, 0)} kPa"));
            double desplante = CotaTerreno - CotaBase;
            d.Verificaciones.Add(new Verificacion("Df", desplante, DesplanteMinimo, desplante >= DesplanteMinimo, $"Desplante {Fmt.N(desplante)} m ≥ {Fmt.N(DesplanteMinimo)} m", true));
            double hReal = CotaCorona - CotaBase;
            if (HilerasPorCotas && Math.Abs(H - hReal) > 0.01)
                d.Calculo.Add($"ℹ La corona queda en {Fmt.Cota(CotaBase + H)} (pedida {Fmt.Cota(CotaCorona)}): {anchos.Count} hileras de {Fmt.N(h)} m.");
        }

        /// <summary>Rectángulos de las cajas de la hilera de base a lo largo de una polilínea en planta (cara a la izquierda o derecha).</summary>
        public static List<List<P2>> DistribuirEnPlanta(IList<P2> eje, double largoCaja, double anchoFila, bool haciaIzquierda)
        {
            var r = new List<List<P2>>();
            for (int i = 0; i + 1 < eje.Count; i++)
            {
                P2 a = eje[i], b = eje[i + 1]; double L = (b - a).Largo; if (L < 1e-6) continue;
                var u = (b - a).Unitario; var n = u.NormalIzq * (haciaIzquierda ? anchoFila : -anchoFila);
                for (double s = 0; s < L - 1e-6; s += largoCaja)
                {
                    double l = Math.Min(largoCaja, L - s);
                    var p0 = a + u * s; var p1 = a + u * (s + l);
                    r.Add(new List<P2> { p0, p1, p1 + n, p0 + n });
                }
            }
            return r;
        }
    }
}

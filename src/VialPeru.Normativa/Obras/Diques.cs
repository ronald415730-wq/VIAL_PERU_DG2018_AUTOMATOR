// =====================================================================================
//  DIQUES DE PROTECCIÓN RIBEREÑA (defensa ribereña con enrocado)
//  Cuerpo de relleno compactado + protección del talud lado río:
//    geotextil (tipo de catálogo o agregado a mano) → filtro de grava → enrocado en talud,
//    uña de enrocado (altura automática = socavación + margen, se actualiza sola),
//    corona del enrocado (berma) de ancho configurable, altura del enrocado configurable
//    (dato, hasta la corona o hasta NAME + resguardo).
//  Diámetro de roca D50 por Isbash y espesor recomendado (2·D50).
//  Origen (0,0): pie del talud lado río a la cota del fondo de cauce / terreno.
//  El río queda a la izquierda (Sentido = Izquierda lo pone a la derecha).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace VialPeru.Normativa.Obras
{
    public enum ModoAlturaEnrocado { Dato, HastaCorona, HastaNameMasResguardo }

    public sealed class ParametrosDique : ParametrosObra
    {
        public override string TipoObra => "DIQUE";

        [Category("1. Cuerpo del dique"), DisplayName("Cota fondo de cauce / terreno al pie (m)"), Description("Cota del punto de inserción (pie del talud lado río).")]
        public double CotaFondo { get => CotaInsercion; set => CotaInsercion = value; }
        [Category("1. Cuerpo del dique"), DisplayName("Cota de corona (m)")] public double CotaCorona { get; set; } = 104.50;
        [Category("1. Cuerpo del dique"), DisplayName("Ancho de corona (m)")] public double AnchoCorona { get; set; } = 4.0;
        [Category("1. Cuerpo del dique"), DisplayName("Talud lado río (H:V)")] public double TaludRio { get; set; } = 2.0;
        [Category("1. Cuerpo del dique"), DisplayName("Talud lado tierra (H:V)")] public double TaludTierra { get; set; } = 2.0;
        [Category("1. Cuerpo del dique"), DisplayName("Afirmado en corona (m)"), Description("Espesor de afirmado sobre la corona (0 = no).")]
        public double Afirmado { get; set; } = 0.20;

        [Category("2. Hidráulica"), DisplayName("Cota NAME (m)"), Description("Nivel de aguas máximas extraordinarias.")]
        public double CotaName { get; set; } = 103.30;
        [Category("2. Hidráulica"), DisplayName("Borde libre mínimo (m)")] public double BordeLibreMin { get; set; } = 1.00;
        [Category("2. Hidráulica"), DisplayName("Velocidad media V (m/s)"), Description("Para el D50 de Isbash.")]
        public double Velocidad { get; set; } = 3.0;
        [Category("2. Hidráulica"), DisplayName("Peso específico roca (t/m³)")] public double GammaRoca { get; set; } = 2.65;
        [Category("2. Hidráulica"), DisplayName("Profundidad de socavación ds (m)")] public double Socavacion { get; set; } = 1.50;

        [Category("3. Enrocado en talud"), DisplayName("Colocar enrocado en talud")] public bool ConEnrocado { get; set; } = true;
        [Category("3. Enrocado en talud"), DisplayName("Espesor automático (2·D50)")] public bool EspesorAuto { get; set; } = false;
        [Category("3. Enrocado en talud"), DisplayName("Espesor del enrocado e (m)")] public double EspesorEnrocado { get; set; } = 1.00;
        [Category("3. Enrocado en talud"), DisplayName("Altura del enrocado: modo")] public ModoAlturaEnrocado ModoAltura { get; set; } = ModoAlturaEnrocado.HastaNameMasResguardo;
        [Category("3. Enrocado en talud"), DisplayName("Altura del enrocado (m)"), Description("Vertical desde el fondo de cauce (si el modo es Dato).")]
        public double AlturaEnrocado { get; set; } = 3.50;
        [Category("3. Enrocado en talud"), DisplayName("Resguardo sobre NAME (m)")] public double Resguardo { get; set; } = 0.50;
        [Category("3. Enrocado en talud"), DisplayName("Ancho de corona del enrocado (m)"), Description("Berma horizontal en la parte superior del enrocado.")]
        public double AnchoCoronaEnrocado { get; set; } = 1.00;

        [Category("4. Uña de enrocado"), DisplayName("Colocar uña")] public bool ConUna { get; set; } = true;
        [Category("4. Uña de enrocado"), DisplayName("Profundidad automática (ds + margen)"), Description("La altura de la uña se recalcula al cambiar la socavación.")]
        public bool UnaAuto { get; set; } = true;
        [Category("4. Uña de enrocado"), DisplayName("Margen sobre la socavación (m)")] public double MargenUna { get; set; } = 0.30;
        [Category("4. Uña de enrocado"), DisplayName("Profundidad de la uña (m)")] public double ProfundidadUna { get; set; } = 1.80;
        [Category("4. Uña de enrocado"), DisplayName("Ancho de base automático (1.5·profundidad)")] public bool AnchoUnaAuto { get; set; } = true;
        [Category("4. Uña de enrocado"), DisplayName("Ancho de base de la uña (m)")] public double AnchoUna { get; set; } = 2.50;
        [Category("4. Uña de enrocado"), DisplayName("Talud de la uña lado río (H:V)")] public double TaludUna { get; set; } = 1.0;

        [Category("5. Filtro y geotextil"), DisplayName("Colocar filtro de grava")] public bool ConGrava { get; set; } = true;
        [Category("5. Filtro y geotextil"), DisplayName("Espesor de grava (m)")] public double EspesorGrava { get; set; } = 0.20;
        [Category("5. Filtro y geotextil"), DisplayName("Colocar geotextil")] public bool ConGeotextil { get; set; } = true;
        [Category("5. Filtro y geotextil"), DisplayName("Tipo de geotextil"), Description("Elija de la lista o escriba uno nuevo (agréguelo con «Agregar geotextil»)."), TypeConverter(typeof(ListaGeotextiles))]
        public string Geotextil { get; set; } = "NT 2500";

        // ---------------------------------------------------------------- derivados
        public double H => CotaCorona - CotaFondo;
        public double D50 => Velocidad * Velocidad / (2 * 9.81 * 0.86 * 0.86 * Math.Max(0.1, GammaRoca - 1.0));   // Isbash, piedra expuesta
        public double E => !ConEnrocado ? 0 : EspesorAuto ? Math.Max(0.30, Math.Ceiling(2 * D50 / 0.05) * 0.05) : EspesorEnrocado;
        public double Du => !ConUna ? 0 : UnaAuto ? Socavacion + MargenUna : ProfundidadUna;
        public double Bu => !ConUna ? 0 : AnchoUnaAuto ? Math.Max(1.0, Math.Ceiling(1.5 * Du / 0.25) * 0.25) : AnchoUna;
        public double G => ConGrava ? EspesorGrava : 0;
        public double Henr
        {
            get
            {
                double h = ModoAltura == ModoAlturaEnrocado.HastaCorona ? H : ModoAltura == ModoAlturaEnrocado.HastaNameMasResguardo ? CotaName + Resguardo - CotaFondo : AlturaEnrocado;
                return Math.Max(0.5, Math.Min(H, h));
            }
        }

        protected override DibujoObra Construir()
        {
            var d = new DibujoObra { Tipo = TipoObra, Titulo = "DETALLE TÍPICO · DIQUE DE PROTECCIÓN RIBEREÑA CON ENROCADO" };
            double zR = TaludRio, zT = TaludTierra, H = this.H, he = ConEnrocado ? Henr : H, du = Du, bu = Bu, e = E, g = G;
            if (H <= 0) { d.Calculo.Add("✖ La cota de corona debe ser mayor que la del fondo."); return d; }

            // superficie de apoyo de la protección (excavación de uña + talud + berma)
            var L0 = new List<P2>();
            if (ConUna) { L0.Add(new P2(-zR * du - bu - TaludUna * du, 0)); L0.Add(new P2(-zR * du - bu, -du)); L0.Add(new P2(-zR * du, -du)); }
            else L0.Add(new P2(0, 0));
            var p4 = new P2(zR * he, he);
            L0.Add(p4);
            double benr = ConEnrocado ? AnchoCoronaEnrocado : 0;
            if (benr > 0) L0.Add(p4 + new P2(benr, 0));
            var pTop = L0[L0.Count - 1];
            int iTalud = ConUna ? 2 : 0;                     // índice de L0 donde empieza el talud

            // cuerpo del dique
            var cuerpo = new List<P2> { new P2(0, 0), p4 };
            if (benr > 0 && he < H - 1e-6) cuerpo.Add(pTop);
            double xc = (he < H - 1e-6 ? pTop.X + zR * (H - he) : pTop.X);
            if (he >= H - 1e-6) xc = p4.X;
            cuerpo.Add(new P2(xc, H));
            cuerpo.Add(new P2(xc + AnchoCorona, H));
            cuerpo.Add(new P2(xc + AnchoCorona + zT * H, 0));
            d.Agregar(new Elemento("Cuerpo del dique", Material.RellenoCompactado, Geo2.Limpiar(cuerpo), true, "Cuerpo de dique: relleno compactado al 95% P.M. en capas de 0.30 m") { EsContorno = true });
            if (Afirmado > 0)
                d.Agregar(new Elemento("Afirmado", Material.Grava, Geo2.Rectangulo(xc, H, AnchoCorona, Afirmado), true, $"Afirmado e = {Fmt.N(Afirmado)} m en corona"));

            // geotextil
            if (ConGeotextil) d.Agregar(new Elemento("Geotextil", Material.Geotextil, L0, false, Geotextiles.Buscar(Geotextil).Descripcion));
            // filtro de grava
            var I = g > 0 ? Geo2.Desfase(L0, g) : new List<P2>(L0);
            if (g > 0) d.Agregar(new Elemento("Filtro de grava", Material.Grava, Geo2.Franja(L0, g), true, $"Filtro de grava e = {Fmt.N(g)} m"));
            // enrocado en talud
            if (ConEnrocado)
            {
                var iTal = I.Skip(iTalud).ToList();
                var banda = Geo2.RecortarY(Geo2.Franja(iTal, e), 0, abajo: false);
                d.Agregar(new Elemento("Enrocado en talud", Material.Enrocado, banda, true, $"Enrocado en talud e = {Fmt.N(e)} m, D50 ≥ {Fmt.N(D50)} m") { EsContorno = true });
            }
            // uña
            List<P2> una = null;
            if (ConUna)
            {
                una = Geo2.RecortarY(new List<P2> { I[0], I[1], I[2], I[3] }, 0, abajo: true);
                d.Agregar(new Elemento("Uña de enrocado", Material.EnrocadoUna, una, true, $"Uña de enrocado: profundidad {Fmt.N(du)} m, base {Fmt.N(bu)} m") { EsContorno = true });
            }

            // terreno, agua
            double xIzq = L0[0].X - 2.5, xDer = xc + AnchoCorona + zT * H + 2.5;
            d.Agregar(new Elemento("Fondo de cauce", Material.Terreno, new List<P2> { new P2(xIzq, 0), new P2(L0[0].X, 0) }, false, "Fondo de cauce"));
            d.Agregar(new Elemento("Terreno lado tierra", Material.Terreno, new List<P2> { new P2(xc + AnchoCorona + zT * H, 0), new P2(xDer, 0) }, false, "Terreno natural"));
            double yName = CotaName - CotaFondo;
            if (yName > 0)
            {
                var caraExt = Geo2.Desfase(L0.Skip(iTalud).ToList(), g + e);
                double xAgua = Geo2.EnY(caraExt[0], caraExt[1], yName).X;
                d.Agregar(new Elemento("NAME", Material.Agua, new List<P2> { new P2(xIzq, yName), new P2(xAgua, yName) }, false, "NAME") { Discontinua = true });
                d.Niveles.Add(new Nivel(new P2(xIzq + 1.0, yName), "NAME " + Fmt.Cota(CotaName), true));
            }
            d.Niveles.Add(new Nivel(new P2(xc + AnchoCorona / 2, H + Afirmado), "Corona " + C(H)));
            d.Niveles.Add(new Nivel(new P2(xIzq + 0.5, 0), "Fondo " + C(0)));
            if (ConUna) d.Niveles.Add(new Nivel(new P2(L0[1].X + bu / 2, -du), "Fondo uña " + C(-du)));
            if (ConEnrocado && he < H) d.Niveles.Add(new Nivel(pTop, "Enrocado " + C(he)));

            // cotas
            if (Acotar)
            {
                d.Cotas.Add(new Cota(new P2(xc, H + Afirmado), new P2(xc + AnchoCorona, H + Afirmado), 0.5, $"Corona = {Fmt.N(AnchoCorona)}"));
                d.Cotas.Add(new Cota(new P2(xDer - 1.0, 0), new P2(xDer - 1.0, H), 0, $"H = {Fmt.N(H)}"));
                if (ConUna)
                {
                    d.Cotas.Add(new Cota(L0[1], L0[2], -0.5, $"Base uña = {Fmt.N(bu)}"));
                    d.Cotas.Add(new Cota(new P2(L0[0].X - 0.6, -du), new P2(L0[0].X - 0.6, 0), 0, $"Uña = {Fmt.N(du)}"));
                }
                if (ConEnrocado)
                {
                    d.Cotas.Add(new Cota(new P2(xIzq + 0.3, 0), new P2(xIzq + 0.3, he), 0, $"Enrocado = {Fmt.N(he)}"));
                    if (benr > 0) d.Cotas.Add(new Cota(p4 + new P2(0, g + e), pTop + new P2(0, g + e), 0.4, $"Berma = {Fmt.N(benr)}"));
                }
            }

            // etiquetas de todos los elementos
            if (Etiquetar)
            {
                // columna de notas sobre el lado río, apiladas HACIA ARRIBA para no tapar la sección
                double paso = Math.Max(0.55, AlturaTexto * 3.2);
                var y0 = H + 1.2; int k = 0;
                foreach (var el in d.Elementos.Where(x => x.Material != Material.Terreno && x.Material != Material.Agua))
                {
                    P2 anc = el.Cerrado ? Geo2.Centroide(el.Puntos) : el.Puntos[Math.Min(el.Puntos.Count - 1, iTalud + 1)];
                    if (el.Material == Material.Geotextil) anc = new P2((L0[iTalud].X + p4.X) / 2, (L0[iTalud].Y + p4.Y) / 2);
                    d.Etiquetas.Add(new Etiqueta(anc, new P2(xIzq - 0.5, y0 + k * paso), el.Descripcion));
                    k++;
                }
                d.Etiquetas.Add(new Etiqueta(new P2(zR * he * 0.5 - 1.2, he * 0.5 + 0.6), new P2(zR * he * 0.5 - 3.0, he * 0.5 + 1.4), $"Z = {Fmt.N(zR, 1)} : 1"));
                d.Etiquetas.Add(new Etiqueta(new P2(xc + AnchoCorona + zT * H * 0.5 + 0.2, H * 0.5), new P2(xc + AnchoCorona + zT * H * 0.5 + 1.8, H * 0.5 + 1.0), $"Z = {Fmt.N(zT, 1)} : 1"));
            }

            // cálculo y verificaciones
            double bl = CotaCorona - CotaName;
            d.Calculo.Add($"Altura del dique H = {Fmt.N(H)} m · corona {Fmt.N(AnchoCorona)} m · taludes {Fmt.N(zR, 1)}:1 (río) y {Fmt.N(zT, 1)}:1 (tierra)");
            d.Calculo.Add($"Isbash: D50 = V²/(2g·C²·Δ) = {Fmt.N(D50, 3)} m (V = {Fmt.N(Velocidad)} m/s, C = 0.86, Δ = {Fmt.N(GammaRoca - 1, 2)})");
            d.Calculo.Add($"Enrocado: e = {Fmt.N(e)} m · altura {Fmt.N(he)} m (cota {C(he)}) · berma {Fmt.N(benr)} m");
            if (ConUna) d.Calculo.Add($"Uña: profundidad = {(UnaAuto ? $"ds {Fmt.N(Socavacion)} + {Fmt.N(MargenUna)} = " : "")}{Fmt.N(du)} m · base = {Fmt.N(bu)} m");
            d.Verificaciones.Add(new Verificacion("BL", bl, BordeLibreMin, bl >= BordeLibreMin, $"Borde libre {Fmt.N(bl)} m ≥ {Fmt.N(BordeLibreMin)} m"));
            if (ConEnrocado)
            {
                d.Verificaciones.Add(new Verificacion("e", e, 2 * D50, e >= 2 * D50 - 1e-6, $"Espesor {Fmt.N(e)} m ≥ 2·D50 = {Fmt.N(2 * D50)} m"));
                d.Verificaciones.Add(new Verificacion("Henr", he, yName, he >= yName, $"Enrocado hasta {C(he)} ≥ NAME {Fmt.Cota(CotaName)}"));
                d.Verificaciones.Add(new Verificacion("talud", zR, 1.5, zR >= 1.5, $"Talud del enrocado {Fmt.N(zR, 1)}:1 ≥ 1.5:1", true));
            }
            if (ConUna) d.Verificaciones.Add(new Verificacion("uña", du, Socavacion, du >= Socavacion, $"Uña {Fmt.N(du)} m ≥ socavación {Fmt.N(Socavacion)} m"));

            // metrados
            foreach (var el in d.Elementos.Where(x => x.Cerrado))
                d.Metrados.Add(new FilaMetrado(el.Nombre, el.Area, "m³"));
            if (ConGeotextil) d.Metrados.Add(new FilaMetrado($"Geotextil {Geotextil} (+10% traslapes)", Geo2.Longitud(L0, false) * 1.10, "m²"));
            if (ConUna) d.Metrados.Add(new FilaMetrado("Excavación de uña", Math.Abs(Geo2.AreaFirmada(new List<P2> { L0[0], L0[1], L0[2], new P2(0, 0) })), "m³"));
            d.Metrados.Add(new FilaMetrado("Perfilado y compactación de talud lado río", Math.Sqrt(1 + zR * zR) * he, "m²"));
            return d;
        }
    }
}

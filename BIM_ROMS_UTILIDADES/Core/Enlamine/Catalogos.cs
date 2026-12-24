// =====================================================================================
//  Catálogos del Enlamine: 12 membretes, 12 nortes, 12 planos de ubicación, 12 estilos de texto,
//  capas normalizadas, fuentes y bloques. Sin dependencias de AutoCAD (lo usa también la vista previa WPF).
// =====================================================================================
using System.Collections.Generic;
using System.Linq;

namespace BimRomsSanea.Enlamine.Core
{
    /// <summary>Capas del módulo: nombre, color ACI, grosor (centésimas de mm) y si se imprime.</summary>
    public static class CapasEnlamine
    {
        public const string Numeracion = "NUMERACION_ROMS";
        public const string AcotLote = "ACOT_LOTE_INTERIOR";
        public const string Membrete = "LAMINA_MEMBRETE";
        public const string Leyenda = "LAMINA_LEYENDA";
        public const string Grilla = "GRILLA_UTM";
        public const string Cuadros = "CUADROS_TECNICOS";
        public const string Marco = "LAMINA_MARCO";
        public const string Norte = "LAMINA_NORTE";
        public const string Ubicacion = "LAMINA_UBICACION";
        public const string Ventanas = "LAMINA_VENTANAS";   // no imprimible

        public static readonly (string nombre, short aci, int grosor, bool imprime)[] Todas =
        {
            (Numeracion, 1, 25, true), (AcotLote, 3, 18, true), (Membrete, 7, 35, true), (Leyenda, 7, 18, true),
            (Grilla, 8, 13, true), (Cuadros, 7, 18, true), (Marco, 7, 50, true), (Norte, 7, 25, true),
            (Ubicacion, 8, 13, true), (Ventanas, 6, 9, false)
        };

        /// <summary>Capas de origen típicas para seleccionar lotes.</summary>
        public static readonly string[] CapasLote = { "LOTE", "MANZANA", "PARCELA", "DME_PLATAFORMA" };
    }

    /// <summary>Fuentes permitidas del módulo.</summary>
    public static class FuentesEnlamine
    {
        public const string EstiloRomans = "ROMS_ROMANS";       // romans.shx
        public const string EstiloArial = "ROMS_ARIAL";         // Arial
        public const string EstiloArialBlack = "ROMS_ARIAL_BLACK"; // Arial Black
        public static readonly (string estilo, string archivo, string ttf, double ancho)[] Estilos =
        {
            (EstiloRomans, "romans.shx", null, 0.85),
            (EstiloArial, "arial.ttf", "Arial", 1.0),
            (EstiloArialBlack, "ariblk.ttf", "Arial Black", 1.0),
        };
    }

    /// <summary>Estilo de membrete (lámina completa: marco + columna derecha + rótulo).</summary>
    public class EstiloMembrete
    {
        public int Id; public string Nombre; public string Descripcion;
        public short AciPrincipal, AciAcento, AciTexto;     // colores ACI
        public string Hex1, Hex2;                            // colores de vista previa (WPF)
        public string FuenteTitulo, FuenteTexto;
        public bool FranjaSuperiorTitulo, MarcoDoble, RellenoCabeceras, LogoCirculo, Compacto;
        public string Rotulo = "MEMBRETE";
        public string Codigo => $"ROMS_MBR_{Id:00}";
    }

    public class EstiloNorte
    {
        public int Id; public string Nombre; public string Descripcion;
        public string Codigo => $"ROMS_NORTE_{Id:00}";
    }

    public class EstiloUbicacion
    {
        public int Id; public string Nombre; public string Descripcion;
        public string HexRelleno, HexResalte;
        public short AciRelleno, AciResalte, AciBorde;
        public bool TresNiveles = true;       // Perú → Departamento → Provincia/Distrito
        public bool ConCuadroFactor = true;   // cuadro con zona UTM, k, convergencia
        public bool ViewportSecundario;       // ventana secundaria a 1/5000…1/25000
        public int EscalaSecundaria = 10000;
    }

    public enum ModoTexto
    {
        Horizontal = 1, AlineadoLegible, Perpendicular, CentroideCirculo, TramoArribaLongitudAbajo, MLeaderAuto,
        MascaraFondo, Compacto080, Expandido115, Anotativo, CajaTexto, AutoAlineadoViewport
    }

    public class EstiloTexto
    {
        public ModoTexto Modo; public string Nombre; public string Descripcion; public string Capa; public string Fuente;
        public double FactorAncho = 1.0; public double AlturaMm = 2.5;
        public int Id => (int)Modo;
    }

    public static class Catalogos
    {
        public static readonly List<EstiloMembrete> Membretes = new List<EstiloMembrete>
        {
            M(1, "Corporativo Azul", "Azul BIM_ROMS, cabeceras rellenas, logotipo circular.", 5, 4, 7, "#1E3A8A", "#3B82F6", true, false, true, true),
            M(2, "Expediente Técnico", "Sobrio blanco y negro, marco doble, apto para expedientes del Estado.", 7, 8, 7, "#111827", "#6B7280", false, true, false, false),
            M(3, "Catastral SUNARP", "Rótulo tipo plano perimétrico / ubicación para inscripción registral.", 1, 8, 7, "#7F1D1D", "#DC2626", true, true, false, false),
            M(4, "Habilitación Urbana", "Verde urbanismo, cuadro de áreas destacado.", 3, 96, 7, "#14532D", "#22C55E", true, false, true, false),
            M(5, "Minimalista Horizontal", "Líneas finas, sin rellenos, tipografía Arial.", 8, 9, 7, "#374151", "#9CA3AF", false, false, false, false),
            M(6, "Vial DG-2018", "Amarillo vial, rótulo de progresivas y tramo.", 2, 40, 7, "#854D0E", "#EAB308", true, false, true, false),
            M(7, "Hidráulico / Diques", "Celeste hidráulico, leyenda de cauces y diques.", 4, 140, 7, "#0C4A6E", "#06B6D4", true, false, true, false),
            M(8, "Topográfico GNSS", "Naranja topografía, cuadro de puntos GNSS y precisión.", 30, 32, 7, "#9A3412", "#F97316", true, false, true, true),
            M(9, "Peritaje / Replanteo", "Morado pericial, campos de juzgado y expediente.", 6, 216, 7, "#581C87", "#A855F7", false, true, true, false),
            M(10, "Académico HMX", "HMX Ingeniería & Capacitación: rótulo de curso y alumno.", 150, 154, 7, "#155E75", "#22D3EE", true, false, true, true),
            M(11, "Gerencial Oscuro / Ámbar", "Cabeceras oscuras con acento ámbar (imprime en gris).", 250, 40, 7, "#1F2937", "#F59E0B", true, false, true, true),
            M(12, "Compacto A4", "Rótulo reducido para A4 y A3: todo en una franja.", 7, 8, 7, "#0F172A", "#64748B", false, false, false, false, compacto: true),
        };

        static EstiloMembrete M(int id, string n, string d, short p, short a, short t, string h1, string h2, bool franja, bool doble, bool relleno, bool logo, bool compacto = false) =>
            new EstiloMembrete
            {
                Id = id, Nombre = n, Descripcion = d, AciPrincipal = p, AciAcento = a, AciTexto = t, Hex1 = h1, Hex2 = h2,
                FranjaSuperiorTitulo = franja, MarcoDoble = doble, RellenoCabeceras = relleno, LogoCirculo = logo, Compacto = compacto,
                FuenteTitulo = id == 5 ? FuentesEnlamine.EstiloArial : FuentesEnlamine.EstiloArialBlack,
                FuenteTexto = id == 2 || id == 3 ? FuentesEnlamine.EstiloRomans : FuentesEnlamine.EstiloArial
            };

        public static readonly List<EstiloNorte> Nortes = new List<EstiloNorte>
        {
            N(1, "Flecha simple", "Flecha negra con N."), N(2, "Rosa de 4 puntas", "Rosa de los vientos de 4 rumbos."),
            N(3, "Rosa de 8 puntas", "Rosa de 8 rumbos con N, S, E, W."), N(4, "Topográfico bicolor", "Flecha partida mitad sólida."),
            N(5, "Geodésico 0–360°", "Círculo graduado cada 10° con flecha."), N(6, "Arquitectónico", "Círculo con flecha triangular."),
            N(7, "SUNARP", "Norte de planos registrales: flecha y círculo doble."), N(8, "Vial", "Flecha estilizada para planos viales."),
            N(9, "Magnético + Cuadrícula", "NC y NM con convergencia/declinación anotadas."), N(10, "BIM_ROMS cian", "Diseño de marca BIM_ROMS."),
            N(11, "Compacto A4", "Flecha pequeña para láminas A4."), N(12, "Brújula náutica", "Rosa náutica con anillo exterior."),
        };
        static EstiloNorte N(int id, string n, string d) => new EstiloNorte { Id = id, Nombre = n, Descripcion = d };

        public static readonly List<EstiloUbicacion> Ubicaciones = new List<EstiloUbicacion>
        {
            U(1, "Clásico gris", "Perú gris, departamento resaltado en rojo.", "#E5E7EB", "#DC2626", 254, 1, 8),
            U(2, "Institucional azul", "Tonos azules con resalte amarillo.", "#DBEAFE", "#F59E0B", 151, 40, 5),
            U(3, "SUNARP", "Blanco y negro con trama para inscripción registral.", "#FFFFFF", "#111827", 7, 250, 7),
            U(4, "Verde urbano", "Ideal para habilitaciones urbanas.", "#DCFCE7", "#16A34A", 72, 3, 94),
            U(5, "Minimalista", "Solo contornos finos y resalte con trama.", "#FFFFFF", "#374151", 7, 8, 8),
            U(6, "Vial", "Ocre con resalte naranja.", "#FEF3C7", "#EA580C", 51, 30, 42),
            U(7, "Hidrográfico", "Celeste con resalte azul marino.", "#E0F2FE", "#1E3A8A", 131, 5, 150),
            U(8, "Topográfico", "Arena con resalte naranja y cuadro de zona UTM.", "#FFEDD5", "#C2410C", 41, 30, 32),
            U(9, "Pericial", "Lila con resalte morado.", "#F3E8FF", "#7E22CE", 211, 6, 216),
            U(10, "Académico HMX", "Cian con resalte turquesa.", "#CFFAFE", "#0E7490", 131, 4, 150),
            U(11, "Oscuro / ámbar", "Gris oscuro con resalte ámbar.", "#374151", "#F59E0B", 250, 40, 8),
            U(12, "Compacto + ventana 1/10000", "Mapa pequeño y ventana secundaria del entorno.", "#F1F5F9", "#DC2626", 254, 1, 8, vp: true),
        };
        static EstiloUbicacion U(int id, string n, string d, string h1, string h2, short a1, short a2, short ab, bool vp = false) =>
            new EstiloUbicacion { Id = id, Nombre = n, Descripcion = d, HexRelleno = h1, HexResalte = h2, AciRelleno = a1, AciResalte = a2, AciBorde = ab, ViewportSecundario = vp };

        public static readonly List<EstiloTexto> Textos = new List<EstiloTexto>
        {
            T(ModoTexto.Horizontal, "Horizontal", "Textos siempre horizontales en la lámina.", CapasEnlamine.AcotLote, FuentesEnlamine.EstiloRomans),
            T(ModoTexto.AlineadoLegible, "Alineado legible", "Paralelo al lado, nunca de cabeza.", CapasEnlamine.AcotLote, FuentesEnlamine.EstiloRomans),
            T(ModoTexto.Perpendicular, "Perpendicular", "Perpendicular al lado, hacia fuera.", CapasEnlamine.AcotLote, FuentesEnlamine.EstiloRomans),
            T(ModoTexto.CentroideCirculo, "Centroide + círculo (ARIAL BLACK)", "Número de lote en el centroide dentro de un círculo.", CapasEnlamine.Numeracion, FuentesEnlamine.EstiloArialBlack, 1, 3.5),
            T(ModoTexto.TramoArribaLongitudAbajo, "Tramo arriba / longitud abajo", "Nombre del tramo (A-B) sobre la línea y longitud debajo.", CapasEnlamine.AcotLote, FuentesEnlamine.EstiloRomans),
            T(ModoTexto.MLeaderAuto, "MLeader automático", "Directriz múltiple al centroide con área y perímetro.", CapasEnlamine.Numeracion, FuentesEnlamine.EstiloArial),
            T(ModoTexto.MascaraFondo, "Máscara de fondo", "MText con máscara de fondo (oculta líneas debajo).", CapasEnlamine.AcotLote, FuentesEnlamine.EstiloArial),
            T(ModoTexto.Compacto080, "Compacto 0.80", "Factor de anchura 0.80 para lados cortos.", CapasEnlamine.AcotLote, FuentesEnlamine.EstiloRomans, 0.80),
            T(ModoTexto.Expandido115, "Expandido 1.15", "Factor de anchura 1.15 para láminas grandes.", CapasEnlamine.AcotLote, FuentesEnlamine.EstiloRomans, 1.15),
            T(ModoTexto.Anotativo, "Anotativo", "Texto anotativo: misma altura impresa en todas las escalas.", CapasEnlamine.AcotLote, FuentesEnlamine.EstiloArial),
            T(ModoTexto.CajaTexto, "Caja de texto", "Datos del lote en un recuadro junto al centroide.", CapasEnlamine.Cuadros, FuentesEnlamine.EstiloArial),
            T(ModoTexto.AutoAlineadoViewport, "Auto-alineado al viewport rotado", "Horizontal respecto a la lámina aunque la vista esté girada.", CapasEnlamine.AcotLote, FuentesEnlamine.EstiloRomans),
        };
        static EstiloTexto T(ModoTexto m, string n, string d, string capa, string fuente, double ancho = 1.0, double alt = 2.0) =>
            new EstiloTexto { Modo = m, Nombre = n, Descripcion = d, Capa = capa, Fuente = fuente, FactorAncho = ancho, AlturaMm = alt };

        public static readonly List<DisenoEtiqueta> DisenosEtiqueta = new List<DisenoEtiqueta>
        {
            D(1, "Clásico rojo / verde", 1, 3, 254, 151, 70, true, "#DC2626", "#16A34A", "#F3F4F6", "#7DD3FC", "#1D4ED8", 4, 2),
            D(2, "Catastral negro", 7, 7, 255, 254, 85, false, "#111827", "#111827", "#FFFFFF", "#E5E7EB", "#111827", 4, 5),
            D(3, "Azul institucional", 5, 150, 254, 151, 75, true, "#1D4ED8", "#0369A1", "#EFF6FF", "#BFDBFE", "#1E3A8A", 4, 2),
            D(4, "Urbano verde", 94, 3, 254, 72, 65, true, "#166534", "#15803D", "#F0FDF4", "#BBF7D0", "#14532D", 4, 2, 11),
            D(5, "Vial ámbar", 30, 40, 254, 51, 70, true, "#EA580C", "#B45309", "#FFFBEB", "#FDE68A", "#92400E", 4, 5),
            D(6, "Hidráulico cian", 150, 4, 254, 131, 70, true, "#0E7490", "#0891B2", "#ECFEFF", "#A5F3FC", "#155E75", 4, 2),
            D(7, "Topográfico naranja", 30, 1, 254, 41, 70, true, "#C2410C", "#DC2626", "#FFF7ED", "#FED7AA", "#9A3412", 4, 5, 3),
            D(8, "Pericial morado", 6, 216, 254, 211, 70, true, "#7E22CE", "#9333EA", "#FAF5FF", "#E9D5FF", "#581C87", 4, 7),
            D(9, "Alto contraste", 1, 5, 7, 254, 80, true, "#FF0000", "#0000FF", "#FFFFFF", "#D1D5DB", "#000000", 4, 7),
            D(10, "Académico HMX", 4, 150, 254, 131, 65, true, "#0891B2", "#0E7490", "#F0F9FF", "#CFFAFE", "#155E75", 4, 6),
            D(11, "Gerencial ámbar", 40, 30, 250, 252, 60, true, "#F59E0B", "#EA580C", "#374151", "#9CA3AF", "#1F2937", 4, 12),
            D(12, "Minimal sin relleno", 7, 8, 255, 254, 90, false, "#111827", "#6B7280", "#FFFFFF", "#F3F4F6", "#374151", 4, 8),
        };
        static DisenoEtiqueta D(int id, string n, short num, short txt, short masc, short rell, int tr, bool r,
            string hn, string ht, string hm, string hr, string hl, params int[] textos) =>
            new DisenoEtiqueta { Id = id, Nombre = n, AciNumeros = num, AciTextos = txt, AciMascara = masc, AciRelleno = rell, Transparencia = tr, Relleno = r,
                HexNumeros = hn, HexTextos = ht, HexMascara = hm, HexRelleno = hr, HexLinea = hl, Textos = textos };
        public static DisenoEtiqueta Diseno(int id) => DisenosEtiqueta.FirstOrDefault(d => d.Id == id) ?? DisenosEtiqueta[0];

        public static EstiloMembrete Membrete(int id) => Membretes.FirstOrDefault(m => m.Id == id) ?? Membretes[0];
        public static EstiloNorte Norte(int id) => Nortes.FirstOrDefault(m => m.Id == id) ?? Nortes[0];
        public static EstiloUbicacion Ubicacion(int id) => Ubicaciones.FirstOrDefault(m => m.Id == id) ?? Ubicaciones[0];
        public static EstiloTexto Texto(int id) => Textos.FirstOrDefault(m => m.Id == id) ?? Textos[0];
    }

    /// <summary>Datos del proyecto que llenan los atributos del membrete.</summary>
    public class DatosProyecto
    {
        public string Proyecto = "PROYECTO", Propietario = "PROPIETARIO", Ubicacion = "", Departamento = "", Provincia = "", Distrito = "";
        public string Plano = "PLANO PERIMÉTRICO Y DE UBICACIÓN", Lamina = "LT-01", Fecha = System.DateTime.Today.ToString("dd/MM/yyyy");
        public string Profesional = Autor.Nombre, Cip = Autor.Cip, Dibujo = Autor.Marca, Revision = "0";
        public int ZonaUtm = 17; public string Datum = "WGS84";
        public int Lamina_N = 1, Laminas_Total = 1;
        public string LaminaXdeY => $"{Lamina_N} de {Laminas_Total}";
    }

    /// <summary>Opciones completas del enlamine (las arma la ventana WPF o los valores por defecto).</summary>
    public class OpcionesEnlamine
    {
        public int Membrete = 1, Norte = 10, Ubicacion = 1;
        public string Formato = "AUTO"; public Orientacion Orient = Orientacion.Horizontal;
        public int EscalaFija = 0;              // 0 = automática
        public double Margen = 0.12;            // 10–15 %
        public bool GirarVista = true, Grilla = true, GrillaCruces = true, GrillaEtiquetasExternas = true;
        public double GrillaEspaciamiento = 0;  // 0 = automático
        public List<int> Textos = new List<int> { 4, 2 };
        public bool Lote = false;               // un layout por lote
        public bool ExportarPdf = false, ExportarExcel = false;
        public string PrefijoLayout = "LAMINA_", PrefijoLote = "LT-";
        public string CapasSeleccion = string.Join(",", CapasEnlamine.CapasLote);
        public DatosProyecto Datos = new DatosProyecto();
        public bool ViewportSecundario = false; public int EscalaSecundaria = 10000;

        // Colores y transparencia (pedido del usuario: números y letras con color propio, legibles sobre fondo blanco)
        public short AciNumeros = 1;            // rojo: número de lote / vértice
        public short AciTextos = 3;             // verde: longitudes y tramos
        public short AciMascara = 254;          // gris claro detrás de los textos (máscara de fondo)
        public bool RellenoLotes = true;        // sombreado sólido del lote
        public short AciRelleno = 151;          // celeste
        public int TransparenciaRelleno = 70;   // 0 = opaco … 90 = casi invisible (%)
        public int DisenoEtiquetas = 1;         // 1..12 (ver Catalogos.DisenosEtiqueta)
    }

    /// <summary>
    /// 12 diseños de etiquetado (cómo queda el lote en la lámina): combinan colores de números, textos,
    /// máscara, relleno y transparencia. Se ven en la galería de la ventana y se aplican con un clic.
    /// </summary>
    public class DisenoEtiqueta
    {
        public int Id; public string Nombre;
        public short AciNumeros, AciTextos, AciMascara, AciRelleno; public int Transparencia; public bool Relleno;
        public string HexNumeros, HexTextos, HexMascara, HexRelleno, HexLinea;
        public int[] Textos;   // estilos de texto (ModoTexto) que activa
        public void Aplicar(OpcionesEnlamine o)
        {
            o.AciNumeros = AciNumeros; o.AciTextos = AciTextos; o.AciMascara = AciMascara; o.AciRelleno = AciRelleno;
            o.TransparenciaRelleno = Transparencia; o.RellenoLotes = Relleno; o.Textos = Textos.ToList(); o.DisenoEtiquetas = Id;
        }
    }
}

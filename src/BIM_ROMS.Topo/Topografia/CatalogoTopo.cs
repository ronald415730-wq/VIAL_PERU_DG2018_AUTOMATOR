// =====================================================================================
//  Catálogo único de los 15 comandos de BIM_ROMS Topografía: lo usan la cinta, el menú
//  desplegable, la ventana BR_TOPO y la pestaña 10 de BIM_ROMS_C3D.
// =====================================================================================
using System;
using System.Linq;

namespace VialPeru.Plugin.Topo
{
    public sealed class ComandoTopo
    {
        public string Comando { get; }
        public string Texto { get; }
        public string Corto { get; }
        public string Ayuda { get; }
        public ComandoTopo(string comando, string texto, string corto, string ayuda)
        { Comando = comando; Texto = texto; Corto = corto; Ayuda = ayuda; }
        /// <summary>Texto del menú, como en el menú original: "Suite Maestra Automática (TOPOPOLIG)".</summary>
        public string TextoMenu => $"{Texto} ({Comando})";
    }

    public sealed class GrupoTopo
    {
        public int Indice { get; }
        public string Titulo { get; }
        public ComandoTopo[] Comandos { get; }
        public GrupoTopo(int indice, string titulo, params ComandoTopo[] comandos) { Indice = indice; Titulo = titulo; Comandos = comandos; }
    }

    public static class CatalogoTopo
    {
        public const string Nombre = "BIM_ROMS Topografía";

        public static readonly GrupoTopo[] Grupos =
        {
            new GrupoTopo(1, "Poligonales, Curvas y Replanteo",
                new ComandoTopo("TOPOPOLIG", "Suite Maestra Automática", "Suite\nMaestra",
                    "Una o varias poligonales abiertas o cerradas: círculos achurados en vértices, nombres en Arial Black, cotas de distancia, ángulos internos en G-M-S, achurado, resumen de área/perímetro/ha en el centro, cuadros en el modelo y Excel."),
                new ComandoTopo("TRAZAPOL", "Trazar Poligonal por Azimut/Rumbo", "Trazar\nAz/Rumbo",
                    "Dibuja la poligonal ingresando azimut (o rumbo N45°30'15\"E) y distancia por tramo. Informa el error de cierre."),
                new ComandoTopo("POLIG", "Acotar Poligonal y Cuadro", "Acotar y\nCuadro",
                    "Acota vértices, distancias y ángulos y dibuja el cuadro de datos técnicos (sin achurado ni Excel)."),
                new ComandoTopo("ACOTACURVA", "Acotar Longitud de Arco en Curva", "Acotar\nCurva",
                    "Cota de longitud de arco en arcos y tramos curvos de polilínea, con R, L, Δ y cuerda."),
                new ComandoTopo("BOWDITCH", "Compensar Poligonal Bowditch", "Bowditch",
                    "Compensa una poligonal medida por el método de Bowditch: error de cierre, precisión 1/N, correcciones, poligonal compensada y cuadro."),
                new ComandoTopo("REPLANTEO", "Planilla de Replanteo Estación Total", "Replanteo\nEst. Total",
                    "Desde una estación y una referencia (o el norte) calcula azimut, ángulo horizontal y distancia a cada punto, con radiales, cuadro y Excel.")),
            new GrupoTopo(2, "Cartografía y Láminas ISO",
                new ComandoTopo("GRILLAUTM", "Grilla de Coordenadas UTM", "Grilla\nUTM",
                    "Cuadrícula UTM con líneas o cruces y rótulos E/N en los bordes."),
                new ComandoTopo("NORTESC", "Norte Magnético y Escala Gráfica", "Norte y\nEscala",
                    "Símbolo de norte geográfico y magnético (declinación) y escala gráfica a la escala del plano."),
                new ComandoTopo("LEYENDA", "Cuadro de Leyenda Topográfica", "Leyenda",
                    "Leyenda con una muestra (línea, achurado, punto o texto) por cada capa usada."),
                new ComandoTopo("MEMBRETE", "Marco ISO A1/A3 y Membrete CIP", "Marco\nISO CIP",
                    "Marco ISO A0 a A4 con membrete del profesional (Reg. CIP) a escala en el modelo."),
                new ComandoTopo("AUTOLAYOUT", "Crear Layout Automático con Viewport", "Layout\nAuto",
                    "Crea el layout con papel ISO (DWG To PDF), el marco con membrete y la ventana a escala, bloqueada.")),
            new GrupoTopo(3, "GNSS, Google Earth y Memorias Word",
                new ComandoTopo("IMPORTCSV", "Importar Puntos Campo CSV", "Importar\nCSV",
                    "Importa PNEZD/PENZD/NEZ... (coma, punto y coma, tabulación o espacios) como puntos COGO en Civil 3D o puntos con número, cota y descripción en AutoCAD."),
                new ComandoTopo("EXPORTGNSS", "Exportar Puntos Colectora GNSS", "Exportar\nGNSS",
                    "Exporta puntos y vértices a CSV (PENZD, PNEZD o latitud/longitud WGS84) para la colectora o la estación total."),
                new ComandoTopo("EXPORTKML", "Exportar Poligonal a Google Earth KML", "Google\nEarth",
                    "Convierte poligonales y puntos de UTM a WGS84 y genera el KML con área, perímetro y vértices."),
                new ComandoTopo("MEMORIAWORD", "Generar Memoria Descriptiva Word", "Memoria\nWord",
                    "Memoria descriptiva .docx: generalidades, ubicación, datum, linderos por el Norte/Este/Sur/Oeste, área, perímetro, cuadro técnico y firma CIP.")),
        };

        public static ComandoTopo Buscar(string comando) =>
            Grupos.SelectMany(g => g.Comandos).FirstOrDefault(c => string.Equals(c.Comando, comando, StringComparison.OrdinalIgnoreCase));
    }
}

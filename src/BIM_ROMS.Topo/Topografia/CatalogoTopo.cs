// =====================================================================================
//  Catálogo único de los comandos de BIM_ROMS_UTILIDADES: lo usan la cinta, el menú
//  desplegable, la ventana BR_TOPO y la pestaña 10 de BIM_ROMS_CARRETERAS.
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
        public const string Nombre = "BIM_ROMS_UTILIDADES";

        public static readonly GrupoTopo[] Grupos =
        {
            new GrupoTopo(1, "Poligonales, Curvas y Replanteo",
                new ComandoTopo("TOPOPOLIG", "Suite Maestra Automática", "Suite\nMaestra",
                    "Abre la ventana con vista previa en vivo y los estilos A-F y personales (todas las opciones editables: colores ACI/RGB, 10 fuentes, tipos y grosores de línea, ON/OFF por elemento). Aplicar: vértices, ángulos G-M-S, distancias, achurado, resumen, cuadros y Excel. Línea de comandos: -TOPOPOLIG."),
                new ComandoTopo("TRAZAPOL", "Trazar Poligonal por Azimut/Rumbo", "Trazar\nAz/Rumbo",
                    "Dibuja la poligonal ingresando azimut (o rumbo N45°30'15\"E) y distancia por tramo. Informa el error de cierre."),
                new ComandoTopo("POLIG", "Acotar Poligonal y Cuadro", "Acotar y\nCuadro",
                    "Misma ventana de estilos en modo \"solo acotar y cuadro\" (sin achurado ni Excel). Línea de comandos: -POLIG."),
                new ComandoTopo("ACOTACURVA", "Acotar Longitud de Arco en Curva", "Acotar\nCurva",
                    "Cota de longitud de arco en arcos y tramos curvos de polilínea, con R, L, Δ y cuerda."),
                new ComandoTopo("BOWDITCH", "Compensar Poligonal Bowditch", "Bowditch",
                    "Ventana de compensación: libreta de campo (ángulos G-M-S y lados) o polilínea, 4 métodos (Bowditch, Tránsito, Crandall, mínimos cuadrados), tolerancias, comparación, poligonal compensada anotada, cuadro y Excel. Línea de comandos: -BOWDITCH."),
                new ComandoTopo("BR_TOPOREAP", "Reaplicar estilo a poligonales anotadas", "Reaplicar\nestilo",
                    "Vuelve a dibujar todas las poligonales ya anotadas por BIM_ROMS con el estilo de poligonal activo (cambie el estilo en TOPOPOLIG y reaplique)."),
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
                    "Crea el layout con papel ISO (DWG To PDF), el marco con membrete y la ventana a escala, bloqueada."),
                new ComandoTopo("LAMINAAUTO", "Láminas automáticas por lote", "Láminas\nauto",
                    "Seleccione uno o varios predios (o toda una capa) y genera una lámina por predio con las opciones del plano perimétrico: formato y escala automáticos, giro de mejor ajuste, grilla, norte, cuadro técnico, ubicación (viewport o mapa del Perú con ubigeo) y membrete."),
                new ComandoTopo("LAMINAVIAL", "Láminas de carretera a lo largo del eje", "Láminas\nvía",
                    "Seleccione el eje (polilínea o alineamiento de Civil 3D) y crea las láminas de planta a lo largo de la vía: viewport girado por tramo, progresivas, líneas de corte, grilla, norte, escala gráfica, plano clave o mapa del Perú y membrete con el distrito de cada tramo."),
                new ComandoTopo("PLANOPERIMETRICO", "Plano Perimétrico A3-A2-A1", "Plano\nperimétrico",
                    "Ventana para el plano perimétrico y de ubicación: vértices, marcadores, cotas, ángulos y hatch del predio; layout A3/A2/A1 con viewports girables, grilla de coordenadas, norte, cuadro de datos técnicos (3 formatos), membrete editable, centroide y leyenda.")),
            new GrupoTopo(3, "GNSS, Google Earth y Memorias Word",
                new ComandoTopo("IMPORTCSV", "Importar Puntos Campo CSV", "Importar\nCSV",
                    "Importa PNEZD/PENZD/NEZ... (coma, punto y coma, tabulación o espacios) como puntos COGO en Civil 3D o puntos con número, cota y descripción en AutoCAD."),
                new ComandoTopo("EXPORTGNSS", "Exportar Puntos Colectora GNSS", "Exportar\nGNSS",
                    "Exporta puntos y vértices a CSV (PENZD, PNEZD o latitud/longitud WGS84) para la colectora o la estación total."),
                new ComandoTopo("EXPORTKML", "Exportar Poligonal a Google Earth KML", "Google\nEarth",
                    "Convierte poligonales y puntos de UTM a WGS84 y genera el KML con área, perímetro y vértices."),
                new ComandoTopo("MEMORIAWORD", "Generar Memoria Descriptiva Word", "Memoria\nWord",
                    "Memoria descriptiva completa .docx: portada, índice, definición, objetivos, base legal, antecedentes, ubicación con croquis (grilla UTM, norte geográfico y magnético, escala gráfica), sistema de referencia, metodología, equipos de precisión, materiales, personal, linderos, área, cuadro técnico, conclusiones, firma CIP y anexos (certificados de calibración, panel fotográfico, memoria de cálculo y planos)."),
                new ComandoTopo("MEMORIACALCULO", "Generar Memoria de Cálculo Word", "Memoria\ncálculo",
                    "Memoria de cálculo .docx: coordenadas UTM y geográficas, ángulos internos con comprobación, azimuts, rumbos, proyecciones, área por Gauss, factores de escala y elevación, distancias y área topográficas.")),
            new GrupoTopo(4, "Poligonal ROMS: estilos, cuadros, Excel y memorias",
                new ComandoTopo("BR_POLIGONA", "Poligonal ROMS (formulario de estilos)", "Poligonal\nROMS",
                    "Ventana no modal con vista previa: 4 estilos de ángulo, 4 de tramo, 4 de vértice/MLeader, 6 resúmenes, 6 cuadros, 4 membretes, 4 memorias, 3 informes y 4 temas de Excel."),
                new ComandoTopo("BR_POLDIB", "Dibujar poligonal con el estilo elegido", "Dibujar\nestilo",
                    "Sectores de ángulo sombreados, cotas angulares en G-M-S, nodos, etiquetas de vértice y de tramo según el estilo activo."),
                new ComandoTopo("BR_POLREAP", "Reaplicar estilo a poligonales dibujadas", "Reaplicar\nestilo",
                    "Vuelve a dibujar las anotaciones de las poligonales elegidas con el estilo actual."),
                new ComandoTopo("BR_POLBOR", "Borrar anotaciones de la poligonal", "Borrar\nanotac.",
                    "Elimina ángulos, nodos, etiquetas, resumen y cuadro creados por la suite para las poligonales elegidas."),
                new ComandoTopo("BR_POLRES", "Resumen de área en el centroide", "Resumen\ncentroide",
                    "Uno de los 6 estilos de resumen (minimalista, corporativo, KPI, sello catastral, cebra, ejecutivo) en el centroide."),
                new ComandoTopo("BR_POLCUADRO", "Cuadro técnico (6 modelos)", "Cuadro\n6 modelos",
                    "Cuadro clásico, SUNARP, 3D, geodésico GNSS, alcantarillado o ejecutivo con curvas, como tabla de AutoCAD."),
                new ComandoTopo("BR_POLLAM", "Lámina ISO A1-A4 con membrete", "Lámina\nISO",
                    "Layout ISO A1 a A4 con DWG To PDF.pc3, ventana a escala y uno de los 4 membretes."),
                new ComandoTopo("BR_POLXLS", "Excel con fórmulas vivas (4 temas)", "Excel\n4 temas",
                    "Hojas Resumen, Cuadro Construcción, Cálculo Compensación (Bowditch/Tránsito/Crandall) y PNEZD, con gráfico XY."),
                new ComandoTopo("BR_POLCSV", "Exportar cuadro a CSV", "CSV",
                    "Exporta las columnas del modelo de cuadro elegido a CSV separado por punto y coma."),
                new ComandoTopo("BR_POLMEM", "Memoria descriptiva Word (4 tipos)", "Memoria\n4 tipos",
                    "SUNARP, subdivisión, levantamiento/GNSS o alcantarillado/vías, con linderos y cuadro."),
                new ComandoTopo("BR_POLINF", "Informes de cierre y control de calidad", "Informes\ncierre",
                    "Cierre y compensación, control de calidad de campo o resumen ejecutivo de una página."),
                new ComandoTopo("BR_POLREINST", "Reinstalar suite VBA de poligonales", "Reinstalar\nVBA",
                    "Vuelve a crear el proyecto VBA desde los módulos del instalador (use si cambió de versión o algo falló).")),
        };

        public static ComandoTopo Buscar(string comando) =>
            Grupos.SelectMany(g => g.Comandos).FirstOrDefault(c => string.Equals(c.Comando, comando, StringComparison.OrdinalIgnoreCase));
    }
}

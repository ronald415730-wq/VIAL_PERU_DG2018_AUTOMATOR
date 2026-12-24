// =====================================================================================
//  Catálogo de acciones de BIM_ROMS_CARRETERAS
//  Una sola lista alimenta la pestaña de cinta "BIM_ROMS_CARRETERAS", el menú desplegable
//  y los comandos BR_*. Cada acción es un botón del formulario (nombre del campo).
// =====================================================================================
namespace VialPeru.Plugin.Core
{
    /// <summary>Una acción = un botón del formulario frmVialDG2018.</summary>
    internal sealed class AccionBR
    {
        public string Boton { get; }
        public string Texto { get; }
        /// <summary>Se muestra como botón directo en la cinta (además de en la lista completa).</summary>
        public bool Destacada { get; }
        public AccionBR(string boton, string texto, bool destacada = false) { Boton = boton; Texto = texto; Destacada = destacada; }
    }

    /// <summary>Un módulo = una pestaña del formulario, un panel de la cinta y un submenú.</summary>
    internal sealed class ModuloBR
    {
        public int Indice { get; }
        public string Titulo { get; }
        public string Comando { get; }
        public AccionBR[] Acciones { get; }
        public ModuloBR(int indice, string titulo, string comando, params AccionBR[] acciones)
        { Indice = indice; Titulo = titulo; Comando = comando; Acciones = acciones; }
    }

    internal static class CatalogoAcciones
    {
        public static readonly ModuloBR[] Modulos =
        {
            new ModuloBR(0, "Plantilla y estilos", "BR_PLANTILLA",
                new AccionBR("btnNuevoDesdeDwt", "Nuevo dibujo desde .dwt", true),
                new AccionBR("btnImportarEstilos", "Importar estilos al dibujo actual", true),
                new AccionBR("btnListarEstilos", "Leer estilos del dibujo", true)),

            new ModuloBR(1, "Puntos y superficie", "BR_PUNTOS",
                new AccionBR("btnImportarPuntos", "Importar puntos", true),
                new AccionBR("btnExportarPuntos", "Exportar puntos (CSV/TXT)"),
                new AccionBR("btnCrearTin", "Crear superficie TIN", true),
                new AccionBR("btnContorno", "Contorno envolvente"),
                new AccionBR("btnEtiquetarCurvas", "Etiquetar curvas de nivel", true),
                new AccionBR("btnCrearRecorrido", "Crear alineamiento de recorrido (picar puntos)"),
                new AccionBR("btnEtiquetarRecorrido", "Etiquetar curvas a lo largo del recorrido")),

            new ModuloBR(2, "Alineamiento DG-2018", "BR_ALINEAMIENTO",
                new AccionBR("btnAlinPolilinea", "Crear alineamiento desde polilínea", true),
                new AccionBR("btnAlinDesdeCero", "Crear alineamiento picando PIs"),
                new AccionBR("btnLeerPIs", "Leer PIs del alineamiento"),
                new AccionBR("btnInsertarCurvas", "Insertar curvas DG-2018", true),
                new AccionBR("btnVerificarAlin", "Verificar curvas"),
                new AccionBR("btnEtiquetarAlin", "Etiquetar PC/PT/PI/TE/EC/CE/ET"),
                new AccionBR("btnPeralte", "Calcular y aplicar peralte", true),
                new AccionBR("btnExportarVerif", "Exportar verificación CSV"),
                new AccionBR("btnOffsets", "Crear offsets a ambos lados"),
                new AccionBR("btnAplicarEstiloAlin", "Aplicar estilo y etiquetas")),

            new ModuloBR(3, "Perfil y rasante", "BR_PERFIL",
                new AccionBR("btnTerrenoYVista", "Perfil de terreno + vista (1 paso)", true),
                new AccionBR("btnPerfilTerreno", "Crear perfil de terreno"),
                new AccionBR("btnVistaPerfil", "Crear vista de perfil"),
                new AccionBR("btnNombreRasante", "Nombre libre (otra rasante)"),
                new AccionBR("btnPicarPIV", "Picar PIV en la vista de perfil", true),
                new AccionBR("btnLeerPIV", "Leer PIV de la rasante"),
                new AccionBR("btnLimpiarPIV", "Limpiar grilla de PIV"),
                new AccionBR("btnCrearRasante", "Crear rasante", true),
                new AccionBR("btnActualizarRasante", "Actualizar rasante con la grilla"),
                new AccionBR("btnAgregarPIV", "Agregar PIV de la grilla a la rasante"),
                new AccionBR("btnContinuarRasante", "Continuar rasante con la grilla"),
                new AccionBR("btnVerificarRasante", "Verificar K / L mínimos"),
                new AccionBR("btnEstiloPerfil", "Aplicar estilo a la rasante"),
                new AccionBR("btnEstiloVista", "Aplicar estilo a la vista"),
                new AccionBR("btnEtiquetasVert", "Etiquetar curvas convexas / cóncavas"),
                new AccionBR("btnBandas", "Configurar bandas de la vista"),
                new AccionBR("btnAchurarCorte", "Achurar CORTE"),
                new AccionBR("btnAchurarRelleno", "Achurar RELLENO"),
                new AccionBR("btnAchurarPers", "Crear achurado personalizado"),
                new AccionBR("btnQuitarAchurado", "Quitar achurado (por nombre)"),
                new AccionBR("btnListarAchurados", "Listar achurados de la vista"),
                new AccionBR("btnCombinarSup", "Achurar combinación de superficies (estratos)")),

            new ModuloBR(4, "Ensamblaje y corredor", "BR_CORREDOR",
                new AccionBR("btnArmarEnsamblaje", "Armar ensamblaje (pide punto)", true),
                new AccionBR("btnObjetivosAncho", "Seleccionar objetivos de ancho"),
                new AccionBR("btnCrearCorredor", "Crear corredor", true),
                new AccionBR("btnVerCodigos", "Ver códigos del corredor"),
                new AccionBR("btnSupCorredor", "Crear superficies TOP y DATUM", true)),

            new ModuloBR(5, "Secciones transversales", "BR_SECCIONES",
                new AccionBR("btnCrearLineas", "Crear líneas de muestreo", true),
                new AccionBR("btnVistasSeccion", "Crear vistas de sección", true)),

            new ModuloBR(6, "Metrados y reportes", "BR_METRADOS",
                new AccionBR("btnLeerFormas", "Leer formas (shapes) del corredor"),
                new AccionBR("btnCrearLista", "Crear lista de materiales (QTO)", true),
                new AccionBR("btnTablasSecciones", "Insertar tablas en secciones"),
                new AccionBR("btnAreas", "Áreas 2D / 3D"),
                new AccionBR("btnLongRasante", "Longitud horizontal / inclinada de rasante"),
                new AccionBR("btnLongSeleccion", "Longitudes de objetos seleccionados"),
                new AccionBR("btnReporte", "Reporte consolidado a Excel (1 clic)", true)),

            new ModuloBR(7, "Membretes BIM_ROMS", "BR_MEMBRETES",
                new AccionBR("btnCrearLayouts", "Crear layouts", true),
                new AccionBR("btnGenerar20", "Generar los 20 estilos de membrete"),
                new AccionBR("btnCatalogoMbt", "Insertar catálogo en el modelo"),
                new AccionBR("btnLeerPlantilla", "Leer bloques de la plantilla"),
                new AccionBR("btnInsertarMbt", "Insertar membrete en los layouts marcados", true),
                new AccionBR("btnSincronizarMbt", "Sincronizar TODOS los layouts", true)),

            new ModuloBR(8, "Layouts y página", "BR_LAYOUTS",
                new AccionBR("btnAjustarLayouts", "Ajustar páginas al membrete", true),
                new AccionBR("btnAplicarPS", "Aplicar configuración de página", true),
                new AccionBR("btnGuardarPS", "Guardar configuración desde el primer layout marcado")),

            new ModuloBR(9, "Ploteo y PDF", "BR_PLOTEO",
                new AccionBR("btnAsignarCTB", "Asignar CTB/STB a los layouts marcados"),
                new AccionBR("btnPlotear", "PLOTEAR (PDF / trazador)", true)),
        };
    }
}

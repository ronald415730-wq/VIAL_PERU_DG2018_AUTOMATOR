// =====================================================================================
//  frmVialDG2018 - Formulario principal (no modal) del plugin VIAL_PERU_DG2018_AUTOMATOR
//  Construido en código (sin diseñador) para que compile igual en cualquier equipo.
//  Cada botón ejecuta su acción dentro del contexto de comando de AutoCAD
//  (ExecuteInCommandContextAsync), así los Get* del editor (puntos, selecciones) funcionan
//  aunque el formulario sea no modal.
//  Pestañas:  0 Plantilla y estilos | 1 Puntos y superficie | 2 Alineamiento DG-2018
//             3 Perfil y rasante    | 4 Ensamblaje y corredor | 5 Secciones | 6 Metrados
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.Civil;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;
using VialPeru.Plugin.Modules;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using DxfCode = Autodesk.AutoCAD.DatabaseServices.DxfCode;
using ObjectId = Autodesk.AutoCAD.DatabaseServices.ObjectId;
using TypedValue = Autodesk.AutoCAD.DatabaseServices.TypedValue;

namespace VialPeru.Plugin.UI
{
    public sealed class frmVialDG2018 : Form
    {
        // ------------------------- estado compartido -------------------------
        private readonly ConfiguracionEstilos _estilos = new ConfiguracionEstilos();
        private Guid _listaMateriales = Guid.Empty;
        private readonly List<FilaMedicion> _mediciones = new List<FilaMedicion>();
        private readonly List<ObjectId> _objetivosAncho = new List<ObjectId>();
        private bool _ocupado;

        // ------------------------- controles generales -----------------------
        private readonly TabControl tabPrincipal = new TabControl { Dock = DockStyle.Fill };
        private readonly ListBox lstLog = new ListBox { Dock = DockStyle.Fill, HorizontalScrollbar = true, Font = new Font("Consolas", 8.5f) };
        private readonly Button btnActualizarListas = Boton("Actualizar listas del dibujo");
        private readonly Button btnLimpiarLog = Boton("Limpiar registro");
        private readonly ToolStripStatusLabel lblEstado = new ToolStripStatusLabel("Listo");
        private readonly ToolStripProgressBar prgEstado = new ToolStripProgressBar { Width = 160 };
        private readonly ToolStripStatusLabel lblDocumento = new ToolStripStatusLabel();

        // ------------------------- Pestaña 0 ---------------------------------
        private readonly TextBox txtPlantillaDwt = Texto();
        private readonly Button btnExaminarDwt = Boton("...");
        private readonly Button btnNuevoDesdeDwt = Boton("Nuevo dibujo desde .dwt");
        private readonly Button btnImportarEstilos = Boton("Importar estilos al dibujo actual");
        private readonly Button btnListarEstilos = Boton("Leer estilos del dibujo");
        private readonly Dictionary<CategoriaEstilo, ComboBox> cboEstilo = new Dictionary<CategoriaEstilo, ComboBox>();

        // ------------------------- Pestaña 1 ---------------------------------
        private readonly TextBox txtArchivoPuntos = Texto();
        private readonly Button btnExaminarPuntos = Boton("...");
        private readonly ComboBox cboFormatoPuntos = Combo(true);
        private readonly ComboBox cboGrupoPuntos = Combo(false);
        private readonly Button btnImportarPuntos = Boton("Importar puntos");
        private readonly CheckBox chkOrdenPENZD = Check("Orden PENZD (si no, PNEZD)", false);
        private readonly ComboBox cboSeparador = Combo(true);
        private readonly CheckBox chkSoloSeleccion = Check("Solo puntos seleccionados en pantalla", false);
        private readonly Button btnExportarPuntos = Boton("Exportar puntos (CSV/TXT)");
        private readonly TextBox txtNombreSuperficie = Texto("TN - Terreno Natural");
        private readonly NumericUpDown numIntMenor = Numero(0.01m, 100, 1, 2);
        private readonly NumericUpDown numIntMayor = Numero(0.01m, 500, 5, 2);
        private readonly CheckBox chkLimpiarTin = Check("Limpiar triángulos largos (longitud máxima)", true);
        private readonly NumericUpDown numLongMaxima = Numero(0, 10000, 0, 2);
        private readonly CheckBox chkEnvolvente = Check("Aplicar contorno envolvente (shrinkwrap)", true);
        private readonly Button btnCrearTin = Boton("Crear superficie TIN");
        private readonly ComboBox cboSuperficie = Combo(true);
        private readonly Button btnContorno = Boton("Contorno envolvente");
        private readonly ComboBox cboEtiquetaMayor = Combo(true);
        private readonly ComboBox cboEtiquetaMenor = Combo(true);
        private readonly NumericUpDown numSeparacionEtiq = Numero(1, 5000, 50, 1);
        private readonly Button btnEtiquetarCurvas = Boton("Etiquetar curvas de nivel");

        // ------------------------- Pestaña 2 ---------------------------------
        private readonly ComboBox cboClasificacion = Combo(true);
        private readonly ComboBox cboOrografia = Combo(true);
        private readonly ComboBox cboZonaPeralte = Combo(true);
        private readonly NumericUpDown numVelocidad = Numero(20, 150, 60, 0);
        private readonly NumericUpDown numAnchoCarril = Numero(2.5m, 4.5m, 3.6m, 2);
        private readonly NumericUpDown numCarrilesGiran = Numero(1, 4, 1, 0);
        private readonly NumericUpDown numCarrilesTotales = Numero(1, 8, 2, 0);
        private readonly CheckBox chkEspirales = Check("Usar curvas de transición (clotoides)", true);
        private readonly NumericUpDown numRadioDefecto = Numero(0, 10000, 0, 1);
        private readonly TextBox txtRadiosPorPI = Texto();
        private readonly Label lblCriterios = new Label { AutoSize = true, ForeColor = Color.DarkBlue, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        private readonly TextBox txtNombreAlineamiento = Texto("EJE PRINCIPAL");
        private readonly Button btnAlinPolilinea = Boton("Crear desde polilínea");
        private readonly Button btnAlinDesdeCero = Boton("Crear picando PIs");
        private readonly ComboBox cboAlineamiento = Combo(true);
        private readonly Button btnInsertarCurvas = Boton("Insertar curvas DG-2018");
        private readonly Button btnVerificarAlin = Boton("Verificar curvas");
        private readonly Button btnEtiquetarAlin = Boton("Etiquetar PC/PT/PI/TE/EC/CE/ET");
        private readonly Button btnPeralte = Boton("Calcular y aplicar peralte");
        private readonly Button btnExportarVerif = Boton("Exportar verificación CSV");
        private readonly DataGridView dgvCurvas = Grilla(true);

        // ------------------------- Pestaña 3 ---------------------------------
        private readonly ComboBox cboAlinPerfil = Combo(true);
        private readonly ComboBox cboSupPerfil = Combo(true);
        private readonly TextBox txtNombrePerfilTN = Texto("TN");
        private readonly Button btnPerfilTerreno = Boton("Crear perfil de terreno");
        private readonly Button btnVistaPerfil = Boton("Crear vista de perfil");
        private readonly RadioButton rbMetodoA = new RadioButton { Text = "Método A: PIV + parábolas", Checked = true, AutoSize = true };
        private readonly RadioButton rbMetodoB = new RadioButton { Text = "Método B: tangentes + curvas", AutoSize = true };
        private readonly CheckBox chkAdelantamiento = Check("K por visibilidad de adelantamiento", false);
        private readonly NumericUpDown numVelPerfil = Numero(20, 150, 60, 0);
        private readonly TextBox txtNombreRasante = Texto("RASANTE");
        private readonly DataGridView dgvPIV = Grilla(false);
        private readonly Button btnCrearRasante = Boton("Crear rasante");
        private readonly ComboBox cboRasante = Combo(true);
        private readonly Button btnContinuarRasante = Boton("Continuar rasante con la grilla");
        private readonly Button btnVerificarRasante = Boton("Verificar K / L mínimos");
        private readonly Label lblKmin = new Label { AutoSize = true, ForeColor = Color.DarkBlue };
        private readonly DataGridView dgvCurvasVert = Grilla(true);

        // ------------------------- Pestaña 4 ---------------------------------
        private readonly TextBox txtCarpetaPKT = Texto();
        private readonly Button btnExaminarPKT = Boton("...");
        private readonly ListBox lstPKT = new ListBox { Height = 140, Width = 260, SelectionMode = System.Windows.Forms.SelectionMode.MultiExtended };
        private readonly ListBox lstPktDerecha = new ListBox { Height = 140, Width = 200 };
        private readonly ListBox lstPktIzquierda = new ListBox { Height = 140, Width = 200 };
        private readonly Button btnPktDer = Boton("Agregar a DERECHA →");
        private readonly Button btnPktIzq = Boton("Agregar a IZQUIERDA →");
        private readonly Button btnPktQuitar = Boton("Quitar selección");
        private readonly Button btnPktEspejo = Boton("Izquierda = espejo de derecha");
        private readonly TextBox txtNombreEnsamblaje = Texto("ENS DG-2018");
        private readonly Button btnArmarEnsamblaje = Boton("Armar ensamblaje (pide punto)");
        private readonly TextBox txtNombreCorredor = Texto("Corredor DG-2018");
        private readonly ComboBox cboAlinCorr = Combo(true);
        private readonly ComboBox cboRasCorr = Combo(true);
        private readonly ComboBox cboEnsamblaje = Combo(true);
        private readonly ComboBox cboTerrenoCorr = Combo(true);
        private readonly NumericUpDown numFreqTan = Numero(0.5m, 100, 10, 1);
        private readonly NumericUpDown numFreqCurv = Numero(0.5m, 100, 5, 1);
        private readonly NumericUpDown numFreqEsp = Numero(0.5m, 100, 5, 1);
        private readonly NumericUpDown numFreqVert = Numero(0.5m, 100, 5, 1);
        private readonly CheckBox chkFreqGeoH = Check("En puntos de geometría horizontal", true);
        private readonly CheckBox chkFreqGeoV = Check("En puntos de geometría vertical", true);
        private readonly CheckBox chkFreqPeralte = Check("En puntos críticos de peralte", true);
        private readonly Button btnObjetivosAncho = Boton("Seleccionar objetivos de ancho");
        private readonly Button btnCrearCorredor = Boton("Crear corredor");
        private readonly ComboBox cboCorredor = Combo(true);
        private readonly TextBox txtCodigosTop = Texto("Top,Pave,Crown,ETW,Daylight");
        private readonly TextBox txtCodigosDatum = Texto("Datum,Subbase,Daylight");
        private readonly Button btnVerCodigos = Boton("Ver códigos del corredor");
        private readonly Button btnSupCorredor = Boton("Crear superficies TOP y DATUM");
        private readonly ListBox lstCodigos = new ListBox { Height = 110, Width = 420 };

        // ------------------------- Pestaña 5 ---------------------------------
        private readonly ComboBox cboAlinSec = Combo(true);
        private readonly ComboBox cboRasSec = Combo(true);
        private readonly TextBox txtNombreGrupoLM = Texto("LM DG-2018");
        private readonly CheckBox chkTodoAlineamiento = Check("Todo el alineamiento", true);
        private readonly NumericUpDown numPkIni = Numero(0, 1000000, 0, 2);
        private readonly NumericUpDown numPkFin = Numero(0, 1000000, 0, 2);
        private readonly NumericUpDown numAnchoIzq = Numero(1, 1000, 30, 2);
        private readonly NumericUpDown numAnchoDer = Numero(1, 1000, 30, 2);
        private readonly NumericUpDown numIncTan = Numero(1, 1000, 20, 2);
        private readonly NumericUpDown numIncCurva = Numero(1, 1000, 10, 2);
        private readonly CheckBox chkLmInicioFin = Check("Inicio y fin del rango", true);
        private readonly CheckBox chkLmCurvaH = Check("Puntos de curva horizontal (PC/PT/TE/EC/CE/ET)", true);
        private readonly CheckBox chkLmCurvaV = Check("Puntos de curva vertical (PCV/PIV/PTV)", true);
        private readonly CheckBox chkLmPeralte = Check("Puntos críticos de peralte", true);
        private readonly CheckedListBox clbFuentes = new CheckedListBox { Height = 110, Width = 420, CheckOnClick = true };
        private readonly Button btnCrearLineas = Boton("Crear líneas de muestreo");
        private readonly ComboBox cboGrupoLM = Combo(true);
        private readonly TextBox txtPlantillaLaminas = Texto();
        private readonly Button btnExaminarLaminas = Boton("...");
        private readonly ComboBox cboPresentacion = Combo(true);
        private readonly Button btnVistasSeccion = Boton("Crear vistas de sección");

        // ------------------------- Pestaña 6 ---------------------------------
        private readonly ComboBox cboAlinMet = Combo(true);
        private readonly ComboBox cboGrupoMet = Combo(true);
        private readonly ComboBox cboCorredorMet = Combo(true);
        private readonly ComboBox cboTerrenoMet = Combo(true);
        private readonly ComboBox cboDatumMet = Combo(true);
        private readonly CheckedListBox clbFormas = new CheckedListBox { Height = 100, Width = 300, CheckOnClick = true };
        private readonly Button btnLeerFormas = Boton("Leer formas (shapes) del corredor");
        private readonly NumericUpDown numEsponjamiento = Numero(0.5m, 2, 1, 3);
        private readonly NumericUpDown numCompactacion = Numero(0.5m, 2, 1, 3);
        private readonly TextBox txtNombreLista = Texto("Metrados DG-2018");
        private readonly Button btnCrearLista = Boton("Crear lista de materiales (QTO)");
        private readonly CheckBox chkTablaTotal = Check("Tabla de volumen total", true);
        private readonly CheckBox chkTablaMaterial = Check("Tabla de materiales", true);
        private readonly Button btnTablasSecciones = Boton("Insertar tablas en secciones");
        private readonly CheckedListBox clbSupArea = new CheckedListBox { Height = 90, Width = 300, CheckOnClick = true };
        private readonly Button btnAreas = Boton("Áreas 2D / 3D");
        private readonly ComboBox cboRasMet = Combo(true);
        private readonly Button btnLongRasante = Boton("Longitud horizontal / inclinada de rasante");
        private readonly Button btnLongSeleccion = Boton("Longitudes de objetos seleccionados");
        private readonly DataGridView dgvMediciones = Grilla(true);
        private readonly TextBox txtArchivoXlsx = Texto();
        private readonly Button btnExaminarXlsx = Boton("...");
        private readonly CheckBox chkDibujarTablas = Check("Dibujar tablas en el espacio modelo", true);
        private readonly Button btnReporte = Boton("REPORTE CONSOLIDADO (1 clic)");
        private readonly Label lblResumen = new Label { AutoSize = true, ForeColor = Color.DarkGreen, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

        // =====================================================================
        public frmVialDG2018()
        {
            Text = "VIAL PERÚ DG-2018 AUTOMATOR - Civil 3D";
            Size = new Size(1320, 900);
            MinimumSize = new Size(1050, 680);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            Font = Tema.Fuente;
            BackColor = Tema.Fondo;
            ForeColor = Tema.Texto;
            DoubleBuffered = true;

            // ---- Zona central: pestañas (arriba) + registro (abajo)
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, BackColor = Tema.Fondo, SplitterWidth = 6 };
            split.Panel1.Controls.Add(tabPrincipal);
            split.Panel1.Padding = new Padding(0);

            // Cabecera del registro: barra oscura con título y botones
            var cabLog = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Tema.Barra, Padding = new Padding(12, 5, 8, 5) };
            var lblReg = new Label { Text = "🧾  REGISTRO DE OPERACIONES", Dock = DockStyle.Left, AutoSize = true, ForeColor = Color.White, Font = Tema.FuenteNegrita, Padding = new Padding(0, 8, 0, 0) };
            var botonesLog = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Tema.Barra };
            botonesLog.Controls.AddRange(new Control[] { btnActualizarListas, btnLimpiarLog });
            cabLog.Controls.Add(botonesLog);
            cabLog.Controls.Add(lblReg);
            Tema.EstilizarBoton(btnActualizarListas, Color.FromArgb(37, 99, 235));
            Tema.EstilizarBoton(btnLimpiarLog, Color.FromArgb(71, 85, 105));
            btnActualizarListas.Text = "⟳  Actualizar listas del dibujo";
            btnLimpiarLog.Text = "🗑  Limpiar";
            Tema.EstilizarLog(lstLog);
            split.Panel2.BackColor = Tema.LogFondo;
            split.Panel2.Controls.Add(lstLog);
            split.Panel2.Controls.Add(cabLog);

            // ---- Barra de estado inferior
            var estado = new StatusStrip { BackColor = Tema.Barra, ForeColor = Color.White, SizingGrip = false, RenderMode = ToolStripRenderMode.System, Padding = new Padding(10, 0, 10, 0) };
            lblEstado.ForeColor = Tema.Exito;
            lblEstado.Font = Tema.FuenteNegrita;
            prgEstado.Style = ProgressBarStyle.Marquee;
            prgEstado.MarqueeAnimationSpeed = 30;
            prgEstado.Visible = false;
            lblDocumento.Spring = true;
            lblDocumento.TextAlign = ContentAlignment.MiddleRight;
            lblDocumento.ForeColor = Color.FromArgb(148, 163, 184);
            estado.Items.AddRange(new ToolStripItem[] { lblEstado, prgEstado, lblDocumento });

            // ---- Ensamblado: la zona central se agrega al frente para que ocupe el espacio libre
            Controls.Add(split);
            Controls.Add(Tema.CrearBarraLateral(tabPrincipal));
            Controls.Add(Tema.CrearEncabezado());
            Controls.Add(estado);
            split.BringToFront();
            Shown += (s, e) => { split.SplitterDistance = Math.Max(300, split.Height - 190); };

            ConstruirTabPlantilla();
            ConstruirTabPuntos();
            ConstruirTabAlineamiento();
            ConstruirTabPerfil();
            ConstruirTabCorredor();
            ConstruirTabSecciones();
            ConstruirTabMetrados();
            ConectarEventos();
            AplicarTema();

            Log.Mensaje += AlRecibirLog;
            FormClosed += (s, e) => Log.Mensaje -= AlRecibirLog;
            Load += (s, e) => Ejecutar("Cargar listas", ActualizarTodo, refrescar: false);
        }

        // =====================================================================
        //  Construcción de pestañas
        // =====================================================================

        private void ConstruirTabPlantilla()
        {
            var g = new Grilla4(tabPrincipal, "0 · Plantilla y estilos");
            g.Seccion("Plantilla .dwt");
            g.Par("Archivo .dwt", ConBoton(txtPlantillaDwt, btnExaminarDwt));
            g.Botones(btnNuevoDesdeDwt, btnImportarEstilos, btnListarEstilos);
            g.Seccion("Estilos a usar en todo el proyecto (se llenan desde el dibujo / plantilla)");
            foreach (CategoriaEstilo c in Enum.GetValues(typeof(CategoriaEstilo)))
            {
                var cbo = Combo(true);
                cbo.Tag = c;
                cbo.SelectedIndexChanged += (s, e) => _estilos[(CategoriaEstilo)((ComboBox)s).Tag] = ((ComboBox)s).Text;
                cboEstilo[c] = cbo;
                g.Par(modPlantillaEstilos.Descripcion(c), cbo);
            }
        }

        private void ConstruirTabPuntos()
        {
            cboFormatoPuntos.Items.AddRange(modPuntosSuperficie.FormatosPuntos().Cast<object>().ToArray());
            if (cboFormatoPuntos.Items.Count > 0) cboFormatoPuntos.SelectedIndex = 0;
            cboSeparador.Items.AddRange(new object[] { "Coma (,)", "Punto y coma (;)", "Tabulación", "Espacio" });
            cboSeparador.SelectedIndex = 0;

            var g = new Grilla4(tabPrincipal, "1 · Puntos y superficie");
            g.Seccion("Importar / exportar puntos COGO");
            g.Par("Archivo de puntos", ConBoton(txtArchivoPuntos, btnExaminarPuntos));
            g.Par("Formato", cboFormatoPuntos);
            g.Par("Grupo de puntos", cboGrupoPuntos);
            g.Botones(btnImportarPuntos);
            g.Par("Separador", cboSeparador);
            g.Par("", chkOrdenPENZD);
            g.Par("", chkSoloSeleccion);
            g.Botones(btnExportarPuntos);
            g.Seccion("Superficie TIN desde el grupo de puntos");
            g.Par("Nombre de superficie", txtNombreSuperficie);
            g.Par("Intervalo menor (m)", numIntMenor);
            g.Par("Intervalo mayor (m)", numIntMayor);
            g.Par("", chkLimpiarTin);
            g.Par("Long. máx. triángulo (m, 0=auto)", numLongMaxima);
            g.Par("", chkEnvolvente);
            g.Botones(btnCrearTin);
            g.Seccion("Superficie existente: contorno y etiquetas de curvas de nivel");
            g.Par("Superficie", cboSuperficie);
            g.Par("Etiqueta curva mayor", cboEtiquetaMayor);
            g.Par("Etiqueta curva menor", cboEtiquetaMenor);
            g.Par("Separación de etiquetas (m)", numSeparacionEtiq);
            g.Botones(btnContorno, btnEtiquetarCurvas);
        }

        private void ConstruirTabAlineamiento()
        {
            cboClasificacion.Items.AddRange(Enum.GetNames(typeof(ClasificacionVia)));
            cboClasificacion.SelectedItem = ClasificacionVia.CarreteraSegundaClase.ToString();
            cboOrografia.Items.AddRange(Enum.GetNames(typeof(Orografia)));
            cboOrografia.SelectedItem = Orografia.Ondulado.ToString();
            cboZonaPeralte.Items.AddRange(Enum.GetNames(typeof(ZonaPeralte)));
            cboZonaPeralte.SelectedItem = ZonaPeralte.RuralPlanoOnduladoAccidentado.ToString();

            var g = new Grilla4(tabPrincipal, "2 · Alineamiento DG-2018");
            g.Seccion("Criterios de diseño DG-2018");
            g.Par("Clasificación de la vía", cboClasificacion);
            g.Par("Orografía", cboOrografia);
            g.Par("Zona de peralte (emáx)", cboZonaPeralte);
            g.Par("Velocidad de diseño (km/h)", numVelocidad);
            g.Par("Ancho de carril (m)", numAnchoCarril);
            g.Par("Carriles que giran / totales", Juntar(numCarrilesGiran, numCarrilesTotales));
            g.Par("", chkEspirales);
            g.Par("Radio por defecto (m, 0=Rmín)", numRadioDefecto);
            g.Par("Radios por PI (m, separados por ;)", txtRadiosPorPI);
            g.Ancho(lblCriterios);
            g.Seccion("Crear / editar alineamiento");
            g.Par("Nombre", txtNombreAlineamiento);
            g.Botones(btnAlinPolilinea, btnAlinDesdeCero);
            g.Par("Alineamiento", cboAlineamiento);
            g.Botones(btnInsertarCurvas, btnVerificarAlin, btnEtiquetarAlin, btnPeralte, btnExportarVerif);
            g.Relleno(dgvCurvas, 260);
        }

        private void ConstruirTabPerfil()
        {
            dgvPIV.Columns.Add("Progresiva", "Progresiva (m)");
            dgvPIV.Columns.Add("Cota", "Cota (m)");
            dgvPIV.Columns.Add("L", "L curva (m, 0=DG)");
            dgvPIV.Columns.Add("L2", "L salida asim. (m)");

            var g = new Grilla4(tabPrincipal, "3 · Perfil y rasante");
            g.Seccion("Perfil de terreno y vista de perfil");
            g.Par("Alineamiento", cboAlinPerfil);
            g.Par("Superficie (terreno)", cboSupPerfil);
            g.Par("Nombre perfil terreno", txtNombrePerfilTN);
            g.Botones(btnPerfilTerreno, btnVistaPerfil);
            g.Seccion("Rasante (perfil de diseño)");
            g.Par("Método", Juntar(rbMetodoA, rbMetodoB));
            g.Par("Velocidad de diseño (km/h)", numVelPerfil);
            g.Par("", chkAdelantamiento);
            g.Ancho(lblKmin);
            g.Par("Nombre de rasante", txtNombreRasante);
            g.Relleno(dgvPIV, 150);
            g.Botones(btnCrearRasante);
            g.Par("Rasante existente", cboRasante);
            g.Botones(btnContinuarRasante, btnVerificarRasante);
            g.Relleno(dgvCurvasVert, 160);
        }

        private void ConstruirTabCorredor()
        {
            var g = new Grilla4(tabPrincipal, "4 · Ensamblaje y corredor");
            g.Seccion("Subensamblajes .pkt (Subassembly Composer)");
            g.Par("Carpeta de .pkt", ConBoton(txtCarpetaPKT, btnExaminarPKT));
            var botonesPkt = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true };
            botonesPkt.Controls.AddRange(new Control[] { btnPktDer, btnPktIzq, btnPktQuitar, btnPktEspejo });
            var pk = new FlowLayoutPanel { AutoSize = true };
            pk.Controls.AddRange(new Control[] { Titulado("Disponibles", lstPKT), botonesPkt, Titulado("Derecha (eje → afuera)", lstPktDerecha), Titulado("Izquierda (eje → afuera)", lstPktIzquierda) });
            g.Ancho(pk);
            g.Par("Nombre del ensamblaje", txtNombreEnsamblaje);
            g.Botones(btnArmarEnsamblaje);
            g.Seccion("Corredor");
            g.Par("Nombre", txtNombreCorredor);
            g.Par("Alineamiento", cboAlinCorr);
            g.Par("Rasante", cboRasCorr);
            g.Par("Ensamblaje", cboEnsamblaje);
            g.Par("Superficie objetivo (terreno)", cboTerrenoCorr);
            g.Par("Frecuencia tangentes (m)", numFreqTan);
            g.Par("Frecuencia curvas (m)", numFreqCurv);
            g.Par("Frecuencia espirales (m)", numFreqEsp);
            g.Par("Frecuencia curvas verticales (m)", numFreqVert);
            g.Par("", chkFreqGeoH);
            g.Par("", chkFreqGeoV);
            g.Par("", chkFreqPeralte);
            g.Botones(btnObjetivosAncho, btnCrearCorredor);
            g.Seccion("Superficies del corredor");
            g.Par("Corredor", cboCorredor);
            g.Par("Códigos TOP (enlaces)", txtCodigosTop);
            g.Par("Códigos DATUM (enlaces)", txtCodigosDatum);
            g.Botones(btnVerCodigos, btnSupCorredor);
            g.Ancho(lstCodigos);
        }

        private void ConstruirTabSecciones()
        {
            var g = new Grilla4(tabPrincipal, "5 · Secciones transversales");
            g.Seccion("Líneas de muestreo");
            g.Par("Alineamiento", cboAlinSec);
            g.Par("Rasante (para PCV/PIV/PTV)", cboRasSec);
            g.Par("Nombre del grupo", txtNombreGrupoLM);
            g.Par("", chkTodoAlineamiento);
            g.Par("Progresiva inicial / final (m)", Juntar(numPkIni, numPkFin));
            g.Par("Ancho izquierdo / derecho (m)", Juntar(numAnchoIzq, numAnchoDer));
            g.Par("Incremento tangente / curva (m)", Juntar(numIncTan, numIncCurva));
            g.Par("", chkLmInicioFin);
            g.Par("", chkLmCurvaH);
            g.Par("", chkLmCurvaV);
            g.Par("", chkLmPeralte);
            g.Par("Fuentes a muestrear", clbFuentes);
            g.Botones(btnCrearLineas);
            g.Seccion("Vistas de sección (láminas)");
            g.Par("Grupo de líneas de muestreo", cboGrupoLM);
            g.Par("Plantilla de láminas (.dwt)", ConBoton(txtPlantillaLaminas, btnExaminarLaminas));
            g.Par("Presentación (layout)", cboPresentacion);
            g.Botones(btnVistasSeccion);
        }

        private void ConstruirTabMetrados()
        {
            dgvMediciones.DataSource = new BindingSource { DataSource = _mediciones };
            var g = new Grilla4(tabPrincipal, "6 · Metrados y reportes");
            g.Seccion("Lista de materiales (QTO)");
            g.Par("Alineamiento", cboAlinMet);
            g.Par("Grupo de líneas de muestreo", cboGrupoMet);
            g.Par("Corredor", cboCorredorMet);
            g.Par("Terreno natural (base)", cboTerrenoMet);
            g.Par("DATUM (comparación)", cboDatumMet);
            g.Par("Capas estructurales (formas)", Juntar(clbFormas, btnLeerFormas));
            g.Par("Factor esponjamiento corte", numEsponjamiento);
            g.Par("Factor compactación relleno", numCompactacion);
            g.Par("Nombre de la lista", txtNombreLista);
            g.Botones(btnCrearLista);
            g.Par("", Juntar(chkTablaTotal, chkTablaMaterial));
            g.Botones(btnTablasSecciones);
            g.Seccion("Áreas y longitudes");
            g.Par("Superficies", clbSupArea);
            g.Par("Rasante (del alineamiento)", cboRasMet);
            g.Botones(btnAreas, btnLongRasante, btnLongSeleccion);
            g.Relleno(dgvMediciones, 130);
            g.Seccion("Reporte consolidado");
            g.Par("Archivo Excel (.xlsx)", ConBoton(txtArchivoXlsx, btnExaminarXlsx));
            g.Par("", chkDibujarTablas);
            g.Botones(btnReporte);
            g.Ancho(lblResumen);
        }

        // =====================================================================
        //  Eventos
        // =====================================================================

        private void ConectarEventos()
        {
            btnActualizarListas.Click += (s, e) => Ejecutar("Actualizar listas", ActualizarTodo, refrescar: false);
            btnLimpiarLog.Click += (s, e) => lstLog.Items.Clear();

            // ---- Pestaña 0
            btnExaminarDwt.Click += (s, e) => Examinar(txtPlantillaDwt, "Plantillas (*.dwt)|*.dwt", false);
            btnNuevoDesdeDwt.Click += (s, e) => Ejecutar("Nuevo dibujo", () =>
            {
                RequiereArchivo(txtPlantillaDwt.Text);
                modPlantillaEstilos.NuevoDibujoDesdePlantilla(txtPlantillaDwt.Text);
            });
            btnImportarEstilos.Click += (s, e) => Ejecutar("Importar estilos", () =>
            {
                RequiereArchivo(txtPlantillaDwt.Text);
                int n = modPlantillaEstilos.ImportarEstilosDesdePlantilla(txtPlantillaDwt.Text);
                Log.Info($"{n} estilos importados desde la plantilla.");
            });
            btnListarEstilos.Click += (s, e) => Ejecutar("Leer estilos", LlenarEstilos, refrescar: false);

            // ---- Pestaña 1
            btnExaminarPuntos.Click += (s, e) => Examinar(txtArchivoPuntos, "Puntos (*.csv;*.txt;*.prn)|*.csv;*.txt;*.prn|Todos|*.*", false);
            btnImportarPuntos.Click += (s, e) => Ejecutar("Importar puntos", () =>
            {
                RequiereArchivo(txtArchivoPuntos.Text);
                modPuntosSuperficie.ImportarPuntos(txtArchivoPuntos.Text, cboFormatoPuntos.Text, NombreGrupo(), _estilos);
            });
            btnExportarPuntos.Click += (s, e) =>
            {
                string archivo = Guardar("CSV (*.csv)|*.csv|Texto (*.txt)|*.txt", "puntos.csv");
                if (archivo == null) return;
                Ejecutar("Exportar puntos", () =>
                {
                    IEnumerable<ObjectId> sel = null;
                    if (chkSoloSeleccion.Checked)
                    {
                        sel = Seleccionar("\nSeleccione los puntos COGO a exportar: ", "AECC_COGO_POINT");
                        if (sel == null) return;
                    }
                    char sep = cboSeparador.SelectedIndex switch { 1 => ';', 2 => '\t', 3 => ' ', _ => ',' };
                    modPuntosSuperficie.ExportarPuntos(archivo, NombreGrupo(), chkOrdenPENZD.Checked, sep, sel);
                }, refrescar: false);
            };
            btnCrearTin.Click += (s, e) => Ejecutar("Crear TIN", () =>
            {
                ObjectId sup = modPuntosSuperficie.CrearSuperficieTin(txtNombreSuperficie.Text, NombreGrupo(), _estilos,
                    D(numIntMenor), D(numIntMayor), chkLimpiarTin.Checked, D(numLongMaxima));
                if (chkEnvolvente.Checked && !sup.IsNull) modPuntosSuperficie.AplicarContornoEnvolvente(sup);
            });
            btnContorno.Click += (s, e) => Ejecutar("Contorno", () => modPuntosSuperficie.AplicarContornoEnvolvente(Id(cboSuperficie, "una superficie")), refrescar: false);
            btnEtiquetarCurvas.Click += (s, e) => Ejecutar("Etiquetar curvas", () =>
                modPuntosSuperficie.EtiquetarCurvasNivel(Id(cboSuperficie, "una superficie"), _estilos, cboEtiquetaMayor.Text, cboEtiquetaMenor.Text, D(numSeparacionEtiq)), refrescar: false);

            // ---- Pestaña 2
            foreach (Control c in new Control[] { cboClasificacion, cboOrografia, cboZonaPeralte })
                ((ComboBox)c).SelectedIndexChanged += (s, e) => ActualizarCriterios();
            cboOrografia.SelectedIndexChanged += (s, e) =>
            {
                if (Enum.TryParse(cboOrografia.Text, out Orografia o)) cboZonaPeralte.SelectedItem = DG2018.ZonaSugerida(o).ToString();
            };
            numVelocidad.ValueChanged += (s, e) => { numVelPerfil.Value = numVelocidad.Value; ActualizarCriterios(); };
            numAnchoCarril.ValueChanged += (s, e) => ActualizarCriterios();
            btnAlinPolilinea.Click += (s, e) => Ejecutar("Alineamiento desde polilínea", () =>
            {
                var r = CivilContext.Ed.GetEntity(new PromptEntityOptions("\nSeleccione la polilínea del eje: "));
                if (r.Status != PromptStatus.OK) return;
                modAlineamientoDG2018.CrearDesdePolilinea(r.ObjectId, txtNombreAlineamiento.Text, _estilos, Parametros());
            });
            btnAlinDesdeCero.Click += (s, e) => Ejecutar("Alineamiento por PIs", () =>
                modAlineamientoDG2018.CrearDesdeCero(txtNombreAlineamiento.Text, _estilos, Parametros()));
            btnInsertarCurvas.Click += (s, e) => Ejecutar("Insertar curvas", () =>
            {
                modAlineamientoDG2018.InsertarCurvas(Id(cboAlineamiento, "un alineamiento"), Parametros());
                MostrarVerificacion();
            });
            btnVerificarAlin.Click += (s, e) => Ejecutar("Verificar alineamiento", MostrarVerificacion, refrescar: false);
            btnEtiquetarAlin.Click += (s, e) => Ejecutar("Etiquetar alineamiento", () => modAlineamientoDG2018.EtiquetarAlineamiento(Id(cboAlineamiento, "un alineamiento"), _estilos), refrescar: false);
            btnPeralte.Click += (s, e) => Ejecutar("Peralte", () =>
            {
                var est = modAlineamientoDG2018.AplicarPeralte(Id(cboAlineamiento, "un alineamiento"), Parametros());
                Log.Info($"Peralte aplicado: {est.Count} estaciones críticas.");
            }, refrescar: false);
            btnExportarVerif.Click += (s, e) =>
            {
                if (dgvCurvas.DataSource is not List<FilaCurva> filas || filas.Count == 0) { Log.Info("Primero verifique el alineamiento."); return; }
                string archivo = Guardar("CSV (*.csv)|*.csv", "verificacion_curvas.csv");
                if (archivo != null) Ejecutar("Exportar verificación", () => modAlineamientoDG2018.ExportarVerificacion(filas, archivo), refrescar: false);
            };

            // ---- Pestaña 3
            cboAlinPerfil.SelectedIndexChanged += (s, e) => LlenarPerfiles(cboAlinPerfil, cboRasante);
            numVelPerfil.ValueChanged += (s, e) => ActualizarKmin();
            chkAdelantamiento.CheckedChanged += (s, e) => ActualizarKmin();
            btnPerfilTerreno.Click += (s, e) => Ejecutar("Perfil de terreno", () =>
                modPerfilRasante.PerfilTerreno(Id(cboAlinPerfil, "un alineamiento"), Id(cboSupPerfil, "una superficie"), txtNombrePerfilTN.Text, _estilos));
            btnVistaPerfil.Click += (s, e) => Ejecutar("Vista de perfil", () =>
                modPerfilRasante.VistaPerfil(Id(cboAlinPerfil, "un alineamiento"), "VP " + cboAlinPerfil.Text, _estilos), refrescar: false);
            btnCrearRasante.Click += (s, e) => Ejecutar("Crear rasante", () =>
            {
                var v = LeerPIV();
                ObjectId al = Id(cboAlinPerfil, "un alineamiento");
                ObjectId pr = rbMetodoA.Checked
                    ? modPerfilRasante.RasantePorPIV(al, txtNombreRasante.Text, v, D(numVelPerfil), chkAdelantamiento.Checked, _estilos)
                    : modPerfilRasante.RasantePorTangentes(al, txtNombreRasante.Text, v, D(numVelPerfil), chkAdelantamiento.Checked, _estilos);
                if (!pr.IsNull) dgvCurvasVert.DataSource = modPerfilRasante.VerificarRasante(pr, D(numVelPerfil), chkAdelantamiento.Checked);
            });
            btnContinuarRasante.Click += (s, e) => Ejecutar("Continuar rasante", () =>
                modPerfilRasante.ContinuarRasante(Id(cboRasante, "una rasante"), LeerPIV(), D(numVelPerfil), chkAdelantamiento.Checked));
            btnVerificarRasante.Click += (s, e) => Ejecutar("Verificar rasante", () =>
                dgvCurvasVert.DataSource = modPerfilRasante.VerificarRasante(Id(cboRasante, "una rasante"), D(numVelPerfil), chkAdelantamiento.Checked), refrescar: false);

            // ---- Pestaña 4
            btnExaminarPKT.Click += (s, e) =>
            {
                using var f = new FolderBrowserDialog { Description = "Carpeta con subensamblajes .pkt" };
                if (f.ShowDialog(this) != DialogResult.OK) return;
                txtCarpetaPKT.Text = f.SelectedPath;
                lstPKT.Items.Clear();
                lstPKT.Items.AddRange(modCorredorPKT.ListarPKT(f.SelectedPath).Select(Path.GetFileName).Cast<object>().ToArray());
                Log.Info($"{lstPKT.Items.Count} archivos .pkt encontrados.");
            };
            btnPktDer.Click += (s, e) => { foreach (var i in lstPKT.SelectedItems) lstPktDerecha.Items.Add(i); };
            btnPktIzq.Click += (s, e) => { foreach (var i in lstPKT.SelectedItems) lstPktIzquierda.Items.Add(i); };
            btnPktQuitar.Click += (s, e) =>
            {
                if (lstPktDerecha.SelectedIndex >= 0) lstPktDerecha.Items.RemoveAt(lstPktDerecha.SelectedIndex);
                if (lstPktIzquierda.SelectedIndex >= 0) lstPktIzquierda.Items.RemoveAt(lstPktIzquierda.SelectedIndex);
            };
            btnPktEspejo.Click += (s, e) => { lstPktIzquierda.Items.Clear(); foreach (var i in lstPktDerecha.Items) lstPktIzquierda.Items.Add(i); };
            btnArmarEnsamblaje.Click += (s, e) => Ejecutar("Armar ensamblaje", () =>
            {
                if (lstPktDerecha.Items.Count + lstPktIzquierda.Items.Count == 0) throw new InvalidOperationException("Agregue al menos un .pkt a la derecha o izquierda.");
                var r = CivilContext.Ed.GetPoint(new PromptPointOptions("\nUbicación del ensamblaje: "));
                if (r.Status != PromptStatus.OK) return;
                List<string> Rutas(ListBox l) => l.Items.Cast<object>().Select(o => Path.Combine(txtCarpetaPKT.Text, o.ToString())).ToList();
                modCorredorPKT.ArmarEnsamblaje(txtNombreEnsamblaje.Text, Rutas(lstPktDerecha), Rutas(lstPktIzquierda), r.Value, _estilos);
            });
            cboAlinCorr.SelectedIndexChanged += (s, e) => LlenarPerfiles(cboAlinCorr, cboRasCorr);
            btnObjetivosAncho.Click += (s, e) => Ejecutar("Objetivos de ancho", () =>
            {
                var sel = Seleccionar("\nSeleccione alineamientos o polilíneas de borde (objetivos de ancho): ", "AECC_ALIGNMENT,LWPOLYLINE,POLYLINE,AECC_FEATURE_LINE");
                _objetivosAncho.Clear();
                if (sel != null) _objetivosAncho.AddRange(sel);
                Log.Info($"{_objetivosAncho.Count} objetivos de ancho seleccionados.");
            }, refrescar: false);
            btnCrearCorredor.Click += (s, e) => Ejecutar("Crear corredor", () =>
            {
                var p = ParametrosCorr();
                p.AlineamientoId = Id(cboAlinCorr, "un alineamiento");
                p.RasanteId = Id(cboRasCorr, "una rasante");
                p.EnsamblajeId = Id(cboEnsamblaje, "un ensamblaje");
                p.SuperficieTerrenoId = IdOpcional(cboTerrenoCorr);
                modCorredorPKT.CrearCorredor(p, _estilos);
            });
            btnVerCodigos.Click += (s, e) => Ejecutar("Códigos", () =>
            {
                ObjectId c = Id(cboCorredor, "un corredor");
                lstCodigos.Items.Clear();
                lstCodigos.Items.Add("ENLACES: " + string.Join(", ", modCorredorPKT.CodigosEnlace(c)));
                lstCodigos.Items.Add("FORMAS: " + string.Join(", ", modCorredorPKT.CodigosForma(c)));
            }, refrescar: false);
            btnSupCorredor.Click += (s, e) => Ejecutar("Superficies del corredor", () =>
            {
                var r = modCorredorPKT.CrearSuperficiesCorredor(Id(cboCorredor, "un corredor"), ParametrosCorr(), _estilos);
                Log.Info($"TOP {(r.top.IsNull ? "no creada" : "creada")}, DATUM {(r.datum.IsNull ? "no creada" : "creada")}.");
            });

            // ---- Pestaña 5
            cboAlinSec.SelectedIndexChanged += (s, e) => { LlenarPerfiles(cboAlinSec, cboRasSec); LlenarGrupos(cboAlinSec, cboGrupoLM); };
            chkTodoAlineamiento.CheckedChanged += (s, e) => numPkIni.Enabled = numPkFin.Enabled = !chkTodoAlineamiento.Checked;
            numPkIni.Enabled = numPkFin.Enabled = false;
            btnCrearLineas.Click += (s, e) => Ejecutar("Líneas de muestreo", () =>
            {
                var p = new ParametrosMuestreo
                {
                    Nombre = txtNombreGrupoLM.Text,
                    AlineamientoId = Id(cboAlinSec, "un alineamiento"),
                    RasanteId = IdOpcional(cboRasSec),
                    TodoElAlineamiento = chkTodoAlineamiento.Checked,
                    ProgresivaInicial = D(numPkIni), ProgresivaFinal = D(numPkFin),
                    AnchoIzquierdo = D(numAnchoIzq), AnchoDerecho = D(numAnchoDer),
                    IncrementoTangente = D(numIncTan), IncrementoCurva = D(numIncCurva),
                    IncluirInicioFin = chkLmInicioFin.Checked, IncluirPuntosCurvaHorizontal = chkLmCurvaH.Checked,
                    IncluirPuntosCurvaVertical = chkLmCurvaV.Checked, IncluirPuntosPeralte = chkLmPeralte.Checked
                };
                p.Fuentes.AddRange(clbFuentes.CheckedItems.OfType<ItemEstilo>().Select(i => i.Id));
                modSeccionesTransversales.CrearLineasMuestreo(p, _estilos);
            });
            btnExaminarLaminas.Click += (s, e) =>
            {
                if (!Examinar(txtPlantillaLaminas, "Plantillas (*.dwt)|*.dwt", false)) return;
                cboPresentacion.Items.Clear();
                try { cboPresentacion.Items.AddRange(modSeccionesTransversales.PresentacionesDePlantilla(txtPlantillaLaminas.Text)); }
                catch (Exception ex) { Log.Error("Leer presentaciones", ex); }
                if (cboPresentacion.Items.Count > 0) cboPresentacion.SelectedIndex = 0;
            };
            btnVistasSeccion.Click += (s, e) => Ejecutar("Vistas de sección", () =>
            {
                string plantilla = string.IsNullOrWhiteSpace(txtPlantillaLaminas.Text) ? null : txtPlantillaLaminas.Text;
                modSeccionesTransversales.CrearVistasSeccion(Id(cboGrupoLM, "un grupo de líneas de muestreo"), _estilos, plantilla, plantilla == null ? null : cboPresentacion.Text);
            });

            // ---- Pestaña 6
            cboAlinMet.SelectedIndexChanged += (s, e) => { LlenarGrupos(cboAlinMet, cboGrupoMet); LlenarPerfiles(cboAlinMet, cboRasMet); };
            btnLeerFormas.Click += (s, e) => Ejecutar("Formas", () =>
            {
                clbFormas.Items.Clear();
                foreach (string f in modCorredorPKT.CodigosForma(Id(cboCorredorMet, "un corredor"))) clbFormas.Items.Add(f, true);
            }, refrescar: false);
            btnCrearLista.Click += (s, e) => Ejecutar("Lista de materiales", () => _listaMateriales = modMetradosReportes.CrearListaMateriales(ParametrosMet(), _estilos), refrescar: false);
            btnTablasSecciones.Click += (s, e) => Ejecutar("Tablas en secciones", () =>
            {
                if (_listaMateriales == Guid.Empty) _listaMateriales = modMetradosReportes.CrearListaMateriales(ParametrosMet(), _estilos);
                modMetradosReportes.InsertarTablasEnSecciones(Id(cboGrupoMet, "un grupo de líneas de muestreo"), _listaMateriales, _estilos, chkTablaTotal.Checked, chkTablaMaterial.Checked);
            }, refrescar: false);
            btnAreas.Click += (s, e) => Ejecutar("Áreas", () =>
                AgregarMediciones(modMetradosReportes.AreasSuperficies(clbSupArea.CheckedItems.OfType<ItemEstilo>().Select(i => i.Id))), refrescar: false);
            btnLongRasante.Click += (s, e) => Ejecutar("Longitud de rasante", () =>
                AgregarMediciones(new[] { modMetradosReportes.LongitudRasante(Id(cboAlinMet, "un alineamiento"), Id(cboRasMet, "una rasante")) }), refrescar: false);
            btnLongSeleccion.Click += (s, e) => Ejecutar("Longitudes", () => AgregarMediciones(modMetradosReportes.LongitudesSeleccion()), refrescar: false);
            btnExaminarXlsx.Click += (s, e) => { string a = Guardar("Excel (*.xlsx)|*.xlsx", "Metrados_DG2018.xlsx"); if (a != null) txtArchivoXlsx.Text = a; };
            btnReporte.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtArchivoXlsx.Text))
                {
                    string a = Guardar("Excel (*.xlsx)|*.xlsx", "Metrados_DG2018.xlsx");
                    if (a == null) return;
                    txtArchivoXlsx.Text = a;
                }
                Ejecutar("Reporte consolidado", () =>
                {
                    var p = ParametrosMet();
                    if (_listaMateriales == Guid.Empty) _listaMateriales = modMetradosReportes.CrearListaMateriales(p, _estilos);
                    lblResumen.Text = modMetradosReportes.ReporteConsolidado(p, _mediciones, txtArchivoXlsx.Text, chkDibujarTablas.Checked);
                }, refrescar: false);
            };
        }

        // =====================================================================
        //  Ejecución segura de acciones
        // =====================================================================

        /// <summary>
        /// Ejecuta la acción en el contexto de comando del documento activo (permite pedir puntos
        /// y selecciones desde un formulario no modal). Los errores se muestran en el registro.
        /// </summary>
        private void Ejecutar(string nombre, Action accion, bool refrescar = true)
        {
            if (_ocupado) { Log.Info("Espere a que termine la operación en curso."); return; }
            if (AcApp.DocumentManager.MdiActiveDocument == null) { Log.Info("Abra un dibujo de Civil 3D primero."); return; }
            _ocupado = true;
            UseWaitCursor = true;
            Estado($"⏳  {nombre}…", Tema.Alerta, trabajando: true);
            try
            {
                AcApp.DocumentManager.ExecuteInCommandContextAsync(_ =>
                {
                    try
                    {
                        accion();
                        if (refrescar) ActualizarTodo();
                        Estado($"✔  {nombre}: listo", Tema.Exito, trabajando: false);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(nombre, ex);
                        Estado($"✖  {nombre}: error (vea el registro)", Tema.Peligro, trabajando: false);
                    }
                    finally { _ocupado = false; UseWaitCursor = false; }
                    return Task.CompletedTask;
                }, null);
            }
            catch (Exception ex)
            {
                _ocupado = false; UseWaitCursor = false;
                Log.Error(nombre, ex);
                Estado($"✖  {nombre}: error", Tema.Peligro, trabajando: false);
            }
        }

        /// <summary>Actualiza la barra de estado (texto, color, animación y nombre del dibujo activo).</summary>
        private void Estado(string texto, Color color, bool trabajando)
        {
            if (IsDisposed) return;
            lblEstado.Text = texto;
            lblEstado.ForeColor = color;
            prgEstado.Visible = trabajando;
            try { lblDocumento.Text = "📄 " + System.IO.Path.GetFileName(AcApp.DocumentManager.MdiActiveDocument?.Name ?? "sin dibujo"); }
            catch { lblDocumento.Text = ""; }
        }

        /// <summary>Aplica colores del módulo a cada pestaña y resalta los controles principales.</summary>
        private void AplicarTema()
        {
            for (int i = 0; i < tabPrincipal.TabPages.Count; i++)
                Tema.Aplicar(tabPrincipal.TabPages[i], Tema.Modulos[Math.Min(i, Tema.Modulos.Length - 1)].Acento);

            // Etiquetas informativas como "tarjetas" de color suave
            void Chip(Label l, Color c) { l.BackColor = Tema.Aclarar(c, 0.88); l.ForeColor = Tema.Oscurecer(c, 0.2); l.Padding = new Padding(10, 7, 10, 7); l.Margin = new Padding(0, 6, 0, 6); }
            Chip(lblCriterios, Tema.Modulos[2].Acento);
            Chip(lblKmin, Tema.Modulos[3].Acento);
            Chip(lblResumen, Tema.Exito);

            // Botón principal del reporte: grande y destacado
            Tema.EstilizarBoton(btnReporte, Tema.Oscurecer(Tema.Modulos[6].Acento, 0.15));
            btnReporte.Text = "📊  GENERAR REPORTE CONSOLIDADO  (1 clic)";
            btnReporte.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            btnReporte.MinimumSize = new Size(380, 48);

            Estado("✔  Listo", Tema.Exito, trabajando: false);
        }

        private void AlRecibirLog(string linea)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action<string>(AlRecibirLog), linea); return; }
            lstLog.Items.Add(linea);
            lstLog.TopIndex = Math.Max(0, lstLog.Items.Count - 1);
        }

        // =====================================================================
        //  Llenado de listas desde el dibujo
        // =====================================================================

        private void ActualizarTodo()
        {
            LlenarEstilos();
            Rellenar(cboGrupoPuntos, modPuntosSuperficie.GruposDePuntos().Cast<object>(), editable: true);
            var sup = modPuntosSuperficie.Superficies();
            foreach (var c in new[] { cboSuperficie, cboSupPerfil, cboTerrenoCorr, cboTerrenoMet, cboDatumMet }) Rellenar(c, sup);
            var alin = modAlineamientoDG2018.Alineamientos();
            foreach (var c in new[] { cboAlineamiento, cboAlinPerfil, cboAlinCorr, cboAlinSec, cboAlinMet }) Rellenar(c, alin);
            Rellenar(cboEnsamblaje, modCorredorPKT.Ensamblajes());
            var corr = modCorredorPKT.Corredores();
            Rellenar(cboCorredor, corr);
            Rellenar(cboCorredorMet, corr);
            RellenarChecked(clbFuentes, sup.Concat(corr));
            RellenarChecked(clbSupArea, sup);
            ActualizarCriterios();
            ActualizarKmin();
        }

        private void LlenarEstilos()
        {
            var todos = modPlantillaEstilos.ListarEstilosDibujo();
            foreach (var kv in cboEstilo)
                Rellenar(kv.Value, todos.TryGetValue(kv.Key, out var l) ? l : new List<ItemEstilo>());
            if (todos.TryGetValue(CategoriaEstilo.EtiquetaCurvaNivel, out var et))
            {
                Rellenar(cboEtiquetaMayor, et);
                Rellenar(cboEtiquetaMenor, et);
            }
            foreach (var kv in cboEstilo) _estilos[kv.Key] = kv.Value.Text;
        }

        private void LlenarPerfiles(ComboBox alin, ComboBox perfiles)
        {
            if (alin.SelectedItem is not ItemEstilo a) { perfiles.Items.Clear(); return; }
            try { Rellenar(perfiles, modPerfilRasante.Perfiles(a.Id)); } catch (Exception ex) { Log.Error("Listar perfiles", ex); }
        }

        private void LlenarGrupos(ComboBox alin, ComboBox grupos)
        {
            if (alin.SelectedItem is not ItemEstilo a) { grupos.Items.Clear(); return; }
            try { Rellenar(grupos, modSeccionesTransversales.GruposMuestreo(a.Id)); } catch (Exception ex) { Log.Error("Listar grupos", ex); }
        }

        /// <summary>Muestra Rmín, emáx, rango de velocidad, espiral mínima y sobreancho para los criterios elegidos.</summary>
        private void ActualizarCriterios()
        {
            try
            {
                var n = modAlineamientoDG2018.Normativa;
                var p = Parametros();
                var (vmin, vmax) = n.RangoVelocidad(p.Clasificacion, p.Orografia);
                double emax = n.PeralteMaximo(p.Zona);
                double rmin = n.RadioMinimo(p.Velocidad, emax);
                var esp = n.EspiralMinima(p.Velocidad, rmin, emax, p.AnchoCarril * p.CarrilesQueGiran);
                double sa = n.Sobreancho(p.Velocidad, rmin, p.CarrilesTotales);
                string aviso = p.Velocidad < vmin || p.Velocidad > vmax ? "  ⚠ VELOCIDAD FUERA DE RANGO" : "";
                lblCriterios.ForeColor = aviso.Length > 0 ? Tema.Peligro : Tema.Oscurecer(Tema.Modulos[2].Acento, 0.2);
                lblCriterios.Text = $"V permitida {vmin:0}-{vmax:0} km/h{aviso}  |  emáx {emax:0.#}%  |  Rmín {rmin:0} m  |  " +
                                    $"Le mín (Rmín) {esp.L:0} m  |  Sobreancho (Rmín) {sa:0.00} m";
            }
            catch (Exception ex) { lblCriterios.Text = "Criterios no disponibles: " + ex.Message; }
        }

        private void ActualizarKmin()
        {
            try
            {
                var n = modAlineamientoDG2018.Normativa;
                double v = D(numVelPerfil);
                lblKmin.Text = $"Dp {n.DistanciaParada(v):0} m  |  K convexo mín {n.KConvexo(v, chkAdelantamiento.Checked):0.0}  |  " +
                               $"K cóncavo mín {n.KConcavo(v):0.0}  |  L mín ≥ 0.6·V = {0.6 * v:0} m";
            }
            catch (Exception ex) { lblKmin.Text = ex.Message; }
        }

        private void MostrarVerificacion()
        {
            var filas = modAlineamientoDG2018.VerificarAlineamiento(Id(cboAlineamiento, "un alineamiento"), Parametros());
            dgvCurvas.DataSource = filas;
            foreach (DataGridViewRow r in dgvCurvas.Rows)
                if (r.DataBoundItem is FilaCurva f && !f.Cumple) r.DefaultCellStyle.BackColor = Color.MistyRose;
            Log.Info($"{filas.Count} curvas verificadas, {filas.Count(f => !f.Cumple)} no cumplen.");
        }

        private void AgregarMediciones(IEnumerable<FilaMedicion> filas)
        {
            _mediciones.AddRange(filas);
            dgvMediciones.DataSource = null;
            dgvMediciones.DataSource = new BindingSource { DataSource = _mediciones };
        }

        // =====================================================================
        //  Lectura de parámetros desde los controles
        // =====================================================================

        private ParametrosDisenoHorizontal Parametros()
        {
            var p = new ParametrosDisenoHorizontal
            {
                Clasificacion = Enum.TryParse(cboClasificacion.Text, out ClasificacionVia c) ? c : ClasificacionVia.CarreteraSegundaClase,
                Orografia = Enum.TryParse(cboOrografia.Text, out Orografia o) ? o : Orografia.Ondulado,
                Zona = Enum.TryParse(cboZonaPeralte.Text, out ZonaPeralte z) ? z : ZonaPeralte.RuralPlanoOnduladoAccidentado,
                Velocidad = D(numVelocidad),
                AnchoCarril = D(numAnchoCarril),
                CarrilesQueGiran = (int)numCarrilesGiran.Value,
                CarrilesTotales = (int)numCarrilesTotales.Value,
                UsarEspirales = chkEspirales.Checked,
                RadioPorDefecto = D(numRadioDefecto)
            };
            foreach (string t in txtRadiosPorPI.Text.Split(new[] { ';', '|' }, StringSplitOptions.RemoveEmptyEntries))
                if (double.TryParse(t.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double r)) p.RadiosPorPI.Add(r);
            return p;
        }

        private ParametrosCorredor ParametrosCorr()
        {
            var p = new ParametrosCorredor
            {
                Nombre = txtNombreCorredor.Text,
                FrecuenciaTangentes = D(numFreqTan), FrecuenciaCurvas = D(numFreqCurv),
                FrecuenciaEspirales = D(numFreqEsp), FrecuenciaCurvasVerticales = D(numFreqVert),
                EnPuntosGeometriaHorizontal = chkFreqGeoH.Checked, EnPuntosGeometriaVertical = chkFreqGeoV.Checked,
                EnPuntosPeralte = chkFreqPeralte.Checked,
                CodigosTop = Lista(txtCodigosTop.Text), CodigosDatum = Lista(txtCodigosDatum.Text)
            };
            p.ObjetivosAncho.AddRange(_objetivosAncho);
            return p;
        }

        private ParametrosMetrados ParametrosMet() => new ParametrosMetrados
        {
            GrupoMuestreoId = Id(cboGrupoMet, "un grupo de líneas de muestreo"),
            CorredorId = Id(cboCorredorMet, "un corredor"),
            TerrenoId = Id(cboTerrenoMet, "la superficie de terreno natural"),
            DatumId = Id(cboDatumMet, "la superficie DATUM"),
            CodigosForma = clbFormas.CheckedItems.Cast<object>().Select(o => o.ToString()).ToList(),
            NombreLista = txtNombreLista.Text,
            FactorEsponjamiento = D(numEsponjamiento),
            FactorCompactacion = D(numCompactacion)
        };

        private List<VerticePIV> LeerPIV()
        {
            var v = new List<VerticePIV>();
            foreach (DataGridViewRow r in dgvPIV.Rows)
            {
                if (r.IsNewRow) continue;
                double Celda(int i) => double.TryParse(Convert.ToString(r.Cells[i].Value)?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double x) ? x : 0;
                if (r.Cells[0].Value == null || r.Cells[1].Value == null) continue;
                v.Add(new VerticePIV { Progresiva = Celda(0), Cota = Celda(1), LongitudCurva = Celda(2), LongitudSalida = Celda(3) });
            }
            if (v.Count < 2) throw new InvalidOperationException("Ingrese al menos 2 vértices (progresiva y cota) en la grilla.");
            return v.OrderBy(x => x.Progresiva).ToList();
        }

        private string NombreGrupo() => string.IsNullOrWhiteSpace(cboGrupoPuntos.Text) ? "TOPOGRAFIA" : cboGrupoPuntos.Text.Trim();

        private static List<string> Lista(string t) => t.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

        private static double D(NumericUpDown n) => (double)n.Value;

        private static ObjectId Id(ComboBox c, string que)
            => c.SelectedItem is ItemEstilo i ? i.Id : throw new InvalidOperationException($"Seleccione {que}.");

        private static ObjectId IdOpcional(ComboBox c) => c.SelectedItem is ItemEstilo i ? i.Id : ObjectId.Null;

        private static void RequiereArchivo(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta)) throw new FileNotFoundException("No se encontró el archivo.", ruta);
        }

        private static IEnumerable<ObjectId> Seleccionar(string mensaje, string tiposDxf)
        {
            var filtro = new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, tiposDxf) });
            var r = CivilContext.Ed.GetSelection(new PromptSelectionOptions { MessageForAdding = mensaje }, filtro);
            return r.Status == PromptStatus.OK ? r.Value.GetObjectIds() : null;
        }

        // =====================================================================
        //  Utilidades de interfaz
        // =====================================================================

        private bool Examinar(TextBox destino, string filtro, bool guardar)
        {
            using var d = new OpenFileDialog { Filter = filtro };
            if (d.ShowDialog(this) != DialogResult.OK) return false;
            destino.Text = d.FileName;
            return true;
        }

        private string Guardar(string filtro, string nombre)
        {
            using var d = new SaveFileDialog { Filter = filtro, FileName = nombre };
            return d.ShowDialog(this) == DialogResult.OK ? d.FileName : null;
        }

        private static void Rellenar(ComboBox c, IEnumerable<object> items, bool editable = false)
        {
            string previo = c.Text;
            c.BeginUpdate();
            c.Items.Clear();
            c.Items.AddRange(items.ToArray());
            c.EndUpdate();
            int i = c.FindStringExact(previo);
            if (i >= 0) c.SelectedIndex = i;
            else if (editable) c.Text = previo;
            else if (c.Items.Count > 0) c.SelectedIndex = 0;
        }

        private static void Rellenar(ComboBox c, IEnumerable<ItemEstilo> items) => Rellenar(c, items.Cast<object>());

        private static void RellenarChecked(CheckedListBox l, IEnumerable<ItemEstilo> items)
        {
            var marcados = new HashSet<string>(l.CheckedItems.Cast<object>().Select(o => o.ToString()));
            l.Items.Clear();
            foreach (var i in items) l.Items.Add(i, marcados.Contains(i.Nombre));
        }

        private static Button Boton(string t) => new Button { Text = t, AutoSize = true, Padding = new Padding(6, 2, 6, 2) };
        private static TextBox Texto(string t = "") => new TextBox { Text = t, Width = 300 };
        private static CheckBox Check(string t, bool v) => new CheckBox { Text = t, Checked = v, AutoSize = true };
        private static ComboBox Combo(bool lista) => new ComboBox { Width = 300, DropDownStyle = lista ? ComboBoxStyle.DropDownList : ComboBoxStyle.DropDown };

        private static NumericUpDown Numero(decimal min, decimal max, decimal valor, int dec)
            => new NumericUpDown { Minimum = min, Maximum = max, Value = valor, DecimalPlaces = dec, Width = 110, Increment = dec == 0 ? 1 : 0.5m };

        private static DataGridView Grilla(bool soloLectura) => new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = soloLectura, AllowUserToAddRows = !soloLectura,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells, RowHeadersWidth = 30,
            BackgroundColor = SystemColors.Window
        };

        private static Control ConBoton(Control c, Button b) => Juntar(c, b);

        private static Control Juntar(params Control[] cs)
        {
            var f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            f.Controls.AddRange(cs);
            return f;
        }

        private static Control Titulado(string titulo, Control c)
        {
            var f = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true };
            f.Controls.Add(new Label { Text = titulo, AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
            f.Controls.Add(c);
            return f;
        }

        /// <summary>Ayudante de maquetación: pestaña con desplazamiento y una grilla de 2 columnas (etiqueta | control).</summary>
        private sealed class Grilla4
        {
            private readonly TableLayoutPanel _t;
            private readonly Color _acento;
            private int _fila;

            public Grilla4(TabControl tabs, string titulo)
            {
                var m = Tema.Modulos[Math.Min(tabs.TabPages.Count, Tema.Modulos.Length - 1)];
                _acento = m.Acento;
                var tp = new TabPage(titulo) { AutoScroll = true, Padding = new Padding(22, 16, 22, 16), BackColor = Tema.Fondo };

                // Tarjeta blanca que contiene la grilla de controles
                var tarjeta = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Tema.Tarjeta, Padding = new Padding(22, 14, 22, 20) };
                tarjeta.Paint += (s, e) =>
                {
                    using var pen = new Pen(Tema.Borde);
                    e.Graphics.DrawRectangle(pen, 0, 0, tarjeta.Width - 1, tarjeta.Height - 1);
                    using var b = new SolidBrush(_acento);
                    e.Graphics.FillRectangle(b, 0, 0, tarjeta.Width, 4);   // filete superior del color del módulo
                };
                _t = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, GrowStyle = TableLayoutPanelGrowStyle.AddRows, BackColor = Tema.Tarjeta };
                _t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));
                _t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                tarjeta.Controls.Add(_t);

                // Encabezado de la pestaña: icono + título grande + subtítulo
                var cab = new Tema.DoubleBufferedPanel { Dock = DockStyle.Top, Height = 64, BackColor = Tema.Fondo };
                cab.Paint += (s, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (var b = new SolidBrush(_acento)) g.FillEllipse(b, 0, 6, 46, 46);
                    TextRenderer.DrawText(g, m.Icono, Tema.FuenteIcono, new Rectangle(0, 6, 46, 46), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    using var f1 = new Font("Segoe UI", 16f, FontStyle.Bold);
                    TextRenderer.DrawText(g, m.Titulo, f1, new Point(58, 4), Tema.Texto);
                    TextRenderer.DrawText(g, m.Subtitulo, Tema.Fuente, new Point(60, 34), Tema.TextoSuave);
                };
                tp.Controls.Add(tarjeta);
                tp.Controls.Add(cab);
                tabs.TabPages.Add(tp);
            }

            public void Seccion(string t) => Ancho(Tema.Seccion(t, _acento));

            public void Par(string etiqueta, Control c)
            {
                _t.Controls.Add(new Label { Text = etiqueta, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 8, 0), ForeColor = Tema.TextoSuave, Font = Tema.FuenteNegrita }, 0, _fila);
                c.Margin = new Padding(0, 4, 0, 4);
                _t.Controls.Add(c, 1, _fila++);
            }

            public void Botones(params Button[] bs) => Ancho(Juntar(bs));

            public void Ancho(Control c)
            {
                _t.Controls.Add(c, 0, _fila);
                _t.SetColumnSpan(c, 2);
                _fila++;
            }

            public void Relleno(Control c, int alto)
            {
                c.Dock = DockStyle.None;
                c.Height = alto;
                c.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
                c.Width = 920;
                Ancho(c);
            }
        }
    }
}

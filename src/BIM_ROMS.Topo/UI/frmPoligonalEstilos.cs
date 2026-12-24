// =====================================================================================
//  Ventana no modal de TOPOPOLIG / POLIG / BOWDITCH (Entrega 2).
//  Pestaña 1 "Estilo y vista previa": biblioteca A-F + personales, grilla con TODAS las
//    opciones del estilo, interruptores ON/OFF rápidos, color AutoCAD (ACI/RGB), vista previa
//    en vivo con la muestra o con una polilínea del dibujo, y botones Aplicar / Reaplicar /
//    Guardar estilo / Renombrar / Restablecer / Eliminar / Exportar / Importar / Ajustar tamaños.
//  Pestaña 2 "Compensación": libreta de campo (ángulos G-M-S y distancias), 4 métodos
//    (Bowditch, Tránsito, Crandall, mínimos cuadrados), resultados en vivo, comparación de
//    métodos, dibujo de la poligonal compensada, cuadro y Excel.
//  Desde una ventana no modal no se interactúa con el editor: los botones lanzan comandos
//  (-TOPOPOLIG, -POLIG, BR_TOPOREAP, BR_TOPOTOMAR, BR_COMPDIB).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;
using VialPeru.Plugin.Topo;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.UI
{
    public enum ModoPoligonal { Suite, Acotar, Compensar }

    public sealed class frmPoligonalEstilos : Form
    {
        public static frmPoligonalEstilos Instancia { get; private set; }
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly Color Acento = Color.FromArgb(37, 99, 235);

        private ModoPoligonal _modo;
        private readonly TabControl _tabs = new TabControl { Dock = DockStyle.Fill };

        // ---- Pestaña de estilo ----
        private readonly ListBox _lista = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        private readonly PropertyGrid _grilla = new PropertyGrid { Dock = DockStyle.Fill, PropertySort = PropertySort.Categorized, ToolbarVisible = true, HelpVisible = true };
        private readonly CheckedListBox _switches = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false };
        private readonly VistaPreviaPoligonal _vista = new VistaPreviaPoligonal { Dock = DockStyle.Fill };
        private readonly RadioButton _rbMuestra = new RadioButton { Text = "Muestra", Checked = true, AutoSize = true };
        private readonly RadioButton _rbPol = new RadioButton { Text = "Polilínea del dibujo", AutoSize = true, Enabled = false };
        private readonly CheckBox _chkOscuro = new CheckBox { Text = "Fondo oscuro", AutoSize = true };
        private readonly RadioButton _rbSuite = new RadioButton { Text = "Suite completa (achurado, cuadros y Excel)", AutoSize = true, ForeColor = Color.White };
        private readonly RadioButton _rbAcotar = new RadioButton { Text = "Solo acotar y cuadro", AutoSize = true, ForeColor = Color.White };
        private readonly ToolTip _tips = new ToolTip { AutoPopDelay = 12000 };
        private List<(double X, double Y)> _pol;
        private bool _polCerrada;
        private EstiloPoligonal _copiaGuardada;
        private bool _llenando;

        // ---- Pestaña de compensación ----
        private readonly DataGridView _libreta = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, RowHeadersWidth = 28 };
        private readonly DataGridView _resultado = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false };
        private readonly ComboBox _cboMetodo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
        private readonly ComboBox _cboSentido = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
        private readonly TextBox _txtAz = new TextBox { Width = 110, Text = "0°00'00\"" };
        private readonly TextBox _txtE = new TextBox { Width = 105, Text = "500000.000" };
        private readonly TextBox _txtN = new TextBox { Width = 105, Text = "8500000.000" };
        private readonly NumericUpDown _numSa = new NumericUpDown { Width = 60, DecimalPlaces = 1, Minimum = 0.1m, Maximum = 120, Value = 5 };
        private readonly NumericUpDown _numSmm = new NumericUpDown { Width = 60, DecimalPlaces = 1, Minimum = 0.1m, Maximum = 100, Value = 3 };
        private readonly NumericUpDown _numPpm = new NumericUpDown { Width = 60, DecimalPlaces = 1, Minimum = 0, Maximum = 100, Value = 2 };
        private readonly NumericUpDown _numPrec = new NumericUpDown { Width = 80, Minimum = 500, Maximum = 1000000, Increment = 1000, Value = 5000 };
        private readonly NumericUpDown _numK = new NumericUpDown { Width = 55, DecimalPlaces = 1, Minimum = 1, Maximum = 120, Value = 10 };
        private readonly Label _lblResumen = new Label { Dock = DockStyle.Fill, Font = new Font("Consolas", 9f), Padding = new Padding(6) };
        private readonly VistaPreviaPoligonal _vistaComp = new VistaPreviaPoligonal { Dock = DockStyle.Fill };
        private readonly CheckBox _chkAnotar = new CheckBox { Text = "Anotar con el estilo activo", Checked = true, AutoSize = true, ForeColor = Color.White };
        private readonly CheckBox _chkCuadro = new CheckBox { Text = "Insertar cuadro", Checked = true, AutoSize = true, ForeColor = Color.White };
        private readonly CheckBox _chkExcel = new CheckBox { Text = "Exportar Excel", AutoSize = true, ForeColor = Color.White };
        private ResultadoCompensacion _r;
        private ObservacionesPoligonal _obs;

        // =====================================================================
        public static void Mostrar(ModoPoligonal modo)
        {
            if (Instancia == null || Instancia.IsDisposed) Instancia = new frmPoligonalEstilos();
            Instancia.CambiarModo(modo);
            if (!Instancia.Visible) AcApp.ShowModelessDialog(Instancia);
            else Instancia.Activate();
        }

        private frmPoligonalEstilos()
        {
            Size = new Size(1360, 840);
            MinimumSize = new Size(1100, 680);
            StartPosition = FormStartPosition.CenterScreen;
            Font = Tema.Fuente;
            BackColor = Tema.Fondo;
            ForeColor = Tema.Texto;

            var pEstilo = new TabPage("  🎨  Estilo y vista previa  ") { BackColor = Tema.Fondo, Padding = new Padding(8) };
            var pComp = new TabPage("  📐  Compensación (libreta de campo)  ") { BackColor = Tema.Fondo, Padding = new Padding(8) };
            ConstruirEstilo(pEstilo);
            ConstruirCompensacion(pComp);
            _tabs.TabPages.Add(pEstilo);
            _tabs.TabPages.Add(pComp);
            _tabs.SelectedIndexChanged += (s, e) => ActualizarPie();

            Controls.Add(_tabs);
            Controls.Add(Pie());
            Controls.Add(Tema.CrearEncabezado("Poligonales con estilo  ·  TOPOPOLIG · POLIG · BOWDITCH",
                "Vista previa en vivo · estilos A-F y personales · 4 métodos de compensación  —  " + Licencia.Autor, "BIM_ROMS_UTILIDADES", "📐", Tema.ModulosTopo));
            _tabs.BringToFront();
            FormClosing += (s, e) => EstilosTopo.Guardar();
            LlenarLista();
            CargarEjemplo();
        }

        private void CambiarModo(ModoPoligonal m)
        {
            _modo = m;
            Text = $"BIM_ROMS · {(m == ModoPoligonal.Compensar ? "BOWDITCH - Compensación de poligonales" : m == ModoPoligonal.Acotar ? "POLIG - Acotar poligonal y cuadro" : "TOPOPOLIG - Suite maestra")}  ·  {Licencia.Empresa}";
            _tabs.SelectedIndex = m == ModoPoligonal.Compensar ? 1 : 0;
            _rbSuite.Checked = m != ModoPoligonal.Acotar;
            _rbAcotar.Checked = m == ModoPoligonal.Acotar;
            ActualizarPie();
        }

        // =====================================================================
        //  Utilidades de interfaz
        // =====================================================================
        private Button Boton(string texto, Color color, EventHandler click, string ayuda = null)
        {
            var b = new Button { Text = texto, AutoSize = true, Margin = new Padding(3), MinimumSize = new Size(0, 30) };
            Tema.EstilizarBoton(b, color);
            b.Click += (s, e) =>
            {
                try { click(s, e); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "BIM_ROMS", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            if (ayuda != null) _tips.SetToolTip(b, ayuda);
            return b;
        }

        private static void Enviar(string comando)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) { MessageBox.Show("Abra un dibujo primero.", "BIM_ROMS"); return; }
            doc.SendStringToExecute("\x03\x03_" + comando + " ", true, false, true);
        }

        public static string Preguntar(IWin32Window dueño, string titulo, string mensaje, string valor)
        {
            using (var f = new Form { Text = titulo, Size = new Size(460, 170), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, Font = Tema.Fuente })
            {
                var l = new Label { Text = mensaje, Location = new Point(12, 12), Size = new Size(420, 22) };
                var t = new TextBox { Text = valor ?? "", Location = new Point(12, 40), Width = 420 };
                var ok = new Button { Text = "Aceptar", DialogResult = DialogResult.OK, Location = new Point(262, 82), Width = 80 };
                var no = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Location = new Point(352, 82), Width = 80 };
                f.Controls.AddRange(new Control[] { l, t, ok, no });
                f.AcceptButton = ok; f.CancelButton = no;
                return f.ShowDialog(dueño) == DialogResult.OK ? t.Text : null;
            }
        }

        private Control Pie()
        {
            var pie = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 54, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8, 9, 8, 6), BackColor = Tema.Barra, WrapContents = false };
            pie.Tag = "pie";
            return pie;
        }

        private void ActualizarPie()
        {
            var pie = Controls.OfType<FlowLayoutPanel>().FirstOrDefault(c => (string)c.Tag == "pie");
            if (pie == null) return;
            pie.SuspendLayout();
            pie.Controls.Clear();
            if (_tabs.SelectedIndex == 0)
            {
                pie.Controls.Add(_rbSuite);
                pie.Controls.Add(_rbAcotar);
                pie.Controls.Add(Boton("▶  Aplicar a poligonales…", Tema.Exito, (s, e) => { EstilosTopo.Guardar(); Enviar(_rbAcotar.Checked ? "-POLIG" : "-TOPOPOLIG"); },
                    "Guarda el estilo y pide las poligonales del dibujo para anotarlas (y, en la suite, achurado, cuadros y Excel)."));
                pie.Controls.Add(Boton("⟳  Reaplicar a lo dibujado", Acento, (s, e) => { EstilosTopo.Guardar(); Enviar("BR_TOPOREAP"); },
                    "Vuelve a dibujar con el estilo activo todas las poligonales ya anotadas por BIM_ROMS."));
            }
            else
            {
                pie.Controls.Add(_chkAnotar);
                pie.Controls.Add(_chkCuadro);
                pie.Controls.Add(_chkExcel);
                pie.Controls.Add(Boton("▶  Dibujar poligonal compensada", Tema.Exito, (s, e) => DibujarCompensada(),
                    "Dibuja la poligonal compensada en BR-TOPO-COMPENSADA, la anota con el estilo activo e inserta el cuadro."));
                pie.Controls.Add(Boton("📊  Solo Excel", Acento, (s, e) => { var w = Trabajo(); if (w != null) modEstiloPoligonal.ExportarExcel(w); }));
            }
            pie.Controls.Add(Boton("Cerrar", Color.FromArgb(71, 85, 105), (s, e) => Close()));
            pie.ResumeLayout();
        }

        // =====================================================================
        //  Pestaña 1: estilo y vista previa
        // =====================================================================
        private void ConstruirEstilo(TabPage pagina)
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 285));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 390));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // --- Columna 1: biblioteca, botones e interruptores ---
            var c1 = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1 };
            c1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c1.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
            c1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c1.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            c1.Controls.Add(Tema.Seccion("Biblioteca de estilos (A-F + personales)", Acento), 0, 0);
            _lista.SelectedIndexChanged += (s, e) => SeleccionarEstilo();
            c1.Controls.Add(_lista, 0, 1);
            var bots = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            var gris = Color.FromArgb(71, 85, 105);
            bots.Controls.Add(Boton("💾 Guardar estilo", Tema.Exito, (s, e) => GuardarEstilo(), "Guarda una copia del estilo actual como estilo personal (P1, P2…)."));
            bots.Controls.Add(Boton("✎ Renombrar", Acento, (s, e) => Renombrar()));
            bots.Controls.Add(Boton("↺ Restablecer", Tema.Alerta, (s, e) => Restablecer(), "Fábrica: vuelve a los valores originales. Personal: deshace los cambios desde que lo eligió."));
            bots.Controls.Add(Boton("🗑 Eliminar", Tema.Peligro, (s, e) => Eliminar(), "Elimina un estilo personal (los de fábrica no se eliminan)."));
            bots.Controls.Add(Boton("⇪ Exportar", gris, (s, e) => Exportar(), "Guarda el estilo en un archivo .xml para compartirlo."));
            bots.Controls.Add(Boton("⇩ Importar", gris, (s, e) => Importar(), "Agrega un estilo desde un archivo .xml como estilo personal."));
            bots.Controls.Add(Boton("📏 Ajustar tamaños", gris, (s, e) => AjustarTamanos(), "Multiplica radios y alturas de texto del estilo por un factor (o los ajusta al tamaño de la polilínea)."));
            c1.Controls.Add(bots, 0, 2);
            c1.Controls.Add(Tema.Seccion("Interruptores ON / OFF", Acento), 0, 3);
            _switches.ItemCheck += (s, e) => { if (!_llenando && IsHandleCreated) BeginInvoke(new Action(CambiarInterruptor)); };
            c1.Controls.Add(_switches, 0, 4);
            t.Controls.Add(c1, 0, 0);

            // --- Columna 2: grilla con todas las opciones ---
            var c2 = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
            c2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c2.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            c2.Controls.Add(Tema.Seccion("Opciones del estilo (todas editables)", Acento), 0, 0);
            var herr = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            herr.Controls.Add(Boton("🎨 Color AutoCAD…", Color.FromArgb(124, 58, 237), (s, e) => ElegirColor(), "Elija un color ACI o RGB con el diálogo de AutoCAD para la opción de color seleccionada en la grilla."));
            herr.Controls.Add(Boton("⊞ Expandir todo", gris, (s, e) => _grilla.ExpandAllGridItems()));
            herr.Controls.Add(Boton("⊟ Contraer", gris, (s, e) => _grilla.CollapseAllGridItems()));
            c2.Controls.Add(herr, 0, 1);
            _grilla.PropertyValueChanged += (s, e) => { Cambiado(); LlenarInterruptores(); };
            c2.Controls.Add(_grilla, 0, 2);
            t.Controls.Add(c2, 1, 0);

            // --- Columna 3: vista previa ---
            var c3 = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
            c3.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c3.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c3.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            c3.Controls.Add(Tema.Seccion("Vista previa en vivo (igual a lo que se dibuja)", Acento), 0, 0);
            var barra = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            barra.Controls.Add(_rbMuestra);
            barra.Controls.Add(_rbPol);
            barra.Controls.Add(Boton("⌖ Tomar polilínea del dibujo", Acento, (s, e) => Enviar("BR_TOPOTOMAR"), "Elija una polilínea en el dibujo para verla con el estilo."));
            barra.Controls.Add(_chkOscuro);
            _rbMuestra.CheckedChanged += (s, e) => RefrescarVista();
            _rbPol.CheckedChanged += (s, e) => RefrescarVista();
            _rbAcotar.CheckedChanged += (s, e) => RefrescarVista();
            _chkOscuro.CheckedChanged += (s, e) => { _vista.FondoOscuro = _chkOscuro.Checked; _vista.Invalidate(); };
            c3.Controls.Add(barra, 0, 1);
            c3.Controls.Add(_vista, 0, 2);
            t.Controls.Add(c3, 2, 0);
            pagina.Controls.Add(t);
        }

        private void LlenarLista(string seleccionar = null)
        {
            _llenando = true;
            var b = EstilosTopo.Biblioteca;
            _lista.Items.Clear();
            foreach (var e in b.Estilos) _lista.Items.Add(e);
            var sel = b.Buscar(seleccionar ?? b.Activo) ?? b.Estilos.First();
            _llenando = false;
            _lista.SelectedItem = sel;
        }

        private EstiloPoligonal Actual => _lista.SelectedItem as EstiloPoligonal;

        private void SeleccionarEstilo()
        {
            if (_llenando || Actual == null) return;
            EstilosTopo.Biblioteca.Activo = Actual.Codigo;
            _copiaGuardada = Actual.Clonar();
            _grilla.SelectedObject = Actual;
            LlenarInterruptores();
            RefrescarVista();
            EstilosTopo.Guardar();
        }

        private void Cambiado()
        {
            int i = _lista.SelectedIndex;
            if (i >= 0) { _llenando = true; _lista.Items[i] = _lista.Items[i]; _llenando = false; }   // refresca el nombre
            RefrescarVista();
            EstilosTopo.Guardar();
        }

        /// <summary>Todas las opciones ON/OFF del estilo, como casillas.</summary>
        private void LlenarInterruptores()
        {
            var e = Actual;
            if (e == null) return;
            _llenando = true;
            _switches.Items.Clear();
            foreach (PropertyDescriptor p in TypeDescriptor.GetProperties(e))
            {
                if (!(p.GetValue(e) is ParteEstilo parte)) continue;
                foreach (PropertyDescriptor q in TypeDescriptor.GetProperties(parte))
                    if (q.PropertyType == typeof(bool))
                        _switches.Items.Add(new Interruptor(p, q, $"{p.DisplayName} · {q.DisplayName}"), (bool)q.GetValue(parte));
            }
            _llenando = false;
        }

        private sealed class Interruptor
        {
            public PropertyDescriptor Parte, Prop; public string Texto;
            public Interruptor(PropertyDescriptor p, PropertyDescriptor q, string t) { Parte = p; Prop = q; Texto = t; }
            public override string ToString() => Texto;
        }

        private void CambiarInterruptor()
        {
            if (_llenando || Actual == null) return;
            for (int i = 0; i < _switches.Items.Count; i++)
            {
                var s = (Interruptor)_switches.Items[i];
                s.Prop.SetValue(s.Parte.GetValue(Actual), _switches.GetItemChecked(i));
            }
            _grilla.Refresh();
            Cambiado();
        }

        private void RefrescarVista()
        {
            var e = Actual;
            _vista.Estilo = e;
            bool usarPol = _rbPol.Checked && _pol != null;
            _vista.Puntos = usarPol ? _pol : DisenoAnotacion.Muestra();
            _vista.Cerrado = usarPol ? _polCerrada : true;
            _vista.Achurar = !_rbAcotar.Checked;
            try
            {
                var d = new DisenoAnotacion(_vista.Puntos, _vista.Cerrado);
                _vista.Leyenda = $"{e}  ·  {(usarPol ? "polilínea del dibujo" : "muestra")}  ·  {d.P.Count} vértices  ·  " +
                                 (d.Cerrado ? $"área {d.Area:N2} m²  ·  perímetro {d.Perimetro:N2} m" : $"longitud {d.Perimetro:N2} m");
            }
            catch { _vista.Leyenda = e?.ToString() ?? ""; }
            _vista.Invalidate();
        }

        /// <summary>Llamado por el comando BR_TOPOTOMAR con la polilínea elegida.</summary>
        public void RecibirPolilinea(List<(double X, double Y)> v, bool cerrada)
        {
            if (v == null || v.Count < 2) return;
            if (_tabs.SelectedIndex == 1)
            {
                try
                {
                    ObservacionesPoligonal o;
                    if (cerrada) o = ObservacionesPoligonal.DesdeCoordenadas(v);
                    else
                    {
                        double gap = Topografia.Distancia(v[0], v[v.Count - 1]), per = Topografia.Perimetro(v, false);
                        if (v.Count < 4 || gap > per * 0.05)
                            throw new InvalidOperationException("La polilínea abierta debe volver cerca de su inicio (poligonal medida con error de cierre).");
                        o = ObservacionesPoligonal.DesdeMedicion(v);
                    }
                    CargarObservaciones(o);
                    Log.Info($"Libreta cargada desde la polilínea: {o.N} vértices.");
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "BIM_ROMS", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                return;
            }
            _pol = v; _polCerrada = cerrada;
            _rbPol.Enabled = true; _rbPol.Checked = true;
            RefrescarVista();
        }

        private void GuardarEstilo()
        {
            if (Actual == null) return;
            string n = Preguntar(this, "Guardar estilo", "Nombre del nuevo estilo personal:", Actual.Nombre + " (personal)");
            if (n == null) return;
            var e = EstilosTopo.Biblioteca.GuardarComo(Actual, n);
            EstilosTopo.Guardar();
            LlenarLista(e.Codigo);
            Log.Info($"Estilo guardado: {e}.");
        }

        private void Renombrar()
        {
            if (Actual == null) return;
            string n = Preguntar(this, "Renombrar estilo", "Nuevo nombre:", Actual.Nombre);
            if (n == null || !EstilosTopo.Biblioteca.Renombrar(Actual.Codigo, n)) return;
            EstilosTopo.Guardar();
            LlenarLista(Actual.Codigo);
        }

        private void Restablecer()
        {
            var e = Actual;
            if (e == null) return;
            if (e.DeFabrica)
            {
                if (MessageBox.Show(this, $"¿Restablecer \"{e}\" a sus valores de fábrica?", "BIM_ROMS", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                EstilosTopo.Biblioteca.Restablecer(e.Codigo);
            }
            else
            {
                int i = EstilosTopo.Biblioteca.Estilos.IndexOf(e);
                if (i >= 0 && _copiaGuardada != null) EstilosTopo.Biblioteca.Estilos[i] = _copiaGuardada.Clonar();
            }
            EstilosTopo.Guardar();
            LlenarLista(e.Codigo);
        }

        private void Eliminar()
        {
            var e = Actual;
            if (e == null) return;
            if (e.DeFabrica) { MessageBox.Show(this, "Los estilos de fábrica (A-F) no se eliminan; use Restablecer.", "BIM_ROMS"); return; }
            if (MessageBox.Show(this, $"¿Eliminar el estilo \"{e}\"?", "BIM_ROMS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            EstilosTopo.Biblioteca.Eliminar(e.Codigo);
            EstilosTopo.Guardar();
            LlenarLista();
        }

        private void Exportar()
        {
            if (Actual == null) return;
            using (var d = new SaveFileDialog { Filter = "Estilo BIM_ROMS (*.xml)|*.xml", FileName = "Estilo_" + Actual.Codigo + "_" + string.Concat(Actual.Nombre.Where(char.IsLetterOrDigit)) + ".xml" })
                if (d.ShowDialog(this) == DialogResult.OK) { BibliotecaEstilos.ExportarEstilo(Actual, d.FileName); Log.Info("Estilo exportado: " + d.FileName); }
        }

        private void Importar()
        {
            using (var d = new OpenFileDialog { Filter = "Estilo BIM_ROMS (*.xml)|*.xml" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                var e = EstilosTopo.Biblioteca.ImportarEstilo(d.FileName);
                EstilosTopo.Guardar();
                LlenarLista(e.Codigo);
                Log.Info($"Estilo importado: {e}.");
            }
        }

        private void AjustarTamanos()
        {
            var e = Actual;
            if (e == null) return;
            string sugerido = "1.5";
            if (_pol != null && _pol.Count >= 2)
            {
                double ext = Math.Max(_pol.Max(q => q.X) - _pol.Min(q => q.X), _pol.Max(q => q.Y) - _pol.Min(q => q.Y));
                sugerido = (ext / 60.0).ToString("0.###", Inv);   // la muestra mide ~60 m
            }
            string t = Preguntar(this, "Ajustar tamaños", "Factor para radios y alturas de texto (sugerido según la polilínea):", sugerido);
            if (t == null) return;
            if (!double.TryParse(t.Replace(',', '.'), NumberStyles.Float, Inv, out double k) || k <= 0) { MessageBox.Show(this, "Factor no válido.", "BIM_ROMS"); return; }
            e.Vertice.Radio *= k; e.Vertice.Altura *= k;
            e.Angulo.Radio *= k; e.Angulo.Altura *= k;
            e.Tramo.Altura *= k;
            e.Resumen.Altura *= k;
            e.Cuadro.Altura *= k;
            _grilla.Refresh();
            Cambiado();
        }

        private void ElegirColor()
        {
            var item = _grilla.SelectedGridItem;
            var pd = item?.PropertyDescriptor;
            if (pd == null || pd.PropertyType != typeof(string) || !pd.Name.Contains("Color"))
            { MessageBox.Show(this, "Seleccione primero en la grilla una opción de color (Color, Color del texto, Color del sector…).", "BIM_ROMS"); return; }
            object destino = item.Parent?.Value is ParteEstilo parte ? parte : (object)Actual;
            var actual = ColorBR.Leer(pd.GetValue(destino) as string);
            var dlg = new Autodesk.AutoCAD.Windows.ColorDialog { IncludeByBlockByLayer = true };
            dlg.Color = actual.EsRgb ? Autodesk.AutoCAD.Colors.Color.FromRgb(actual.R, actual.G, actual.B)
                      : actual.Aci == 256 ? Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByLayer, 256)
                      : Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, actual.Aci == 0 ? (short)7 : actual.Aci);
            if (dlg.ShowDialog() != DialogResult.OK) return;
            var c = dlg.Color;
            string valor = c.ColorMethod == Autodesk.AutoCAD.Colors.ColorMethod.ByLayer ? "256"
                         : c.ColorMethod == Autodesk.AutoCAD.Colors.ColorMethod.ByBlock ? "0"
                         : c.ColorMethod == Autodesk.AutoCAD.Colors.ColorMethod.ByAci ? c.ColorIndex.ToString(Inv)
                         : $"{c.Red},{c.Green},{c.Blue}";
            pd.SetValue(destino, valor);
            _grilla.Refresh();
            Cambiado();
        }

        // =====================================================================
        //  Pestaña 2: compensación
        // =====================================================================
        private void ConstruirCompensacion(TabPage pagina)
        {
            foreach (MetodoCompensacion m in Enum.GetValues(typeof(MetodoCompensacion))) _cboMetodo.Items.Add(new ItemMetodo(m));
            _cboMetodo.SelectedIndex = 0;
            _cboSentido.Items.AddRange(new object[] { "Antihorario (+1)", "Horario (−1)" });
            _cboSentido.SelectedIndex = 0;

            var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
            raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var prm = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(2) };
            void Campo(string etiqueta, Control c, string ayuda = null)
            {
                var l = new Label { Text = etiqueta, AutoSize = true, Margin = new Padding(8, 8, 2, 0) };
                c.Margin = new Padding(0, 4, 4, 0);
                prm.Controls.Add(l); prm.Controls.Add(c);
                if (ayuda != null) { _tips.SetToolTip(l, ayuda); _tips.SetToolTip(c, ayuda); }
            }
            Campo("Método", _cboMetodo, "Bowditch: según la longitud. Tránsito: según |ΔE| y |ΔN|. Crandall: ángulos fijos. Mínimos cuadrados: ajuste riguroso con pesos.");
            Campo("Az. V1→V2", _txtAz, "Azimut del primer lado: 45.5 · 45°30'15\" · N45°30'15\"E.");
            Campo("E V1", _txtE);
            Campo("N V1", _txtN);
            Campo("Sentido", _cboSentido, "Antihorario: el interior queda a la izquierda al recorrer V1→V2→…");
            Campo("σ ángulo (\")", _numSa, "Solo mínimos cuadrados: precisión angular del instrumento.");
            Campo("σ dist (mm)", _numSmm);
            Campo("+ ppm", _numPpm);
            Campo("Precisión mín. 1/", _numPrec, "Tolerancia lineal (DG-2018 / términos de referencia).");
            Campo("k angular (\")", _numK, "Tolerancia angular = k·√n segundos.");
            prm.Controls.Add(Boton("⚖ Comparar 4 métodos", Color.FromArgb(124, 58, 237), (s, e) => Comparar(), "Área y diferencias de coordenadas de los 4 métodos con la misma libreta."));
            foreach (Control c in new Control[] { _cboMetodo, _cboSentido }) ((ComboBox)c).SelectedIndexChanged += (s, e) => Calcular();
            foreach (var c in new[] { _txtAz, _txtE, _txtN }) c.TextChanged += (s, e) => Calcular();
            foreach (var c in new[] { _numSa, _numSmm, _numPpm, _numPrec, _numK }) c.ValueChanged += (s, e) => Calcular();
            raiz.Controls.Add(prm, 0, 0);

            var cuerpo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 420));
            cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Libreta de campo
            var izq = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
            izq.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            izq.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            izq.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            izq.Controls.Add(Tema.Seccion("Libreta de campo: ángulo interno y lado", Acento), 0, 0);
            var bl = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            var gris = Color.FromArgb(71, 85, 105);
            bl.Controls.Add(Boton("⌖ Desde polilínea", Acento, (s, e) => Enviar("BR_TOPOTOMAR"), "Cerrada: ángulos y lados exactos. Abierta que vuelve al inicio: poligonal medida con su error de cierre."));
            bl.Controls.Add(Boton("＋ Vértice", gris, (s, e) => { _libreta.Rows.Add("V" + (_libreta.Rows.Count + 1), "90°00'00\"", "10.000"); Calcular(); }));
            bl.Controls.Add(Boton("－ Quitar", gris, (s, e) => { if (_libreta.CurrentRow != null) { _libreta.Rows.Remove(_libreta.CurrentRow); Calcular(); } }));
            bl.Controls.Add(Boton("📋 Pegar de Excel", gris, (s, e) => PegarExcel(), "Pegue columnas Vértice · Ángulo · Distancia (o Ángulo · Distancia) copiadas de Excel."));
            bl.Controls.Add(Boton("Ejemplo", gris, (s, e) => CargarEjemplo()));
            izq.Controls.Add(bl, 0, 1);
            _libreta.Columns.Add("V", "Vértice");
            _libreta.Columns.Add("A", "Ángulo interno (G-M-S)");
            _libreta.Columns.Add("D", "Lado Vi→Vi+1 (m)");
            _libreta.Columns[0].Width = 70; _libreta.Columns[1].Width = 170; _libreta.Columns[2].Width = 130;
            Tema.EstilizarGrilla(_libreta, Acento);
            _libreta.ReadOnly = false;
            _libreta.CellEndEdit += (s, e) => Calcular();
            izq.Controls.Add(_libreta, 0, 2);
            cuerpo.Controls.Add(izq, 0, 0);

            // Resultados
            var der = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1 };
            der.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            der.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            der.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            der.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            der.Controls.Add(Tema.Seccion("Resultados (se recalculan al editar)", Acento), 0, 0);
            Tema.EstilizarGrilla(_resultado, Acento);
            der.Controls.Add(_resultado, 0, 1);
            der.Controls.Add(Tema.Seccion("Cierre y gráfico (rojo: medido · verde: compensado · ámbar: error)", Acento), 0, 2);
            var abajo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            abajo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            abajo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            abajo.Controls.Add(_lblResumen, 0, 0);
            abajo.Controls.Add(_vistaComp, 1, 0);
            der.Controls.Add(abajo, 0, 3);
            cuerpo.Controls.Add(der, 1, 0);

            raiz.Controls.Add(cuerpo, 0, 1);
            pagina.Controls.Add(raiz);
        }

        private sealed class ItemMetodo
        {
            public MetodoCompensacion M;
            public ItemMetodo(MetodoCompensacion m) { M = m; }
            public override string ToString() => Compensacion.Nombre(M);
        }

        private void CargarEjemplo()
        {
            var o = ObservacionesPoligonal.DesdeCoordenadas(DisenoAnotacion.Muestra().Select(p => (p.X + 500000, p.Y + 8500000)).ToList());
            double[] dSeg = { 8, -3, 5, 4, -2 }; double[] dDist = { 0.012, -0.008, 0.015, 0.004, -0.010 };
            for (int i = 0; i < o.N; i++) { o.Angulos[i] += dSeg[i] / 3600.0; o.Distancias[i] += dDist[i]; }
            CargarObservaciones(o);
        }

        private void CargarObservaciones(ObservacionesPoligonal o)
        {
            _llenando = true;
            _libreta.Rows.Clear();
            for (int i = 0; i < o.N; i++)
                _libreta.Rows.Add(EstilosTopo.Activo.NombreVertice(i), Topografia.GMS(o.Angulos[i], 1), o.Distancias[i].ToString("F4", Inv));
            _txtAz.Text = Topografia.GMS(o.AzimutInicial, 1);
            _txtE.Text = o.EsteInicial.ToString("F3", Inv);
            _txtN.Text = o.NorteInicial.ToString("F3", Inv);
            _cboSentido.SelectedIndex = o.Sentido >= 0 ? 0 : 1;
            _llenando = false;
            Calcular();
        }

        private void PegarExcel()
        {
            string t = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(t)) { MessageBox.Show(this, "El portapapeles está vacío.", "BIM_ROMS"); return; }
            var filas = t.Replace("\r", "").Split('\n').Where(x => x.Trim().Length > 0).Select(x => x.Split('\t', ';')).ToList();
            _llenando = true;
            _libreta.Rows.Clear();
            foreach (var f in filas)
            {
                if (f.Length >= 3) _libreta.Rows.Add(f[0].Trim(), f[1].Trim(), f[2].Trim());
                else if (f.Length == 2) _libreta.Rows.Add("V" + (_libreta.Rows.Count + 1), f[0].Trim(), f[1].Trim());
            }
            // Si la primera fila es un encabezado, se quita
            if (_libreta.Rows.Count > 0 && !EsNumero(Convert.ToString(_libreta.Rows[0].Cells[2].Value))) _libreta.Rows.RemoveAt(0);
            _llenando = false;
            Calcular();
        }

        private static bool EsNumero(string s) => double.TryParse((s ?? "").Replace(',', '.'), NumberStyles.Float, Inv, out _);

        private ObservacionesPoligonal LeerLibreta()
        {
            int n = _libreta.Rows.Count;
            var o = new ObservacionesPoligonal { Angulos = new double[n], Distancias = new double[n], Sentido = _cboSentido.SelectedIndex == 1 ? -1 : 1 };
            for (int i = 0; i < n; i++)
            {
                var row = _libreta.Rows[i];
                try { o.Angulos[i] = Topografia.LeerAngulo(Convert.ToString(row.Cells[1].Value)); }
                catch { throw new FormatException($"Ángulo no válido en la fila {i + 1}."); }
                if (!double.TryParse(Convert.ToString(row.Cells[2].Value).Replace(',', '.'), NumberStyles.Float, Inv, out double d))
                    throw new FormatException($"Distancia no válida en la fila {i + 1}.");
                o.Distancias[i] = d;
            }
            o.AzimutInicial = Topografia.LeerAngulo(_txtAz.Text);
            if (!double.TryParse(_txtE.Text.Replace(',', '.'), NumberStyles.Float, Inv, out double e0) ||
                !double.TryParse(_txtN.Text.Replace(',', '.'), NumberStyles.Float, Inv, out double n0))
                throw new FormatException("Coordenadas iniciales no válidas.");
            o.EsteInicial = e0; o.NorteInicial = n0;
            return o;
        }

        private PrecisionInstrumento Precision => new PrecisionInstrumento
        { SigmaAnguloSeg = (double)_numSa.Value, SigmaDistanciaMm = (double)_numSmm.Value, SigmaDistanciaPpm = (double)_numPpm.Value };

        private MetodoCompensacion Metodo => ((ItemMetodo)_cboMetodo.SelectedItem).M;

        private string[] Nombres => Enumerable.Range(0, _libreta.Rows.Count)
            .Select(i => Convert.ToString(_libreta.Rows[i].Cells[0].Value) is string s && s.Trim().Length > 0 ? s.Trim() : "V" + (i + 1)).ToArray();

        private void Calcular()
        {
            if (_llenando || _cboMetodo.SelectedItem == null) return;
            _resultado.Columns.Clear();
            _r = null;
            try
            {
                _obs = LeerLibreta();
                _r = Compensacion.Calcular(_obs, Metodo, Precision);
            }
            catch (Exception ex)
            {
                _lblResumen.ForeColor = Tema.Peligro;
                _lblResumen.Text = "⚠ " + ex.Message;
                _vistaComp.Compensado = null; _vistaComp.Invalidate();
                return;
            }
            var r = _r; var nom = Nombres;
            foreach (var c in new[] { "Vértice", "Áng. comp.", "Corr. (\")", "Azimut", "Dist. comp.", "ΔE", "ΔN", "Corr. ΔE", "Corr. ΔN", "Este", "Norte" })
                _resultado.Columns.Add(c, c);
            for (int i = 0; i < r.N; i++)
                _resultado.Rows.Add(nom[i], Topografia.GMS(r.AngulosCompensados[i], 1), r.CorreccionAngularSeg[i].ToString("F2", Inv), Topografia.GMS(r.Azimuts[i], 1),
                    r.DistanciasCompensadas[i].ToString("F4", Inv), r.ProyeccionE[i].ToString("F4", Inv), r.ProyeccionN[i].ToString("F4", Inv),
                    r.CorreccionE[i].ToString("F4", Inv), r.CorreccionN[i].ToString("F4", Inv), r.Este[i].ToString("F3", Inv), r.Norte[i].ToString("F3", Inv));

            double k = (double)_numK.Value, pm = (double)_numPrec.Value;
            bool okA = r.CumpleAngular(k), okL = r.CumpleLineal(pm);
            _lblResumen.ForeColor = okA && okL ? Color.FromArgb(5, 120, 85) : Tema.Peligro;
            _lblResumen.Text =
                $"Método: {Compensacion.Nombre(r.Metodo)}\n" +
                $"Σ ángulos  = {Topografia.GMS(r.SumaAngulos, 1)}   teórico {Topografia.GMS(r.SumaTeorica)}\n" +
                $"Error ang. = {r.ErrorAngularSeg,8:F1}\"   tolerancia {r.ToleranciaAngularSeg(k):F1}\"  → {(okA ? "CUMPLE" : "NO CUMPLE")}\n" +
                $"Error ΔE   = {r.ErrorE,10:F4} m\nError ΔN   = {r.ErrorN,10:F4} m\n" +
                $"Error lin. = {r.ErrorLineal,10:F4} m   perímetro {r.Perimetro:N3} m\n" +
                $"Precisión  = {r.TextoPrecision}   mínima 1/{pm:N0}  → {(okL ? "CUMPLE" : "NO CUMPLE")}\n" +
                $"Área comp. = {r.Area:N2} m²  ({r.Area / 10000:N4} ha)" +
                (r.Metodo == MetodoCompensacion.MinimosCuadrados ? $"\nσ0 = {r.SigmaCero:F3} · iteraciones {r.Iteraciones}" : "");

            // Gráfico: recorrido medido (sin compensar) y compensado
            var med = new List<(double X, double Y)> { (_obs.EsteInicial, _obs.NorteInicial) };
            double az = _obs.AzimutInicial;
            for (int i = 0; i < _obs.N; i++)
            {
                if (i > 0) az = Topografia.Normalizar360(az + 180 + _obs.Sentido * _obs.Angulos[i]);
                var u = med[med.Count - 1];
                med.Add((u.X + _obs.Distancias[i] * Math.Sin(az * Math.PI / 180), u.Y + _obs.Distancias[i] * Math.Cos(az * Math.PI / 180)));
            }
            _vistaComp.Medido = med;
            _vistaComp.Compensado = Enumerable.Range(0, r.N).Select(i => (r.Este[i], r.Norte[i])).ToList();
            _vistaComp.Leyenda = $"Error de cierre {r.ErrorLineal * 1000:F1} mm · {r.TextoPrecision}";
            _vistaComp.Invalidate();
        }

        private void Comparar()
        {
            var o = LeerLibreta();
            var lineas = new List<string> { "MÉTODO                ÁREA (m²)        Δ máx. coord (mm)   corr. ang. máx (\")" };
            ResultadoCompensacion b = null;
            foreach (MetodoCompensacion m in Enum.GetValues(typeof(MetodoCompensacion)))
            {
                var r = Compensacion.Calcular(o, m, Precision);
                b = b ?? r;
                double dmax = Enumerable.Range(0, r.N).Max(i => Math.Sqrt(Math.Pow(r.Este[i] - b.Este[i], 2) + Math.Pow(r.Norte[i] - b.Norte[i], 2))) * 1000;
                lineas.Add($"{Compensacion.Nombre(m),-20} {r.Area,14:N4}   {dmax,14:F2}       {r.CorreccionAngularSeg.Max(Math.Abs),10:F2}");
            }
            lineas.Add("");
            lineas.Add("Δ máx. coord: mayor diferencia de un vértice respecto a Bowditch.");
            MessageBox.Show(this, string.Join("\n", lineas), "Comparación de métodos de compensación", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private modEstiloPoligonal.TrabajoCompensacion Trabajo()
        {
            if (_r == null) { MessageBox.Show(this, "Corrija la libreta: no hay un resultado válido.", "BIM_ROMS"); return null; }
            return new modEstiloPoligonal.TrabajoCompensacion
            {
                R = _r, Nombres = Nombres, PrecisionMinima = (double)_numPrec.Value, KAngular = (double)_numK.Value,
                Anotar = _chkAnotar.Checked, Cuadro = _chkCuadro.Checked, Excel = _chkExcel.Checked,
            };
        }

        private void DibujarCompensada()
        {
            var w = Trabajo();
            if (w == null) return;
            modEstiloPoligonal.Pendiente = w;
            EstilosTopo.Guardar();
            Enviar("BR_COMPDIB");
        }
    }
}

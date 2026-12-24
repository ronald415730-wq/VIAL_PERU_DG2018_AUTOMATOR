// =====================================================================================
//  Ventana del Enlamine: carga EnlamineMembretesWindow.xaml (recurso), arma las galerías de
//  12 diseños, permite seleccionar poligonales y muestra la vista previa en vivo.
//  Cada comando (ROMS_MEMBRETE_12, ROMS_NORTE_12, ROMS_UBICACION_12, ROMS_TEXTOS_12…) la abre
//  en su pestaña, con todas las herramientas para cambiar y visualizar el resultado.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using BimRomsSanea.Enlamine.Cad;
using BimRomsSanea.Enlamine.Core;
using BimRomsSanea.Enlamine.Exports;
using BimRomsSanea.Enlamine.Comandos;

namespace BimRomsSanea.Enlamine.UI
{
    public enum PestanaEnlamine { Poligonales = 0, Membrete, Norte, Ubicacion, Textos, Grilla, Proyecto, Salida }

    public class EnlamineMembretesWindow : Window
    {
        public OpcionesEnlamine Opciones { get; }
        public List<LoteInfo> Lotes { get; private set; } = new List<LoteInfo>();
        public bool Aceptado { get; private set; }
        readonly FrameworkElement raiz;
        bool cargando = true;

        T C<T>(string n) where T : class => raiz.FindName(n) as T;

        public EnlamineMembretesWindow(OpcionesEnlamine o, List<LoteInfo> lotesIniciales, PestanaEnlamine pestana)
        {
            Opciones = o; Lotes = lotesIniciales ?? new List<LoteInfo>();
            Title = "BIM_ROMS_UTILIDADES · Enlamine automático | " + Autor.Firma;
            Width = 1320; Height = 860; MinWidth = 1000; MinHeight = 650;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new SolidColorBrush(Color.FromRgb(17, 24, 39));
            using (var s = typeof(EnlamineMembretesWindow).Assembly.GetManifestResourceStream("BimRomsSanea.Enlamine.EnlamineMembretesWindow.xaml"))
                raiz = (FrameworkElement)XamlReader.Load(s);
            Content = raiz;
            try { VistaPrevia.Aci = a => { int rgb = Autodesk.AutoCAD.Colors.EntityColor.LookUpRgb((byte)Math.Max(1, Math.Min(255, (int)a))); return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb); }; } catch { }
            Construir();
            C<TabControl>("tabs").SelectedIndex = (int)pestana;
            cargando = false;
            Refrescar();
        }

        // ------------------------------------------------------------------ construcción
        void Construir()
        {
            C<TextBlock>("txtPie").Text = $"{Autor.Firma} | {Autor.Marca} | {Autor.Empresa} | {Autor.Contacto} | {Autor.Linea}";
            C<TextBox>("txtCapas").Text = Opciones.CapasSeleccion;
            C<RadioButton>("rbLote").IsChecked = Opciones.Lote;

            Galeria("galMembretes", Catalogos.Membretes.Select(VistaPrevia.Membrete), Opciones.Membrete, id => Opciones.Membrete = id);
            Galeria("galNortes", Catalogos.Nortes.Select(VistaPrevia.Norte), Opciones.Norte, id => Opciones.Norte = id);
            Galeria("galUbicacion", Catalogos.Ubicaciones.Select(VistaPrevia.Ubicacion), Opciones.Ubicacion, id => Opciones.Ubicacion = id);
            Galeria("galDisenos", Catalogos.DisenosEtiqueta.Select(VistaPrevia.Diseno), Opciones.DisenoEtiquetas, id => { Catalogos.Diseno(id).Aplicar(Opciones); SincronizarColores(); });

            var fmt = C<ComboBox>("cmbFormato"); fmt.ItemsSource = new[] { "AUTO" }.Concat(FormatoIso.Nombres).ToList(); fmt.SelectedItem = Opciones.Formato;
            var ori = C<ComboBox>("cmbOrient"); ori.ItemsSource = new[] { "Horizontal", "Vertical" }; ori.SelectedIndex = (int)Opciones.Orient;
            var esc = C<ComboBox>("cmbEscala"); esc.ItemsSource = new[] { "Automática" }.Concat(Escalas.Ampliadas.Select(e => "1/" + e)).ToList();
            esc.SelectedIndex = Opciones.EscalaFija > 0 ? Array.IndexOf(Escalas.Ampliadas, Opciones.EscalaFija) + 1 : 0;
            C<Slider>("sldMargen").Value = Opciones.Margen * 100;
            C<CheckBox>("chkGirar").IsChecked = Opciones.GirarVista;

            var zona = C<ComboBox>("cmbZona"); zona.ItemsSource = ProyeccionUtm.ZonasPeru.Select(z => $"WGS84 / UTM {z}S").ToList(); zona.SelectedIndex = Math.Max(0, Array.IndexOf(ProyeccionUtm.ZonasPeru, Opciones.Datos.ZonaUtm));
            var dep = C<ComboBox>("cmbDep"); dep.ItemsSource = MapaPeru.Departamentos.Select(d => d.Nombre).OrderBy(n => n).ToList(); dep.Text = Opciones.Datos.Departamento;
            C<ComboBox>("cmbProv").Text = Opciones.Datos.Provincia; C<ComboBox>("cmbDist").Text = Opciones.Datos.Distrito;
            var es2 = C<ComboBox>("cmbEscSec"); es2.ItemsSource = new[] { "1/5000", "1/10000", "1/25000" }; es2.SelectedItem = "1/" + Opciones.EscalaSecundaria; if (es2.SelectedIndex < 0) es2.SelectedIndex = 1;
            C<CheckBox>("chkVpSec").IsChecked = Opciones.ViewportSecundario;

            var pnl = C<StackPanel>("pnlTextos");
            foreach (var t in Catalogos.Textos)
            {
                var cb = new CheckBox { Content = $"{t.Id:00} · {t.Nombre} — {t.Descripcion}  [{t.Capa}]", Tag = t.Id, IsChecked = Opciones.Textos.Contains(t.Id) };
                cb.Checked += (s, e) => LeerTextos(); cb.Unchecked += (s, e) => LeerTextos();
                pnl.Children.Add(cb);
            }
            C<Slider>("sldTransp").Value = Opciones.TransparenciaRelleno;
            C<CheckBox>("chkRelleno").IsChecked = Opciones.RellenoLotes;
            SincronizarColores();
            BotonColor(C<Button>("btnColNum"), () => Opciones.AciNumeros, v => Opciones.AciNumeros = v);
            BotonColor(C<Button>("btnColTxt"), () => Opciones.AciTextos, v => Opciones.AciTextos = v);
            BotonColor(C<Button>("btnColMas"), () => Opciones.AciMascara, v => Opciones.AciMascara = v);
            BotonColor(C<Button>("btnColRel"), () => Opciones.AciRelleno, v => Opciones.AciRelleno = v);

            C<CheckBox>("chkGrilla").IsChecked = Opciones.Grilla;
            C<RadioButton>("rbLineas").IsChecked = !Opciones.GrillaCruces;
            C<RadioButton>("rbInternas").IsChecked = !Opciones.GrillaEtiquetasExternas;
            C<TextBox>("txtEsp").Text = Fmt.N3(Opciones.GrillaEspaciamiento);

            // Proyecto: campos del membrete
            var g = C<Grid>("grdProyecto"); var d = Opciones.Datos;
            var campos = new (string et, Func<string> get, Action<string> set)[]
            {
                ("Proyecto", () => d.Proyecto, v => d.Proyecto = v), ("Propietario", () => d.Propietario, v => d.Propietario = v),
                ("Ubicación (vacío = auto)", () => d.Ubicacion, v => d.Ubicacion = v), ("Plano", () => d.Plano, v => d.Plano = v),
                ("Fecha", () => d.Fecha, v => d.Fecha = v), ("Revisión", () => d.Revision, v => d.Revision = v),
                ("Profesional", () => d.Profesional, v => d.Profesional = v), ("CIP", () => d.Cip, v => d.Cip = v), ("Dibujo", () => d.Dibujo, v => d.Dibujo = v),
            };
            for (int i = 0; i < campos.Length; i++)
            {
                g.RowDefinitions.Add(new RowDefinition());
                var tb = new TextBlock { Text = campos[i].et }; Grid.SetRow(tb, i); g.Children.Add(tb);
                var tx = new TextBox { Text = campos[i].get() }; Grid.SetRow(tx, i); Grid.SetColumn(tx, 1); g.Children.Add(tx);
                var set = campos[i].set; tx.TextChanged += (s, e) => { set(tx.Text); Refrescar(); };
            }

            C<CheckBox>("chkPdf").IsChecked = Opciones.ExportarPdf; C<CheckBox>("chkExcel").IsChecked = Opciones.ExportarExcel;
            C<TextBox>("txtPrefLay").Text = Opciones.PrefijoLayout; C<TextBox>("txtPrefLote").Text = Opciones.PrefijoLote;

            // eventos genéricos → refrescar
            foreach (var n in new[] { "cmbFormato", "cmbOrient", "cmbEscala", "cmbZona", "cmbEscSec" }) C<ComboBox>(n).SelectionChanged += (s, e) => Refrescar();
            foreach (var n in new[] { "cmbDep", "cmbProv", "cmbDist" }) { var cb = C<ComboBox>(n); cb.SelectionChanged += (s, e) => { CambioUbicacion(n); Refrescar(); }; cb.LostFocus += (s, e) => Refrescar(); }
            foreach (var n in new[] { "sldMargen", "sldTransp" }) C<Slider>(n).ValueChanged += (s, e) => Refrescar();
            foreach (var n in new[] { "chkGirar", "chkRelleno", "chkGrilla", "chkVpSec", "chkPdf", "chkExcel" }) { var c = C<CheckBox>(n); c.Checked += (s, e) => Refrescar(); c.Unchecked += (s, e) => Refrescar(); }
            foreach (var n in new[] { "rbUna", "rbLote", "rbCruces", "rbLineas", "rbExternas", "rbInternas" }) C<RadioButton>(n).Checked += (s, e) => Refrescar();
            foreach (var n in new[] { "txtEsp", "txtPrefLay", "txtPrefLote", "txtCapas" }) C<TextBox>(n).TextChanged += (s, e) => Refrescar();

            C<Button>("btnSeleccionar").Click += (s, e) => Seleccionar(false);
            C<Button>("btnPorCapas").Click += (s, e) => Seleccionar(true);
            C<Button>("btnMarcarTodos").Click += (s, e) => MarcarLotes(true);
            C<Button>("btnDesmarcar").Click += (s, e) => MarcarLotes(false);
            C<Button>("btnResaltar").Click += (s, e) => Resaltar();
            C<Button>("btnEnlaminar").Click += (s, e) =>
            {
                Leer();
                if (LotesMarcados().Count == 0) { MessageBox.Show(this, "Seleccione al menos una poligonal (pestaña 1).", "Enlamine", MessageBoxButton.OK, MessageBoxImage.Information); C<TabControl>("tabs").SelectedIndex = 0; return; }
                Lotes = LotesMarcados(); Aceptado = true; Close();
            };
            C<Button>("btnCerrar").Click += (s, e) => Close();
            C<Button>("btnRestablecer").Click += (s, e) => { var n = new OpcionesEnlamine(); ConfigEnlamine.Copiar(n, Opciones); cargando = true; Construir2(); cargando = false; Refrescar(); };
            C<Button>("btnGuardarCfg").Click += (s, e) => { Leer(); string r = ConfigEnlamine.Guardar(Opciones); C<TextBlock>("txtInfoPrev").Text = "Configuración guardada en " + r; };
            C<Button>("btnPdfAhora").Click += (s, e) => Accion(() => "PDF: " + ExportadorPdf.Publicar(ExportadorPdf.Layouts(), true));
            C<Button>("btnExcelExp").Click += (s, e) => Accion(() => "Excel: " + SincronizadorExcel.Exportar());
            C<Button>("btnExcelImp").Click += (s, e) =>
            {
                var od = new Microsoft.Win32.OpenFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", InitialDirectory = RutasEnlamine.Asegurar(RutasEnlamine.Excel) };
                if (od.ShowDialog(this) == true) Accion(() => $"Atributos actualizados desde Excel: {SincronizadorExcel.Importar(od.FileName)}");
            };
            C<Button>("btnSincNortes").Click += (s, e) => Accion(() => $"Nortes girados: {ComandosEnlamineAcciones.SincronizarNortes()}");
            RellenarLotes();
        }

        /// <summary>Recarga los controles con las opciones (tras Restablecer).</summary>
        void Construir2()
        {
            Seleccion("galMembretes", Opciones.Membrete); Seleccion("galNortes", Opciones.Norte); Seleccion("galUbicacion", Opciones.Ubicacion); Seleccion("galDisenos", Opciones.DisenoEtiquetas);
            C<ComboBox>("cmbFormato").SelectedItem = Opciones.Formato; C<ComboBox>("cmbOrient").SelectedIndex = (int)Opciones.Orient; C<ComboBox>("cmbEscala").SelectedIndex = 0;
            C<Slider>("sldMargen").Value = Opciones.Margen * 100; C<Slider>("sldTransp").Value = Opciones.TransparenciaRelleno;
            foreach (CheckBox cb in C<StackPanel>("pnlTextos").Children) cb.IsChecked = Opciones.Textos.Contains((int)cb.Tag);
            SincronizarColores();
        }

        void Galeria(string nombre, IEnumerable<Border> tarjetas, int seleccionado, Action<int> alElegir)
        {
            var lb = C<ListBox>(nombre);
            foreach (var t in tarjetas) lb.Items.Add(t);
            Seleccion(nombre, seleccionado);
            lb.SelectionChanged += (s, e) => { if (cargando) return; if (lb.SelectedItem is Border b && b.Tag is int id) { alElegir(id); Refrescar(); } };
        }
        void Seleccion(string nombre, int id) { var lb = C<ListBox>(nombre); lb.SelectedItem = lb.Items.Cast<Border>().FirstOrDefault(b => (int)b.Tag == id); }

        void BotonColor(Button b, Func<short> get, Action<short> set)
        {
            b.Click += (s, e) =>
            {
                try
                {
                    var cd = new Autodesk.AutoCAD.Windows.ColorDialog { Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, get()), IncludeByBlockByLayer = false };
                    if (cd.ShowDialog() == System.Windows.Forms.DialogResult.OK && cd.Color.IsByAci) { set(cd.Color.ColorIndex); SincronizarColores(); Refrescar(); }
                }
                catch (Exception ex) { C<TextBlock>("txtInfoPrev").Text = "Selector de color: " + ex.Message; }
            };
        }

        void SincronizarColores()
        {
            void Sw(string n, short aci) { var b = C<Border>(n); if (b != null) { b.Background = new SolidColorBrush(VistaPrevia.Aci(aci)); b.ToolTip = "ACI " + aci; } }
            Sw("swNum", Opciones.AciNumeros); Sw("swTxt", Opciones.AciTextos); Sw("swMas", Opciones.AciMascara); Sw("swRel", Opciones.AciRelleno);
            if (C<Slider>("sldTransp") is Slider sl && !cargando) { cargando = true; sl.Value = Opciones.TransparenciaRelleno; C<CheckBox>("chkRelleno").IsChecked = Opciones.RellenoLotes;
                foreach (CheckBox cb in C<StackPanel>("pnlTextos").Children) cb.IsChecked = Opciones.Textos.Contains((int)cb.Tag); cargando = false; }
        }

        void LeerTextos()
        {
            if (cargando) return;
            Opciones.Textos = C<StackPanel>("pnlTextos").Children.OfType<CheckBox>().Where(c => c.IsChecked == true).Select(c => (int)c.Tag).ToList();
            Refrescar();
        }

        void CambioUbicacion(string origen)
        {
            if (cargando) return;
            var dep = MapaPeru.Buscar('D', C<ComboBox>("cmbDep").SelectedItem as string ?? C<ComboBox>("cmbDep").Text);
            if (origen == "cmbDep" && dep != null) C<ComboBox>("cmbProv").ItemsSource = MapaPeru.ProvinciasDe(dep.Codigo).Select(p => p.Nombre).OrderBy(n => n).ToList();
            if (origen == "cmbProv" && dep != null)
            {
                var prov = MapaPeru.Buscar('P', C<ComboBox>("cmbProv").SelectedItem as string ?? "", dep.Codigo);
                if (prov != null) C<ComboBox>("cmbDist").ItemsSource = MapaPeru.DistritosDe(prov.Codigo).Select(p => p.Nombre).OrderBy(n => n).ToList();
            }
        }

        // ------------------------------------------------------------------ poligonales
        void Seleccionar(bool porCapa)
        {
            Leer();
            try
            {
                List<Autodesk.AutoCAD.DatabaseServices.ObjectId> ids;
                using (CadEnl.Ed.StartUserInteraction(this)) ids = CadEnl.SeleccionarLotes(Opciones.CapasSeleccion, porCapa);
                var nuevos = Enlaminador.LeerLotes(ids, Opciones.PrefijoLote);
                if (nuevos.Count == 0) { C<TextBlock>("txtResumenLotes").Text = porCapa ? "No hay polilíneas cerradas en las capas indicadas." : "No se seleccionaron polilíneas cerradas."; return; }
                Lotes = nuevos; RellenarLotes(); AutoUbicacion(); Refrescar();
            }
            catch (Exception ex) { C<TextBlock>("txtResumenLotes").Text = "Error al seleccionar: " + ex.Message; }
        }

        void RellenarLotes()
        {
            var lb = C<ListBox>("lstLotes"); lb.Items.Clear();
            foreach (var l in Lotes)
            {
                var cb = new CheckBox { Content = $"{l.Nombre} · Área {Fmt.N3(l.M.Area)} m² ({Fmt.N3(l.M.AreaHa)} ha) · Perím. {Fmt.N3(l.M.Perimetro)} m · {l.M.NumVertices} vért. · C({Fmt.N3(l.M.Centroide.X)}, {Fmt.N3(l.M.Centroide.Y)})", IsChecked = true, Tag = l };
                cb.Checked += (s, e) => Refrescar(); cb.Unchecked += (s, e) => Refrescar();
                lb.Items.Add(cb);
            }
            C<TextBlock>("txtResumenLotes").Text = Lotes.Count == 0 ? "Aún no hay poligonales: use los botones de arriba." : $"{Lotes.Count} poligonal(es) · área total {Fmt.N3(Lotes.Sum(l => l.M.Area))} m²";
        }

        List<LoteInfo> LotesMarcados() => C<ListBox>("lstLotes").Items.OfType<CheckBox>().Where(c => c.IsChecked == true).Select(c => (LoteInfo)c.Tag).ToList();
        void MarcarLotes(bool v) { cargando = true; foreach (CheckBox c in C<ListBox>("lstLotes").Items) c.IsChecked = v; cargando = false; Refrescar(); }

        void Resaltar()
        {
            try
            {
                var ids = LotesMarcados().Select(l => l.Id).ToArray();
                CadEnl.Ed.SetImpliedSelection(ids);
                C<TextBlock>("txtResumenLotes").Text = $"{ids.Length} poligonal(es) resaltadas en el dibujo.";
            }
            catch (Exception ex) { C<TextBlock>("txtResumenLotes").Text = ex.Message; }
        }

        void AutoUbicacion()
        {
            var m = LotesMarcados().Select(l => l.M).ToList(); if (m.Count == 0) return;
            var c = m[0].Centroide;
            if (!ProyeccionUtm.EsteValido(c.X)) { C<TextBlock>("txtAutoUbic").Text = "Las coordenadas no parecen UTM: indique departamento, provincia y distrito."; return; }
            var (lat, lon) = ProyeccionUtm.AGeograficas(c.X, c.Y, Opciones.Datos.ZonaUtm);
            var (dep, prov, dist) = MapaPeru.Localizar(lon, lat);
            if (dep == null) { C<TextBlock>("txtAutoUbic").Text = "El centroide cae fuera del Perú con la zona elegida: revise la zona UTM."; return; }
            cargando = true;
            C<ComboBox>("cmbDep").Text = dep.Nombre; C<ComboBox>("cmbProv").Text = prov?.Nombre ?? ""; C<ComboBox>("cmbDist").Text = dist?.Nombre ?? "";
            cargando = false;
            C<TextBlock>("txtAutoUbic").Text = $"Ubicación automática: {dist?.Nombre} - {prov?.Nombre} - {dep.Nombre} ({ProyeccionUtm.GradosSexagesimales(lat, true)}, {ProyeccionUtm.GradosSexagesimales(lon, false)})";
        }

        // ------------------------------------------------------------------ lectura y vista previa
        void Leer()
        {
            var o = Opciones;
            o.CapasSeleccion = C<TextBox>("txtCapas").Text;
            o.Lote = C<RadioButton>("rbLote").IsChecked == true;
            o.Formato = C<ComboBox>("cmbFormato").SelectedItem as string ?? "AUTO";
            o.Orient = C<ComboBox>("cmbOrient").SelectedIndex == 1 ? Orientacion.Vertical : Orientacion.Horizontal;
            int ie = C<ComboBox>("cmbEscala").SelectedIndex; o.EscalaFija = ie > 0 ? Escalas.Ampliadas[ie - 1] : 0;
            o.Margen = C<Slider>("sldMargen").Value / 100.0; C<TextBlock>("txtMargen").Text = Fmt.N0(C<Slider>("sldMargen").Value) + " %";
            o.GirarVista = C<CheckBox>("chkGirar").IsChecked == true;
            o.Datos.ZonaUtm = ProyeccionUtm.ZonasPeru[Math.Max(0, C<ComboBox>("cmbZona").SelectedIndex)];
            o.Datos.Departamento = C<ComboBox>("cmbDep").Text; o.Datos.Provincia = C<ComboBox>("cmbProv").Text; o.Datos.Distrito = C<ComboBox>("cmbDist").Text;
            o.ViewportSecundario = C<CheckBox>("chkVpSec").IsChecked == true;
            o.EscalaSecundaria = int.TryParse((C<ComboBox>("cmbEscSec").SelectedItem as string ?? "1/10000").Substring(2), out var es) ? es : 10000;
            o.TransparenciaRelleno = (int)C<Slider>("sldTransp").Value; C<TextBlock>("txtTransp").Text = o.TransparenciaRelleno + "%";
            o.RellenoLotes = C<CheckBox>("chkRelleno").IsChecked == true;
            o.Grilla = C<CheckBox>("chkGrilla").IsChecked == true; o.GrillaCruces = C<RadioButton>("rbCruces").IsChecked == true;
            o.GrillaEtiquetasExternas = C<RadioButton>("rbExternas").IsChecked == true;
            o.GrillaEspaciamiento = double.TryParse(C<TextBox>("txtEsp").Text, System.Globalization.NumberStyles.Float, Fmt.Ci, out var g) ? Math.Max(0, g) : 0;
            o.ExportarPdf = C<CheckBox>("chkPdf").IsChecked == true; o.ExportarExcel = C<CheckBox>("chkExcel").IsChecked == true;
            o.PrefijoLayout = C<TextBox>("txtPrefLay").Text; o.PrefijoLote = C<TextBox>("txtPrefLote").Text;
        }

        void Refrescar()
        {
            if (cargando) return;
            try
            {
                Leer();
                var marcados = LotesMarcados();
                var lista = Opciones.Lote && marcados.Count > 0 ? new List<Metricas> { marcados[0].M } : marcados.Select(l => l.M).ToList();
                string info = VistaPrevia.Lamina(C<Canvas>("cnvPrevia"), Opciones, lista);
                var e = Catalogos.Membrete(Opciones.Membrete);
                C<TextBlock>("txtInfoPrev").Text = $"Membrete {e.Id:00} {e.Nombre} · Norte {Opciones.Norte:00} · Ubicación {Opciones.Ubicacion:00} · Diseño {Opciones.DisenoEtiquetas:00} · {info}"
                    + (Opciones.Lote && marcados.Count > 1 ? $" · modo masivo: se crearán {marcados.Count} láminas (se muestra la primera)" : "");
            }
            catch (Exception ex) { C<TextBlock>("txtInfoPrev").Text = "Vista previa: " + ex.Message; }
        }

        void Accion(Func<string> f)
        {
            try { Leer(); C<TextBlock>("txtInfoPrev").Text = f(); }
            catch (Exception ex) { C<TextBlock>("txtInfoPrev").Text = "Error: " + ex.Message; }
        }
    }

    /// <summary>Guarda y lee las opciones (clave=valor) en C:\BIM_ROMS_UTILIDADES\Config\enlamine.cfg.</summary>
    public static class ConfigEnlamine
    {
        static string Ruta => Path.Combine(RutasEnlamine.Asegurar(RutasEnlamine.Configuracion), "enlamine.cfg");

        public static string Guardar(OpcionesEnlamine o)
        {
            var l = new List<string> { "# BIM_ROMS_UTILIDADES · Enlamine · " + Autor.Firma };
            foreach (var (obj, pref) in new object[] { o, o.Datos }.Select((x, i) => (x, i == 0 ? "" : "Datos.")))
                foreach (var f in obj.GetType().GetFields())
                {
                    var v = f.GetValue(obj);
                    if (v is List<int> li) l.Add($"{pref}{f.Name}={string.Join(",", li)}");
                    else if (v is double d) l.Add($"{pref}{f.Name}={d.ToString(Fmt.Ci)}");
                    else if (v != null && (v is string || v.GetType().IsPrimitive || v.GetType().IsEnum)) l.Add($"{pref}{f.Name}={v}");
                }
            File.WriteAllLines(Ruta, l);
            return Ruta;
        }

        public static OpcionesEnlamine Cargar()
        {
            var o = new OpcionesEnlamine();
            try
            {
                if (!File.Exists(Ruta)) return o;
                foreach (var linea in File.ReadAllLines(Ruta))
                {
                    int i = linea.IndexOf('='); if (i < 1 || linea.StartsWith("#")) continue;
                    string k = linea.Substring(0, i), v = linea.Substring(i + 1);
                    object obj = o; if (k.StartsWith("Datos.")) { obj = o.Datos; k = k.Substring(6); }
                    var f = obj.GetType().GetField(k); if (f == null) continue;
                    try
                    {
                        if (f.FieldType == typeof(List<int>)) f.SetValue(obj, v.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList());
                        else if (f.FieldType.IsEnum) f.SetValue(obj, Enum.Parse(f.FieldType, v));
                        else f.SetValue(obj, Convert.ChangeType(v, f.FieldType, Fmt.Ci));
                    }
                    catch { }
                }
                o.Datos.Fecha = DateTime.Today.ToString("dd/MM/yyyy");
            }
            catch { }
            return o;
        }

        public static void Copiar(OpcionesEnlamine desde, OpcionesEnlamine hacia)
        {
            foreach (var f in typeof(OpcionesEnlamine).GetFields()) if (f.Name != "Datos") f.SetValue(hacia, f.GetValue(desde));
        }
    }
}

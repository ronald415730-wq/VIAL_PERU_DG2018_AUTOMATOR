// Ventanas modernas (WinForms con estilo plano a colores): Centro de Herramientas y Licencia.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using BimRomsSanea.Licencias;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace BimRomsSanea.Interfaz
{
    public static class Estilo
    {
        public static readonly Color Fondo = Color.FromArgb(15, 23, 42);       // slate-900
        public static readonly Color Panel = Color.FromArgb(30, 41, 59);       // slate-800
        public static readonly Color Texto = Color.FromArgb(241, 245, 249);
        public static readonly Color TextoSuave = Color.FromArgb(148, 163, 184);
        public static readonly Color Acento = Color.FromArgb(20, 184, 166);    // teal
        public static Color C(System.Windows.Media.Color c) => Color.FromArgb(c.A, c.R, c.G, c.B);
        public static readonly Font Titulo = new Font("Segoe UI Semibold", 15f);
        public static readonly Font Normal = new Font("Segoe UI", 9.5f);
        public static readonly Font Negrita = new Font("Segoe UI Semibold", 9.5f);

        public static Panel Cabecera(string titulo, string sub)
        {
            var p = new Panel { Dock = DockStyle.Top, Height = 64 };
            p.Paint += (s, e) =>
            {
                using var br = new LinearGradientBrush(p.ClientRectangle, Color.FromArgb(15, 118, 110), Color.FromArgb(29, 78, 216), 0f);
                e.Graphics.FillRectangle(br, p.ClientRectangle);
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                e.Graphics.DrawString(titulo, Titulo, Brushes.White, 16, 8);
                using var b2 = new SolidBrush(Color.FromArgb(220, 255, 255, 255));
                e.Graphics.DrawString(sub, Normal, b2, 18, 38);
            };
            return p;
        }

        /// <summary>
        /// ComboBox legible en tema oscuro. Con DropDownList y estilos visuales de Windows, WinForms IGNORA
        /// BackColor y pinta la caja en blanco: el texto claro quedaba "blanco sobre blanco".
        /// Aquí se dibujan la caja y cada ítem a mano (OwnerDrawFixed): fondo oscuro, texto claro,
        /// selección en color de acento. Funciona igual en Windows 10/11 y en AutoCAD 2024–2027.
        /// </summary>
        public static ComboBox ComboOscuro(ComboBox c)
        {
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = FlatStyle.Flat;
            c.DrawMode = DrawMode.OwnerDrawFixed;
            c.ItemHeight = Math.Max(c.ItemHeight, (int)Math.Ceiling(c.Font.GetHeight()) + 6);
            c.BackColor = Panel; c.ForeColor = Texto;
            c.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                bool enCaja = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
                var fondo = sel && !enCaja ? Acento : Panel;
                using (var b = new SolidBrush(fondo)) e.Graphics.FillRectangle(b, e.Bounds);
                TextRenderer.DrawText(e.Graphics, c.GetItemText(c.Items[e.Index]), c.Font, e.Bounds,
                    sel && !enCaja ? Color.White : Texto, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            return c;
        }

        public static Button Boton(string texto, Color c)
        {
            var b = new Button { Text = texto, FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Color.White, Font = Negrita, Height = 34, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(c, 0.25f);
            return b;
        }
    }

    /// <summary>Centro de herramientas: todas las herramientas, por categoría, con buscador.</summary>
    public class CentroHerramientas : Form
    {
        static CentroHerramientas _inst;
        readonly FlowLayoutPanel _lista = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Estilo.Fondo, Padding = new Padding(8) };
        readonly TextBox _buscar = new() { Dock = DockStyle.Top, Font = new Font("Segoe UI", 11f), BackColor = Estilo.Panel, ForeColor = Estilo.Texto, BorderStyle = BorderStyle.FixedSingle };
        readonly ListBox _cats = new() { Dock = DockStyle.Left, Width = 220, BackColor = Estilo.Panel, ForeColor = Estilo.Texto, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI Semibold", 10.5f), DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 38 };

        public static void Mostrar()
        {
            if (_inst == null || _inst.IsDisposed) _inst = new CentroHerramientas();
            AcApp.ShowModelessDialog(_inst);
            _inst.Activate();
        }

        CentroHerramientas()
        {
            Text = "BIM ROMS SANEA - Centro de Herramientas";
            Width = 1100; Height = 720; BackColor = Estilo.Fondo; StartPosition = FormStartPosition.CenterScreen;
            var cab = Estilo.Cabecera("BIM ROMS SANEA  ·  Centro de Herramientas", $"{Info.Autor} - {Info.Cip} - Tel. {Info.Telefono} - {Info.Correo}");
            _buscar.PlaceholderText = "  Buscar herramienta (nombre o descripción)…";
            var cuerpo = new Panel { Dock = DockStyle.Fill, BackColor = Estilo.Fondo };
            cuerpo.Controls.Add(_lista); cuerpo.Controls.Add(_buscar);
            Controls.Add(cuerpo); Controls.Add(_cats); Controls.Add(cab);

            _cats.Items.Add("★ Todas");
            foreach (var c in Catalogo.Categorias) _cats.Items.Add(c.Nombre);
            _cats.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                string n = _cats.Items[e.Index].ToString();
                var cat = Catalogo.Categorias.FirstOrDefault(c => c.Nombre == n);
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using var fondo = new SolidBrush(sel ? Color.FromArgb(51, 65, 85) : Estilo.Panel);
                e.Graphics.FillRectangle(fondo, e.Bounds);
                if (cat != null)
                {
                    using var bc = new SolidBrush(Estilo.C(cat.Color2));
                    e.Graphics.FillRectangle(bc, e.Bounds.X, e.Bounds.Y + 6, 5, e.Bounds.Height - 12);
                }
                TextRenderer.DrawText(e.Graphics, n, _cats.Font, new Point(e.Bounds.X + 14, e.Bounds.Y + 9), Estilo.Texto);
            };
            _cats.SelectedIndexChanged += (s, e) => Llenar();
            _buscar.TextChanged += (s, e) => Llenar();
            _cats.SelectedIndex = 0;
        }

        void Llenar()
        {
            _lista.SuspendLayout();
            _lista.Controls.Clear();
            string cat = _cats.SelectedIndex <= 0 ? null : _cats.SelectedItem.ToString();
            string q = _buscar.Text.Trim().ToLowerInvariant();
            foreach (var h in Catalogo.Todas())
            {
                if (cat != null && !h.Categoria.Equals(cat, StringComparison.OrdinalIgnoreCase)) continue;
                if (q.Length > 0 && !(h.Nombre + " " + h.Descripcion + " " + h.Accion).ToLowerInvariant().Contains(q)) continue;
                _lista.Controls.Add(Tarjeta(h));
            }
            _lista.ResumeLayout();
        }

        Control Tarjeta(Herramienta h)
        {
            var c = Catalogo.BuscarCategoria(h.Categoria);
            var p = new Panel { Width = 270, Height = 112, Margin = new Padding(6), BackColor = Estilo.Panel, Cursor = Cursors.Hand };
            var ico = Iconos.Crear(string.IsNullOrEmpty(h.Glifo) ? c.Glifo : h.Glifo, c.Color1, c.Color2, 40);
            Bitmap bmp;
            using (var ms = new MemoryStream())
            {
                var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(ico)); enc.Save(ms);
                bmp = new Bitmap(ms);
            }
            p.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var franja = new SolidBrush(Estilo.C(c.Color2));
                e.Graphics.FillRectangle(franja, 0, 0, 4, p.Height);
                e.Graphics.DrawImage(bmp, 12, 12, 40, 40);
                TextRenderer.DrawText(e.Graphics, h.Nombre.Replace("\n", " "), Estilo.Negrita, new Rectangle(60, 10, 205, 40), Estilo.Texto, TextFormatFlags.WordBreak);
                TextRenderer.DrawText(e.Graphics, h.Descripcion, new Font("Segoe UI", 8.25f), new Rectangle(12, 56, 252, 52), Estilo.TextoSuave, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            };
            var tip = new ToolTip(); tip.SetToolTip(p, h.Descripcion + "\n" + h.Accion);
            p.MouseEnter += (s, e) => p.BackColor = Color.FromArgb(51, 65, 85);
            p.MouseLeave += (s, e) => p.BackColor = Estilo.Panel;
            p.Click += (s, e) => App.Ejecutar(h.Accion);
            return p;
        }
    }

    /// <summary>Ventana de licencia: muestra ID de equipo, estado y permite instalar el .lic</summary>
    public class VentanaLicencia : Form
    {
        public static void Mostrar()
        {
            using var f = new VentanaLicencia();
            AcApp.ShowModalDialog(f);
        }

        VentanaLicencia()
        {
            App.RevisarLicencia();
            Text = "BIM ROMS SANEA - Licencia"; Width = 640; Height = 730; BackColor = Estilo.Fondo;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            Controls.Add(Estilo.Cabecera("Licencia BIM ROMS SANEA", "Licencia por equipo instalado"));
            string id = LicenciaCore.IdEquipo();
            bool ok = App.EstadoLicencia == LicenciaCore.Estado.Valida;
            int y = 80;
            Label L(string t, Font f, Color c, int h = 24) { var l = new Label { Text = t, Font = f, ForeColor = c, Left = 20, Top = y, Width = 590, Height = h, BackColor = Color.Transparent }; Controls.Add(l); y += h + 4; return l; }

            L("ID de este equipo:", Estilo.Normal, Estilo.TextoSuave);
            var tId = new TextBox { Text = id, ReadOnly = true, Left = 20, Top = y, Width = 420, Font = new Font("Consolas", 14f), BackColor = Estilo.Panel, ForeColor = Color.FromArgb(94, 234, 212), BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(tId);
            var bCopiar = Estilo.Boton("Copiar ID", Color.FromArgb(15, 118, 110)); bCopiar.Left = 450; bCopiar.Top = y; bCopiar.Width = 150;
            bCopiar.Click += (s, e) => { Clipboard.SetText(id); bCopiar.Text = "¡Copiado!"; };
            Controls.Add(bCopiar); y += 46;

            L("Estado: " + LicenciaCore.Mensaje(App.EstadoLicencia), new Font("Segoe UI Semibold", 12f), ok ? Color.FromArgb(74, 222, 128) : Color.FromArgb(251, 113, 133), 28);
            if (App.Licencia != null && App.EstadoLicencia != LicenciaCore.Estado.NoExiste)
            {
                L($"Cliente: {App.Licencia.Cliente}", Estilo.Normal, Estilo.Texto);
                int dr = LicenciaCore.DiasRestantes(App.Licencia);
                string plan = App.Licencia.Codigo != "" ? LicenciaCore.DescribirPlan(App.Licencia.Meses) : App.Licencia.Meses + " meses";
                string resta = App.Licencia.Meses == LicenciaCore.PlanPermanente && App.Licencia.Codigo != "" ? "sin vencimiento" : dr >= 0 ? $"quedan {dr} días" : $"venció hace {-dr} días";
                L($"Plan: {plan}   Emitida: {App.Licencia.Emision:dd/MM/yyyy}   Vence: {App.Licencia.Vence:dd/MM/yyyy}  ({resta})", Estilo.Normal, dr <= 15 ? Color.FromArgb(251, 191, 36) : Estilo.Texto);
            }
            y += 6;
            L("Para obtener o renovar su licencia envíe el ID de equipo a:", Estilo.Normal, Estilo.TextoSuave);
            L($"{Info.Autor} - {Info.Cip}", Estilo.Negrita, Estilo.Texto);
            L($"Tel./WhatsApp: {Info.Telefono}   Correo: {Info.Correo}", Estilo.Negrita, Estilo.Texto);

            y += 6;
            L("Contraseña de licencia (DNI_PLAN: _12 meses, _15D días, _P permanente) — solo ESTE equipo:", Estilo.Normal, Estilo.TextoSuave);
            var tPass = new TextBox { Left = 20, Top = y, Width = 300, Font = new Font("Consolas", 14f), BackColor = Estilo.Panel, ForeColor = Estilo.Texto, BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true };
            Controls.Add(tPass);
            var cVer = new CheckBox { Text = "Mostrar", Left = 330, Top = y + 6, Width = 90, ForeColor = Estilo.TextoSuave, Font = Estilo.Normal };
            cVer.CheckedChanged += (s, e) => tPass.UseSystemPasswordChar = !cVer.Checked;
            Controls.Add(cVer);
            var bPass = Estilo.Boton("Activar este equipo", Color.FromArgb(124, 58, 237)); bPass.Left = 430; bPass.Top = y - 2; bPass.Width = 170;
            bPass.Click += (s, e) =>
            {
                if (!LicenciaCore.LeerDniMeses(tPass.Text, out _, out _)) { MessageBox.Show("Formato: DNI_12 (meses), DNI_15D (días de prueba) o DNI_P (permanente).", "Licencia", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                try
                {
                    string pem;
                    using (var st = typeof(VentanaLicencia).Assembly.GetManifestResourceStream("BimRoms.clave.pem"))
                    using (var rd = new StreamReader(st)) pem = rd.ReadToEnd();
                    string codigo = LicenciaCore.CrearCodigo(id, tPass.Text, pem, DateTime.Today);
                    var lic = LicenciaCore.LeerCodigo(codigo) ?? throw new Exception("No se pudo verificar la licencia generada.");
                    lic.Cliente = Environment.UserName + " @ " + Environment.MachineName;
                    Directory.CreateDirectory(Rutas.Licencia);
                    File.WriteAllText(Rutas.ArchivoLicencia, lic.Serializar());
                    tPass.Clear();
                    App.RevisarLicencia();
                    MessageBox.Show($"Equipo {id} activado: {LicenciaCore.DescribirPlan(lic.Meses)}.\nVence: {lic.Vence:dd/MM/yyyy}\n\nLa licencia solo funciona en este equipo.", "BIM ROMS SANEA", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Close();
                }
                catch (System.Security.Cryptography.CryptographicException) { tPass.Clear(); MessageBox.Show("Contraseña de licencia incorrecta.", "Licencia", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                catch (Exception ex) { MessageBox.Show("No se pudo activar: " + ex.Message, "Licencia", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            Controls.Add(bPass); y += 46;
            AcceptButton = bPass;

            y += 6;
            L("Pegue aquí el CÓDIGO DE ACTIVACIÓN recibido (ROMS-XXXXX-...):", Estilo.Normal, Estilo.TextoSuave);
            var tCod = new TextBox { Left = 20, Top = y, Width = 580, Height = 58, Multiline = true, Font = new Font("Consolas", 10.5f), BackColor = Estilo.Panel, ForeColor = Estilo.Texto, BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(tCod);
            var bActivar = Estilo.Boton("Activar con código", Color.FromArgb(15, 118, 110)); bActivar.Left = 20; bActivar.Top = 592; bActivar.Width = 190;
            bActivar.Click += (s, e) =>
            {
                var lic = LicenciaCore.LeerCodigo(tCod.Text);
                if (lic == null) { MessageBox.Show("El código no es válido. Cópielo completo, tal como lo recibió.", "Licencia", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (!string.Equals(lic.IdEquipo, id, StringComparison.OrdinalIgnoreCase)) { MessageBox.Show("Este código fue generado para otro equipo (" + lic.IdEquipo + ").\nEnvíe el ID de ESTE equipo: " + id, "Licencia", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (DateTime.Today > lic.Vence) { MessageBox.Show("El código ya venció el " + lic.Vence.ToString("dd/MM/yyyy") + ".", "Licencia", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                Directory.CreateDirectory(Rutas.Licencia);
                File.WriteAllText(Rutas.ArchivoLicencia, lic.Serializar());
                App.RevisarLicencia();
                MessageBox.Show($"Licencia activada: {LicenciaCore.DescribirPlan(lic.Meses)}.\nVence: {lic.Vence:dd/MM/yyyy}", "BIM ROMS SANEA", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            };
            Controls.Add(bActivar);
            var bInstalar = Estilo.Boton("Instalar archivo .lic", Color.FromArgb(29, 78, 216)); bInstalar.Left = 220; bInstalar.Top = 592; bInstalar.Width = 190;
            bInstalar.Click += (s, e) =>
            {
                using var od = new OpenFileDialog { Filter = "Licencia BIM ROMS (*.lic)|*.lic", Title = "Seleccione su licencia" };
                if (od.ShowDialog() != DialogResult.OK) return;
                var est = LicenciaCore.Validar(od.FileName, out _);
                if (est != LicenciaCore.Estado.Valida) { MessageBox.Show(LicenciaCore.Mensaje(est), "Licencia", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                Directory.CreateDirectory(Rutas.Licencia);
                File.Copy(od.FileName, Rutas.ArchivoLicencia, true);
                App.RevisarLicencia();
                MessageBox.Show("Licencia instalada correctamente.\nVence: " + App.Licencia.Vence.ToString("dd/MM/yyyy"), "BIM ROMS SANEA", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            };
            var bCerrar = Estilo.Boton("Cerrar", Color.FromArgb(71, 85, 105)); bCerrar.Left = 480; bCerrar.Top = 592; bCerrar.Width = 120;
            bCerrar.Click += (s, e) => Close();
            Controls.Add(bInstalar); Controls.Add(bCerrar);
            // Opciones adicionales: respaldo, desactivar (transferir) y datos de soporte
            var bResp = Estilo.Boton("Respaldar licencia", Color.FromArgb(71, 85, 105)); bResp.Left = 20; bResp.Top = 636; bResp.Width = 190;
            bResp.Click += (s, e) =>
            {
                if (!File.Exists(Rutas.ArchivoLicencia)) { MessageBox.Show("No hay licencia instalada.", "Licencia"); return; }
                using var sd = new SaveFileDialog { FileName = $"BIM_ROMS_SANEA_{id.Substring(4, 4)}_respaldo.lic", Filter = "Licencia (*.lic)|*.lic" };
                if (sd.ShowDialog() == DialogResult.OK) { File.Copy(Rutas.ArchivoLicencia, sd.FileName, true); MessageBox.Show("Respaldo guardado. Solo sirve en este equipo.", "Licencia"); }
            };
            var bDes = Estilo.Boton("Desactivar este equipo", Color.FromArgb(190, 18, 60)); bDes.Left = 220; bDes.Top = 636; bDes.Width = 190;
            bDes.Click += (s, e) =>
            {
                if (!File.Exists(Rutas.ArchivoLicencia)) { MessageBox.Show("No hay licencia instalada.", "Licencia"); return; }
                if (MessageBox.Show("¿Quitar la licencia de este equipo?\nSe guardará una copia en 08_LICENCIA\\DESACTIVADAS por si desea reactivarla.", "Desactivar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                string dir = Path.Combine(Rutas.Licencia, "DESACTIVADAS"); Directory.CreateDirectory(dir);
                File.Move(Rutas.ArchivoLicencia, Path.Combine(dir, $"BIM_ROMS_SANEA_{DateTime.Now:yyyyMMdd_HHmm}.lic"), true);
                App.RevisarLicencia(); MessageBox.Show("Equipo desactivado.", "Licencia"); Close();
            };
            var bSop = Estilo.Boton("Copiar datos soporte", Color.FromArgb(71, 85, 105)); bSop.Left = 420; bSop.Top = 636; bSop.Width = 180;
            bSop.Click += (s, e) =>
            {
                var l = App.Licencia;
                Clipboard.SetText($"BIM ROMS SANEA {Info.Version}\nID equipo: {id}\nPC: {Environment.MachineName} / {Environment.UserName}\nEstado: {LicenciaCore.Mensaje(App.EstadoLicencia)}" +
                    (l != null ? $"\nCliente: {l.Cliente}\nVence: {l.Vence:dd/MM/yyyy}" : ""));
                bSop.Text = "¡Copiado!";
            };
            Controls.Add(bResp); Controls.Add(bDes); Controls.Add(bSop);
        }
    }

    /// <summary>Formulario genérico de opciones (pares etiqueta/valor) con estilo de la suite.</summary>
    public class FormOpciones : Form
    {
        readonly System.Collections.Generic.List<(string clave, Control ctl)> _campos = new();
        int _y = 76;
        public FormOpciones(string titulo, string sub)
        {
            Text = "BIM ROMS SANEA - " + titulo; Width = 560; BackColor = Estilo.Fondo; FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            Controls.Add(Estilo.Cabecera(titulo, sub));
        }
        public FormOpciones Texto(string clave, string etiqueta, string valor)
        {
            Controls.Add(new Label { Text = etiqueta, Left = 20, Top = _y + 4, Width = 250, ForeColor = Estilo.Texto, Font = Estilo.Normal });
            var t = new TextBox { Text = valor, Left = 280, Top = _y, Width = 240, BackColor = Estilo.Panel, ForeColor = Estilo.Texto, BorderStyle = BorderStyle.FixedSingle, Font = Estilo.Normal };
            Controls.Add(t); _campos.Add((clave, t)); _y += 32; return this;
        }
        public FormOpciones Lista(string clave, string etiqueta, System.Collections.Generic.IEnumerable<string> items, string sel = null)
        {
            Controls.Add(new Label { Text = etiqueta, Left = 20, Top = _y + 4, Width = 250, ForeColor = Estilo.Texto, Font = Estilo.Normal });
            var c = Estilo.ComboOscuro(new ComboBox { Left = 280, Top = _y, Width = 240, Font = Estilo.Normal });
            foreach (var i in items) c.Items.Add(i);
            if (sel != null && c.Items.Contains(sel)) c.SelectedItem = sel; else if (c.Items.Count > 0) c.SelectedIndex = 0;
            Controls.Add(c); _campos.Add((clave, c)); _y += 32; return this;
        }
        /// <summary>Deslizador numérico (p. ej. transparencia del sombreado 0–90 %). Se lee con D(clave, …).</summary>
        public FormOpciones Deslizador(string clave, string etiqueta, int min, int max, int valor, string unidad = "")
        {
            Controls.Add(new Label { Text = etiqueta, Left = 20, Top = _y + 4, Width = 250, ForeColor = Estilo.Texto, Font = Estilo.Normal });
            var t = new TrackBar { Left = 276, Top = _y - 2, Width = 190, Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, valor)), TickStyle = TickStyle.None, BackColor = Estilo.Fondo, AutoSize = false, Height = 30 };
            var l = new Label { Left = 470, Top = _y + 4, Width = 60, ForeColor = Estilo.Acento, Font = Estilo.Negrita, Text = t.Value + unidad };
            t.ValueChanged += (s, e) => l.Text = t.Value + unidad;
            var oculto = new TextBox { Visible = false, Text = t.Value.ToString() };
            t.ValueChanged += (s, e) => oculto.Text = t.Value.ToString();
            Controls.Add(t); Controls.Add(l); Controls.Add(oculto); _campos.Add((clave, oculto)); _y += 34; return this;
        }

        public FormOpciones Casilla(string clave, string etiqueta, bool valor)
        {
            var c = new CheckBox { Text = etiqueta, Checked = valor, Left = 20, Top = _y, Width = 500, ForeColor = Estilo.Texto, Font = Estilo.Normal };
            Controls.Add(c); _campos.Add((clave, c)); _y += 30; return this;
        }
        public bool Mostrar()
        {
            var ok = Estilo.Boton("Aceptar", Color.FromArgb(15, 118, 110)); ok.Left = 280; ok.Top = _y + 12; ok.Width = 115; ok.DialogResult = DialogResult.OK;
            var no = Estilo.Boton("Cancelar", Color.FromArgb(71, 85, 105)); no.Left = 405; no.Top = _y + 12; no.Width = 115; no.DialogResult = DialogResult.Cancel;
            // Transparencia de la propia ventana (para ver el dibujo detrás mientras se configura)
            Controls.Add(new Label { Text = "Transparencia de la ventana", Left = 20, Top = _y + 20, Width = 160, ForeColor = Estilo.TextoSuave, Font = Estilo.Normal });
            var op = new TrackBar { Left = 186, Top = _y + 14, Width = 86, Minimum = 0, Maximum = 60, Value = 0, TickStyle = TickStyle.None, BackColor = Estilo.Fondo, AutoSize = false, Height = 30 };
            op.ValueChanged += (s, e) => Opacity = 1.0 - op.Value / 100.0;
            Controls.Add(op);
            Controls.Add(ok); Controls.Add(no); AcceptButton = ok; CancelButton = no; Height = _y + 100;
            return AcApp.ShowModalDialog(this) == DialogResult.OK;
        }
        public string S(string clave) { var c = _campos.First(x => x.clave == clave).ctl; return c is ComboBox cb ? cb.SelectedItem?.ToString() ?? "" : c.Text; }
        public double D(string clave, double def)
        {
            var s = S(clave).Replace(',', '.');
            return double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : def;
        }
        public bool B(string clave) => ((CheckBox)_campos.First(x => x.clave == clave).ctl).Checked;
    }
}

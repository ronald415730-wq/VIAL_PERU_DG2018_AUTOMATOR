// =====================================================================================
//  Tema visual moderno de frmVialDG2018
//  - Encabezado con degradado, pestañas laterales dibujadas a mano (un color por módulo),
//    botones planos con el color del módulo, grillas con cabecera de color,
//    registro oscuro con líneas coloreadas y barra de estado.
//  Todo con WinForms estándar: no requiere librerías externas.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VialPeru.Plugin.UI
{
    /// <summary>Datos visuales de cada pestaña (módulo).</summary>
    public sealed class EstiloModulo
    {
        public string Icono { get; }
        public string Titulo { get; }
        public string Subtitulo { get; }
        public Color Acento { get; }
        public EstiloModulo(string icono, string titulo, string subtitulo, Color acento)
        { Icono = icono; Titulo = titulo; Subtitulo = subtitulo; Acento = acento; }
    }

    public static class Tema
    {
        // ------------------------------ Paleta ------------------------------
        public static readonly Color Fondo = Color.FromArgb(243, 245, 250);
        public static readonly Color Tarjeta = Color.White;
        public static readonly Color Texto = Color.FromArgb(30, 41, 59);
        public static readonly Color TextoSuave = Color.FromArgb(100, 116, 139);
        public static readonly Color Borde = Color.FromArgb(226, 232, 240);
        public static readonly Color Barra = Color.FromArgb(15, 23, 42);       // barra lateral
        public static readonly Color BarraHover = Color.FromArgb(30, 41, 59);
        public static readonly Color LogFondo = Color.FromArgb(17, 24, 39);
        public static readonly Color Exito = Color.FromArgb(16, 185, 129);
        public static readonly Color Alerta = Color.FromArgb(245, 158, 11);
        public static readonly Color Peligro = Color.FromArgb(239, 68, 68);
        public static readonly Color Info = Color.FromArgb(56, 189, 248);

        /// <summary>Un color por módulo, en el orden de las pestañas 0 a 9.</summary>
        public static readonly EstiloModulo[] Modulos =
        {
            new EstiloModulo("🎨", "Plantilla y estilos",    "Módulo 0 · .dwt y estilos",          Color.FromArgb(124, 58, 237)),  // violeta
            new EstiloModulo("📍", "Puntos y superficie",    "Módulo 1 · COGO y TIN",              Color.FromArgb(5, 150, 105)),   // esmeralda
            new EstiloModulo("🛣", "Alineamiento DG-2018",   "Módulo 2 · Eje, curvas y peralte",   Color.FromArgb(37, 99, 235)),   // azul
            new EstiloModulo("📈", "Perfil y rasante",       "Módulo 3 · PIV y curvas verticales", Color.FromArgb(234, 88, 12)),   // naranja
            new EstiloModulo("🧱", "Ensamblaje y corredor",  "Módulo 4 · .pkt, corredor, TOP/DATUM", Color.FromArgb(13, 148, 136)), // turquesa
            new EstiloModulo("✂", "Secciones transversales", "Módulo 5 · Muestreo y láminas",     Color.FromArgb(219, 39, 119)),  // fucsia
            new EstiloModulo("📊", "Metrados y reportes",    "Módulo 6 · QTO, Excel y tablas",     Color.FromArgb(217, 119, 6)),   // ámbar
            new EstiloModulo("🏷", "Membretes BIM_ROMS",     "Módulo 7 · 20 estilos y atributos",  Color.FromArgb(79, 70, 229)),   // índigo
            new EstiloModulo("🗂", "Layouts y página",       "Módulo 8 · Auto-ajuste al membrete", Color.FromArgb(8, 145, 178)),   // cian
            new EstiloModulo("🖨", "Ploteo y PDF",           "Módulo 9 · PDF individual / multipágina", Color.FromArgb(220, 38, 38)), // rojo
            new EstiloModulo("🧭", "Topografía BIM_ROMS",    "Módulo 10 · Poligonales, láminas, GNSS", Color.FromArgb(101, 163, 13)), // lima
            new EstiloModulo("💧", "Canales y revestidos",   "Módulo 11 · Tirante, Manning, revestimiento", Color.FromArgb(2, 132, 199)),   // celeste
            new EstiloModulo("🧺", "Gaviones y Reno",        "Módulo 12 · Cajas, colchón, planta",  Color.FromArgb(161, 98, 7)),    // ocre
            new EstiloModulo("🌊", "Diques ribereños",       "Módulo 13 · Enrocado, uña, grava, geotextil", Color.FromArgb(30, 64, 175)), // azul profundo
            new EstiloModulo("🧱", "Muros de contención",    "Módulo 14 · Ciclópeo, armado, zapatas", Color.FromArgb(87, 83, 78)),  // piedra
        };

        /// <summary>Módulos de la ventana BIM_ROMS_UTILIDADES (AutoCAD y Civil 3D).</summary>
        public static readonly EstiloModulo[] ModulosTopo =
        {
            new EstiloModulo("📐", "Poligonales y replanteo", "1 · Curvas, Bowditch, estación total", Color.FromArgb(220, 38, 38)),   // rojo
            new EstiloModulo("🗺", "Cartografía y láminas",   "2 · Grilla UTM, norte, marco ISO",     Color.FromArgb(37, 99, 235)),   // azul
            new EstiloModulo("🛰", "GNSS, KML y memorias",    "3 · CSV, colectora, Google Earth, Word", Color.FromArgb(5, 150, 105)), // esmeralda
            new EstiloModulo("◆", "Poligonal ROMS",          "4 · Estilos, cuadros, Excel y memorias", Color.FromArgb(217, 119, 6)), // ámbar
            new EstiloModulo("⚙", "Estilos y capas",          "Colores, textos y capas",             Color.FromArgb(124, 58, 237)),  // violeta
        };

        public static readonly Font Fuente = new Font("Segoe UI", 9.5f);
        public static readonly Font FuenteNegrita = new Font("Segoe UI Semibold", 9.5f);
        public static readonly Font FuenteSeccion = new Font("Segoe UI Semibold", 11f);
        public static readonly Font FuenteIcono = new Font("Segoe UI Emoji", 14f);
        public static readonly Font FuenteLog = new Font("Consolas", 9f);

        public static Color Oscurecer(Color c, double f) => Color.FromArgb(c.A, (int)(c.R * (1 - f)), (int)(c.G * (1 - f)), (int)(c.B * (1 - f)));
        public static Color Aclarar(Color c, double f) => Color.FromArgb(c.A, (int)(c.R + (255 - c.R) * f), (int)(c.G + (255 - c.G) * f), (int)(c.B + (255 - c.B) * f));

        public static GraphicsPath Redondeado(Rectangle r, int radio)
        {
            int d = radio * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // =====================================================================
        //  Encabezado con degradado
        // =====================================================================
        public static Panel CrearEncabezado(string titulo = "BIM_ROMS_CARRETERAS  ·  Diseño vial DG-2018",
            string subtitulo = "BIM_ROMS  ·  Ing. Ronald Muro Sandoval  —  Civil 3D · Manual DG-2018 (MTC Perú)",
            string insignia = "BIM_ROMS · Civil 3D", string icono = "🛣", EstiloModulo[] modulos = null)
        {
            var mods = modulos ?? Modulos;
            var p = new DoubleBufferedPanel { Dock = DockStyle.Top, Height = 74 };
            p.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                var r = p.ClientRectangle;
                if (r.Width <= 0) return;
                using (var lg = new LinearGradientBrush(r, Color.FromArgb(15, 23, 42), Color.FromArgb(30, 64, 175), LinearGradientMode.Horizontal))
                    g.FillRectangle(lg, r);
                // franja de colores de los 7 módulos
                int w = r.Width / mods.Length + 1;
                for (int i = 0; i < mods.Length; i++)
                    using (var b = new SolidBrush(mods[i].Acento)) g.FillRectangle(b, i * w, r.Bottom - 4, w, 4);
                using (var f1 = new Font("Segoe UI", 17f, FontStyle.Bold))
                using (var f2 = new Font("Segoe UI", 9.5f))
                {
                    TextRenderer.DrawText(g, icono, FuenteIcono, new Point(18, 18), Color.White);
                    TextRenderer.DrawText(g, titulo, f1, new Point(56, 10), Color.White);
                    TextRenderer.DrawText(g, subtitulo, f2, new Point(59, 44), Color.FromArgb(191, 219, 254));
                }
                // insignia a la derecha
                string ins = insignia;
                using (var fi = new Font("Segoe UI Semibold", 9f))
                {
                    Size t = TextRenderer.MeasureText(ins, fi);
                    var rb = new Rectangle(r.Right - t.Width - 40, 24, t.Width + 22, 26);
                    using (var path = Redondeado(rb, 13))
                    using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255)))
                        g.FillPath(b, path);
                    TextRenderer.DrawText(g, ins, fi, rb, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            };
            p.Resize += (s, e) => p.Invalidate();
            return p;
        }

        // =====================================================================
        //  Barra lateral de navegación (reemplaza las pestañas del TabControl)
        // =====================================================================
        /// <summary>Oculta las pestañas nativas y devuelve una barra lateral oscura con un botón por módulo.</summary>
        public static Panel CrearBarraLateral(TabControl tabs, EstiloModulo[] modulos = null, string pie = "BIM_ROMS_CARRETERAS  ·  Flujo 0 → 10")
        {
            var mods = modulos ?? Modulos;
            // Truco estándar: pestañas planas de 1 px de alto = invisibles; el contenido sigue funcionando.
            tabs.Appearance = TabAppearance.FlatButtons;
            tabs.ItemSize = new Size(0, 1);
            tabs.SizeMode = TabSizeMode.Fixed;

            var barra = new DoubleBufferedPanel { Dock = DockStyle.Left, Width = 250, BackColor = Barra, AutoScroll = true };
            var items = new List<ItemNavegacion>();
            for (int i = 0; i < mods.Length; i++)
            {
                int indice = i;
                var it = new ItemNavegacion(mods[i]) { Location = new Point(0, 10 + i * 56), Size = new Size(234, 54) };
                it.Click += (s, e) => tabs.SelectedIndex = indice;
                items.Add(it);
                barra.Controls.Add(it);
            }
            void Marcar() { for (int i = 0; i < items.Count; i++) items[i].Seleccionado = i == tabs.SelectedIndex; }
            tabs.SelectedIndexChanged += (s, e) => Marcar();
            Marcar();

            barra.Paint += (s, e) =>
            {
                using var f = new Font("Segoe UI", 8f);
                TextRenderer.DrawText(e.Graphics, pie, f, new Point(18, barra.Height - 26), Color.FromArgb(100, 116, 139));
            };
            return barra;
        }

        /// <summary>Botón de la barra lateral: icono en círculo, título y subtítulo; resaltado con el color del módulo.</summary>
        public sealed class ItemNavegacion : Control
        {
            private readonly EstiloModulo _m;
            private bool _sel, _hover;
            public bool Seleccionado { get => _sel; set { _sel = value; Invalidate(); } }

            public ItemNavegacion(EstiloModulo m)
            {
                _m = m;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                MouseEnter += (s, e) => { _hover = true; Invalidate(); };
                MouseLeave += (s, e) => { _hover = false; Invalidate(); };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Barra);
                var r = new Rectangle(10, 3, Width - 20, Height - 6);
                if (_sel)
                {
                    using var path = Redondeado(r, 12);
                    using var lg = new LinearGradientBrush(r, _m.Acento, Oscurecer(_m.Acento, 0.3), LinearGradientMode.Horizontal);
                    g.FillPath(lg, path);
                }
                else if (_hover)
                {
                    using var path = Redondeado(r, 12);
                    using var b = new SolidBrush(BarraHover);
                    g.FillPath(b, path);
                }
                if (!_sel)
                    using (var b = new SolidBrush(_m.Acento)) g.FillRectangle(b, 10, 16, 4, Height - 32);

                var rc = new Rectangle(24, (Height - 38) / 2, 38, 38);
                using (var b = new SolidBrush(_sel ? Color.FromArgb(60, 255, 255, 255) : Color.FromArgb(55, _m.Acento)))
                    g.FillEllipse(b, rc);
                TextRenderer.DrawText(g, _m.Icono, FuenteIcono, rc, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                var rt = new Rectangle(rc.Right + 10, 10, Width - rc.Right - 24, 22);
                TextRenderer.DrawText(g, _m.Titulo, FuenteNegrita, rt, Color.White, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                using var fs = new Font("Segoe UI", 8f);
                TextRenderer.DrawText(g, _m.Subtitulo, fs, new Rectangle(rt.X, rt.Bottom, rt.Width, 18),
                    _sel ? Color.FromArgb(235, 255, 255, 255) : Color.FromArgb(148, 163, 184), TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }
        }

        // =====================================================================
        //  Estilo recursivo de controles
        // =====================================================================
        public static void Aplicar(Control raiz, Color acento)
        {
            foreach (Control c in raiz.Controls)
            {
                switch (c)
                {
                    case Button b: EstilizarBoton(b, b.Text == "..." ? Color.FromArgb(100, 116, 139) : acento); break;
                    case DataGridView d: EstilizarGrilla(d, acento); break;
                    case TextBox t: t.BorderStyle = BorderStyle.FixedSingle; t.BackColor = Color.White; t.ForeColor = Texto; break;
                    case ComboBox cb: cb.FlatStyle = FlatStyle.Flat; cb.BackColor = Color.White; cb.ForeColor = Texto; break;
                    case NumericUpDown n: n.BorderStyle = BorderStyle.FixedSingle; n.BackColor = Color.White; n.ForeColor = Texto; break;
                    case CheckBox ch: ch.ForeColor = Texto; ch.FlatStyle = FlatStyle.Flat; ch.FlatAppearance.CheckedBackColor = Aclarar(acento, 0.6); break;
                    case RadioButton rb: rb.ForeColor = Texto; break;
                    case ListBox l: l.BorderStyle = BorderStyle.FixedSingle; l.BackColor = Color.White; l.ForeColor = Texto; break;
                }
                if (c.HasChildren && c is not DataGridView && c is not NumericUpDown) Aplicar(c, acento);
            }
        }

        public static void EstilizarBoton(Button b, Color color)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = color;
            b.ForeColor = Color.White;
            b.Font = FuenteNegrita;
            b.Cursor = Cursors.Hand;
            b.FlatAppearance.MouseOverBackColor = Oscurecer(color, 0.12);
            b.FlatAppearance.MouseDownBackColor = Oscurecer(color, 0.25);
            b.Padding = new Padding(12, 5, 12, 5);
            b.Margin = new Padding(0, 4, 8, 4);
            b.MinimumSize = new Size(b.Text == "..." ? 36 : 0, 32);
            b.UseVisualStyleBackColor = false;
        }

        public static void EstilizarGrilla(DataGridView d, Color acento)
        {
            d.BorderStyle = BorderStyle.None;
            d.BackgroundColor = Color.White;
            d.GridColor = Borde;
            d.EnableHeadersVisualStyles = false;
            d.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            d.ColumnHeadersHeight = 34;
            d.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            d.ColumnHeadersDefaultCellStyle.BackColor = acento;
            d.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            d.ColumnHeadersDefaultCellStyle.Font = FuenteNegrita;
            d.ColumnHeadersDefaultCellStyle.SelectionBackColor = acento;
            d.RowHeadersVisible = false;
            d.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            d.DefaultCellStyle.SelectionBackColor = Aclarar(acento, 0.7);
            d.DefaultCellStyle.SelectionForeColor = Texto;
            d.DefaultCellStyle.ForeColor = Texto;
            d.DefaultCellStyle.Font = Fuente;
            d.AlternatingRowsDefaultCellStyle.BackColor = Aclarar(acento, 0.93);
            d.RowTemplate.Height = 28;
        }

        // =====================================================================
        //  Título de sección: barra de color + texto + línea fina
        // =====================================================================
        public static Control Seccion(string texto, Color acento)
        {
            var p = new DoubleBufferedPanel { Height = 38, Width = 920, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 14, 0, 4) };
            p.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Redondeado(new Rectangle(0, 8, 6, 22), 3))
                using (var b = new SolidBrush(acento)) g.FillPath(b, path);
                TextRenderer.DrawText(g, texto.ToUpperInvariant(), FuenteSeccion, new Point(14, 8), acento);
                using (var pen = new Pen(Aclarar(acento, 0.75), 1)) g.DrawLine(pen, 14, p.Height - 2, p.Width - 4, p.Height - 2);
            };
            p.Resize += (s, e) => p.Invalidate();
            return p;
        }

        // =====================================================================
        //  Registro oscuro con colores por tipo de mensaje
        // =====================================================================
        public static void EstilizarLog(ListBox l)
        {
            l.BackColor = LogFondo;
            l.ForeColor = Color.FromArgb(203, 213, 225);
            l.BorderStyle = BorderStyle.None;
            l.Font = FuenteLog;
            l.DrawMode = DrawMode.OwnerDrawFixed;
            l.ItemHeight = 20;
            l.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                string t = l.Items[e.Index].ToString();
                using (var b = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? Color.FromArgb(30, 41, 59) : LogFondo))
                    e.Graphics.FillRectangle(b, e.Bounds);

                Color color = ColorLinea(t, out string marca);
                int x = e.Bounds.X + 6;
                // hora en celeste
                int fin = t.IndexOf(']');
                if (t.StartsWith("[") && fin > 0)
                {
                    string hora = t.Substring(0, fin + 1);
                    TextRenderer.DrawText(e.Graphics, hora, l.Font, new Point(x, e.Bounds.Y + 2), Info);
                    x += TextRenderer.MeasureText(hora, l.Font).Width;
                    t = t.Substring(fin + 1);
                }
                TextRenderer.DrawText(e.Graphics, marca, l.Font, new Point(x, e.Bounds.Y + 2), color);
                x += TextRenderer.MeasureText(marca, l.Font).Width - 4;
                TextRenderer.DrawText(e.Graphics, t, l.Font, new Point(x, e.Bounds.Y + 2), color);
            };
        }

        private static Color ColorLinea(string t, out string marca)
        {
            string s = t.ToLowerInvariant();
            if (s.Contains("error")) { marca = " ✖"; return Peligro; }
            if (s.Contains("no cumple") || s.Contains("no existe") || s.Contains("⚠") || s.Contains("espere") || s.Contains("seleccione") || s.Contains("primero"))
            { marca = " ⚠"; return Alerta; }
            if (s.Contains("cread") || s.Contains("importad") || s.Contains("exportad") || s.Contains("aplicad") || s.Contains("insertaron") ||
                s.Contains("verificad") || s.Contains("reporte") || s.Contains("listo") || s.Contains("cargado"))
            { marca = " ✔"; return Exito; }
            marca = " •";
            return Color.FromArgb(203, 213, 225);
        }

        /// <summary>Panel con doble búfer para que los dibujos no parpadeen.</summary>
        public sealed class DoubleBufferedPanel : Panel
        {
            public DoubleBufferedPanel()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            }
        }
    }
}

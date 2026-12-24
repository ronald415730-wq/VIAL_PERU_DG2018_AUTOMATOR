// =====================================================================================
//  Ventana "Plano Perimétrico A3-A2-A1" (comando PLANOPERIMETRICO), tema oscuro.
//  Secciones: Plano · Polígono · Tabla · Grilla · Norte · Membrete · Etiquetas.
//  Los botones guardan las opciones y lanzan comandos BR_PLANO_* (selección en AutoCAD).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using VialPeru.Normativa.Poligonal;
using VialPeru.Plugin.Topo;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.UI
{
    public sealed class frmPlanoPerimetrico : Form
    {
        // ------------------------------ Paleta ------------------------------
        private static readonly Color Fondo = Color.FromArgb(18, 18, 24), Barra = Color.FromArgb(26, 26, 34), Tarjeta = Color.FromArgb(32, 32, 42),
            Borde = Color.FromArgb(56, 56, 76), Texto = Color.FromArgb(232, 232, 242), Tenue = Color.FromArgb(150, 150, 172),
            Morado = Color.FromArgb(139, 61, 255), Rosa = Color.FromArgb(224, 64, 138), Activo = Color.FromArgb(52, 40, 78);
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static frmPlanoPerimetrico Instancia { get; private set; }
        private static ConfigPlano C => ConfigPlano.Actual;

        private readonly Panel _lateral = new Panel { Dock = DockStyle.Left, Width = 150, BackColor = Fondo, Padding = new Padding(10, 12, 6, 10) };
        private readonly Panel _contenido = new Panel { Dock = DockStyle.Fill, BackColor = Fondo, AutoScroll = true, Padding = new Padding(10, 10, 14, 10) };
        private readonly Panel _pie = new Panel { Dock = DockStyle.Bottom, Height = 62, BackColor = Fondo };
        private readonly List<Button> _secciones = new List<Button>();
        private Button _btnGenerar;
        private string _seccion = "Plano";
        private readonly Dictionary<string, int> _subtab = new Dictionary<string, int>();
        private bool _vpUbicacion;   // Grilla / Norte: false = perimétrico, true = ubicación

        public static void Mostrar()
        {
            if (Instancia == null || Instancia.IsDisposed) Instancia = new frmPlanoPerimetrico();
            if (!Instancia.Visible) AcApp.ShowModelessDialog(Instancia); else Instancia.Activate();
        }

        private frmPlanoPerimetrico()
        {
            Text = "Plano Perimétrico A3-A2-A1  ·  BIM_ROMS_UTILIDADES";
            BackColor = Fondo; ForeColor = Texto; Font = new Font("Segoe UI", 9.5f);
            Size = new Size(640, 660); MinimumSize = new Size(560, 480);
            StartPosition = FormStartPosition.CenterScreen;
            Controls.Add(_contenido); Controls.Add(_lateral); Controls.Add(_pie);
            _lateral.Paint += (s, e) => { using var p = new Pen(Borde); e.Graphics.DrawLine(p, _lateral.Width - 1, 8, _lateral.Width - 1, _lateral.Height - 8); };
            var tit = new Label { Text = "Secciones", ForeColor = Tenue, Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI", 8.5f) };
            var lista = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Fondo };
            foreach (var (n, ic) in new[] { ("Plano", "🗋"), ("Polígono", "⬡"), ("Tabla", "▦"), ("Grilla", "⊞"), ("Norte", "⮝"), ("Membrete", "▤"), ("Etiquetas", "🏷"), ("Carretera", "🛣") })
            {
                var b = BotonPlano(ic + "  " + n, 130, 38);
                b.TextAlign = ContentAlignment.MiddleLeft; b.Tag = n;
                b.Click += (s, e) => { _seccion = n; Construir(); };
                _secciones.Add(b); lista.Controls.Add(b);
            }
            var sel = BotonPlano("⌖  Elegir predio", 130, 34); sel.ForeColor = Tenue;
            sel.Click += (s, e) => Lanzar("BR_PLANO_SEL");
            lista.Controls.Add(new Label { Height = 12, Width = 10 }); lista.Controls.Add(sel);
            _lateral.Controls.Add(lista); _lateral.Controls.Add(tit);

            _btnGenerar = BotonGradiente(TextoGenerar(), 200, 40);
            _btnGenerar.Location = new Point(12, 11);
            _btnGenerar.Click += (s, e) => Lanzar("BR_PLANO_GENERAR");
            var apl = BotonPlano("✓  Aplicar", 110, 40); apl.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            apl.FlatAppearance.BorderColor = Rosa; apl.FlatAppearance.BorderSize = 1;
            apl.Click += (s, e) => Lanzar("BR_PLANO_APLICAR");
            _pie.Controls.Add(_btnGenerar); _pie.Controls.Add(apl);
            _pie.Resize += (s, e) => apl.Location = new Point(_pie.Width - apl.Width - 14, 11);
            _pie.Paint += (s, e) => { using var p = new Pen(Borde); e.Graphics.DrawLine(p, 8, 0, _pie.Width - 8, 0); };
            FormClosing += (s, e) => ConfigPlano.Guardar();
            Construir();
        }

        private void Lanzar(string comando)
        {
            ConfigPlano.Guardar();
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            doc.SendStringToExecute("\x03\x03_" + comando + " ", true, false, true);
        }

        /// <summary>Refresca la ventana (p. ej. si el comando ajustó la escala).</summary>
        public void Refrescar() { if (!IsDisposed) Construir(); }

        // =====================================================================
        //  Construcción de cada sección
        // =====================================================================
        private FlowLayoutPanel _flujo;

        private void Construir()
        {
            _contenido.SuspendLayout();
            _contenido.Controls.Clear();
            foreach (var b in _secciones)
            {
                bool act = (string)b.Tag == _seccion;
                b.BackColor = act ? Activo : Fondo; b.ForeColor = act ? Color.White : Texto;
            }
            _btnGenerar.Text = TextoGenerar();
            _flujo = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, BackColor = Fondo, Dock = DockStyle.Top };
            _contenido.Controls.Add(_flujo);
            switch (_seccion)
            {
                case "Plano": SeccionPlano(); break;
                case "Polígono": SeccionPoligono(); break;
                case "Tabla": SeccionTabla(); break;
                case "Grilla": SeccionGrilla(); break;
                case "Norte": SeccionNorte(); break;
                case "Membrete": SeccionMembrete(); break;
                case "Carretera": SeccionCarretera(); break;
                default: SeccionEtiquetas(); break;
            }
            _contenido.ResumeLayout();
        }

        private static string TextoGenerar() => "🗎  Generar Plano " + (string.Equals(C.Formato, "AUTO", StringComparison.OrdinalIgnoreCase) ? "AUTO" : C.Formato);

        private int Ancho => Math.Max(360, _contenido.ClientSize.Width - 34);

        // ------------------------------ Plano ------------------------------
        private void SeccionPlano()
        {
            int t = Subtabs("Plano", new[] { ("▦", "Hoja"), ("🎨", "Colores"), ("⤢", "Escalas") });
            if (t == 0)
            {
                var c = Card("▦", "HOJA Y LÁMINA");
                string[] fmts = { "AUTO", "A3", "A2", "A1" };
                int fsel = Math.Max(0, Array.FindIndex(fmts, x => string.Equals(x, C.Formato, StringComparison.OrdinalIgnoreCase)));
                Fila(c, "Formato", Segmentado(fmts, fsel, i => { C.Formato = fmts[i]; _btnGenerar.Text = TextoGenerar(); Construir(); }));
                if (fsel == 0) Fila(c, "Escala máxima en AUTO   1 :", ComboEscala(C.EscalaMaxima, v => C.EscalaMaxima = v));
                Fila(c, "Lámina (layout)", Caja(C.Lamina, v => C.Lamina = v, 140));
                Fila(c, "Giro automático (mejor ajuste)", Interruptor(C.GiroAutomatico, v => C.GiroAutomatico = v));
                Fila(c, "Rótulo del lote como {LOTE}", Interruptor(C.UsarRotuloLote, v => C.UsarRotuloLote = v));
                Nota(c, "Generar pide uno o varios predios (o toda una capa: LOTE, MANZANA…) y crea una lámina por predio: PU-01, PU-02… AUTO usa la hoja más pequeña donde el predio entra a la escala máxima. El giro automático deja el lado largo del predio horizontal.");
                var u = Card("⌖", "UBICACIÓN", C.Ubicacion, v => C.Ubicacion = v);
                Fila(u, "Tipo", Segmentado(new[] { "Viewport del dibujo", "Mapa del Perú" }, C.UbicacionModo, i => C.UbicacionModo = i));
                Fila(u, "Región, provincia, distrito y ubigeo automáticos", Interruptor(C.UbicacionAutomatica, v => C.UbicacionAutomatica = v));
                Fila(u, "Ocultar cotas y ángulos en la ubicación", Interruptor(C.CongelarAnotacionesEnUbicacion, v => C.CongelarAnotacionesEnUbicacion = v));
                Fila(u, "Escala gráfica en el perimétrico", Interruptor(C.EscalaGrafica, v => C.EscalaGrafica = v));
                Nota(u, "El mapa del Perú dibuja la provincia con sus distritos (límites INEI simplificados) y marca el predio. Usa la zona UTM de BR_TOPO.");
            }
            else if (t == 1)
            {
                var c = Card("🎨", "COLORES DEL PLANO");
                Fila(c, "Principal (membrete y cuadro)", ColorAci(C.ColorPrincipal, v => C.ColorPrincipal = v));
                Fila(c, "Acento (títulos y lámina)", ColorAci(C.ColorAcento, v => C.ColorAcento = v));
            }
            else
            {
                var c = Card("⤢", "ESCALAS");
                Fila(c, "Perimétrico      1 :", ComboEscala(C.EscalaPerimetrico, v => C.EscalaPerimetrico = v));
                Fila(c, "Ubicación        1 :", ComboEscala(C.EscalaUbicacion, v => C.EscalaUbicacion = v));
                Separador(c);
                Fila(c, "Ajustar al polígono", Interruptor(C.AjustarAlPoligono, v => C.AjustarAlPoligono = v));
                Fila(c, "Textos según la escala", Interruptor(C.TextosSegunEscala, v => C.TextosSegunEscala = v));
                Nota(c, "Con «Ajustar al polígono» la escala del perimétrico se elige sola para que el predio entre en la hoja.");
            }
        }

        // ------------------------------ Polígono ------------------------------
        private void SeccionPoligono()
        {
            int t = Subtabs("Polígono", new[] { ("Ⓐ", "Vértices"), ("◉", "Marcadores"), ("⟷", "Cotas"), ("∠", "Ángulos"), ("⬠", "Polígono"), ("▨", "Hatch") });
            switch (t)
            {
                case 0:
                {
                    var c = Card("Ⓐ", "VÉRTICES", C.Vertices, v => C.Vertices = v);
                    Fila(c, "Tamaño", Paso(C.TamVertice, 0.1, v => C.TamVertice = v, "mm"));
                    Fila(c, "Nombres", Segmentado(new[] { "A, B, C…", "1, 2, 3…" }, C.VerticesLetras ? 0 : 1, i => C.VerticesLetras = i == 0));
                    Fila(c, "Prefijo", Caja(C.PrefijoVertice, v => C.PrefijoVertice = v, 80));
                    Fila(c, "Color", ColorAci(C.ColorVertice, v => C.ColorVertice = v));
                    break;
                }
                case 1:
                {
                    var c = Card("◉", "MARCADORES", C.Marcadores, v => C.Marcadores = v);
                    Fila(c, "Radio", Paso(C.RadioMarcador, 0.1, v => C.RadioMarcador = v, "mm"));
                    Fila(c, "Tipo", Segmentado(new[] { "Con hatch", "Sin hatch" }, C.MarcadorConHatch ? 0 : 1, i => C.MarcadorConHatch = i == 0));
                    Fila(c, "Color con hatch", ColorAci(C.ColorMarcadorHatch, v => C.ColorMarcadorHatch = v));
                    Fila(c, "Color sin hatch", ColorAci(C.ColorMarcador, v => C.ColorMarcador = v));
                    break;
                }
                case 2:
                {
                    var c = Card("⟷", "COTAS (LONGITUDES)", C.Cotas, v => C.Cotas = v);
                    Fila(c, "Tamaño", Paso(C.TamCota, 0.1, v => C.TamCota = v, "mm"));
                    Fila(c, "Sufijo «m»", Interruptor(C.SufijoM, v => C.SufijoM = v));
                    Fila(c, "Ubicación", Segmentado(new[] { "Exterior", "Interior" }, C.CotasInterior ? 1 : 0, i => C.CotasInterior = i == 1));
                    Fila(c, "Color", ColorAci(C.ColorCota, v => C.ColorCota = v));
                    break;
                }
                case 3:
                {
                    var c = Card("∠", "ÁNGULOS", C.Angulos, v => C.Angulos = v);
                    Fila(c, "Tamaño", Paso(C.TamAngulo, 0.1, v => C.TamAngulo = v, "mm"));
                    Fila(c, "Arco", Segmentado(new[] { "Solo texto", "Arco", "Doble", "Relleno" }, C.EstiloArco, i => C.EstiloArco = i));
                    Fila(c, "Color", ColorAci(C.ColorAngulo, v => C.ColorAngulo = v));
                    Fila(c, "Relleno", ColorAci(C.ColorRellenoAngulo, v => C.ColorRellenoAngulo = v));
                    break;
                }
                case 4:
                {
                    var c = Card("⬠", "POLÍGONO", C.LineaPoligono, v => C.LineaPoligono = v);
                    Fila(c, "Color de línea", ColorAci(C.ColorPoligono, v => C.ColorPoligono = v));
                    Fila(c, "Grosor", Paso(C.GrosorPoligono, 0.05, v => C.GrosorPoligono = v, "mm"));
                    Fila(c, "Texto al centro", Caja(C.TextoPredio, v => C.TextoPredio = v, 100));
                    Fila(c, "Tamaño del texto", Paso(C.TamTextoPredio, 0.5, v => C.TamTextoPredio = v, "mm"));
                    break;
                }
                default:
                {
                    var c = Card("▨", "HATCH DEL PREDIO", C.Hatch, v => C.Hatch = v);
                    Fila(c, "Tipo", Segmentado(new[] { "Relleno", "Rayado" }, C.HatchRayado ? 1 : 0, i => C.HatchRayado = i == 1));
                    Fila(c, "Color relleno", ColorAci(C.ColorRelleno, v => C.ColorRelleno = v));
                    Fila(c, "Color rayado", ColorAci(C.ColorRayado, v => C.ColorRayado = v));
                    break;
                }
            }
        }

        // ------------------------------ Tabla ------------------------------
        private void SeccionTabla()
        {
            var c = Card("▦", "TABLA DE COORDENADAS", C.Tabla, v => C.Tabla = v);
            Fila(c, "Tamaño", Paso(C.TamTabla, 0.1, v => C.TamTabla = v, "mm"));
            Etiqueta(c, "TÍTULO");
            var tt = Caja(C.TituloTabla, v => C.TituloTabla = v, Ancho - 40); c.Controls.Add(tt);
            Etiqueta(c, "FORMATO");
            var fila = new FlowLayoutPanel { AutoSize = true, BackColor = Tarjeta, Margin = new Padding(0, 2, 0, 4) };
            string[] nombres = { "Pie en el cuadro", "Con totales", "Simple" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var p = new Panel { Size = new Size(110, 112), BackColor = Tarjeta, Margin = new Padding(0, 0, 10, 0), Cursor = Cursors.Hand };
                p.Paint += (s, e) => DibujarMiniTabla(e.Graphics, k, C.FormatoTabla == k, nombres[k], p.ClientRectangle);
                p.Click += (s, e) => { C.FormatoTabla = k; fila.Controls.Cast<Control>().ToList().ForEach(x => x.Invalidate()); };
                fila.Controls.Add(p);
            }
            c.Controls.Add(fila);
        }

        private static void DibujarMiniTabla(Graphics g, int tipo, bool sel, string nombre, Rectangle r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var caja = new Rectangle(8, 4, r.Width - 16, 74);
            using (var pth = Tema.Redondeado(caja, 8))
            {
                using var bf = new SolidBrush(Color.FromArgb(40, 40, 52)); g.FillPath(bf, pth);
                using var pb = new Pen(sel ? Morado : Borde, sel ? 2.2f : 1f); g.DrawPath(pb, pth);
            }
            var hoja = new Rectangle(caja.X + 12, caja.Y + 8, caja.Width - 24, caja.Height - 16);
            g.FillRectangle(Brushes.White, hoja);
            using var pn = new Pen(Color.FromArgb(70, 70, 90));
            for (int i = 0; i < 5; i++) g.DrawLine(pn, hoja.X + 5, hoja.Y + 7 + i * 7, hoja.Right - 5, hoja.Y + 7 + i * 7);
            g.DrawRectangle(pn, hoja.X + 5, hoja.Y + 4, hoja.Width - 10, 30);
            if (tipo == 0) g.FillRectangle(Brushes.LightSteelBlue, hoja.X + 5, hoja.Y + 34, hoja.Width - 10, 6);
            if (tipo == 1) { g.FillRectangle(Brushes.LightSteelBlue, hoja.X + 5, hoja.Y + 34, (hoja.Width - 10) / 2, 6); g.DrawLine(pn, hoja.X + 5, hoja.Y + 46, hoja.X + 30, hoja.Y + 46); }
            if (tipo == 2) { g.DrawLine(pn, hoja.X + 5, hoja.Y + 40, hoja.X + 34, hoja.Y + 40); g.DrawLine(pn, hoja.X + 5, hoja.Y + 46, hoja.X + 26, hoja.Y + 46); }
            if (sel) { g.FillEllipse(new SolidBrush(Morado), caja.Right - 14, caja.Y - 2, 12, 12); }
            TextRenderer.DrawText(g, nombre, new Font("Segoe UI", 8.5f), new Rectangle(0, 82, r.Width, 22), sel ? Color.White : Tenue, TextFormatFlags.HorizontalCenter);
        }

        // ------------------------------ Grilla ------------------------------
        private void SeccionGrilla()
        {
            VistaViewport();
            var gp = _vpUbicacion ? C.GrillaUbicacion : C.GrillaPerimetrico;
            var c = Card("⊞", "GRILLA DE COORDENADAS", gp.Activa, v => gp.Activa = v);
            var esc = _vpUbicacion ? C.EscalaUbicacion : C.EscalaPerimetrico;
            Fila(c, "Intervalo", Segmentado(new[] { "Auto", "Único", "Por eje" }, gp.ModoIntervalo, i => { gp.ModoIntervalo = i; Construir(); }));
            if (gp.ModoIntervalo == 0)
                Nota(c, $"Cada {PlanoPerimetrico.IntervaloAuto(esc, 270, 5).ToString("0.##", Inv)} m aprox., según la escala 1/{esc}.");
            else if (gp.ModoIntervalo == 1) Fila(c, "Cada", Paso(gp.Paso, 5, v => gp.Paso = v, "m"));
            else { Fila(c, "Este cada", Paso(gp.PasoE, 5, v => gp.PasoE = v, "m")); Fila(c, "Norte cada", Paso(gp.PasoN, 5, v => gp.PasoN = v, "m")); }
            Fila(c, "Línea", Segmentado(new[] { "Continua", "Discontinua" }, gp.Discontinua ? 1 : 0, i => gp.Discontinua = i == 1));
            Fila(c, "Marcas en el borde", Interruptor(gp.Marcas, v => gp.Marcas = v));

            var n = Card("Aa", "NÚMEROS");
            Fila(n, "Ubicación", Segmentado(new[] { "Sobre la línea", "Fuera" }, gp.NumerosFuera ? 1 : 0, i => gp.NumerosFuera = i == 1));
            Etiqueta(n, "Números en");
            n.Controls.Add(SelectorLados(gp));
            Fila(n, "Tamaño", Paso(gp.Tamano, 0.1, v => gp.Tamano = v, "mm"));
            var cb = Combo(PlanoPerimetrico.FormatosRotulo, gp.Formato, i => gp.Formato = i, 230);
            Fila(n, "Formato", cb);
            Fila(n, "Negrita", Interruptor(gp.Negrita, v => gp.Negrita = v));

            var k = Card("🎨", "COLOR Y CAPA");
            Fila(k, "Líneas", ColorAci(gp.ColorLineas, v => gp.ColorLineas = v));
            Fila(k, "Números", ColorAci(gp.ColorNumeros, v => gp.ColorNumeros = v));
            Fila(k, "Capa", Caja(gp.Capa, v => gp.Capa = v, 160));
        }

        private Control SelectorLados(GrillaPlano gp)
        {
            var p = new Panel { Size = new Size(260, 120), BackColor = Tarjeta, Margin = new Padding(40, 0, 0, 4) };
            Button B(string t, int x, int y, Func<bool> get, Action<bool> set)
            {
                var b = BotonPlano(t, 58, 26); b.Location = new Point(x, y);
                void Pintar() { b.BackColor = get() ? Activo : Tarjeta; b.FlatAppearance.BorderColor = get() ? Morado : Borde; b.FlatAppearance.BorderSize = 1; }
                b.Click += (s, e) => { set(!get()); Pintar(); };
                Pintar(); return b;
            }
            p.Controls.Add(B("Arriba", 101, 0, () => gp.Arriba, v => gp.Arriba = v));
            p.Controls.Add(B("Izq.", 10, 46, () => gp.Izquierda, v => gp.Izquierda = v));
            p.Controls.Add(B("Der.", 192, 46, () => gp.Derecha, v => gp.Derecha = v));
            p.Controls.Add(B("Abajo", 101, 92, () => gp.Abajo, v => gp.Abajo = v));
            p.Paint += (s, e) =>
            {
                using var pen = new Pen(Morado, 2f);
                e.Graphics.DrawRectangle(pen, 82, 32, 96, 56);
                using var pf = new Pen(Borde); e.Graphics.DrawLine(pf, 130, 32, 130, 88); e.Graphics.DrawLine(pf, 82, 60, 178, 60);
            };
            return p;
        }

        private void VistaViewport()
        {
            var c = new Panel { Width = Ancho, Height = 44, BackColor = Fondo, Margin = new Padding(0, 0, 0, 6) };
            c.Controls.Add(new Label { Text = "VIEWPORT", ForeColor = Tenue, Location = new Point(0, 14), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
            var s = Segmentado(new[] { "Perimétrico", "Ubicación" }, _vpUbicacion ? 1 : 0, i => { _vpUbicacion = i == 1; Construir(); });
            s.Location = new Point(Ancho - s.Width - 4, 6); s.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            c.Controls.Add(s);
            _flujo.Controls.Add(c);
        }

        // ------------------------------ Norte ------------------------------
        private void SeccionNorte()
        {
            int t = Subtabs("Norte", new[] { ("⮝", "Símbolo"), ("⟳", "Rotación") });
            if (t == 0)
            {
                var c = Card("⮝", "NORTE MAGNÉTICO");
                var estilos = new FlowLayoutPanel { AutoSize = true, BackColor = Tarjeta, Margin = new Padding(0, 2, 0, 6) };
                for (int i = 0; i < Nortes.Nombres.Length; i++)
                {
                    int k = i;
                    var pn = new Panel { Size = new Size(96, 112), BackColor = Tarjeta, Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand };
                    pn.Paint += (s2, e2) => DibujarNorte(e2.Graphics, k, C.EstiloNorte == k, pn.ClientRectangle);
                    pn.Click += (s2, e2) => { C.EstiloNorte = k; estilos.Controls.Cast<Control>().ToList().ForEach(x => x.Invalidate()); };
                    estilos.Controls.Add(pn);
                }
                c.Controls.Add(estilos);
                Fila(c, "Color", ColorAci(C.ColorNorte, v => C.ColorNorte = v));
                var pc = Card("🗋", "PERIMÉTRICO", C.Norte, v => C.Norte = v);
                Fila(pc, "Posición", SelectorEsquina(C.PosNortePerimetrico, v => C.PosNortePerimetrico = v));
                Fila(pc, "Tamaño", Paso(C.TamNorte, 1, v => C.TamNorte = v, "mm"));
                var uc = Card("⌖", "UBICACIÓN", C.NorteUbicacion, v => C.NorteUbicacion = v);
                Fila(uc, "Posición", SelectorEsquina(C.PosNorteUbicacion, v => C.PosNorteUbicacion = v));
                Fila(uc, "Tamaño", Paso(C.TamNorteUbicacion, 1, v => C.TamNorteUbicacion = v, "mm"));
                Nota(uc, "El norte gira solo con la vista (giro manual o automático).");
                return;
            }
            VistaViewport();
            var r = Card("⟳", "ÁNGULO DE ROTACIÓN");
            double Get() => _vpUbicacion ? C.GiroUbicacion : C.GiroPerimetrico;
            void Set(double v) { v = Math.Round(((v % 360) + 540) % 360 - 180, 2); if (_vpUbicacion) C.GiroUbicacion = v; else C.GiroPerimetrico = v; }
            var fila = new FlowLayoutPanel { AutoSize = true, BackColor = Tarjeta };
            var brujula = new Panel { Size = new Size(120, 120), BackColor = Tarjeta, Margin = new Padding(0, 0, 18, 0) };
            brujula.Paint += (s, e) => DibujarBrujula(e.Graphics, Get());
            Control paso = null;
            paso = Paso(Get(), 1, v => { Set(v); brujula.Invalidate(); }, "°");
            paso.Margin = new Padding(0, 44, 0, 0);
            fila.Controls.Add(brujula); fila.Controls.Add(paso);
            r.Controls.Add(fila);
            var bots = new FlowLayoutPanel { AutoSize = true, BackColor = Tarjeta, Margin = new Padding(0, 8, 0, 4) };
            foreach (var (txt, val) in new[] { ("↺ 90°", 90.0), ("↺ 45°", 45.0), ("0°", 0.0), ("↻ 45°", -45.0), ("↻ 90°", -90.0) })
            {
                var b = BotonPlano(txt, 66, 30); b.FlatAppearance.BorderColor = Morado; b.FlatAppearance.BorderSize = 1;
                b.Click += (s, e) => { Set(val); Construir(); };
                bots.Controls.Add(b);
            }
            r.Controls.Add(bots);
            Nota(r, "Ángulo antihorario de la vista. El norte y la grilla giran con ella.");
        }

        private static void DibujarBrujula(Graphics g, double giro)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var pc = new Pen(Borde, 2f); g.DrawEllipse(pc, 8, 8, 104, 104);
            var f = new Font("Segoe UI", 8f);
            TextRenderer.DrawText(g, "N", f, new Point(55, 10), Tenue); TextRenderer.DrawText(g, "S", f, new Point(56, 96), Tenue);
            TextRenderer.DrawText(g, "O", f, new Point(12, 53), Tenue); TextRenderer.DrawText(g, "E", f, new Point(100, 53), Tenue);
            double a = (90 + giro) * Math.PI / 180;
            var c = new PointF(60, 60); var p = new PointF(60 + (float)(40 * Math.Cos(a)), 60 - (float)(40 * Math.Sin(a)));
            var q = new PointF(60 - (float)(30 * Math.Cos(a)), 60 + (float)(30 * Math.Sin(a)));
            using var pr = new Pen(Rosa, 4f) { EndCap = LineCap.Triangle }; g.DrawLine(pr, c, p);
            using var pg = new Pen(Color.FromArgb(90, 90, 110), 4f); g.DrawLine(pg, c, q);
            g.FillEllipse(Brushes.White, 55, 55, 10, 10);
        }

        // ------------------------------ Membrete ------------------------------
        private void SeccionMembrete()
        {
            int t = Subtabs("Membrete", new[] { ("🎨", "Estilo"), ("✎", "Datos") });
            if (t == 0)
            {
                var c = Card("▤", "MEMBRETE", C.Membrete, v => C.Membrete = v);
                Fila(c, "Color de la banda", ColorAci(C.ColorPrincipal, v => C.ColorPrincipal = v));
                Fila(c, "Color de la lámina", ColorAci(C.ColorAcento, v => C.ColorAcento = v));
                Nota(c, "Campos vacíos: se usan los datos del proyecto de BR_TOPO (propietario, proyecto, ubicación y profesional).");
                return;
            }
            var d = Card("✎", "DATOS DEL MEMBRETE");
            void Campo(string n, string v, Action<string> s) => Fila(d, n, Caja(v, s, 250));
            Campo("Propietario", C.Propietario, v => C.Propietario = v);
            Campo("Proyecto", C.Proyecto, v => C.Proyecto = v);
            Campo("Plano", C.Plano, v => C.Plano = v);
            Campo("Región", C.Region, v => C.Region = v);
            Campo("Provincia", C.Provincia, v => C.Provincia = v);
            Campo("Distrito", C.Distrito, v => C.Distrito = v);
            Campo("Dirección", C.Direccion, v => C.Direccion = v);
            Campo("Profesional", C.Profesional, v => C.Profesional = v);
            Campo("Ubigeo", C.Ubigeo, v => C.Ubigeo = v);
            Campo("Lámina", C.Lamina, v => C.Lamina = v);
            Campo("Fecha (vacío = mes actual)", C.Fecha, v => C.Fecha = v);
            Nota(d, "En Plano, Dirección y el texto del predio puede usar {LOTE} (texto del lote dentro del polígono), {AREA}, {PERIMETRO} y {LAMINA}. Región, provincia, distrito y ubigeo vacíos se completan con el mapa del Perú.");
        }

        // ------------------------------ Etiquetas ------------------------------
        private void SeccionCarretera()
        {
            var c = Card("🛣", "LÁMINAS DE CARRETERA (LAMINAVIAL)");
            string[] fmts = { "A3", "A2", "A1" };
            int fs = Math.Max(0, Array.IndexOf(fmts, C.VialFormato));
            Fila(c, "Formato", Segmentado(fmts, fs, i => C.VialFormato = fmts[i]));
            Fila(c, "Escala de la planta   1 :", ComboEscala(C.VialEscala, v => C.VialEscala = v));
            Fila(c, "Primera lámina", Caja(C.VialLamina, v => C.VialLamina = v, 140));
            Fila(c, "Plano ({PK0}, {PK1})", Caja(C.VialPlano, v => C.VialPlano = v, 250));
            Fila(c, "Progresiva inicial (m) para polilíneas", Paso(C.VialPkInicial, 10, v => C.VialPkInicial = v, "m", 0));
            Fila(c, "Marca de progresiva cada", Paso(C.VialPasoMarca, 5, v => C.VialPasoMarca = v, "m"));
            Fila(c, "Texto de progresiva cada", Paso(C.VialPasoEtiqueta, 10, v => C.VialPasoEtiqueta = v, "m"));
            Fila(c, "Tamaño del texto", Paso(C.VialTamTexto, 0.1, v => C.VialTamTexto = v, "mm"));
            Fila(c, "Líneas de corte entre láminas", Interruptor(C.VialLineasCorte, v => C.VialLineasCorte = v));
            Fila(c, "Color de progresivas", ColorAci(C.VialColorProgresivas, v => C.VialColorProgresivas = v));
            Nota(c, "Seleccione el eje (polilínea, línea, arco o alineamiento de Civil 3D). Se crea una lámina por tramo, con el viewport girado según la vía, la grilla, el norte, la escala gráfica y el membrete de este plano. La ubicación es el plano clave de toda la vía (o el mapa del Perú si lo eligió en Plano). Los alineamientos usan su propia progresiva inicial.");
            var b = BotonGradiente("🛣  Generar láminas de la vía", 240, 40); b.Margin = new Padding(0, 14, 0, 0);
            b.Click += (s, e) => Lanzar("LAMINAVIAL");
            _flujo.Controls.Add(b);
        }

        private void SeccionEtiquetas()
        {
            foreach (var (tit, cmd, tipo) in new[] { ("CENTROIDE", "BR_PLANO_CENTROIDE", 0), ("LEYENDA", "BR_PLANO_LEYENDA", 1) })
            {
                var c = Card(tipo == 0 ? "✛" : "☰", tit);
                var fila = new FlowLayoutPanel { AutoSize = true, BackColor = Tarjeta };
                var prev = new Panel { Size = new Size(150, 90), BackColor = Color.White, Margin = new Padding(0, 0, 16, 0) };
                prev.Paint += (s, e) => DibujarEtiqueta(e.Graphics, tipo);
                var b = BotonGradiente("⇲  Insertar", 180, 38); b.Margin = new Padding(0, 26, 0, 0);
                b.Click += (s, e) => Lanzar(cmd);
                fila.Controls.Add(prev); fila.Controls.Add(b);
                c.Controls.Add(fila);
            }
            var t = Card("Aa", "TAMAÑO");
            Fila(t, "Texto de las etiquetas", Paso(C.TamEtiqueta, 0.1, v => C.TamEtiqueta = v, "mm"));
            Nota(t, "En un layout se insertan en mm; en el modelo, a la escala del perimétrico.");
        }

        private static void DibujarEtiqueta(Graphics g, int tipo)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var f = new Font("Arial", 6.5f, FontStyle.Bold);
            if (tipo == 0)
            {
                using var pv = new Pen(Color.SeaGreen, 1.5f);
                g.DrawRectangle(pv, 10, 6, 130, 78); g.DrawLine(pv, 10, 20, 140, 20);
                TextRenderer.DrawText(g, "CENTROIDE", f, new Rectangle(10, 7, 130, 12), Color.Black, TextFormatFlags.HorizontalCenter);
                g.FillPolygon(Brushes.RoyalBlue, new[] { new Point(18, 30), new Point(22, 26), new Point(26, 30), new Point(22, 34) });
                TextRenderer.DrawText(g, "COORDENADA NORTE (N)", new Font("Arial", 5.5f, FontStyle.Bold), new Point(30, 25), Color.Black);
                g.DrawRectangle(Pens.Black, 30, 37, 100, 10);
                g.FillPolygon(Brushes.Red, new[] { new Point(18, 58), new Point(22, 54), new Point(26, 58), new Point(22, 62) });
                TextRenderer.DrawText(g, "COORDENADA ESTE (E)", new Font("Arial", 5.5f, FontStyle.Bold), new Point(30, 53), Color.Black);
                g.DrawRectangle(Pens.Black, 30, 65, 100, 10);
            }
            else
            {
                g.DrawRectangle(Pens.Gray, 10, 6, 130, 78); g.DrawLine(Pens.Gray, 10, 20, 140, 20);
                TextRenderer.DrawText(g, "LEYENDA", f, new Rectangle(10, 7, 130, 12), Color.Red, TextFormatFlags.HorizontalCenter);
                string[] t = { "VÉRTICE DEL POLÍGONO", "PERÍMETRO", "PREDIO", "NORTE MAGNÉTICO" };
                for (int i = 0; i < 4; i++)
                {
                    int y = 22 + i * 15;
                    g.DrawLine(Pens.Gray, 10, y + 15, 140, y + 15);
                    TextRenderer.DrawText(g, t[i], new Font("Arial", 5.2f, FontStyle.Bold), new Point(13, y + 3), Color.Black);
                }
                g.DrawLine(Pens.Gray, 112, 20, 112, 84);
                g.FillEllipse(Brushes.Red, 122, 26, 7, 7);
                g.DrawLine(new Pen(Color.Black, 2), 117, 44, 134, 44);
                g.FillRectangle(Brushes.Khaki, 118, 54, 14, 7);
                g.FillPolygon(Brushes.Black, new[] { new Point(125, 67), new Point(129, 79), new Point(125, 76), new Point(121, 79) });
            }
        }

        private static void DibujarNorte(Graphics g, int estilo, bool sel, Rectangle r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var caja = new Rectangle(6, 4, r.Width - 12, 80);
            using (var pth = Tema.Redondeado(caja, 8))
            {
                using var bf = new SolidBrush(Color.FromArgb(24, 24, 32)); g.FillPath(bf, pth);
                using var pb = new Pen(sel ? Morado : Borde, sel ? 2.2f : 1f); g.DrawPath(pb, pth);
            }
            var f = Nortes.Forma(estilo);
            float cx = caja.X + caja.Width / 2f, cy = caja.Y + caja.Height / 2f + 4, k = 58;
            PointF Pt((double X, double Y) q) => new PointF(cx + (float)q.X * k, cy - (float)q.Y * k);
            foreach (var rr in f.Rellenos) if (rr.Count >= 3) g.FillPolygon(Brushes.White, rr.Select(Pt).ToArray());
            using (var pl = new Pen(Color.White, 1.3f)) foreach (var l in f.Lineas) if (l.Count >= 2) g.DrawLines(pl, l.Select(Pt).ToArray());
            var pn = Pt(f.PosN);
            TextRenderer.DrawText(g, "N", new Font("Segoe UI", 7f, FontStyle.Bold), new Point((int)pn.X - 5, (int)pn.Y - 9), Color.White);
            if (sel) g.FillEllipse(new SolidBrush(Morado), caja.Right - 12, caja.Y - 3, 12, 12);
            TextRenderer.DrawText(g, Nortes.Nombres[estilo], new Font("Segoe UI", 8f, sel ? FontStyle.Bold : FontStyle.Regular), new Rectangle(0, 88, r.Width, 22), sel ? Color.White : Tenue, TextFormatFlags.HorizontalCenter);
        }

        /// <summary>Recuadro con las 4 esquinas: 0 sup. izq., 1 sup. der., 2 inf. izq., 3 inf. der.</summary>
        private static Control SelectorEsquina(int valor, Action<int> alCambiar)
        {
            int v = valor;
            var p = new Panel { Size = new Size(96, 56), BackColor = Tarjeta, Cursor = Cursors.Hand };
            Rectangle Marco() => new Rectangle(12, 8, 72, 40);
            PointF Centro(int k) { var m = Marco(); return new PointF(k % 2 == 0 ? m.X : m.Right, k < 2 ? m.Y : m.Bottom); }
            p.Paint += (s, e) =>
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                using var pm = new Pen(Borde, 1.2f); g.DrawRectangle(pm, Marco());
                for (int k = 0; k < 4; k++)
                {
                    var c = Centro(k);
                    if (k == v) { using var br = new LinearGradientBrush(new RectangleF(c.X - 7, c.Y - 7, 14, 14), Morado, Rosa, 45f); g.FillEllipse(br, c.X - 7, c.Y - 7, 14, 14); }
                    else { using var pc = new Pen(Tenue, 1.4f); g.DrawEllipse(pc, c.X - 6, c.Y - 6, 12, 12); }
                }
                TextRenderer.DrawText(g, "N", new Font("Segoe UI", 7.5f, FontStyle.Bold), Marco(), Tenue, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            p.MouseClick += (s, e) =>
            {
                int mejor = 0; double dmin = double.MaxValue;
                for (int k = 0; k < 4; k++) { var c = Centro(k); double d = (c.X - e.X) * (c.X - e.X) + (c.Y - e.Y) * (c.Y - e.Y); if (d < dmin) { dmin = d; mejor = k; } }
                v = mejor; alCambiar(v); p.Invalidate();
            };
            return p;
        }

        // =====================================================================
        //  Controles con estilo
        // =====================================================================
        private int Subtabs(string seccion, (string Icono, string Nombre)[] tabs)
        {
            if (!_subtab.TryGetValue(seccion, out int sel)) sel = 0;
            var barra = new FlowLayoutPanel { AutoSize = true, BackColor = Barra, Padding = new Padding(8, 6, 8, 6), Margin = new Padding((Ancho - tabs.Length * 52) / 2, 0, 0, 10) };
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                var b = new Button
                {
                    Text = tabs[i].Icono, Size = new Size(42, 42), FlatStyle = FlatStyle.Flat, ForeColor = Texto, Margin = new Padding(4, 0, 4, 0),
                    BackColor = k == sel ? Activo : Barra, Font = new Font("Segoe UI Symbol", 12f), Cursor = Cursors.Hand,
                };
                b.FlatAppearance.BorderSize = k == sel ? 2 : 1; b.FlatAppearance.BorderColor = k == sel ? Morado : Borde;
                new ToolTip().SetToolTip(b, tabs[i].Nombre);
                b.Click += (s, e) => { _subtab[seccion] = k; Construir(); };
                barra.Controls.Add(b);
            }
            _flujo.Controls.Add(barra);
            return sel;
        }

        private FlowLayoutPanel Card(string icono, string titulo, bool? activo = null, Action<bool> alCambiar = null)
        {
            var c = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, BackColor = Tarjeta,
                Padding = new Padding(14, 10, 14, 12), Margin = new Padding(0, 0, 0, 12), MinimumSize = new Size(Ancho, 0),
            };
            c.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var p = new Pen(Borde); using var pth = Tema.Redondeado(new Rectangle(0, 0, c.Width - 1, c.Height - 1), 10);
                e.Graphics.DrawPath(p, pth);
            };
            var cab = new Panel { Width = Ancho - 28, Height = 34, BackColor = Tarjeta };
            var ic = new Label { Text = icono, Location = new Point(0, 5), Size = new Size(26, 24), TextAlign = ContentAlignment.MiddleCenter, BackColor = Activo, ForeColor = Rosa, Font = new Font("Segoe UI Symbol", 9.5f) };
            var tl = new Label { Text = titulo, Location = new Point(34, 9), AutoSize = true, ForeColor = Texto, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            cab.Controls.Add(ic); cab.Controls.Add(tl);
            if (activo.HasValue)
            {
                var sw = Interruptor(activo.Value, alCambiar);
                sw.Location = new Point(cab.Width - sw.Width, 6); sw.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                cab.Controls.Add(sw);
            }
            c.Controls.Add(cab);
            _flujo.Controls.Add(c);
            return c;
        }

        private void Fila(Control card, string etiqueta, Control editor)
        {
            if (editor.AutoSize) editor.Size = editor.PreferredSize;
            var p = new Panel { Width = Ancho - 28, Height = Math.Max(36, editor.Height + 8), BackColor = Tarjeta };
            p.Controls.Add(new Label { Text = etiqueta, AutoSize = false, Location = new Point(0, 0), Size = new Size(170, p.Height), TextAlign = ContentAlignment.MiddleLeft, ForeColor = Texto });
            editor.Location = new Point(p.Width - editor.Width, (p.Height - editor.Height) / 2);
            editor.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            p.Controls.Add(editor);
            card.Controls.Add(p);
        }

        private static void Etiqueta(Control card, string t) =>
            card.Controls.Add(new Label { Text = t, ForeColor = Tenue, AutoSize = true, Margin = new Padding(0, 8, 0, 4), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });

        private void Nota(Control card, string t) =>
            card.Controls.Add(new Label { Text = t, ForeColor = Tenue, AutoSize = true, MaximumSize = new Size(Ancho - 30, 0), Margin = new Padding(0, 6, 0, 0), Font = new Font("Segoe UI", 8.5f) });

        private void Separador(Control card) =>
            card.Controls.Add(new Panel { Height = 1, Width = Ancho - 28, BackColor = Borde, Margin = new Padding(0, 6, 0, 6) });

        private static Button BotonPlano(string texto, int w, int h)
        {
            var b = new Button { Text = texto, Size = new Size(w, h), FlatStyle = FlatStyle.Flat, BackColor = Fondo, ForeColor = Texto, Cursor = Cursors.Hand, Margin = new Padding(0, 2, 0, 2) };
            b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = Activo;
            return b;
        }

        private static Button BotonGradiente(string texto, int w, int h)
        {
            var b = new Button { Text = "", Size = new Size(w, h), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Tag = texto };
            b.FlatAppearance.BorderSize = 0;
            b.TextChanged += (s, e) => { if (b.Text != "") { b.Tag = b.Text; b.Text = ""; b.Invalidate(); } };
            b.Paint += (s, e) =>
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(b.Parent?.BackColor ?? Fondo);
                using var pth = Tema.Redondeado(new Rectangle(0, 0, b.Width - 1, b.Height - 1), 10);
                using var br = new LinearGradientBrush(b.ClientRectangle, Morado, Rosa, 0f);
                g.FillPath(br, pth);
                TextRenderer.DrawText(g, (string)b.Tag, new Font("Segoe UI", 9.5f, FontStyle.Bold), b.ClientRectangle, Color.White,
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            return b;
        }

        private static Control Interruptor(bool valor, Action<bool> alCambiar)
        {
            bool v = valor;
            var p = new Panel { Size = new Size(46, 24), Cursor = Cursors.Hand, BackColor = Tarjeta };
            p.Paint += (s, e) =>
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                using var pth = Tema.Redondeado(new Rectangle(1, 1, 43, 21), 10);
                if (v) { using var br = new LinearGradientBrush(new Rectangle(0, 0, 46, 24), Morado, Rosa, 0f); g.FillPath(br, pth); }
                else { using var br = new SolidBrush(Color.FromArgb(60, 60, 76)); g.FillPath(br, pth); }
                g.FillEllipse(Brushes.White, v ? 25 : 4, 4, 16, 16);
            };
            p.Click += (s, e) => { v = !v; alCambiar?.Invoke(v); p.Invalidate(); };
            return p;
        }

        private static Control Segmentado(string[] opciones, int sel, Action<int> alCambiar)
        {
            var p = new FlowLayoutPanel { AutoSize = true, BackColor = Fondo, Padding = new Padding(3), Margin = new Padding(0) };
            var bots = new List<Button>();
            void Pintar(int k) { for (int i = 0; i < bots.Count; i++) { bots[i].BackColor = i == k ? Activo : Fondo; bots[i].ForeColor = i == k ? Color.White : Tenue; bots[i].FlatAppearance.BorderSize = i == k ? 1 : 0; } }
            for (int i = 0; i < opciones.Length; i++)
            {
                int k = i;
                var b = new Button { Text = opciones[i], AutoSize = true, MinimumSize = new Size(54, 28), FlatStyle = FlatStyle.Flat, Margin = new Padding(1), Cursor = Cursors.Hand, Font = new Font("Segoe UI", 8.75f, FontStyle.Bold) };
                b.FlatAppearance.BorderColor = Rosa;
                b.Click += (s, e) => { Pintar(k); alCambiar(k); };
                bots.Add(b); p.Controls.Add(b);
            }
            Pintar(sel);
            p.Paint += (s, e) => { using var pen = new Pen(Morado); e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1); };
            return p;
        }

        private static Control Paso(double valor, double paso, Action<double> alCambiar, string unidad, double? minimo = null)
        {
            double v = valor;
            var p = new FlowLayoutPanel { AutoSize = true, BackColor = Tarjeta, Margin = new Padding(0) };
            var menos = BotonPlano("–", 30, 28); var mas = BotonPlano("+", 30, 28);
            menos.BackColor = mas.BackColor = Barra;
            var t = new TextBox { Text = v.ToString("0.##", Inv), Width = 64, TextAlign = HorizontalAlignment.Center, BackColor = Barra, ForeColor = Texto, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(2, 3, 2, 0) };
            void Fijar(double n) { v = Math.Round(n, 3); t.Text = v.ToString("0.##", Inv); alCambiar(v); }
            menos.Click += (s, e) => Fijar(unidad == "°" ? v - paso : Math.Max(minimo ?? paso, v - paso));
            mas.Click += (s, e) => Fijar(v + paso);
            t.Leave += (s, e) => { if (double.TryParse(t.Text.Replace(',', '.'), NumberStyles.Float, Inv, out var n)) Fijar(n); else t.Text = v.ToString("0.##", Inv); };
            t.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; menos.Focus(); } };
            p.Controls.Add(menos); p.Controls.Add(t); p.Controls.Add(mas);
            p.Controls.Add(new Label { Text = unidad, ForeColor = Tenue, AutoSize = true, Margin = new Padding(4, 7, 0, 0) });
            return p;
        }

        private static TextBox Caja(string valor, Action<string> alCambiar, int ancho)
        {
            var t = new TextBox { Text = valor ?? "", Width = ancho, BackColor = Barra, ForeColor = Texto, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 2, 0, 4) };
            t.TextChanged += (s, e) => alCambiar(t.Text);
            return t;
        }

        private static ComboBox Combo(string[] items, int sel, Action<int> alCambiar, int ancho)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = ancho, BackColor = Barra, ForeColor = Texto, FlatStyle = FlatStyle.Flat };
            c.Items.AddRange(items);
            c.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, sel));
            c.SelectedIndexChanged += (s, e) => alCambiar(c.SelectedIndex);
            return c;
        }

        private static ComboBox ComboEscala(int valor, Action<int> alCambiar)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Width = 110, BackColor = Barra, ForeColor = Texto, FlatStyle = FlatStyle.Flat };
            c.Items.AddRange(PlanoPerimetrico.Escalas.Select(e => (object)e.ToString(Inv)).ToArray());
            c.Text = valor.ToString(Inv);
            void Leer() { if (int.TryParse(c.Text.Trim(), NumberStyles.Integer, Inv, out int n) && n > 0) alCambiar(n); }
            c.SelectedIndexChanged += (s, e) => Leer();
            c.TextChanged += (s, e) => Leer();
            return c;
        }

        private static Control ColorAci(short valor, Action<short> alCambiar)
        {
            short v = valor;
            var b = new Button { Size = new Size(30, 26), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(0) };
            b.FlatAppearance.BorderColor = Borde;
            void Pintar()
            {
                try { b.BackColor = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, v).ColorValue; }
                catch { b.BackColor = Color.Gray; }
            }
            b.Click += (s, e) =>
            {
                var dlg = new Autodesk.AutoCAD.Windows.ColorDialog { IncludeByBlockByLayer = false };
                dlg.Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, v == 0 ? (short)7 : v);
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var col = dlg.Color;
                v = col.IsByAci ? col.ColorIndex : (short)Autodesk.AutoCAD.Colors.EntityColor.LookUpAci(col.ColorValue.R, col.ColorValue.G, col.ColorValue.B);
                alCambiar(v); Pintar();
            };
            Pintar();
            new ToolTip().SetToolTip(b, "Color ACI " + v);
            return b;
        }
    }
}

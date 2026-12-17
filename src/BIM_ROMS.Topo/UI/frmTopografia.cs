// =====================================================================================
//  Ventana "BIM_ROMS Topografía" (comando BR_TOPO): barra lateral con 4 módulos.
//  1-3: tarjetas de los comandos del módulo + sus opciones (grilla de propiedades).
//  4  : estilos, colores y capas (todas las opciones + color de cada capa BR-*).
//  Los botones guardan las opciones y lanzan el comando en el dibujo activo.
// =====================================================================================
using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LayerTable = Autodesk.AutoCAD.DatabaseServices.LayerTable;
using LayerTableRecord = Autodesk.AutoCAD.DatabaseServices.LayerTableRecord;
using OpenMode = Autodesk.AutoCAD.DatabaseServices.OpenMode;
using VialPeru.Plugin.Core;
using VialPeru.Plugin.Topo;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.UI
{
    public sealed class frmTopografia : Form
    {
        private readonly TabControl _tabs = new TabControl { Dock = DockStyle.Fill };
        private readonly PropertyGrid[] _grillas = new PropertyGrid[8];
        private readonly DataGridView _capas = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false };

        public frmTopografia()
        {
            Text = $"{CatalogoTopo.Nombre}  ·  {Licencia.Empresa} · {Licencia.Autor}";
            Size = new Size(1180, 780);
            MinimumSize = new Size(960, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Font = Tema.Fuente;
            BackColor = Tema.Fondo;
            ForeColor = Tema.Texto;

            foreach (var g in CatalogoTopo.Grupos) _tabs.TabPages.Add(PaginaGrupo(g));
            _tabs.TabPages.Add(PaginaEstilos());

            var pie = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 8, 10, 8), BackColor = Tema.Barra };
            var guardar = new Button { Text = "💾  Guardar opciones", AutoSize = true };
            var restablecer = new Button { Text = "↺  Valores por defecto", AutoSize = true };
            var cerrar = new Button { Text = "Cerrar", AutoSize = true };
            Tema.EstilizarBoton(guardar, Tema.Exito);
            Tema.EstilizarBoton(restablecer, Color.FromArgb(71, 85, 105));
            Tema.EstilizarBoton(cerrar, Color.FromArgb(71, 85, 105));
            guardar.Click += (s, e) => { GuardarCapas(); ConfigTopo.Guardar(); Log.Info("Opciones de topografía guardadas."); };
            restablecer.Click += (s, e) =>
            {
                if (MessageBox.Show(this, "¿Volver a los valores por defecto?", CatalogoTopo.Nombre, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                ConfigTopo.Restablecer();
                Refrescar();
            };
            cerrar.Click += (s, e) => Close();
            pie.Controls.AddRange(new Control[] { cerrar, guardar, restablecer });

            Controls.Add(_tabs);
            Controls.Add(Tema.CrearBarraLateral(_tabs, Tema.ModulosTopo, "BIM_ROMS Topografía  ·  AutoCAD / Civil 3D"));
            Controls.Add(Tema.CrearEncabezado($"{CatalogoTopo.Nombre}", "Poligonales · cartografía ISO · GNSS · Google Earth · memorias Word  —  " + Licencia.Autor,
                                              "AutoCAD · Civil 3D", "🧭", Tema.ModulosTopo));
            Controls.Add(pie);
            _tabs.BringToFront();
            FormClosing += (s, e) => { GuardarCapas(); ConfigTopo.Guardar(); };
            Refrescar();
        }

        public void IrAPagina(int i) { if (i >= 0 && i < _tabs.TabPages.Count) _tabs.SelectedIndex = i; }

        private void Refrescar()
        {
            foreach (var g in _grillas) if (g != null) g.SelectedObject = ConfigTopo.Actual;
            _capas.Rows.Clear();
            var cfg = ConfigTopo.Actual;
            foreach (var kv in AcadTopo.Capas) _capas.Rows.Add(kv.Key, cfg.ColorCapa(kv.Key, kv.Value), kv.Value);
        }

        private PropertyGrid Grilla(int grupo)
        {
            var pg = new PropertyGrid
            {
                Dock = DockStyle.Fill, PropertySort = PropertySort.Categorized, ToolbarVisible = false, HelpVisible = true,
                BrowsableAttributes = new AttributeCollection(new GrupoAttribute(grupo), BrowsableAttribute.Yes),
                LineColor = Tema.Borde, CategoryForeColor = Tema.Texto, ViewBackColor = Color.White,
            };
            _grillas[grupo - 1] = pg;
            return pg;
        }

        private static Control Titulo(EstiloModulo m)
        {
            var cab = new Tema.DoubleBufferedPanel { Dock = DockStyle.Top, Height = 64, BackColor = Tema.Fondo };
            cab.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(m.Acento)) g.FillEllipse(b, 0, 6, 46, 46);
                TextRenderer.DrawText(g, m.Icono, Tema.FuenteIcono, new Rectangle(0, 6, 46, 46), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                using var f1 = new Font("Segoe UI", 16f, FontStyle.Bold);
                TextRenderer.DrawText(g, m.Titulo, f1, new Point(58, 4), Tema.Texto);
                TextRenderer.DrawText(g, m.Subtitulo, Tema.Fuente, new Point(60, 34), Tema.TextoSuave);
            };
            return cab;
        }

        private TabPage PaginaGrupo(GrupoTopo g)
        {
            var m = Tema.ModulosTopo[g.Indice - 1];
            var tp = new TabPage($"{g.Indice} · {g.Titulo}") { Padding = new Padding(22, 16, 22, 16), BackColor = Tema.Fondo };
            var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 560, BackColor = Tema.Fondo, FixedPanel = FixedPanel.Panel2 };
            var lista = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Tema.Fondo };
            lista.Controls.Add(Tema.Seccion($"{g.Indice}. {g.Titulo}", m.Acento));
            foreach (var c in g.Comandos) lista.Controls.Add(Tarjeta(c, m.Acento));
            split.Panel1.Controls.Add(lista);
            var opc = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0), BackColor = Tema.Fondo };
            if (g.Indice <= 3) opc.Controls.Add(Grilla(g.Indice));
            else opc.Controls.Add(new Label
            {
                Dock = DockStyle.Fill, ForeColor = Tema.TextoSuave, Font = Tema.Fuente,
                Text = "Las opciones de esta suite (estilos, precisión, escala, datos del proyecto, temas de Excel, membretes, " +
                       "memorias e informes) están en su propia ventana con vista previa: botón «Poligonal ROMS» (BR_POLIGONA).\n\n" +
                       "La primera vez se prepara sola: carga el módulo VBA de AutoCAD e instala la suite desde el instalador. " +
                       "Requiere el módulo VBA (AutoCAD VBA Enabler) de su versión.",
            });
            opc.Controls.Add(new Label { Text = "OPCIONES DEL MÓDULO", Dock = DockStyle.Top, Height = 30, ForeColor = m.Acento, Font = Tema.FuenteSeccion });
            split.Panel2.Controls.Add(opc);
            tp.Controls.Add(split);
            tp.Controls.Add(Titulo(m));
            tp.Layout += (s, e) => { try { split.SplitterDistance = Math.Max(300, (int)(split.Width * 0.55)); } catch { } };
            return tp;
        }

        private Control Tarjeta(ComandoTopo c, Color acento)
        {
            var p = new Panel { Width = 540, Height = 92, BackColor = Tema.Tarjeta, Margin = new Padding(0, 6, 0, 6), Padding = new Padding(14, 10, 12, 8) };
            p.Paint += (s, e) =>
            {
                using var pen = new Pen(Tema.Borde);
                e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                using var b = new SolidBrush(acento);
                e.Graphics.FillRectangle(b, 0, 0, 5, p.Height);
            };
            var btn = new Button { Text = "▶  " + c.TextoMenu, AutoSize = true, Location = new Point(14, 8) };
            Tema.EstilizarBoton(btn, acento);
            btn.Click += (s, e) => Lanzar(c.Comando);
            var lbl = new Label { Text = c.Ayuda, Location = new Point(16, 48), Size = new Size(510, 40), ForeColor = Tema.TextoSuave };
            p.Controls.Add(btn);
            p.Controls.Add(lbl);
            return p;
        }

        private TabPage PaginaEstilos()
        {
            var m = Tema.ModulosTopo[Tema.ModulosTopo.Length - 1];
            var tp = new TabPage("Estilos y capas") { Padding = new Padding(22, 16, 22, 16), BackColor = Tema.Fondo };
            var split = new SplitContainer { Dock = DockStyle.Fill, BackColor = Tema.Fondo };
            split.Panel1.Controls.Add(Grilla(4));
            split.Panel1.Controls.Add(new Label { Text = "COLORES, TEXTOS Y ACHURADOS", Dock = DockStyle.Top, Height = 30, ForeColor = m.Acento, Font = Tema.FuenteSeccion });

            _capas.Columns.Add(new DataGridViewTextBoxColumn { Name = "Capa", HeaderText = "Capa", ReadOnly = true, Width = 210 });
            _capas.Columns.Add(new DataGridViewTextBoxColumn { Name = "Color", HeaderText = "Color ACI", Width = 90 });
            _capas.Columns.Add(new DataGridViewTextBoxColumn { Name = "Defecto", HeaderText = "Por defecto", ReadOnly = true, Width = 90 });
            Tema.EstilizarGrilla(_capas, m.Acento);
            _capas.CellFormatting += (s, e) =>
            {
                if (e.ColumnIndex != 1 || e.Value == null) return;
                if (short.TryParse(Convert.ToString(e.Value), out short aci) && aci > 0 && aci < 256)
                {
                    var col = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, aci).ColorValue;
                    e.CellStyle.BackColor = col;
                    e.CellStyle.ForeColor = col.GetBrightness() > 0.55 ? Color.Black : Color.White;
                }
            };
            _capas.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex != 1) return;
                short.TryParse(Convert.ToString(_capas.Rows[e.RowIndex].Cells[1].Value), out short aci);
                var dlg = new Autodesk.AutoCAD.Windows.ColorDialog
                { Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, aci == 0 ? (short)7 : aci), IncludeByBlockByLayer = false };
                if (dlg.ShowDialog() == DialogResult.OK && dlg.Color.IsByAci) _capas.Rows[e.RowIndex].Cells[1].Value = dlg.Color.ColorIndex;
            };
            var aplicar = new Button { Text = "🎨  Aplicar colores a las capas del dibujo", AutoSize = true, Dock = DockStyle.Bottom };
            Tema.EstilizarBoton(aplicar, m.Acento);
            aplicar.Click += (s, e) => AplicarCapas();
            split.Panel2.Padding = new Padding(10, 0, 0, 0);
            split.Panel2.Controls.Add(_capas);
            split.Panel2.Controls.Add(new Label { Text = "CAPAS BR-* (doble clic en el color para elegir)", Dock = DockStyle.Top, Height = 30, ForeColor = m.Acento, Font = Tema.FuenteSeccion });
            split.Panel2.Controls.Add(aplicar);
            tp.Controls.Add(split);
            tp.Controls.Add(Titulo(m));
            tp.Layout += (s, e) => { try { split.SplitterDistance = Math.Max(300, split.Width / 2); } catch { } };
            return tp;
        }

        private void GuardarCapas()
        {
            var cfg = ConfigTopo.Actual;
            cfg.ColoresCapas.Clear();
            foreach (DataGridViewRow r in _capas.Rows)
            {
                string capa = Convert.ToString(r.Cells[0].Value);
                if (short.TryParse(Convert.ToString(r.Cells[1].Value), out short c) && c > 0 && c < 256 && AcadTopo.Capas.TryGetValue(capa, out short d) && c != d)
                    cfg.ColoresCapas.Add(new CapaColor { Capa = capa, Color = c });
            }
        }

        private void AplicarCapas()
        {
            GuardarCapas();
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            int n = 0;
            using (doc.LockDocument())
            using (var tr = doc.TransactionManager.StartTransaction())
            {
                var lt = (LayerTable)tr.GetObject(doc.Database.LayerTableId, OpenMode.ForRead);
                foreach (var kv in AcadTopo.Capas)
                {
                    if (!lt.Has(kv.Key)) continue;
                    var ltr = (LayerTableRecord)tr.GetObject(lt[kv.Key], OpenMode.ForWrite);
                    ltr.Color = AcadTopo.Aci(ConfigTopo.Actual.ColorCapa(kv.Key, kv.Value));
                    n++;
                }
                tr.Commit();
            }
            doc.Editor.Regen();
            Log.Info($"Colores aplicados a {n} capas del dibujo.");
        }

        private void Lanzar(string comando)
        {
            GuardarCapas();
            ConfigTopo.Guardar();
            try { Autodesk.AutoCAD.Internal.Utils.SetFocusToDwgView(); } catch { }
            CintaTopo.Enviar(comando);
        }
    }
}

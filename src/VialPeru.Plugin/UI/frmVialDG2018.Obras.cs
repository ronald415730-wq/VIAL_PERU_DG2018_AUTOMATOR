// =====================================================================================
//  frmVialDG2018 · Parte 2: pestaña 4 (.pkt mejorado) y pestañas 11-14 de OBRAS
//   11 Canales y revestimientos · 12 Gaviones y colchón Reno · 13 Diques ribereños · 14 Muros
//  Cada pestaña: modelos de inicio, grilla de parámetros (cada cambio redibuja la vista previa),
//  cálculo + verificaciones + metrados, y botones para dibujar en Civil 3D, leer una obra
//  ya dibujada, actualizarla en su sitio y crear el subensamblaje desde sus contornos.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using VialPeru.Normativa.Obras;
using VialPeru.Plugin.Core;
using VialPeru.Plugin.Modules;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using ObjectId = Autodesk.AutoCAD.DatabaseServices.ObjectId;

namespace VialPeru.Plugin.UI
{
    public sealed partial class frmVialDG2018
    {
        // =====================================================================
        //  Pestaña 4 · Subensamblajes .pkt (mejorado)
        // =====================================================================
        private sealed class ItemPkt
        {
            public readonly string Ruta;
            public ItemPkt(string r) { Ruta = r; }
            public override string ToString() => Path.GetFileNameWithoutExtension(Ruta) + "    ·  " + Path.GetFileName(Path.GetDirectoryName(Ruta));
        }

        private readonly List<string> _pktTodos = new List<string>();
        private readonly CheckBox chkPktSub = Check("Incluir subcarpetas", true);
        private readonly TextBox txtBuscarPkt = new TextBox { Width = 260 };
        private readonly Button btnPktArchivos = Boton("➕ Agregar archivos .pkt…");
        private readonly Button btnPktRecargar = Boton("⟳ Releer carpeta");
        private readonly Button btnPktInfo = Boton("ℹ Ver parámetros del .pkt");
        private readonly Button btnPktSubir = Boton("▲ Subir"), btnPktBajar = Boton("▼ Bajar");
        private readonly Button btnPktVaciar = Boton("Vaciar derecha e izquierda");
        private readonly Button btnPktImportar = Boton("Importar seleccionados al dibujo (sin ensamblaje)");
        private readonly Button btnPktAgregarExistente = Boton("Agregar a un ensamblaje existente");
        private readonly ComboBox cboEnsamblajeDestino = Combo(true);
        private readonly ComboBox cboTipoEnsamblaje = Combo(true);
        private readonly Button btnPktGuardar = Boton("💾 Guardar configuración…"), btnPktCargar = Boton("📂 Cargar configuración…");
        private readonly TextBox txtInfoPkt = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Width = 920, Height = 130, Font = new Font("Consolas", 8.5f) };
        private static string ArchivoPktUltimo => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BIM_ROMS", "pkt_ultimo.cfg");

        private void ConstruirSeccionPkt(Grilla4 g)
        {
            g.Seccion("Subensamblajes .pkt (Subassembly Composer)");
            g.Par("Carpeta de .pkt", Juntar(txtCarpetaPKT, btnExaminarPKT, chkPktSub, btnPktRecargar));
            g.Par("Buscar por nombre", Juntar(txtBuscarPkt, btnPktArchivos));
            lstPKT.Height = 180; lstPKT.Width = 300; lstPKT.AllowDrop = true; lstPKT.HorizontalScrollbar = true;
            lstPktDerecha.Height = 180; lstPktIzquierda.Height = 180; lstPktDerecha.Width = 220; lstPktIzquierda.Width = 220;
            var botonesPkt = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true };
            botonesPkt.Controls.AddRange(new Control[] { btnPktDer, btnPktIzq, btnPktQuitar, btnPktEspejo, Juntar(btnPktSubir, btnPktBajar), btnPktVaciar });
            var pk = new FlowLayoutPanel { AutoSize = true };
            pk.Controls.AddRange(new Control[] { Titulado("Disponibles (arrastre aquí .pkt o carpetas)", lstPKT), botonesPkt, Titulado("Derecha (eje → afuera)", lstPktDerecha), Titulado("Izquierda (eje → afuera)", lstPktIzquierda) });
            g.Ancho(pk);
            g.Ancho(Nota("Doble clic en un .pkt: ver sus parámetros. Doble clic en Derecha/Izquierda: quitar. El orden de las listas es el orden de enganche (del eje hacia afuera)."));
            g.Botones(btnPktInfo, btnPktImportar, btnPktGuardar, btnPktCargar);
            g.Ancho(txtInfoPkt);
            cboTipoEnsamblaje.Items.AddRange(new object[] { "Calzada con bombeo sin dividir", "Calzada con bombeo dividida", "Calzada sin bombeo", "Otro" });
            cboTipoEnsamblaje.SelectedIndex = 0;
            g.Par("Nombre del ensamblaje", txtNombreEnsamblaje);
            g.Par("Tipo de ensamblaje", cboTipoEnsamblaje);
            g.Botones(btnArmarEnsamblaje);
            g.Par("Ensamblaje existente", cboEnsamblajeDestino);
            g.Botones(btnPktAgregarExistente);
        }

        private Autodesk.Civil.DatabaseServices.AssemblyType TipoEnsamblaje() => cboTipoEnsamblaje.SelectedIndex switch
        {
            1 => Autodesk.Civil.DatabaseServices.AssemblyType.DividedCrownedRoad,
            2 => Autodesk.Civil.DatabaseServices.AssemblyType.UndividedPlanarRoad,
            3 => Autodesk.Civil.DatabaseServices.AssemblyType.Other,
            _ => Autodesk.Civil.DatabaseServices.AssemblyType.UndividedCrownedRoad,
        };

        private void CargarCarpetaPkt(string carpeta, bool agregar = false)
        {
            if (!agregar) _pktTodos.Clear();
            foreach (var f in modCorredorPKT.ListarPKT(carpeta, chkPktSub.Checked))
                if (!_pktTodos.Contains(f, StringComparer.OrdinalIgnoreCase)) _pktTodos.Add(f);
            FiltrarPkt();
            Log.Info($"{_pktTodos.Count} archivos .pkt disponibles ({carpeta}{(chkPktSub.Checked ? ", con subcarpetas" : "")}).");
        }

        private void FiltrarPkt()
        {
            string q = txtBuscarPkt.Text.Trim();
            lstPKT.BeginUpdate();
            lstPKT.Items.Clear();
            foreach (var f in _pktTodos.Where(f => q == "" || Path.GetFileName(f).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                                       .OrderBy(f => Path.GetFileName(f), StringComparer.CurrentCultureIgnoreCase))
                lstPKT.Items.Add(new ItemPkt(f));
            lstPKT.EndUpdate();
        }

        private static List<string> RutasPkt(ListBox l) => l.Items.OfType<ItemPkt>().Select(i => i.Ruta).ToList();

        private void MoverPkt(int delta)
        {
            foreach (var l in new[] { lstPktDerecha, lstPktIzquierda })
            {
                int i = l.SelectedIndex, j = i + delta;
                if (i < 0 || j < 0 || j >= l.Items.Count) continue;
                var it = l.Items[i]; l.Items.RemoveAt(i); l.Items.Insert(j, it); l.SelectedIndex = j;
            }
        }

        private void MostrarInfoPkt(ItemPkt it)
        {
            if (it == null) { txtInfoPkt.Text = "Seleccione un .pkt."; return; }
            txtInfoPkt.Text = PktInfo.Leer(it.Ruta).Resumen().Replace("\n", "\r\n");
        }

        private void GuardarPktUltimo(string archivo = null)
        {
            try
            {
                archivo ??= ArchivoPktUltimo;
                Directory.CreateDirectory(Path.GetDirectoryName(archivo));
                var l = new List<string> { "CARPETA|" + txtCarpetaPKT.Text, "SUB|" + chkPktSub.Checked, "NOMBRE|" + txtNombreEnsamblaje.Text, "TIPO|" + cboTipoEnsamblaje.SelectedIndex };
                l.AddRange(_pktTodos.Select(r => "PKT|" + r));
                l.AddRange(RutasPkt(lstPktDerecha).Select(r => "DER|" + r));
                l.AddRange(RutasPkt(lstPktIzquierda).Select(r => "IZQ|" + r));
                File.WriteAllLines(archivo, l);
            }
            catch (Exception ex) { Log.Info("No se pudo guardar la configuración .pkt: " + ex.Message); }
        }

        private void CargarPktConfig(string archivo)
        {
            if (!File.Exists(archivo)) return;
            _pktTodos.Clear(); lstPktDerecha.Items.Clear(); lstPktIzquierda.Items.Clear();
            int faltan = 0;
            foreach (var linea in File.ReadAllLines(archivo))
            {
                int i = linea.IndexOf('|'); if (i < 0) continue;
                string k = linea.Substring(0, i), v = linea.Substring(i + 1);
                switch (k)
                {
                    case "CARPETA": txtCarpetaPKT.Text = v; break;
                    case "SUB": chkPktSub.Checked = v == "True"; break;
                    case "NOMBRE": txtNombreEnsamblaje.Text = v; break;
                    case "TIPO": if (int.TryParse(v, out int t) && t >= 0 && t < cboTipoEnsamblaje.Items.Count) cboTipoEnsamblaje.SelectedIndex = t; break;
                    case "PKT": if (File.Exists(v)) _pktTodos.Add(v); else faltan++; break;
                    case "DER": if (File.Exists(v)) lstPktDerecha.Items.Add(new ItemPkt(v)); else faltan++; break;
                    case "IZQ": if (File.Exists(v)) lstPktIzquierda.Items.Add(new ItemPkt(v)); else faltan++; break;
                }
            }
            FiltrarPkt();
            if (faltan > 0) Log.Info($"{faltan} archivo(s) .pkt de la configuración ya no existen y se omitieron.");
        }

        private void ConectarEventosPkt()
        {
            try { CargarPktConfig(ArchivoPktUltimo); } catch { }
            FormClosing += (s, e) => GuardarPktUltimo();

            btnExaminarPKT.Click += (s, e) =>
            {
                using var f = new FolderBrowserDialog { Description = "Carpeta con subensamblajes .pkt", SelectedPath = Directory.Exists(txtCarpetaPKT.Text) ? txtCarpetaPKT.Text : "" };
                if (f.ShowDialog(this) != DialogResult.OK) return;
                txtCarpetaPKT.Text = f.SelectedPath;
                CargarCarpetaPkt(f.SelectedPath);
            };
            btnPktRecargar.Click += (s, e) => CargarCarpetaPkt(txtCarpetaPKT.Text);
            txtBuscarPkt.TextChanged += (s, e) => FiltrarPkt();
            btnPktArchivos.Click += (s, e) =>
            {
                using var f = new OpenFileDialog { Filter = "Subensamblajes (*.pkt)|*.pkt", Multiselect = true, Title = "Agregar subensamblajes .pkt" };
                if (f.ShowDialog(this) != DialogResult.OK) return;
                foreach (var r in f.FileNames) if (!_pktTodos.Contains(r, StringComparer.OrdinalIgnoreCase)) _pktTodos.Add(r);
                FiltrarPkt();
                Log.Info($"{f.FileNames.Length} archivo(s) .pkt agregados.");
            };
            lstPKT.DragEnter += (s, e) => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            lstPKT.DragDrop += (s, e) =>
            {
                int n = 0;
                foreach (var r in (string[])e.Data.GetData(DataFormats.FileDrop))
                {
                    if (Directory.Exists(r)) { foreach (var f in modCorredorPKT.ListarPKT(r, chkPktSub.Checked)) if (!_pktTodos.Contains(f, StringComparer.OrdinalIgnoreCase)) { _pktTodos.Add(f); n++; } }
                    else if (r.EndsWith(".pkt", StringComparison.OrdinalIgnoreCase) && !_pktTodos.Contains(r, StringComparer.OrdinalIgnoreCase)) { _pktTodos.Add(r); n++; }
                }
                FiltrarPkt();
                Log.Info($"{n} archivo(s) .pkt agregados por arrastre.");
            };
            lstPKT.DoubleClick += (s, e) => MostrarInfoPkt(lstPKT.SelectedItem as ItemPkt);
            btnPktInfo.Click += (s, e) => MostrarInfoPkt((lstPKT.SelectedItem ?? lstPktDerecha.SelectedItem ?? lstPktIzquierda.SelectedItem) as ItemPkt);
            btnPktDer.Click += (s, e) => { foreach (var i in lstPKT.SelectedItems.OfType<ItemPkt>()) lstPktDerecha.Items.Add(new ItemPkt(i.Ruta)); };
            btnPktIzq.Click += (s, e) => { foreach (var i in lstPKT.SelectedItems.OfType<ItemPkt>()) lstPktIzquierda.Items.Add(new ItemPkt(i.Ruta)); };
            btnPktQuitar.Click += (s, e) =>
            {
                if (lstPktDerecha.SelectedIndex >= 0) lstPktDerecha.Items.RemoveAt(lstPktDerecha.SelectedIndex);
                if (lstPktIzquierda.SelectedIndex >= 0) lstPktIzquierda.Items.RemoveAt(lstPktIzquierda.SelectedIndex);
            };
            lstPktDerecha.DoubleClick += (s, e) => { if (lstPktDerecha.SelectedIndex >= 0) lstPktDerecha.Items.RemoveAt(lstPktDerecha.SelectedIndex); };
            lstPktIzquierda.DoubleClick += (s, e) => { if (lstPktIzquierda.SelectedIndex >= 0) lstPktIzquierda.Items.RemoveAt(lstPktIzquierda.SelectedIndex); };
            btnPktEspejo.Click += (s, e) => { lstPktIzquierda.Items.Clear(); foreach (var i in lstPktDerecha.Items.OfType<ItemPkt>()) lstPktIzquierda.Items.Add(new ItemPkt(i.Ruta)); };
            btnPktSubir.Click += (s, e) => MoverPkt(-1);
            btnPktBajar.Click += (s, e) => MoverPkt(+1);
            btnPktVaciar.Click += (s, e) => { lstPktDerecha.Items.Clear(); lstPktIzquierda.Items.Clear(); };
            btnPktGuardar.Click += (s, e) =>
            {
                using var f = new SaveFileDialog { Filter = "Configuración de ensamblaje (*.brpkt)|*.brpkt", FileName = txtNombreEnsamblaje.Text + ".brpkt" };
                if (f.ShowDialog(this) == DialogResult.OK) { GuardarPktUltimo(f.FileName); Log.Info("Configuración guardada: " + f.FileName); }
            };
            btnPktCargar.Click += (s, e) =>
            {
                using var f = new OpenFileDialog { Filter = "Configuración de ensamblaje (*.brpkt)|*.brpkt" };
                if (f.ShowDialog(this) == DialogResult.OK) { CargarPktConfig(f.FileName); Log.Info("Configuración cargada: " + f.FileName); }
            };
            btnArmarEnsamblaje.Click += (s, e) => Ejecutar("Armar ensamblaje", () =>
            {
                if (lstPktDerecha.Items.Count + lstPktIzquierda.Items.Count == 0) throw new InvalidOperationException("Agregue al menos un .pkt a la derecha o izquierda.");
                var malos = RutasPkt(lstPktDerecha).Concat(RutasPkt(lstPktIzquierda)).Where(r => !File.Exists(r) || !PktInfo.PareceZip(r)).ToList();
                if (malos.Count > 0) throw new InvalidOperationException("Archivos .pkt inexistentes o dañados: " + string.Join(", ", malos.Select(Path.GetFileName)));
                var r = CivilContext.Ed.GetPoint(new Autodesk.AutoCAD.EditorInput.PromptPointOptions("\nUbicación del ensamblaje: "));
                if (r.Status != Autodesk.AutoCAD.EditorInput.PromptStatus.OK) return;
                modCorredorPKT.ArmarEnsamblaje(txtNombreEnsamblaje.Text, RutasPkt(lstPktDerecha), RutasPkt(lstPktIzquierda), r.Value, _estilos, TipoEnsamblaje());
                GuardarPktUltimo();
            });
            btnPktImportar.Click += (s, e) => Ejecutar("Importar .pkt", () =>
            {
                var sel = lstPKT.SelectedItems.OfType<ItemPkt>().Select(i => i.Ruta).ToList();
                if (sel.Count == 0) throw new InvalidOperationException("Seleccione uno o más .pkt en «Disponibles».");
                var r = CivilContext.Ed.GetPoint(new Autodesk.AutoCAD.EditorInput.PromptPointOptions("\nPunto donde colocar los subensamblajes (en fila): "));
                if (r.Status != Autodesk.AutoCAD.EditorInput.PromptStatus.OK) return;
                Log.Info($"{modCorredorPKT.ImportarAlDibujo(sel, r.Value)} subensamblaje(s) importados al dibujo.");
            });
            btnPktAgregarExistente.Click += (s, e) => Ejecutar("Agregar a ensamblaje existente", () =>
            {
                if (lstPktDerecha.Items.Count + lstPktIzquierda.Items.Count == 0) throw new InvalidOperationException("Agregue .pkt a Derecha y/o Izquierda.");
                modCorredorPKT.AgregarAEnsamblaje(Id(cboEnsamblajeDestino, "un ensamblaje existente"), RutasPkt(lstPktDerecha), RutasPkt(lstPktIzquierda));
            });
        }

        // =====================================================================
        //  Pestañas 11-14 · Obras
        // =====================================================================
        private readonly List<EditorObra> _editoresObra = new List<EditorObra>();

        private sealed class EditorObra
        {
            public ParametrosObra P;
            public readonly PropertyGrid Grid = new PropertyGrid { Dock = DockStyle.Left, Width = 440, ToolbarVisible = true, HelpVisible = true, PropertySort = PropertySort.Categorized };
            public readonly VistaPreviaObra Vista = new VistaPreviaObra { Dock = DockStyle.Fill };
            public readonly TextBox Informe = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Width = 940, Height = 240, Font = new Font("Consolas", 8.5f) };
            public readonly ComboBox Terreno = Combo(true);
            public readonly CheckBox Cuadro = Check("Incluir cuadro de metrados y verificaciones", true);
            public readonly Label LblObra = new Label { AutoSize = true, ForeColor = Tema.TextoSuave, Text = "Obra activa: ninguna (dibuje o seleccione una)" };
            public modObras.ResultadoDibujo Ultimo;
            public modObras.ObraEnDibujo Activa;

            public void Refrescar()
            {
                try
                {
                    var d = P.Generar();
                    Vista.Mostrar(d);
                    Informe.Text = d.Informe().Replace("\r", "").Replace("\n", "\r\n");
                }
                catch (Exception ex) { Informe.Text = "Error al generar: " + ex.Message; }
            }

            public void Cargar(ParametrosObra p) { P = p; Grid.SelectedObject = p; Refrescar(); }
        }

        private void ConstruirTabsObras()
        {
            try { Materiales.Cargar(modObras.ArchivoMateriales); Geotextiles.Cargar(modObras.ArchivoGeotextiles); } catch (Exception ex) { Log.Info("Estilos de obras: " + ex.Message); }

            // ---------------------------------------------------------------- 11 Canales
            CrearEditorObra("11 · Canales y revestimientos", new ParametrosCanal(), "Punto del FONDO del canal (eje)", new (string, Func<ParametrosObra>)[]
            {
                ("Trapezoidal revestido de concreto (z = 1)", () => new ParametrosCanal()),
                ("Rectangular de concreto armado b = 0.60", () => new ParametrosCanal { Forma = FormaCanal.Rectangular, Base = 0.60, Material = Revestimiento.ConcretoArmado, Espesor = 0.15, EspesorFondo = 0.15, Caudal = 0.5 }),
                ("Trapezoidal de mampostería (z = 0.75)", () => new ParametrosCanal { Talud = 0.75, Material = Revestimiento.Mamposteria, Espesor = 0.25, EspesorFondo = 0.25, AnchoUna = 0.30, AltoUna = 0.25 }),
                ("Cuneta triangular (z = 2)", () => new ParametrosCanal { Forma = FormaCanal.Triangular, Talud = 2, Caudal = 0.08, Pendiente = 0.01, Espesor = 0.075, EspesorFondo = 0.075, AnchoUna = 0, Solado = 0 }),
                ("Alcantarilla circular Ø 0.90 m", () => new ParametrosCanal { Forma = FormaCanal.Circular, Diametro = 0.90, Caudal = 0.6, Pendiente = 0.01, Espesor = 0.10 }),
                ("Canal con geomembrana (z = 1.5)", () => new ParametrosCanal { Talud = 1.5, Material = Revestimiento.Geomembrana, Base = 1.0, Solado = 0, AnchoUna = 0 }),
                ("Canal en tierra sin revestir (z = 1.5)", () => new ParametrosCanal { Talud = 1.5, Material = Revestimiento.SinRevestir, Base = 1.0, Excavacion = false }),
            }, (g, ed) =>
            {
                var bOpt = Boton("Usar base de máxima eficiencia");
                bOpt.Click += (s, e) => { if (ed.P is ParametrosCanal c && !double.IsNaN(c.TiranteDiseno)) { c.Base = Math.Round(c.BaseOptima(c.TiranteDiseno), 2); ed.Grid.Refresh(); ed.Refrescar(); } };
                var bCurva = Boton("Curva tirante – caudal");
                bCurva.Click += (s, e) =>
                {
                    if (!(ed.P is ParametrosCanal c)) return;
                    var t = new System.Text.StringBuilder("\r\nCURVA DE DESCARGA (Manning)\r\n   y (m)      Q (m³/s)    V (m/s)\r\n");
                    double ymax = c.Forma == FormaCanal.Circular ? c.Diametro : Math.Max(0.2, (double.IsNaN(c.TiranteDiseno) ? c.Tirante : c.TiranteDiseno) * 1.6);
                    for (int i = 1; i <= 12; i++) { double y = ymax * i / 12; double q = c.QManning(y); var a = c.Geom(y).A; t.AppendLine($"  {y,7:0.000}    {q,9:0.000}    {(a > 0 ? q / a : 0),7:0.00}"); }
                    ed.Informe.AppendText(t.ToString());
                };
                g.Botones(bOpt, bCurva);
            });

            // ---------------------------------------------------------------- 12 Gaviones
            CrearEditorObra("12 · Gaviones y colchón Reno", new ParametrosGavion(), "Punto de la SUBRASANTE / base del gavión (pie de la cara expuesta)", new (string, Func<ParametrosObra>)[]
            {
                ("Muro escalonado exterior · cajas 2×1×1", () => new ParametrosGavion()),
                ("Muro escalonado interior · 4 hileras", () => new ParametrosGavion { Modelo = ModeloGavion.EscalonadoInterior, HilerasPorCotas = false, Hileras = 4, CajasBase = 3, ReduccionPorHilera = 0.5 }),
                ("Muro vertical · 2 hileras", () => new ParametrosGavion { Modelo = ModeloGavion.Vertical, HilerasPorCotas = false, Hileras = 2, CajasBase = 2, Inclinacion = 0 }),
                ("Gaviones caja 1×1×1", () => new ParametrosGavion { Caja = "Caja 1.0×1.0×1.0", CajasBase = 2, ReduccionPorHilera = 0.5 }),
                ("Gaviones de 0.50 m de alto (2×1×0.5)", () => new ParametrosGavion { Caja = "Caja 2.0×1.0×0.5", CajasBase = 3, ReduccionPorHilera = 0.5 }),
                ("Solo colchón Reno 5×2×0.50", () => new ParametrosGavion { Modelo = ModeloGavion.SoloColchonReno, Colchon = "Reno 5.0×2.0×0.50", LargoColchon = 5 }),
                ("Solo colchón Reno 6×2×0.30", () => new ParametrosGavion { Modelo = ModeloGavion.SoloColchonReno, Colchon = "Reno 6.0×2.0×0.30", LargoColchon = 6 }),
            }, (g, ed) =>
            {
                var chkIzq = Check("Cajas hacia la IZQUIERDA del sentido de la polilínea", false);
                var bPlanta = Boton("Distribuir cajas en planta (polilínea)");
                bPlanta.Click += (s, e) => Ejecutar("Gaviones en planta", () => modObras.GavionesEnPlanta((ParametrosGavion)ed.P, chkIzq.Checked), refrescar: false);
                g.Par("Planta", chkIzq);
                g.Botones(bPlanta);
            });

            // ---------------------------------------------------------------- 13 Diques
            CrearEditorObra("13 · Diques de protección ribereña", new ParametrosDique(), "Punto del PIE DEL TALUD lado río (fondo de cauce)", new (string, Func<ParametrosObra>)[]
            {
                ("Dique con enrocado en talud y uña (estándar)", () => new ParametrosDique()),
                ("Enrocado hasta la corona", () => new ParametrosDique { ModoAltura = ModoAlturaEnrocado.HastaCorona, AnchoCoronaEnrocado = 1.0 }),
                ("Solo enrocado en talud (sin uña)", () => new ParametrosDique { ConUna = false }),
                ("Uña profunda (socavación 3.0 m)", () => new ParametrosDique { Socavacion = 3.0, MargenUna = 0.5, TaludRio = 2.0 }),
                ("Enrocado con espesor 2·D50 (V = 4 m/s)", () => new ParametrosDique { Velocidad = 4.0, EspesorAuto = true }),
                ("Terraplén sin protección", () => new ParametrosDique { ConEnrocado = false, ConUna = false, ConGrava = false, ConGeotextil = false }),
            }, (g, ed) =>
            {
                var bGeo = Boton("➕ Agregar geotextil a la lista");
                bGeo.Click += (s, e) =>
                {
                    var nuevo = DialogoGeotextil(this);
                    if (nuevo == null) return;
                    Geotextiles.Guardar(modObras.ArchivoGeotextiles);
                    if (ed.P is ParametrosDique dq) dq.Geotextil = nuevo.Nombre;
                    ed.Grid.Refresh(); ed.Refrescar();
                    Log.Info("Geotextil agregado: " + nuevo.Descripcion);
                };
                var bLista = Boton("Ver catálogo de geotextiles");
                bLista.Click += (s, e) => ed.Informe.AppendText("\r\nGEOTEXTILES\r\n" + string.Join("\r\n", Geotextiles.Lista.Select(x => "  · " + x.Descripcion)) + "\r\n");
                g.Botones(bGeo, bLista);
                g.Ancho(Nota("Uña automática: la profundidad = socavación + margen; cambie la socavación (o el margen) y pulse «Actualizar obra activa»: la uña, la base y los achurados se regeneran en su sitio."));
            });

            // ---------------------------------------------------------------- 14 Muros
            CrearEditorObra("14 · Muros de contención", Pre(new ParametrosMuro { Tipo = TipoMuro.VoladizoT, Altura = 4 }), "Punto de la BASE de la zapata (esquina de la punta)", new (string, Func<ParametrosObra>)[]
            {
                ("Voladizo armado en T invertida · H = 4.0 m", () => Pre(new ParametrosMuro { Tipo = TipoMuro.VoladizoT, Altura = 4 })),
                ("Voladizo armado en T con diente · H = 5.0 m", () => { var m = Pre(new ParametrosMuro { Tipo = TipoMuro.VoladizoT, Altura = 5 }); m.ConDiente = true; return m; }),
                ("Voladizo en L (lindero, sin punta) · H = 3.5 m", () => Pre(new ParametrosMuro { Tipo = TipoMuro.VoladizoL, Altura = 3.5 })),
                ("Gravedad de concreto ciclópeo · H = 3.0 m", () => Pre(new ParametrosMuro { Tipo = TipoMuro.GravedadCiclopeo, Altura = 3 })),
                ("Semigravedad ciclópeo · H = 4.0 m", () => Pre(new ParametrosMuro { Tipo = TipoMuro.SemigravedadCiclopeo, Altura = 4 })),
                ("Con contrafuertes · H = 7.0 m", () => Pre(new ParametrosMuro { Tipo = TipoMuro.Contrafuertes, Altura = 7 })),
                ("Voladizo T con sismo kh = 0.15 · H = 4.0 m", () => { var m = Pre(new ParametrosMuro { Tipo = TipoMuro.VoladizoT, Altura = 4, Kh = 0.15, FsVolteo = 1.5, FsDesliz = 1.25 }); return m; }),
            }, (g, ed) =>
            {
                var bPre = Boton("Predimensionar (según tipo y H)");
                bPre.Click += (s, e) => { if (ed.P is ParametrosMuro m) { m.Predimensionar(); ed.Grid.Refresh(); ed.Refrescar(); } };
                var bOpt = Boton("Ampliar zapata hasta cumplir");
                bOpt.Click += (s, e) =>
                {
                    if (!(ed.P is ParametrosMuro m)) return;
                    bool ok = m.AmpliarHastaCumplir();
                    if (!ok) Log.Info("No se logró cumplir solo ampliando la zapata: revise suelo, altura o tipo de muro.");
                    ed.Grid.Refresh(); ed.Refrescar();
                    Log.Info($"Zapata ajustada: B = {m.AnchoZapata:0.00} m, punta = {m.Punta:0.00} m{(m.ConDiente ? ", con diente" : "")}.");
                };
                g.Botones(bPre, bOpt);
            });
        }

        private static ParametrosMuro Pre(ParametrosMuro m) { m.Predimensionar(); return m; }

        private EditorObra CrearEditorObra(string titulo, ParametrosObra inicial, string ayudaPunto, (string nombre, Func<ParametrosObra> crear)[] modelos, Action<Grilla4, EditorObra> extras)
        {
            var g = new Grilla4(tabPrincipal, titulo);
            var ed = new EditorObra();
            _editoresObra.Add(ed);

            g.Seccion("Modelos de inicio (luego cambie cualquier dato)");
            var cbo = Combo(true); cbo.Width = 420;
            foreach (var m in modelos) cbo.Items.Add(m.nombre);
            cbo.SelectedIndex = 0;
            var bModelo = Boton("Aplicar modelo");
            bModelo.Click += (s, e) => { var p = modelos[cbo.SelectedIndex].crear(); p.Sentido = ed.P.Sentido; ed.Cargar(p); };
            g.Par("Modelo", Juntar(cbo, bModelo));

            g.Seccion("Parámetros y vista previa en vivo");
            var panel = new Panel { Size = new Size(940, 560), MinimumSize = new Size(940, 560), BorderStyle = BorderStyle.FixedSingle };
            panel.Controls.Add(ed.Vista);
            panel.Controls.Add(new Splitter { Dock = DockStyle.Left, Width = 5, BackColor = Tema.Borde });
            panel.Controls.Add(ed.Grid);
            g.Ancho(panel);
            ed.Grid.PropertyValueChanged += (s, e) => ed.Refrescar();

            g.Seccion("Dibujar en Civil 3D");
            g.Par("Superficie de terreno (opcional)", ed.Terreno);
            g.Ancho(Nota("Pique el punto dentro de una VISTA DE SECCIÓN o de PERFIL y se leerán la cota, la exageración vertical y la cota del terreno (con la superficie elegida). También puede picar en el espacio modelo con la cota escrita."));
            g.Par("", ed.Cuadro);
            var bDibujar = Boton("✏ Dibujar (pide punto)");
            var bDibSub = Boton("✏ Dibujar y crear subensamblaje");
            var bSel = Boton("🔍 Seleccionar obra del dibujo");
            var bAct = Boton("⟳ Actualizar obra activa");
            var bSub = Boton("🧩 Subensamblaje de la última obra");
            var bEstilos = Boton("🎨 Capas, colores y achurados…");
            var bGuardar = Boton("💾 Guardar parámetros…");
            var bAbrir = Boton("📂 Cargar parámetros…");
            var bMemoria = Boton("📄 Exportar memoria (.txt)");
            g.Botones(bDibujar, bDibSub, bSel, bAct, bSub);
            g.Botones(bEstilos, bGuardar, bAbrir, bMemoria);
            g.Ancho(ed.LblObra);
            extras?.Invoke(g, ed);

            g.Seccion("Cálculo, verificaciones y metrados por metro lineal");
            g.Ancho(ed.Informe);

            void Dibujar(bool subensamblaje)
            {
                Ejecutar("Dibujar " + titulo.Substring(5), () =>
                {
                    var ins = modObras.PedirInsercion(ayudaPunto, IdOpcional(ed.Terreno));
                    AplicarInsercion(ed, ins);
                    ed.Ultimo = modObras.Dibujar(ed.P, ins, ed.Cuadro.Checked);
                    ed.Activa = new modObras.ObraEnDibujo { Grupo = ed.Ultimo.Grupo, Parametros = ed.P.Clonar(), Insercion = ins };
                    ed.LblObra.Text = "Obra activa: " + ed.Ultimo.Grupo + "  (cambie datos y pulse «Actualizar obra activa»)";
                    if (subensamblaje) modObras.CrearSubensamblaje(ed.Ultimo);
                }, refrescar: false);
            }
            bDibujar.Click += (s, e) => Dibujar(false);
            bDibSub.Click += (s, e) => Dibujar(true);
            bSel.Click += (s, e) => Ejecutar("Seleccionar obra", () =>
            {
                var o = modObras.SeleccionarObra(ed.P.TipoObra);
                ed.Activa = o;
                ed.Cargar(o.Parametros);
                ed.LblObra.Text = "Obra activa: " + o.Grupo + "  (datos cargados en la grilla)";
            }, refrescar: false);
            bAct.Click += (s, e) => Ejecutar("Actualizar obra", () =>
            {
                if (ed.Activa == null) throw new InvalidOperationException("No hay obra activa: dibuje una o use «Seleccionar obra del dibujo».");
                ed.Ultimo = modObras.Actualizar(ed.Activa, ed.P, ed.Cuadro.Checked);
                ed.Activa.Parametros = ed.P.Clonar();
            }, refrescar: false);
            bSub.Click += (s, e) => Ejecutar("Crear subensamblaje", () => modObras.CrearSubensamblaje(ed.Ultimo), refrescar: false);
            bEstilos.Click += (s, e) => { if (DialogoMateriales(this)) { foreach (var x in _editoresObra) x.Refrescar(); } };
            bGuardar.Click += (s, e) =>
            {
                using var f = new SaveFileDialog { Filter = "Parámetros de obra BIM_ROMS (*.brobra)|*.brobra", FileName = ed.P.TipoObra.ToLowerInvariant() + ".brobra" };
                if (f.ShowDialog(this) == DialogResult.OK) { File.WriteAllText(f.FileName, ed.P.Serializar()); Log.Info("Parámetros guardados: " + f.FileName); }
            };
            bAbrir.Click += (s, e) =>
            {
                using var f = new OpenFileDialog { Filter = "Parámetros de obra BIM_ROMS (*.brobra)|*.brobra" };
                if (f.ShowDialog(this) != DialogResult.OK) return;
                var p = ParametrosObra.Deserializar(File.ReadAllText(f.FileName));
                if (p == null || p.TipoObra != ed.P.TipoObra) { Log.Info("El archivo no corresponde a esta pestaña."); return; }
                ed.Cargar(p);
            };
            bMemoria.Click += (s, e) =>
            {
                using var f = new SaveFileDialog { Filter = "Texto (*.txt)|*.txt", FileName = "Memoria_" + ed.P.TipoObra + ".txt" };
                if (f.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllText(f.FileName, "BIM_ROMS · Ing. Ronald Octavio Muro Sandoval · CIP 292149\r\nFecha: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + "\r\n\r\n" + ed.Informe.Text + "\r\n\r\nPARÁMETROS\r\n" + ed.P.Serializar().Replace(";", "\r\n"));
                Log.Info("Memoria exportada: " + f.FileName);
            };

            ed.Cargar(inicial);
            return ed;
        }

        /// <summary>Usa lo que se leyó del punto (cota, terreno) y pide puntos opcionales de corona.</summary>
        private void AplicarInsercion(EditorObra ed, InfoInsercion ins)
        {
            if (ins.Cota.HasValue) ed.P.CotaInsercion = Math.Round(ins.Cota.Value, 3);
            switch (ed.P)
            {
                case ParametrosGavion gv:
                    if (ins.CotaTerreno.HasValue) gv.CotaTerreno = Math.Round(ins.CotaTerreno.Value, 3);
                    var c = modObras.PedirInsercion("Punto de la CORONA del gavión (Enter = usar la cota escrita)", ObjectId.Null, opcional: true);
                    if (c?.Cota != null) gv.CotaCorona = Math.Round(c.Cota.Value, 3);
                    break;
                case ParametrosDique dq:
                    var cd = modObras.PedirInsercion("Punto de la CORONA del dique (Enter = usar la cota escrita)", ObjectId.Null, opcional: true);
                    if (cd?.Cota != null) dq.CotaCorona = Math.Round(cd.Cota.Value, 3);
                    break;
                case ParametrosMuro mu:
                    var cm = modObras.PedirInsercion("Punto de la CORONA del muro (Enter = usar la altura escrita)", ObjectId.Null, opcional: true);
                    if (cm?.Cota != null && ins.Cota.HasValue && cm.Cota.Value > ins.Cota.Value) mu.Altura = Math.Round(cm.Cota.Value - ins.Cota.Value, 2);
                    if (ins.CotaTerreno.HasValue && ins.Cota.HasValue) mu.Desplante = Math.Max(0, Math.Round(ins.CotaTerreno.Value - ins.Cota.Value, 2));
                    break;
            }
            ed.Grid.Refresh();
            ed.Refrescar();
        }

        // ---------------------------------------------------------------- diálogos
        private static TipoGeotextil DialogoGeotextil(IWin32Window dueño)
        {
            using var f = new Form { Text = "Agregar geotextil", Size = new Size(460, 300), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, Font = Tema.Fuente };
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12) };
            var tNom = new TextBox { Width = 250 }; var tTipo = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDown };
            tTipo.Items.AddRange(new object[] { "no tejido", "tejido", "geocompuesto" }); tTipo.Text = "no tejido";
            var nGr = new NumericUpDown { Minimum = 50, Maximum = 2000, Value = 300, Width = 100 };
            var nRt = new NumericUpDown { Minimum = 1, Maximum = 500, Value = 17, DecimalPlaces = 1, Width = 100 };
            var tUso = new TextBox { Width = 250, Text = "filtración bajo enrocado" };
            void F(string e, Control c) { t.Controls.Add(new Label { Text = e, AutoSize = true, Margin = new Padding(0, 6, 8, 0) }); t.Controls.Add(c); }
            F("Nombre / código", tNom); F("Tipo", tTipo); F("Gramaje (g/m²)", nGr); F("Resistencia (kN/m)", nRt); F("Uso", tUso);
            var ok = new Button { Text = "Agregar", DialogResult = DialogResult.OK, Width = 110 };
            t.Controls.Add(new Label()); t.Controls.Add(ok);
            f.Controls.Add(t); f.AcceptButton = ok;
            if (f.ShowDialog(dueño) != DialogResult.OK || string.IsNullOrWhiteSpace(tNom.Text)) return null;
            return Geotextiles.Agregar(tNom.Text, tTipo.Text, (double)nGr.Value, (double)nRt.Value, tUso.Text);
        }

        /// <summary>Tabla editable: capa, color ACI, patrón y escala de achurado, descripción de cada material.</summary>
        private static bool DialogoMateriales(IWin32Window dueño)
        {
            using var f = new Form { Text = "Estilos de obras: capas, colores y achurados", Size = new Size(1000, 600), StartPosition = FormStartPosition.CenterParent, Font = Tema.Fuente };
            var dgv = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible = false };
            dgv.Columns.Add("m", "Material"); dgv.Columns[0].ReadOnly = true;
            dgv.Columns.Add("c", "Capa"); dgv.Columns.Add("col", "Color ACI"); dgv.Columns.Add("p", "Patrón"); dgv.Columns.Add("e", "Escala"); dgv.Columns.Add("a", "Ángulo"); dgv.Columns.Add("d", "Descripción");
            dgv.Columns[6].FillWeight = 260;
            var lista = Materiales.Todos.Where(x => x.Material != Material.Ninguno).ToList();
            foreach (var m in lista) dgv.Rows.Add(m.Material.ToString(), m.Capa, m.Color, m.Patron, m.Escala, m.Angulo, m.Descripcion);
            var pie = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
            var ok = new Button { Text = "Guardar", DialogResult = DialogResult.OK, Width = 110 };
            pie.Controls.Add(ok);
            pie.Controls.Add(new Label { Text = "Patrones: AR-CONC, GRAVEL, AR-SAND, EARTH, ANSI31, SOLID… (vacío = sin achurado)", AutoSize = true, Margin = new Padding(0, 8, 20, 0) });
            f.Controls.Add(dgv); f.Controls.Add(pie);
            if (f.ShowDialog(dueño) != DialogResult.OK) return false;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i < lista.Count; i++)
            {
                var r = dgv.Rows[i]; var m = lista[i];
                m.Capa = Convert.ToString(r.Cells[1].Value)?.Trim() is string c && c != "" ? c : m.Capa;
                if (short.TryParse(Convert.ToString(r.Cells[2].Value), out var col)) m.Color = col;
                m.Patron = Convert.ToString(r.Cells[3].Value)?.Trim() ?? "";
                if (double.TryParse(Convert.ToString(r.Cells[4].Value, ci)?.Replace(',', '.'), System.Globalization.NumberStyles.Float, ci, out var esc)) m.Escala = esc;
                if (double.TryParse(Convert.ToString(r.Cells[5].Value, ci)?.Replace(',', '.'), System.Globalization.NumberStyles.Float, ci, out var ang)) m.Angulo = ang;
                m.Descripcion = Convert.ToString(r.Cells[6].Value) ?? "";
            }
            Materiales.Guardar(modObras.ArchivoMateriales);
            Log.Info("Estilos de obras guardados en " + modObras.ArchivoMateriales);
            return true;
        }
    }
}

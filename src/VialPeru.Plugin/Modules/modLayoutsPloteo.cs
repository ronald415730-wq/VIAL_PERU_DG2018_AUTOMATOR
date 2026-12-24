// =====================================================================================
//  MÓDULOS 8 y 9 - LAYOUTS, CONFIGURACIÓN DE PÁGINA Y PLOTEO MASIVO A PDF (BIM_ROMS)
//  Porta a C# los módulos modLayouts y modPloteoMasivo del sistema VBA:
//   - Crear layouts numerados y listarlos en el orden de las pestañas.
//   - Auto-ajuste de cada layout a su membrete: trazador, papel exacto (o el menor donde
//     cabe), rotación, área de trazado, escala 1:1 o ajustada, centrado, CTB y opciones.
//   - Configuraciones de página (page setups): aplicar y guardar.
//   - PDF individual (un archivo por layout) o impresión directa con PlotEngine.
//   - PDF multipágina: archivo .dsd + -PUBLISH.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.PlottingServices;
using VialPeru.Plugin.Core;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.Modules
{
    /// <summary>Opciones de página / trazado (espejo del cuadro "Trazar" de AutoCAD).</summary>
    public sealed class OpcionesPagina
    {
        public string Trazador { get; set; } = "DWG To PDF.pc3";
        /// <summary>Nombre canónico del papel; vacío = automático según el membrete.</summary>
        public string Papel { get; set; } = "";
        public string CTB { get; set; } = "";
        /// <summary>0 Layout, 1 Extensión, 2 Ventana del membrete, 3 Pantalla.</summary>
        public int AreaTrazado { get; set; } = 2;
        public bool Escala11 { get; set; } = true;
        public bool Centrar { get; set; } = true;
        public double OffsetX { get; set; }
        public double OffsetY { get; set; }
        /// <summary>0 Automática, 1 Horizontal, 2 Vertical.</summary>
        public int Orientacion { get; set; }
        public bool Invertida { get; set; }
        public bool PlotStyles { get; set; } = true;
        public bool Lineweights { get; set; } = true;
        public bool ScaleLineweights { get; set; }
        public bool PaperspaceLast { get; set; } = true;
        public bool HidePaperspace { get; set; }
        /// <summary>0 Como se muestra, 1 Estructura alámbrica, 2 Oculto, 3 Modelizado.</summary>
        public int ShadePlot { get; set; }
        public OpcionesPagina Copia() => (OpcionesPagina)MemberwiseClone();
    }

    /// <summary>Cómo se nombra cada PDF individual.</summary>
    public enum NombrePdf { Layout, Lamina, DibujoLayout, LaminaPlano }

    public static class modLayoutsPloteo
    {
        private static Database Db => CivilContext.Db;

        // ---------------------------------------------------------------------------
        //  Listado y creación de layouts
        // ---------------------------------------------------------------------------

        /// <summary>Layouts (sin Model) en el orden de las pestañas.</summary>
        public static List<string> ListarLayouts()
        {
            return CivilContext.Ejecutar("Listar layouts", tr =>
            {
                var dic = tr.Abrir<DBDictionary>(Db.LayoutDictionaryId);
                return Entradas(dic).Select(e => tr.Abrir<Layout>(e.Value))
                    .Where(l => !l.ModelType).OrderBy(l => l.TabOrder).Select(l => l.LayoutName).ToList();
            });
        }

        /// <summary>Crea N layouts PREFIJO-01, PREFIJO-02... saltando nombres existentes.</summary>
        public static List<string> CrearLayouts(string prefijo, int cantidad)
        {
            if (string.IsNullOrWhiteSpace(prefijo)) prefijo = "LAMINA";
            var creados = new List<string>();
            CivilContext.Ejecutar("Crear layouts", tr =>
            {
                var lm = LayoutManager.Current;
                int k = 1;
                for (int i = 0; i < cantidad; i++)
                {
                    string n;
                    do n = $"{prefijo.Trim()}-{k++:00}"; while (lm.LayoutExists(n));
                    lm.CreateLayout(n);
                    creados.Add(n);
                }
            });
            Log.Info($"{creados.Count} layout(s) creado(s).");
            return creados;
        }

        private static Layout AbrirLayout(Transaction tr, string nombre, OpenMode modo = OpenMode.ForRead)
        {
            var lm = LayoutManager.Current;
            ObjectId id = lm.GetLayoutId(nombre);
            if (id.IsNull) throw new InvalidOperationException($"No existe el layout '{nombre}'.");
            return tr.Abrir<Layout>(id, modo);
        }

        // ---------------------------------------------------------------------------
        //  Membretes en varios layouts
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Inserta el membrete en cada layout (numerando la lámina si se pide), crea la ventana
        /// gráfica y ajusta la página. Devuelve un resumen por layout.
        /// </summary>
        public static List<string> InsertarMembretes(IList<string> layouts, string bloque, string formato, bool horizontal,
            bool reemplazar, IDictionary<string, string> valores, bool laminaAuto, bool viewport, OpcionesPagina ajustar)
        {
            var res = new List<string>();
            CivilContext.Ejecutar("Insertar membretes", tr =>
            {
                for (int i = 0; i < layouts.Count; i++)
                {
                    var lay = AbrirLayout(tr, layouts[i]);
                    var refId = modMembretes.InsertarEnLayout(tr, lay, bloque, formato, horizontal, reemplazar,
                        modMembretes.Valores(valores, i + 1, layouts.Count, laminaAuto));
                    if (viewport) modMembretes.CrearViewport(tr, lay, refId);
                    if (ajustar != null) res.Add($"{layouts[i]}: {AjustarLayout(tr, lay, ajustar, bloque)}");
                    else res.Add($"{layouts[i]}: membrete '{bloque}' insertado");
                }
            });
            Log.Info($"Membrete '{bloque}' insertado en {layouts.Count} layout(s).");
            return res;
        }

        /// <summary>
        /// Revisa TODOS los layouts: inserta el membrete donde falte, actualiza los atributos
        /// (con numeración de láminas) y ajusta la página.
        /// </summary>
        public static List<string> SincronizarTodos(Func<(string bloque, string formato, bool horizontal)> bloqueElegido,
            IDictionary<string, string> valores, bool laminaAuto, bool viewport, OpcionesPagina o)
        {
            var layouts = ListarLayouts();
            var res = new List<string>();
            (string bloque, string formato, bool horizontal)? elegido = null;
            CivilContext.Ejecutar("Sincronizar layouts", tr =>
            {
                for (int i = 0; i < layouts.Count; i++)
                {
                    var lay = AbrirLayout(tr, layouts[i]);
                    var val = modMembretes.Valores(valores, i + 1, layouts.Count, laminaAuto);
                    ObjectId refId = modMembretes.BuscarMembrete(tr, lay);
                    if (refId.IsNull)
                    {
                        elegido ??= bloqueElegido();
                        if (string.IsNullOrEmpty(elegido.Value.bloque)) { res.Add($"{layouts[i]}: sin membrete"); continue; }
                        refId = modMembretes.InsertarEnLayout(tr, lay, elegido.Value.bloque, elegido.Value.formato, elegido.Value.horizontal, false, val);
                        if (viewport) modMembretes.CrearViewport(tr, lay, refId);
                    }
                    else modMembretes.LlenarAtributos(tr, tr.Abrir<BlockReference>(refId), val);
                    res.Add($"{layouts[i]}: {AjustarLayout(tr, lay, o)}");
                }
            });
            Log.Info($"{layouts.Count} layout(s) sincronizados.");
            return res;
        }

        // ---------------------------------------------------------------------------
        //  Auto-ajuste del layout al membrete
        // ---------------------------------------------------------------------------

        public static List<string> AplicarConfiguracion(IList<string> layouts, OpcionesPagina o, string bloque = null)
        {
            var res = new List<string>();
            CivilContext.Ejecutar("Configurar páginas", tr =>
            {
                foreach (var n in layouts) res.Add($"{n}: {AjustarLayout(tr, AbrirLayout(tr, n), o, bloque)}");
            });
            return res;
        }

        /// <summary>Ajusta trazador, papel, rotación, área, escala y estilos del layout a su membrete. Devuelve un resumen.</summary>
        public static string AjustarLayout(Transaction tr, Layout lay, OpcionesPagina opciones, string bloque = null)
        {
            var o = opciones.Copia();
            try
            {
                var psv = PlotSettingsValidator.Current;
                if (!lay.IsWriteEnabled) lay.UpgradeOpen();
                ObjectId refId = modMembretes.BuscarMembrete(tr, lay, bloque);
                string aviso = "";
                double bw = 0, bh = 0, mm = 1;
                Extents3d ext = default;
                bool enPulgadas = false;
                if (refId.IsNull)
                {
                    if (o.AreaTrazado == 2) o.AreaTrazado = 0;
                    aviso = " (sin membrete: se usa el área del layout)";
                }
                else
                {
                    ext = tr.Abrir<BlockReference>(refId).GeometricExtents;
                    bw = ext.MaxPoint.X - ext.MinPoint.X; bh = ext.MaxPoint.Y - ext.MinPoint.Y;
                    enPulgadas = bw < 60 && bh < 60;     // membretes dibujados en pulgadas (11 x 8.5)
                    mm = enPulgadas ? 25.4 : 1;
                }

                // Trazador y papel
                string trazador = string.IsNullOrWhiteSpace(o.Trazador) ? lay.PlotConfigurationName : o.Trazador;
                psv.SetPlotConfigurationName(lay, trazador, null);
                psv.RefreshLists(lay);
                string media = null; double mw = 0, mh = 0; bool exacto = false;
                if (!string.IsNullOrWhiteSpace(o.Papel)) { media = o.Papel; ParsearMedia(media, out mw, out mh); exacto = true; }
                else if (!refId.IsNull) media = ElegirPapel(lay, bw * mm, bh * mm, out mw, out mh, out exacto);
                if (!string.IsNullOrEmpty(media)) psv.SetCanonicalMediaName(lay, media);
                psv.SetPlotPaperUnits(lay, enPulgadas ? PlotPaperUnit.Inches : PlotPaperUnit.Millimeters);
                if (!exacto && !refId.IsNull) { aviso = " (sin papel exacto: se ajusta a escala)"; o.Escala11 = false; }

                // Orientación
                bool horizontal = o.Orientacion switch { 1 => true, 2 => false, _ => refId.IsNull || bw >= bh };
                bool mediaHorizontal = mw >= mh || mw == 0;
                var rot = horizontal == mediaHorizontal ? PlotRotation.Degrees000 : PlotRotation.Degrees090;
                if (o.Invertida) rot = rot == PlotRotation.Degrees000 ? PlotRotation.Degrees180 : PlotRotation.Degrees270;
                psv.SetPlotRotation(lay, rot);

                // Área de trazado
                switch (o.AreaTrazado)
                {
                    case 1: psv.SetPlotType(lay, Autodesk.AutoCAD.DatabaseServices.PlotType.Extents); break;
                    case 2:
                        psv.SetPlotWindowArea(lay, new Extents2d(ext.MinPoint.X, ext.MinPoint.Y, ext.MaxPoint.X, ext.MaxPoint.Y));
                        psv.SetPlotType(lay, Autodesk.AutoCAD.DatabaseServices.PlotType.Window);
                        break;
                    case 3: psv.SetPlotType(lay, Autodesk.AutoCAD.DatabaseServices.PlotType.Display); break;
                    default: psv.SetPlotType(lay, Autodesk.AutoCAD.DatabaseServices.PlotType.Layout); break;
                }

                // Escala, centrado y desfase
                psv.SetUseStandardScale(lay, true);
                psv.SetStdScaleType(lay, o.Escala11 ? StdScaleType.StdScale1To1 : StdScaleType.ScaleToFit);
                psv.SetPlotCentered(lay, o.Centrar);
                if (!o.Centrar) psv.SetPlotOrigin(lay, new Point2d(o.OffsetX, o.OffsetY));

                // Estilos y opciones
                if (!string.IsNullOrWhiteSpace(o.CTB)) psv.SetCurrentStyleSheet(lay, o.CTB);
                lay.PlotPlotStyles = o.PlotStyles;
                lay.PrintLineweights = o.Lineweights;
                lay.ScaleLineweights = o.ScaleLineweights;
                lay.DrawViewportsFirst = o.PaperspaceLast;    // "Trazar el espacio papel al final"
                lay.PlotHidden = o.HidePaperspace;            // "Ocultar objetos del espacio papel"
                AplicarShadePlot(tr, lay, o.ShadePlot);

                string papel = psv.GetLocaleMediaName(lay, lay.CanonicalMediaName);
                string r = refId.IsNull ? $"sin membrete -> {papel}{aviso}" : $"{bw * mm:0.0} x {bh * mm:0.0} mm -> {papel}{aviso}";
                Log.Info($"Layout {lay.LayoutName}: {r}");
                return r;
            }
            catch (Exception ex)
            {
                Log.Info($"Error al ajustar el layout {lay.LayoutName}: {ex.Message}");
                return "ERROR: " + ex.Message;
            }
        }

        /// <summary>Lee ancho y alto (mm) del nombre canónico. Ej.: "ISO_full_bleed_A1_(841.00_x_594.00_MM)".</summary>
        public static bool ParsearMedia(string canonico, out double w, out double h)
        {
            w = h = 0;
            if (string.IsNullOrEmpty(canonico)) return false;
            int a = canonico.LastIndexOf('('), b = canonico.LastIndexOf(')');
            if (a < 0 || b <= a) return false;
            string dentro = canonico.Substring(a + 1, b - a - 1).ToLowerInvariant();
            var p = dentro.Split(new[] { "_x_" }, StringSplitOptions.None);
            if (p.Length != 2) return false;
            double factor = p[1].Contains("inch") ? 25.4 : p[1].Contains("pixel") ? 0 : 1;
            if (factor == 0) return false;
            if (!double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out w)) return false;
            if (!double.TryParse(p[1].Split('_')[0], NumberStyles.Float, CultureInfo.InvariantCulture, out h)) return false;
            w *= factor; h *= factor;
            return w > 0 && h > 0;
        }

        /// <summary>Papel del trazador que mejor coincide con el membrete (±3 mm); si no hay, el menor donde cabe.</summary>
        public static string ElegirPapel(PlotSettings ps, double bw, double bh, out double mw, out double mh, out bool exacto)
        {
            string mejor = null, menor = null;
            double mejorPuntaje = double.MaxValue, menorArea = double.MaxValue;
            foreach (string n in PlotSettingsValidator.Current.GetCanonicalMediaNameList(ps))
            {
                if (!ParsearMedia(n, out double w, out double h)) continue;
                double puntaje = Math.Abs(w - bw) + Math.Abs(h - bh);
                puntaje = Math.Min(puntaje, Math.Abs(w - bh) + Math.Abs(h - bw) + 0.5);
                string l = n.ToLowerInvariant();
                if (l.Contains("full_bleed") || l.Contains("expand")) puntaje -= 0.3;
                if (puntaje < mejorPuntaje) { mejorPuntaje = puntaje; mejor = n; }
                if ((w >= bw - 1 && h >= bh - 1) || (w >= bh - 1 && h >= bw - 1))
                    if (w * h < menorArea) { menorArea = w * h; menor = n; }
            }
            exacto = mejorPuntaje <= 3;
            string r = exacto ? mejor : menor;
            mw = mh = 0;
            if (r != null) ParsearMedia(r, out mw, out mh);
            return r;
        }

        private static void AplicarShadePlot(Transaction tr, Layout lay, int modo)
        {
            var btr = tr.Abrir<BlockTableRecord>(lay.BlockTableRecordId);
            foreach (ObjectId id in btr)
            {
                if (id.ObjectClass.DxfName != "VIEWPORT") continue;
                try { tr.Abrir<Autodesk.AutoCAD.DatabaseServices.Viewport>(id, OpenMode.ForWrite).ShadePlot = (ShadePlotType)modo; } catch { }
            }
        }

        // ---------------------------------------------------------------------------
        //  Configuraciones de página
        // ---------------------------------------------------------------------------

        public static List<string> ListarPageSetups()
        {
            return CivilContext.Ejecutar("Page setups", tr =>
            {
                var dic = tr.Abrir<DBDictionary>(Db.PlotSettingsDictionaryId);
                return Entradas(dic).Where(e => !tr.Abrir<PlotSettings>(e.Value).ModelType).Select(e => e.Key).OrderBy(n => n).ToList();
            });
        }

        public static int AplicarPageSetup(IList<string> layouts, string nombre)
        {
            return CivilContext.Ejecutar("Aplicar page setup", tr =>
            {
                var dic = tr.Abrir<DBDictionary>(Db.PlotSettingsDictionaryId);
                if (!dic.Contains(nombre)) throw new InvalidOperationException($"No existe la configuración de página '{nombre}'.");
                var ps = tr.Abrir<PlotSettings>(dic.GetAt(nombre));
                foreach (var n in layouts) AbrirLayout(tr, n, OpenMode.ForWrite).CopyFrom(ps);
                Log.Info($"Configuración '{nombre}' aplicada a {layouts.Count} layout(s).");
                return layouts.Count;
            });
        }

        public static void GuardarPageSetup(string layout, string nombre)
        {
            CivilContext.Ejecutar("Guardar page setup", tr =>
            {
                var lay = AbrirLayout(tr, layout);
                var dic = tr.Abrir<DBDictionary>(Db.PlotSettingsDictionaryId);
                if (dic.Contains(nombre)) { tr.Abrir<PlotSettings>(dic.GetAt(nombre), OpenMode.ForWrite).CopyFrom(lay); }
                else
                {
                    var ps = new PlotSettings(false);
                    ps.CopyFrom(lay);
                    ps.PlotSettingsName = nombre;
                    ps.AddToPlotSettingsDictionary(Db);
                    tr.AddNewlyCreatedDBObject(ps, true);
                }
                Log.Info($"Configuración de página '{nombre}' guardada desde {layout}.");
            });
        }

        // ---------------------------------------------------------------------------
        //  Listas para el formulario
        // ---------------------------------------------------------------------------

        public static List<string> ListarTrazadores()
        {
            try
            {
                var psv = PlotSettingsValidator.Current;
                return psv.GetPlotDeviceList().Cast<string>().Where(s => !s.Equals("None", StringComparison.OrdinalIgnoreCase)).ToList();
            }
            catch (Exception ex) { Log.Info("Trazadores: " + ex.Message); return new List<string> { "DWG To PDF.pc3" }; }
        }

        /// <summary>Tablas de estilos (.ctb o .stb según PSTYLEMODE).</summary>
        public static List<string> ListarCTB()
        {
            string ext = Convert.ToInt32(AcApp.GetSystemVariable("PSTYLEMODE")) == 1 ? ".ctb" : ".stb";
            var psv = PlotSettingsValidator.Current;
            return psv.GetPlotStyleSheetList().Cast<string>().Where(s => s.EndsWith(ext, StringComparison.OrdinalIgnoreCase)).OrderBy(s => s).ToList();
        }

        /// <summary>Papeles de un trazador: "Nombre local|CanonicalMediaName" (con una configuración temporal).</summary>
        public static List<string> ListarPapeles(string trazador)
        {
            var psv = PlotSettingsValidator.Current;
            using var ps = new PlotSettings(false);
            psv.SetPlotConfigurationName(ps, trazador, null);
            psv.RefreshLists(ps);
            return psv.GetCanonicalMediaNameList(ps).Cast<string>().Select(n => psv.GetLocaleMediaName(ps, n) + "|" + n).ToList();
        }

        public static int AsignarCTB(IList<string> layouts, string ctb)
        {
            return CivilContext.Ejecutar("Asignar CTB", tr =>
            {
                var psv = PlotSettingsValidator.Current;
                foreach (var n in layouts)
                {
                    var lay = AbrirLayout(tr, n, OpenMode.ForWrite);
                    psv.SetCurrentStyleSheet(lay, ctb);
                    lay.PlotPlotStyles = true;
                }
                Log.Info($"Tabla de estilos '{ctb}' asignada a {layouts.Count} layout(s).");
                return layouts.Count;
            });
        }

        /// <summary>Transparencia en el trazado (PLOTTRANSPARENCYOVERRIDE: 0 = no, 2 = sí).</summary>
        public static void AplicarTransparencia(bool activar)
        {
            try { AcApp.SetSystemVariable("PLOTTRANSPARENCYOVERRIDE", (short)(activar ? 2 : 0)); } catch { }
        }

        // ---------------------------------------------------------------------------
        //  PDF individual / impresión
        // ---------------------------------------------------------------------------

        public static string NombreArchivo(Transaction tr, Layout lay, NombrePdf modo)
        {
            ObjectId refId = modMembretes.BuscarMembrete(tr, lay);
            string lamina = modMembretes.LeerAtributo(tr, refId, "LAMINA");
            string plano = modMembretes.LeerAtributo(tr, refId, "PLANO");
            string dibujo = Path.GetFileNameWithoutExtension(CivilContext.Doc.Name);
            string s = modo switch
            {
                NombrePdf.Lamina => lamina.Length > 0 ? lamina : lay.LayoutName,
                NombrePdf.DibujoLayout => $"{dibujo}-{lay.LayoutName}",
                NombrePdf.LaminaPlano => lamina.Length > 0 ? $"{lamina} - {plano}" : lay.LayoutName,
                _ => lay.LayoutName
            };
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Trim();
        }

        private static string RutaLibre(string carpeta, string nombre, string ext, bool sobrescribir)
        {
            string r = Path.Combine(carpeta, nombre + ext);
            for (int i = 2; !sobrescribir && File.Exists(r); i++) r = Path.Combine(carpeta, $"{nombre}_{i}{ext}");
            return r;
        }

        /// <summary>
        /// Un PDF por layout (o impresión directa en el trazador del layout) con PlotEngine, en primer plano.
        /// Aplique antes la configuración de página.
        /// </summary>
        public static int PlotearIndividual(IList<string> layouts, string carpeta, NombrePdf modo, bool aDispositivo, int copias, bool sobrescribir)
        {
            if (PlotFactory.ProcessPlotState != ProcessPlotState.NotPlotting)
                throw new InvalidOperationException("Ya hay un trazado en curso. Espere a que termine.");
            if (!aDispositivo) Directory.CreateDirectory(carpeta);
            object bgAnterior = AcApp.GetSystemVariable("BACKGROUNDPLOT");
            AcApp.SetSystemVariable("BACKGROUNDPLOT", (short)0);
            string layoutActual = LayoutManager.Current.CurrentLayout;
            int ok = 0;
            try
            {
                foreach (var nombre in layouts)
                {
                    try
                    {
                        CivilContext.Ejecutar("Trazar " + nombre, tr =>
                        {
                            var lay = AbrirLayout(tr, nombre);
                            LayoutManager.Current.CurrentLayout = nombre;
                            var pi = new PlotInfo { Layout = lay.ObjectId };
                            var piv = new PlotInfoValidator { MediaMatchingPolicy = MatchingPolicy.MatchEnabled };
                            piv.Validate(pi);
                            string ruta = aDispositivo ? null : RutaLibre(carpeta, NombreArchivo(tr, lay, modo), ".pdf", sobrescribir);
                            using var pe = PlotFactory.CreatePublishEngine();
                            using var ppd = new PlotProgressDialog(false, 1, true);
                            ppd.LowerPlotProgressRange = 0; ppd.UpperPlotProgressRange = 100; ppd.PlotProgressPos = 0;
                            ppd.OnBeginPlot();
                            ppd.IsVisible = true;
                            pe.BeginPlot(ppd, null);
                            pe.BeginDocument(pi, CivilContext.Doc.Name, null, Math.Max(1, copias), !aDispositivo, ruta);
                            ppd.OnBeginSheet();
                            ppd.LowerSheetProgressRange = 0; ppd.UpperSheetProgressRange = 100; ppd.SheetProgressPos = 0;
                            pe.BeginPage(new PlotPageInfo(), pi, true, null);
                            pe.BeginGenerateGraphics(null);
                            pe.EndGenerateGraphics(null);
                            pe.EndPage(null);
                            ppd.SheetProgressPos = 100;
                            ppd.OnEndSheet();
                            pe.EndDocument(null);
                            ppd.PlotProgressPos = 100;
                            ppd.OnEndPlot();
                            pe.EndPlot(null);
                            Log.Info(aDispositivo ? $"Trazado: {nombre} -> {lay.PlotConfigurationName}" : $"Trazado: {nombre} -> {ruta}");
                        });
                        ok++;
                    }
                    catch (Exception ex) { Log.Info($"No se pudo trazar {nombre}: {ex.Message} (revise el trazador y el papel)."); }
                }
            }
            finally
            {
                try { LayoutManager.Current.CurrentLayout = layoutActual; } catch { }
                AcApp.SetSystemVariable("BACKGROUNDPLOT", bgAnterior);
            }
            return ok;
        }

        // ---------------------------------------------------------------------------
        //  PDF multipágina (.dsd + -PUBLISH)
        // ---------------------------------------------------------------------------

        public static void EscribirDSD(IList<string> layouts, string rutaPdf, string rutaDsd, int dpi, bool sello)
        {
            string dwg = CivilContext.Db.Filename;
            string nombreDwg = Path.GetFileNameWithoutExtension(CivilContext.Doc.Name);
            var sb = new StringBuilder();
            sb.AppendLine("[DWF6Version]").AppendLine("Ver=1").AppendLine("[DWF6MinorVersion]").AppendLine("MinorVer=1");
            foreach (var n in layouts)
            {
                sb.AppendLine($"[DWF6Sheet:{nombreDwg}-{n}]").AppendLine("DWG=" + dwg).AppendLine("Layout=" + n)
                  .AppendLine("Setup=").AppendLine("OriginalSheetPath=" + dwg).AppendLine("Has Plot Port=0").AppendLine("Has3DDWF=0");
            }
            sb.AppendLine("[Target]").AppendLine("Type=6").AppendLine("DWF=" + rutaPdf).AppendLine("OUT=" + Path.GetDirectoryName(rutaPdf) + "\\").AppendLine("PWD=");
            sb.AppendLine("[PdfOptions]").AppendLine("IncludeHyperlinks=TRUE").AppendLine("CreateBookmarks=TRUE")
              .AppendLine("CaptureFontsInDrawing=TRUE").AppendLine("ConvertTextToGeometry=FALSE")
              .AppendLine("VectorResolution=" + dpi).AppendLine("RasterResolution=" + (dpi > 600 ? 400 : dpi));
            sb.AppendLine("[AutoCAD Block Data]").AppendLine("IncludeBlockInfo=0").AppendLine("BlockTmplFilePath=");
            sb.AppendLine("[SheetSet Properties]").AppendLine("IsSheetSet=FALSE").AppendLine("IsHomogeneous=FALSE").AppendLine("SheetSetName=")
              .AppendLine("NoOfCopies=1").AppendLine("PlotStampOn=" + (sello ? "TRUE" : "FALSE")).AppendLine("ViewFile=FALSE").AppendLine("JobID=0")
              .AppendLine("SelectionSetName=").AppendLine("AcadProfile=").AppendLine("CategoryName=").AppendLine("LogFilePath=")
              .AppendLine("IncludeLayer=FALSE").AppendLine("LineMerge=FALSE").AppendLine("CurrentPrecision=").AppendLine("PromptForDwfName=FALSE")
              .AppendLine("PwdProtectPublishedDWF=FALSE").AppendLine("PromptForPwd=FALSE").AppendLine("RepublishingMarkups=FALSE")
              .AppendLine("PublishSheetSetMetadata=FALSE").AppendLine("PublishSheetMetadata=FALSE").AppendLine("3DDWFOptions=0 0");
            File.WriteAllText(rutaDsd, sb.ToString(), Encoding.Default);
        }

        /// <summary>
        /// Escribe el .dsd y deja en cola -PUBLISH (se ejecuta al terminar la operación actual).
        /// Requiere el dibujo guardado: PUBLISH lee el archivo .dwg.
        /// </summary>
        public static bool PublicarGrupal(IList<string> layouts, string rutaPdf, int dpi, bool sello)
        {
            var doc = CivilContext.Doc;
            if (string.IsNullOrEmpty(CivilContext.Db.Filename) || !File.Exists(CivilContext.Db.Filename) || Convert.ToInt32(AcApp.GetSystemVariable("DWGTITLED")) == 0)
            { Log.Info("Guarde el dibujo antes de publicar (PUBLISH trabaja con el archivo .dwg)."); return false; }
            if (Convert.ToInt32(AcApp.GetSystemVariable("DBMOD")) != 0)
                Log.Info("Aviso: el dibujo tiene cambios sin guardar; PUBLISH usa la última versión guardada. Guarde (QSAVE) y vuelva a publicar si falta algo.");
            if (!rutaPdf.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) rutaPdf += ".pdf";
            Directory.CreateDirectory(Path.GetDirectoryName(rutaPdf));
            string rutaDsd = Path.ChangeExtension(rutaPdf, ".dsd");
            EscribirDSD(layouts, rutaPdf, rutaDsd, dpi, sello);
            object bg = AcApp.GetSystemVariable("BACKGROUNDPLOT");
            AcApp.SetSystemVariable("FILEDIA", (short)0);
            AcApp.SetSystemVariable("BACKGROUNDPLOT", (short)0);
            doc.SendStringToExecute($"_.-PUBLISH \"{rutaDsd}\"\n(setvar \"FILEDIA\" 1)\n(setvar \"BACKGROUNDPLOT\" {bg})\n", true, false, true);
            Log.Info($"Publicación en cola: {layouts.Count} hoja(s) -> {rutaPdf}");
            return true;
        }
    
        /// <summary>
        /// Entradas de un DBDictionary. En AutoCAD 2025+ (.NET 8) el enumerador no genérico devuelve
        /// System.Collections.DictionaryEntry, así que Cast&lt;DBDictionaryEntry&gt;() fallaba con
        /// "Unable to cast DictionaryEntry". foreach usa el enumerador tipado de DBDictionary.
        /// </summary>
        internal static List<DBDictionaryEntry> Entradas(DBDictionary dic)
        {
            var l = new List<DBDictionaryEntry>();
            foreach (DBDictionaryEntry e in dic) l.Add(e);
            return l;
        }
}
}

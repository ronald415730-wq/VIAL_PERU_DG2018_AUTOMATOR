// =====================================================================================
//  ROMS_ENLAMINAR_AUTO: lotes → métricas → mejor ajuste → layout LAMINA_01_LT-01 con
//  membrete, ventana girada a escala normalizada, norte auto-rotado, grilla UTM,
//  plano de ubicación, escala gráfica y textos. Modo masivo: un layout por lote.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using BimRomsSanea.Enlamine.Core;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace BimRomsSanea.Enlamine.Cad
{
    public class LoteInfo
    {
        public ObjectId Id; public string Nombre; public Metricas M;
        public override string ToString() => $"{Nombre} · {Fmt.N3(M.Area)} m² · {M.NumVertices} vért.";
    }

    public class ResultadoLamina
    {
        public string Layout; public string Lote; public int Escala; public double TwistGrados; public string Formato; public Metricas M;
    }

    public static class Enlaminador
    {
        /// <summary>Lee los lotes seleccionados y calcula sus métricas.</summary>
        public static List<LoteInfo> LeerLotes(IEnumerable<ObjectId> ids, string prefijo = "LT-")
        {
            var r = new List<LoteInfo>();
            using (var tr = CadEnl.Db.TransactionManager.StartTransaction())
            {
                int k = 1;
                foreach (var id in ids)
                {
                    var v = CadEnl.Vertices(tr, id);
                    if (v.Count < 3) continue;
                    var m = Geometria.Analizar(v);
                    if (m.Area < 1e-6) continue;
                    r.Add(new LoteInfo { Id = id, M = m, Nombre = prefijo + (k++).ToString("00") });
                }
                tr.Commit();
            }
            // Orden de lectura: de arriba a abajo y de izquierda a derecha
            r = r.OrderByDescending(l => Math.Round(l.M.Centroide.Y / 5)).ThenBy(l => l.M.Centroide.X).ToList();
            for (int i = 0; i < r.Count; i++) r[i].Nombre = prefijo + (i + 1).ToString("00");
            return r;
        }

        /// <summary>Une varios lotes en un único conjunto (modo "todos en una lámina").</summary>
        public static Metricas Conjunto(IList<LoteInfo> lotes)
        {
            if (lotes.Count == 1) return lotes[0].M;
            var todos = lotes.SelectMany(l => l.M.Vertices).ToList();
            var env = Geometria.EnvolventeConvexa(todos);
            var m = Geometria.Analizar(env);
            m.Area = lotes.Sum(l => l.M.Area); m.Perimetro = lotes.Sum(l => l.M.Perimetro);
            m.Vertices = lotes.SelectMany(l => l.M.Vertices).ToList();
            m.Ajuste = Geometria.RectanguloMinimo(todos);
            return m;
        }

        /// <summary>Crea una lámina completa para el conjunto de lotes indicado.</summary>
        public static ResultadoLamina CrearLamina(IList<LoteInfo> lotes, OpcionesEnlamine o, int numero, int total)
        {
            var doc = CadEnl.Doc; var db = doc.Database;
            var m = Conjunto(lotes);
            string idLote = lotes.Count == 1 ? lotes[0].Nombre : $"{lotes[0].Nombre}…{lotes[lotes.Count - 1].Nombre}";

            // ---- formato y escala
            FormatoIso f; Escalas.Ajuste aj;
            if (o.Formato == "AUTO") (f, aj) = Escalas.FormatoOptimo(m.Ajuste, o.Margen, o.EscalaFija > 0 ? o.EscalaFija : 5000);
            else
            {
                f = FormatoIso.Crear(o.Formato, o.Orient); var z0 = f.ZonaDibujo;
                aj = Escalas.Elegir(m.Ajuste, z0.x1 - z0.x0, z0.y1 - z0.y0, o.Margen, o.GirarVista);
            }
            if (!o.GirarVista && o.Formato == "AUTO") { var z1 = f.ZonaDibujo; aj = Escalas.Elegir(m.Ajuste, z1.x1 - z1.x0, z1.y1 - z1.y0, o.Margen, false, Escalas.Ampliadas); }
            if (o.EscalaFija > 0) aj.Escala = o.EscalaFija;

            var d = o.Datos;
            d.Lamina = idLote; d.Lamina_N = numero; d.Laminas_Total = total;
            string nombre = CadEnl.NombreUnicoLayout($"{o.PrefijoLayout}{numero:00}_{idLote}".Replace("…", "-"));

            using (doc.LockDocument())
            {
                var lm = LayoutManager.Current;
                ObjectId lid = lm.CreateLayout(nombre);
                // Activar el layout ANTES de dibujar: inicializa el papel y la ventana global (n.º 1);
                // encender una ventana gráfica en un layout no inicializado produce eNotInPaperspace.
                lm.CurrentLayout = nombre;
                using (var tr = db.TransactionManager.StartTransaction())
                {
                    CadEnl.CapasModulo(tr); CadEnl.EstilosModulo(tr);
                    var l = (Layout)tr.GetObject(lid, OpenMode.ForWrite);
                    ConfigurarImpresion(l, f);
                    var papel = (BlockTableRecord)tr.GetObject(l.BlockTableRecordId, OpenMode.ForWrite);
                    foreach (ObjectId id in papel) { var e = tr.GetObject(id, OpenMode.ForWrite); if (!(e is Viewport v0 && v0.Number == 1)) e.Erase(); }

                    var z = DisenoLamina.Zonas(f); double hB = DisenoLamina.AlturaBase(f);
                    var est = Catalogos.Membrete(o.Membrete);

                    // ---- ventana principal girada
                    var zd = z[DisenoLamina.Dibujo];
                    var vp = new Viewport { CenterPoint = CadEnl.P3(zd.Centro), Width = zd.Ancho, Height = zd.Alto };
                    CadEnl.Agregar(tr, papel, vp, CadEnl.Capa(tr, CapasEnlamine.Ventanas));
                    vp.ViewDirection = Vector3d.ZAxis;
                    vp.ViewTarget = CadEnl.P3(m.Ajuste.Centro);
                    vp.ViewCenter = Point2d.Origin;
                    vp.TwistAngle = aj.Twist;
                    vp.CustomScale = aj.CustomScale;
                    vp.On = true; vp.Locked = true;

                    // ---- ubicación (primero, porque completa departamento/provincia/distrito)
                    var estU = Catalogos.Ubicacion(o.Ubicacion);
                    string ubic = "";
                    try { ubic = PlanoUbicacion.Dibujar(tr, papel, z[DisenoLamina.Ubicacion], estU, m.Centroide, d, hB); } catch (Exception ex) { CadEnl.M("\n ! Plano de ubicación: " + ex.Message); }
                    if (string.IsNullOrWhiteSpace(d.Ubicacion) && ubic != "") d.Ubicacion = ubic;

                    // ---- membrete (bloque) + valores
                    var defM = GeneradorMembretes.Definir(tr, est, f);
                    var valores = GeneradorMembretes.Valores(d, m, aj.Escala);
                    CadEnl.Insertar(tr, papel, defM, new P2(0, 0), 1, 0, CadEnl.Capa(tr, CapasEnlamine.Membrete), valores);

                    // ---- escala gráfica
                    GrillaUtmLamina.BarraEscala(tr, papel, z[DisenoLamina.Escala], aj.Escala, hB);

                    // ---- norte auto-rotado (esquina superior derecha de la zona de dibujo)
                    var defN = GeneradorNortes.Definir(tr, Catalogos.Norte(o.Norte));
                    double tam = Math.Min(zd.Ancho, zd.Alto) * 0.11;
                    var nb = CadEnl.Insertar(tr, papel, defN, new P2(zd.X1 - tam * 0.75, zd.Y1 - tam * 0.75), tam, aj.Twist, CadEnl.Capa(tr, CapasEnlamine.Norte),
                        new Dictionary<string, string>
                        {
                            ["CONVERGENCIA"] = "γ = " + Fmt.N3(ProyeccionUtm.EsteValido(m.Centroide.X) ? ProyeccionUtm.Convergencia(m.Centroide.X, m.Centroide.Y, d.ZonaUtm) : 0) + "°",
                            ["DECLINACION"] = "δ = (indicar)", ["ZONA"] = $"UTM {d.ZonaUtm}S",
                        });

                    // ---- grilla UTM
                    if (o.Grilla) { try { GrillaUtmLamina.Dibujar(tr, papel, vp, o, hB * 0.6); } catch (Exception ex) { CadEnl.M("\n ! Grilla: " + ex.Message); } }

                    // ---- ventana secundaria del entorno
                    if (o.ViewportSecundario || estU.ViewportSecundario)
                    {
                        var zu = z[DisenoLamina.Ubicacion];
                        var cs = new Caja(zu.X0 + 2, zu.Y0 + 2, zu.X0 + zu.Ancho * 0.42, zu.Y0 + zu.Alto * 0.42);
                        PlanoUbicacion.VentanaSecundaria(tr, db, papel, cs, m.Centroide, o.EscalaSecundaria > 0 ? o.EscalaSecundaria : estU.EscalaSecundaria);
                    }

                    // ---- textos en el modelo (una sola vez por lote)
                    var modelo = (BlockTableRecord)tr.GetObject(SymbolUtilityServices.GetBlockModelSpaceId(db), OpenMode.ForWrite);
                    foreach (var lt in lotes) Rotulador12.Rotular(tr, modelo, lt.M, lt.Nombre, aj.Escala, aj.Twist, o);

                    tr.Commit();
                }
                CadEnl.Ed.Regen();
            }
            return new ResultadoLamina { Layout = nombre, Lote = idLote, Escala = aj.Escala, TwistGrados = aj.Twist * 180 / Math.PI, Formato = f.Codigo, M = m };
        }

        /// <summary>Dispositivo DWG To PDF, papel ISO a sangre completa, mm, escala 1:1.</summary>
        static void ConfigurarImpresion(Layout l, FormatoIso f)
        {
            try
            {
                var psv = PlotSettingsValidator.Current;
                psv.SetPlotConfigurationName(l, "DWG To PDF.pc3", null);
                psv.RefreshLists(l);
                var medios = psv.GetCanonicalMediaNameList(l).Cast<string>().ToList();
                string w = f.Orient == Orientacion.Horizontal ? f.Ancho.ToString("0.00", Fmt.Ci) : f.Alto.ToString("0.00", Fmt.Ci);
                string medio = medios.FirstOrDefault(mm => mm.IndexOf("full_bleed_" + f.Nombre + "_", StringComparison.OrdinalIgnoreCase) >= 0)
                            ?? medios.FirstOrDefault(mm => mm.IndexOf("_" + f.Nombre + "_", StringComparison.OrdinalIgnoreCase) >= 0);
                if (medio != null) psv.SetCanonicalMediaName(l, medio);
                psv.SetPlotPaperUnits(l, PlotPaperUnit.Millimeters);
                psv.SetPlotRotation(l, f.Orient == Orientacion.Horizontal ? PlotRotation.Degrees000 : PlotRotation.Degrees090);
                psv.SetPlotType(l, Autodesk.AutoCAD.DatabaseServices.PlotType.Layout);
                psv.SetUseStandardScale(l, true); psv.SetStdScaleType(l, StdScaleType.StdScale1To1);
                psv.SetPlotCentered(l, false); psv.SetPlotOrigin(l, Point2d.Origin);
                try { psv.SetCurrentStyleSheet(l, "monochrome.ctb"); } catch { }
            }
            catch (Exception ex) { CadEnl.M("\n ! Configuración de impresión: " + ex.Message + " (la lámina se dibuja igual a 1:1 en mm)."); }
        }

        /// <summary>Flujo completo (una lámina con todos los lotes, o una por lote en modo masivo).</summary>
        public static List<ResultadoLamina> Ejecutar(List<LoteInfo> lotes, OpcionesEnlamine o)
        {
            var r = new List<ResultadoLamina>();
            if (lotes.Count == 0) return r;
            if (o.Lote)
                for (int i = 0; i < lotes.Count; i++)
                {
                    try { r.Add(CrearLamina(new[] { lotes[i] }, o, i + 1, lotes.Count)); }
                    catch (Exception ex) { CadEnl.M($"\n ! {lotes[i].Nombre}: {ex.Message}"); }
                }
            else r.Add(CrearLamina(lotes, o, 1, 1));
            // Zoom extensión en el último layout creado
            try { CadEnl.Doc.SendStringToExecute("_.PSPACE _.ZOOM _E ", true, false, false); } catch { }
            return r;
        }
    }

    /// <summary>
    /// "Rotación automática" de los nortes: al terminar un comando que cambió alguna ventana gráfica,
    /// los bloques ROMS_NORTE_* del layout se giran al TwistAngle de su ventana principal.
    /// </summary>
    public static class ReactorNortes
    {
        static bool _activo; static readonly HashSet<ObjectId> _layouts = new HashSet<ObjectId>();

        public static void Activar()
        {
            if (_activo) return; _activo = true;
            foreach (Autodesk.AutoCAD.ApplicationServices.Document d in AcApp.DocumentManager) Enganchar(d);
            AcApp.DocumentManager.DocumentCreated += (s, e) => Enganchar(e.Document);
        }

        static void Enganchar(Autodesk.AutoCAD.ApplicationServices.Document d)
        {
            if (d == null) return;
            d.Database.ObjectModified += (s, e) =>
            {
                try { if (e.DBObject is Viewport v && !v.OwnerId.IsNull) _layouts.Add(v.OwnerId); } catch { }
            };
            d.CommandEnded += (s, e) => Sincronizar(d);
        }

        static void Sincronizar(Autodesk.AutoCAD.ApplicationServices.Document d)
        {
            if (_layouts.Count == 0) return;
            var ids = _layouts.ToList(); _layouts.Clear();
            try
            {
                using (d.LockDocument())
                using (var tr = d.Database.TransactionManager.StartTransaction())
                {
                    foreach (var bid in ids)
                    {
                        if (bid.IsErased) continue;
                        var btr = tr.GetObject(bid, OpenMode.ForRead) as BlockTableRecord;
                        if (btr == null || !btr.IsLayout) continue;
                        var l = (Layout)tr.GetObject(btr.LayoutId, OpenMode.ForRead);
                        GeneradorNortes.Sincronizar(tr, l);
                    }
                    tr.Commit();
                }
            }
            catch { }
        }
    }
}

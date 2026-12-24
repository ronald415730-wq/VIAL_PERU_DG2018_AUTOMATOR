// =====================================================================================
//  Comandos del módulo Enlamine. Cada botón de la cinta abre la MISMA ventana con todas
//  las herramientas y la vista previa en vivo, en la pestaña que corresponde al botón.
//  Las variantes "-" (p. ej. -ROMS_ENLAMINAR_AUTO) trabajan por línea de comandos (scripts/LISP).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using BimRomsSanea.Enlamine.Cad;
using BimRomsSanea.Enlamine.Core;
using BimRomsSanea.Enlamine.Exports;
using BimRomsSanea.Enlamine.UI;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: CommandClass(typeof(BimRomsSanea.Enlamine.Comandos.ComandosEnlamine))]

namespace BimRomsSanea.Enlamine.Comandos
{
    public class ComandosEnlamine
    {
        static OpcionesEnlamine _opc;
        static OpcionesEnlamine Opc => _opc ??= ConfigEnlamine.Cargar();

        // ------------------------------------------------------------------ ventanas
        static void Ventana(PestanaEnlamine pestana, bool preseleccionar = true)
        {
            if (!App.ExigirLicencia()) return;
            ReactorNortes.Activar();
            try
            {
                List<LoteInfo> lotes = new List<LoteInfo>();
                if (preseleccionar)
                {
                    var pre = CadEnl.Ed.SelectImplied();
                    if (pre.Status == PromptStatus.OK) lotes = Enlaminador.LeerLotes(pre.Value.GetObjectIds(), Opc.PrefijoLote);
                }
                var w = new EnlamineMembretesWindow(Opc, lotes, pestana);
                AcApp.ShowModalWindow(AcApp.MainWindow.Handle, w, false);
                if (!w.Aceptado) return;
                ConfigEnlamine.Guardar(Opc);
                Procesar(w.Lotes);
            }
            catch (System.Exception ex) { CadEnl.M("\n[Enlamine] " + ex.Message); }
        }

        static void Procesar(List<LoteInfo> lotes)
        {
            var r = Enlaminador.Ejecutar(lotes, Opc);
            foreach (var x in r)
                CadEnl.M($"\n  ✔ {x.Layout} · {x.Formato} · ESC 1/{x.Escala} · giro {Fmt.N3(x.TwistGrados)}° · área {Fmt.N3(x.M.Area)} m²");
            CadEnl.M($"\n[Enlamine] {r.Count} lámina(s) creadas. {Autor.Firma}");
            if (r.Count == 0) return;
            if (Opc.ExportarPdf) try { CadEnl.M("\n  PDF: " + ExportadorPdf.Publicar(r.Select(x => x.Layout).ToList(), true)); } catch (System.Exception ex) { CadEnl.M("\n  ! PDF: " + ex.Message); }
            if (Opc.ExportarExcel) try { CadEnl.M("\n  Excel: " + SincronizadorExcel.Exportar()); } catch (System.Exception ex) { CadEnl.M("\n  ! Excel: " + ex.Message); }
        }

        [CommandMethod("BIM_ROMS", "ROMS_ENLAMINAR_AUTO", CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Session)]
        public void EnlaminarAuto() => Ventana(PestanaEnlamine.Poligonales);

        [CommandMethod("BIM_ROMS", "ROMS_MEMBRETE_12", CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Session)]
        public void Membrete12() => Ventana(PestanaEnlamine.Membrete);

        [CommandMethod("BIM_ROMS", "ROMS_NORTE_12", CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Session)]
        public void Norte12() => Ventana(PestanaEnlamine.Norte);

        [CommandMethod("BIM_ROMS", "ROMS_UBICACION_12", CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Session)]
        public void Ubicacion12() => Ventana(PestanaEnlamine.Ubicacion);

        [CommandMethod("BIM_ROMS", "ROMS_TEXTOS_12", CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Session)]
        public void Textos12() => Ventana(PestanaEnlamine.Textos);

        [CommandMethod("BIM_ROMS", "ROMS_GRILLA_UTM_VP", CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Session)]
        public void GrillaVentana() => Ventana(PestanaEnlamine.Grilla);

        [CommandMethod("BIM_ROMS", "ROMS_ENLAMINE_PROYECTO", CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Session)]
        public void DatosProyecto() => Ventana(PestanaEnlamine.Proyecto);

        [CommandMethod("BIM_ROMS", "ROMS_EXPORTAR_PDF", CommandFlags.Modal | CommandFlags.Session)]
        public void ExportarPdf() => Ventana(PestanaEnlamine.Salida, false);

        [CommandMethod("BIM_ROMS", "ROMS_ENLAMINE_EXCEL", CommandFlags.Modal | CommandFlags.Session)]
        public void Excel() => Ventana(PestanaEnlamine.Salida, false);

        // ------------------------------------------------------------------ línea de comandos (scripts / LISP)
        [CommandMethod("BIM_ROMS", "-ROMS_ENLAMINAR_AUTO", CommandFlags.Modal | CommandFlags.UsePickSet)]
        public void EnlaminarLinea()
        {
            if (!App.ExigirLicencia()) return;
            ReactorNortes.Activar();
            var ko = new PromptKeywordOptions("\nSeleccionar [Objetos/Capas] <Objetos>: ") { AllowNone = true };
            ko.Keywords.Add("Objetos"); ko.Keywords.Add("Capas");
            var k = CadEnl.Ed.GetKeywords(ko); if (k.Status == PromptStatus.Cancel) return;
            var ids = CadEnl.SeleccionarLotes(Opc.CapasSeleccion, k.StringResult == "Capas");
            var lotes = Enlaminador.LeerLotes(ids, Opc.PrefijoLote);
            if (lotes.Count == 0) { CadEnl.M("\nNo hay polilíneas cerradas válidas."); return; }
            var mo = new PromptKeywordOptions($"\n{lotes.Count} lote(s). Modo [Una/Masivo] <{(Opc.Lote ? "Masivo" : "Una")}>: ") { AllowNone = true };
            mo.Keywords.Add("Una"); mo.Keywords.Add("Masivo");
            var m = CadEnl.Ed.GetKeywords(mo); if (m.Status == PromptStatus.Cancel) return;
            if (m.Status == PromptStatus.OK && m.StringResult != "") Opc.Lote = m.StringResult == "Masivo";
            Procesar(lotes);
        }

        [CommandMethod("BIM_ROMS", "ROMS_NORTE_SINCRONIZAR", CommandFlags.Modal)]
        public void SincronizarNortes()
        {
            if (!App.ExigirLicencia()) return;
            CadEnl.M($"\n[Enlamine] Nortes girados según la ventana: {ComandosEnlamineAcciones.SincronizarNortes()}");
        }

        [CommandMethod("BIM_ROMS", "-ROMS_EXPORTAR_PDF", CommandFlags.Modal)]
        public void PdfLinea()
        {
            if (!App.ExigirLicencia()) return;
            try { CadEnl.M("\n[Enlamine] PDF: " + ExportadorPdf.Publicar(ExportadorPdf.Layouts(), true)); }
            catch (System.Exception ex) { CadEnl.M("\n[Enlamine] " + ex.Message); }
        }

        [CommandMethod("BIM_ROMS", "ROMS_ENLAMINE_DESDE_EXCEL", CommandFlags.Modal)]
        public void DesdeExcel()
        {
            if (!App.ExigirLicencia()) return;
            var od = new Autodesk.AutoCAD.Windows.OpenFileDialog("Control de láminas (Excel)", SincronizadorExcel.RutaPorDefecto(), "xlsx", "BIM_ROMS_Enlamine", Autodesk.AutoCAD.Windows.OpenFileDialog.OpenFileDialogFlags.AllowAnyExtension);
            if (od.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
            try { CadEnl.M($"\n[Enlamine] Atributos actualizados: {SincronizadorExcel.Importar(od.Filename)}"); }
            catch (System.Exception ex) { CadEnl.M("\n[Enlamine] " + ex.Message); }
        }
    }

    /// <summary>Acciones compartidas por comandos y ventana.</summary>
    public static class ComandosEnlamineAcciones
    {
        public static int SincronizarNortes()
        {
            int n = 0;
            using (CadEnl.Doc.LockDocument())
            using (var tr = CadEnl.Db.TransactionManager.StartTransaction())
            {
                var d = (DBDictionary)tr.GetObject(CadEnl.Db.LayoutDictionaryId, OpenMode.ForRead);
                foreach (DBDictionaryEntry e in d)
                {
                    var l = (Layout)tr.GetObject(e.Value, OpenMode.ForRead);
                    if (!l.ModelType) n += GeneradorNortes.Sincronizar(tr, l);
                }
                tr.Commit();
            }
            CadEnl.Ed.Regen();
            return n;
        }
    }
}

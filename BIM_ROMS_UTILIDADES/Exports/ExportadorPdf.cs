// =====================================================================================
//  Exportación a PDF (DWG To PDF.pc3) de las láminas a C:\BIM_ROMS_UTILIDADES\Planos_PDF\
//  Un PDF multipágina o un PDF por lámina.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.PlottingServices;
using Autodesk.AutoCAD.Publishing;
using BimRomsSanea.Enlamine.Cad;
using BimRomsSanea.Enlamine.Core;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace BimRomsSanea.Enlamine.Exports
{
    public static class ExportadorPdf
    {
        public static List<string> Layouts(Func<string, bool> filtro = null)
        {
            var r = new List<(int orden, string n)>();
            using (var tr = CadEnl.Db.TransactionManager.StartTransaction())
            {
                var d = (DBDictionary)tr.GetObject(CadEnl.Db.LayoutDictionaryId, OpenMode.ForRead);
                foreach (DBDictionaryEntry e in d)
                {
                    var l = (Layout)tr.GetObject(e.Value, OpenMode.ForRead);
                    if (!l.ModelType && (filtro == null || filtro(l.LayoutName))) r.Add((l.TabOrder, l.LayoutName));
                }
                tr.Commit();
            }
            return r.OrderBy(x => x.orden).Select(x => x.n).ToList();
        }

        /// <summary>Publica los layouts. Devuelve la ruta del PDF (o de la carpeta si son varios).</summary>
        public static string Publicar(IList<string> layouts, bool multipagina = true)
        {
            var doc = CadEnl.Doc;
            if (layouts == null || layouts.Count == 0) throw new InvalidOperationException("No hay láminas para exportar.");
            if (string.IsNullOrEmpty(doc.Database.Filename) || !File.Exists(doc.Name))
                throw new InvalidOperationException("Guarde el dibujo antes de exportar a PDF.");
            string carpeta = RutasEnlamine.Asegurar(RutasEnlamine.PlanosPdf);
            string baseNom = Path.GetFileNameWithoutExtension(doc.Name);
            string pdf = Path.Combine(carpeta, $"{baseNom}_{DateTime.Now:yyyyMMdd_HHmm}.pdf");

            var col = new DsdEntryCollection();
            foreach (var n in layouts) col.Add(new DsdEntry { DwgName = doc.Name, Layout = n, Title = n, Nps = "", NpsSourceDwg = "" });
            using (var dsd = new DsdData())
            {
                dsd.SetDsdEntryCollection(col);
                dsd.ProjectPath = carpeta + Path.DirectorySeparatorChar; dsd.LogFilePath = Path.ChangeExtension(pdf, ".log");
                dsd.SheetType = multipagina ? SheetType.MultiPdf : SheetType.SinglePdf;
                dsd.NoOfCopies = 1; dsd.DestinationName = pdf; dsd.IsHomogeneous = false; dsd.PromptForDwfName = false;
                dsd.SheetSetName = "BIM_ROMS_ENLAMINE";
                string dsdFile = Path.ChangeExtension(pdf, ".dsd");
                dsd.WriteDsd(dsdFile);
                File.WriteAllText(dsdFile, File.ReadAllText(dsdFile).Replace("PromptForDwfName=TRUE", "PromptForDwfName=FALSE"));
                dsd.ReadDsd(dsdFile);
                object bg = AcApp.GetSystemVariable("BACKGROUNDPLOT");
                AcApp.SetSystemVariable("BACKGROUNDPLOT", 0);
                try
                {
                    var pc = PlotConfigManager.SetCurrentConfig("DWG To PDF.pc3");
                    AcApp.Publisher.PublishExecute(dsd, pc);
                }
                finally { AcApp.SetSystemVariable("BACKGROUNDPLOT", bg); try { File.Delete(dsdFile); } catch { } }
            }
            return multipagina ? pdf : carpeta;
        }
    }
}

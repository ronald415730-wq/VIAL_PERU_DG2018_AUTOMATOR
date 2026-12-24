// =====================================================================================
//  Sincronización bidireccional con Excel (ClosedXML, sin Office):
//   · Exportar: una fila por lámina con layout, lote, escala, giro, formato, métricas y atributos del membrete.
//   · Importar: los cambios de la hoja (atributos) se escriben de vuelta en el membrete de cada layout.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using BimRomsSanea.Enlamine.Cad;
using BimRomsSanea.Enlamine.Core;
using ClosedXML.Excel;

namespace BimRomsSanea.Enlamine.Exports
{
    public static class SincronizadorExcel
    {
        public const string Hoja = "LAMINAS_ROMS";
        static readonly string[] Fijas = { "N°", "LAYOUT", "BLOQUE MEMBRETE", "ESCALA 1/E", "GIRO VISTA (°)" };

        public static string RutaPorDefecto()
        {
            string dwg = Path.GetFileNameWithoutExtension(CadEnl.Doc.Name);
            return Path.Combine(RutasEnlamine.Asegurar(RutasEnlamine.Excel), $"CONTROL_ENLAMINE_{dwg}.xlsx");
        }

        /// <summary>Exporta todos los layouts que contienen un membrete ROMS_MBR_*.</summary>
        public static string Exportar(string ruta = null)
        {
            ruta ??= RutaPorDefecto();
            var filas = new List<(string layout, string bloque, double esc, double giro, Dictionary<string, string> at)>();
            var tags = new List<string>();
            using (var tr = CadEnl.Db.TransactionManager.StartTransaction())
            {
                foreach (var (l, br, vp) in Membretes(tr))
                {
                    var at = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (ObjectId id in br.AttributeCollection)
                    {
                        var a = (AttributeReference)tr.GetObject(id, OpenMode.ForRead);
                        at[a.Tag] = a.IsMTextAttribute ? a.MTextAttribute.Text : a.TextString;
                        if (!tags.Contains(a.Tag, StringComparer.OrdinalIgnoreCase)) tags.Add(a.Tag);
                    }
                    filas.Add((l.LayoutName, CadEnl.NombreBloque(tr, br), vp != null && vp.CustomScale > 0 ? 1000.0 / vp.CustomScale : 0,
                        vp != null ? vp.TwistAngle * 180 / Math.PI : 0, at));
                }
                tr.Commit();
            }
            using (var wb = File.Exists(ruta) ? new XLWorkbook(ruta) : new XLWorkbook())
            {
                var ws = wb.Worksheets.FirstOrDefault(w => w.Name == Hoja) ?? wb.AddWorksheet(Hoja);
                ws.Clear();
                for (int c = 0; c < Fijas.Length; c++) ws.Cell(1, c + 1).Value = Fijas[c];
                for (int t = 0; t < tags.Count; t++) ws.Cell(1, Fijas.Length + t + 1).Value = tags[t];
                var h = ws.Range(1, 1, 1, Fijas.Length + tags.Count);
                h.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E3A8A"); h.Style.Font.FontColor = XLColor.White; h.Style.Font.Bold = true;
                int f = 2;
                foreach (var x in filas)
                {
                    ws.Cell(f, 1).Value = f - 1; ws.Cell(f, 2).Value = x.layout; ws.Cell(f, 3).Value = x.bloque;
                    ws.Cell(f, 4).Value = Math.Round(x.esc, 0); ws.Cell(f, 5).Value = Math.Round(x.giro, 3);
                    ws.Cell(f, 5).Style.NumberFormat.Format = "0.000";
                    for (int t = 0; t < tags.Count; t++) if (x.at.TryGetValue(tags[t], out var v)) ws.Cell(f, Fijas.Length + t + 1).Value = v;
                    f++;
                }
                ws.Range(1, 1, 1, 5).Style.Fill.BackgroundColor = XLColor.FromHtml("#B45309");
                ws.SheetView.FreezeRows(1); ws.SheetView.FreezeColumns(2); ws.Columns().AdjustToContents(8, 50);
                var info = wb.Worksheets.FirstOrDefault(w => w.Name == "LEEME") ?? wb.AddWorksheet("LEEME");
                info.Cell(1, 1).Value = "CONTROL DE LÁMINAS · " + Autor.Modulo;
                info.Cell(2, 1).Value = "Edite las columnas de atributos (a la derecha de GIRO VISTA) y ejecute ROMS_ENLAMINE_DESDE_EXCEL.";
                info.Cell(3, 1).Value = "Las columnas naranjas son informativas (no se escriben de vuelta).";
                info.Cell(5, 1).Value = Autor.Firma + " · " + Autor.Contacto;
                wb.SaveAs(ruta);
            }
            return ruta;
        }

        /// <summary>Escribe los atributos de la hoja en los membretes. Devuelve atributos actualizados.</summary>
        public static int Importar(string ruta)
        {
            var datos = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            using (var wb = new XLWorkbook(ruta))
            {
                var ws = wb.Worksheets.FirstOrDefault(w => w.Name == Hoja) ?? wb.Worksheet(1);
                int ult = ws.LastColumnUsed()?.ColumnNumber() ?? Fijas.Length;
                int ultF = ws.LastRowUsed()?.RowNumber() ?? 1;
                for (int r = 2; r <= ultF; r++)
                {
                    string lay = ws.Cell(r, 2).GetString().Trim(); if (lay == "") continue;
                    var at = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    for (int c = Fijas.Length + 1; c <= ult; c++) { string tag = ws.Cell(1, c).GetString().Trim(); if (tag != "") at[tag] = ws.Cell(r, c).GetString(); }
                    datos[lay] = at;
                }
            }
            int n = 0;
            using (CadEnl.Doc.LockDocument())
            using (var tr = CadEnl.Db.TransactionManager.StartTransaction())
            {
                foreach (var (l, br, _) in Membretes(tr))
                {
                    if (!datos.TryGetValue(l.LayoutName, out var at)) continue;
                    foreach (ObjectId id in br.AttributeCollection)
                    {
                        var a = (AttributeReference)tr.GetObject(id, OpenMode.ForRead);
                        if (!at.TryGetValue(a.Tag, out var v)) continue;
                        string actual = a.IsMTextAttribute ? a.MTextAttribute.Text : a.TextString;
                        if (actual == v) continue;
                        a.UpgradeOpen(); CadEnl.Valor(a, v); n++;
                    }
                }
                tr.Commit();
            }
            CadEnl.Ed.Regen();
            return n;
        }

        static IEnumerable<(Layout l, BlockReference br, Viewport vp)> Membretes(Transaction tr)
        {
            var d = (DBDictionary)tr.GetObject(CadEnl.Db.LayoutDictionaryId, OpenMode.ForRead);
            foreach (DBDictionaryEntry e in d)
            {
                var l = (Layout)tr.GetObject(e.Value, OpenMode.ForRead);
                if (l.ModelType) continue;
                var btr = (BlockTableRecord)tr.GetObject(l.BlockTableRecordId, OpenMode.ForRead);
                BlockReference mbr = null; Viewport vp = null; double area = 0;
                foreach (ObjectId id in btr)
                {
                    var o = tr.GetObject(id, OpenMode.ForRead);
                    if (o is BlockReference br && CadEnl.NombreBloque(tr, br).StartsWith("ROMS_MBR_", StringComparison.OrdinalIgnoreCase)) mbr = br;
                    else if (o is Viewport v && v.Number != 1 && !GeneradorNortes.EsSecundaria(v) && v.Width * v.Height > area) { vp = v; area = v.Width * v.Height; }
                }
                if (mbr != null) yield return (l, mbr, vp);
            }
        }
    }
}

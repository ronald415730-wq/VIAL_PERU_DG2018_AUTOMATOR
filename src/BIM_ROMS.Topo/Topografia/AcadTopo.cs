// =====================================================================================
//  Utilidades AutoCAD de BIM_ROMS Topografía: capas a colores, estilos de texto y cota,
//  achurados, marcas XData, lectura de polilíneas y puntos, cuadros (Table) y Excel.
//  Solo usa la API de AutoCAD (funciona en AutoCAD y en Civil 3D, 2024 a 2027).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using FontDescriptor = Autodesk.AutoCAD.GraphicsInterface.FontDescriptor;
using ClosedXML.Excel;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using AcColor = Autodesk.AutoCAD.Colors.Color;
using ColorMethod = Autodesk.AutoCAD.Colors.ColorMethod;

namespace VialPeru.Plugin.Topo
{
    /// <summary>Un punto topográfico leído del dibujo (COGO, punto, vértice, bloque o círculo).</summary>
    public sealed class PuntoTopo
    {
        public string Nombre { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public string Descripcion { get; set; } = "";
    }

    /// <summary>Datos de una tabla para el dibujo y para Excel.</summary>
    public sealed class DatosTabla
    {
        public string Hoja { get; set; }
        public string Titulo { get; set; }
        public string[] Cabecera { get; set; }
        public List<string[]> Filas { get; set; } = new List<string[]>();
        public List<string> Pies { get; set; } = new List<string>();
        /// <summary>Color ACI del texto de cada columna.</summary>
        public short[] Colores { get; set; }
        /// <summary>Fondo de la fila del título y de la cabecera (ACI); fuente del cuadro (null = Arial).</summary>
        public short FondoTitulo { get; set; } = 250;
        public short FondoCabecera { get; set; } = 5;
        public string Fuente { get; set; }
    }

    public static class AcadTopo
    {
        public const string App = "BR_TOPO";
        public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Capas de BIM_ROMS con su color ACI.</summary>
        public static readonly Dictionary<string, short> Capas = new Dictionary<string, short>
        {
            ["BR-TOPO-POLIGONAL"] = 4, ["BR-TOPO-VERTICE"] = 1, ["BR-TOPO-VERTICE-TXT"] = 2,
            ["BR-TOPO-DISTANCIA"] = 3, ["BR-TOPO-ANGULO"] = 6, ["BR-TOPO-ACHURADO"] = 30,
            ["BR-TOPO-AREA"] = 5, ["BR-TOPO-CUADRO"] = 7, ["BR-TOPO-CURVA"] = 141,
            ["BR-TOPO-COMPENSADA"] = 3, ["BR-TOPO-REPLANTEO"] = 8,
            ["BR-CARTO-GRILLA"] = 8, ["BR-CARTO-GRILLA-TXT"] = 7, ["BR-CARTO-NORTE"] = 1,
            ["BR-CARTO-ESCALA"] = 7, ["BR-CARTO-LEYENDA"] = 7, ["BR-CARTO-MARCO"] = 7, ["BR-VIEWPORT"] = 8,
            ["BR-PTO"] = 1, ["BR-PTO-NUM"] = 2, ["BR-PTO-COTA"] = 3, ["BR-PTO-DESC"] = 4,
        };

        public static Document Doc => AcApp.DocumentManager.MdiActiveDocument
            ?? throw new InvalidOperationException("No hay un dibujo abierto.");
        public static Database Db => Doc.Database;
        public static Editor Ed => Doc.Editor;
        public static AcColor Aci(short c) => AcColor.FromColorIndex(ColorMethod.ByAci, c);

        // =====================================================================
        //  Capas y estilos
        // =====================================================================
        public static ObjectId Capa(Transaction tr, string nombre, short? color = null, bool imprimible = true)
        {
            var lt = (LayerTable)tr.GetObject(Db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(nombre)) return lt[nombre];
            lt.UpgradeOpen();
            short c = color ?? ConfigTopo.Actual.ColorCapa(nombre, Capas.TryGetValue(nombre, out short x) ? x : (short)7);
            var ltr = new LayerTableRecord { Name = nombre, Color = Aci(c), IsPlottable = imprimible };
            ObjectId id = lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
            return id;
        }

        public static ObjectId EstiloTexto(Transaction tr, string nombre, string fuente, bool negrita = false)
        {
            var tt = (TextStyleTable)tr.GetObject(Db.TextStyleTableId, OpenMode.ForRead);
            if (tt.Has(nombre)) return tt[nombre];
            tt.UpgradeOpen();
            var r = new TextStyleTableRecord { Name = nombre, Font = new FontDescriptor(fuente, negrita, false, 0, 0), TextSize = 0 };
            ObjectId id = tt.Add(r);
            tr.AddNewlyCreatedDBObject(r, true);
            return id;
        }

        public static ObjectId Arial(Transaction tr) => EstiloTexto(tr, "BR_ARIAL", "Arial");
        public static ObjectId ArialBlack(Transaction tr) => EstiloTexto(tr, "BR_ARIAL_BLACK", "Arial Black");

        /// <summary>Crea o actualiza un estilo de cota con la configuración indicada.</summary>
        public static ObjectId EstiloCota(Transaction tr, string nombre, Action<DimStyleTableRecord> config)
        {
            var dt = (DimStyleTable)tr.GetObject(Db.DimStyleTableId, OpenMode.ForRead);
            DimStyleTableRecord r;
            ObjectId id;
            if (dt.Has(nombre)) { id = dt[nombre]; r = (DimStyleTableRecord)tr.GetObject(id, OpenMode.ForWrite); }
            else
            {
                r = new DimStyleTableRecord { Name = nombre };
                dt.UpgradeOpen();
                id = dt.Add(r);
                tr.AddNewlyCreatedDBObject(r, true);
            }
            r.Dimtxsty = Arial(tr);
            r.Dimscale = 1;
            r.Dimtih = false; r.Dimtoh = false;     // texto alineado con la cota
            r.Dimtix = true;
            r.Dimzin = 0; r.Dimazin = 0;
            r.Dimclrt = Aci(256); r.Dimclrd = Aci(256); r.Dimclre = Aci(256);   // PorCapa
            config(r);
            return id;
        }

        // =====================================================================
        //  Entidades, marcas XData y achurados
        // =====================================================================
        public static BlockTableRecord Modelo(Transaction tr)
        {
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            return (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
        }

        public static void RegistrarApp(Transaction tr)
        {
            var rat = (RegAppTable)tr.GetObject(Db.RegAppTableId, OpenMode.ForRead);
            if (rat.Has(App)) return;
            rat.UpgradeOpen();
            var r = new RegAppTableRecord { Name = App };
            rat.Add(r);
            tr.AddNewlyCreatedDBObject(r, true);
        }

        /// <summary>Agrega la entidad al bloque, en la capa indicada y marcada con el handle de su objeto de origen.</summary>
        public static T Agregar<T>(Transaction tr, BlockTableRecord btr, T e, string capa, string origen = null) where T : Entity
        {
            e.SetDatabaseDefaults();
            Capa(tr, capa);
            e.Layer = capa;
            btr.AppendEntity(e);
            tr.AddNewlyCreatedDBObject(e, true);
            if (!string.IsNullOrEmpty(origen))
            {
                RegistrarApp(tr);
                e.XData = new ResultBuffer(new TypedValue((int)DxfCode.ExtendedDataRegAppName, App), new TypedValue((int)DxfCode.ExtendedDataAsciiString, origen));
            }
            return e;
        }

        /// <summary>Borra las anotaciones creadas antes para esos objetos (misma marca XData).</summary>
        public static int BorrarAnotaciones(Transaction tr, ICollection<string> origenes)
        {
            if (origenes.Count == 0) return 0;
            int n = 0;
            foreach (ObjectId id in Modelo(tr))
            {
                if (id.IsErased) continue;
                var e = tr.GetObject(id, OpenMode.ForRead) as Entity;
                var rb = e?.GetXDataForApplication(App);
                if (rb == null) continue;
                var v = rb.AsArray();
                if (v.Length > 1 && origenes.Contains(Convert.ToString(v[1].Value, Inv))) { e.UpgradeOpen(); e.Erase(); n++; }
            }
            return n;
        }

        /// <summary>Achurado por contorno de puntos (cerrado) con abultamientos opcionales.</summary>
        public static Hatch Achurar(Transaction tr, BlockTableRecord btr, IList<Point2d> contorno, IList<double> bultos,
            string patron, double escala, short color, int transparencia, string capa, string origen)
        {
            var pts = new Point2dCollection();
            var bul = new DoubleCollection();
            for (int i = 0; i < contorno.Count; i++) { pts.Add(contorno[i]); bul.Add(bultos == null ? 0 : bultos[i]); }
            if (contorno[0].GetDistanceTo(contorno[contorno.Count - 1]) > 1e-9) { pts.Add(contorno[0]); bul.Add(0); }
            var h = new Hatch();
            Agregar(tr, btr, h, capa, origen);
            string p = string.IsNullOrWhiteSpace(patron) ? "SOLID" : patron.Trim().ToUpperInvariant();
            if (p != "SOLID") h.PatternScale = escala <= 0 ? 1 : escala;
            h.SetHatchPattern(HatchPatternType.PreDefined, p);
            h.Associative = false;
            h.Color = Aci(color);
            if (transparencia > 0) h.Transparency = new Autodesk.AutoCAD.Colors.Transparency((byte)Math.Round(255 * (1 - Math.Min(90, transparencia) / 100.0)));
            h.AppendLoop(HatchLoopTypes.Polyline | HatchLoopTypes.External, pts, bul);
            h.EvaluateHatch(true);
            return h;
        }

        public static Hatch AchurarCirculo(Transaction tr, BlockTableRecord btr, Point2d c, double r, short color, string capa, string origen)
            => Achurar(tr, btr, new[] { new Point2d(c.X - r, c.Y), new Point2d(c.X + r, c.Y), new Point2d(c.X - r, c.Y) },
                       new[] { 1.0, 1.0, 0.0 }, "SOLID", 1, color, 0, capa, origen);

        public static DBText Texto(Transaction tr, BlockTableRecord btr, string s, Point3d p, double h, ObjectId estilo,
            string capa, string origen = null, double rot = 0, AttachmentPoint just = AttachmentPoint.MiddleCenter)
        {
            var t = new DBText { TextString = s, Height = h, TextStyleId = estilo, Rotation = rot, Position = p };
            if (just != AttachmentPoint.BaseLeft) { t.Justify = just; t.AlignmentPoint = p; }
            Agregar(tr, btr, t, capa, origen);
            if (just != AttachmentPoint.BaseLeft) t.AdjustAlignment(Db);
            return t;
        }

        public static Polyline Rectangulo(double x, double y, double w, double h)
        {
            var pl = new Polyline();
            pl.AddVertexAt(0, new Point2d(x, y), 0, 0, 0);
            pl.AddVertexAt(1, new Point2d(x + w, y), 0, 0, 0);
            pl.AddVertexAt(2, new Point2d(x + w, y + h), 0, 0, 0);
            pl.AddVertexAt(3, new Point2d(x, y + h), 0, 0, 0);
            pl.Closed = true;
            return pl;
        }

        // =====================================================================
        //  Lectura de polilíneas y puntos
        // =====================================================================
        /// <summary>Vértices (X, Y) de una polilínea 2D, LW o 3D. Quita el vértice final repetido y lo marca como cerrada.</summary>
        public static List<(double X, double Y)> Vertices(Transaction tr, Curve c, out bool cerrada, List<double> z = null)
        {
            var v = new List<(double X, double Y)>();
            cerrada = false;
            void Add(Point3d p) { v.Add((p.X, p.Y)); z?.Add(p.Z); }
            switch (c)
            {
                case Polyline pl:
                    for (int i = 0; i < pl.NumberOfVertices; i++) Add(pl.GetPoint3dAt(i));
                    cerrada = pl.Closed;
                    break;
                case Polyline2d p2:
                    foreach (ObjectId id in p2) { var vx = (Vertex2d)tr.GetObject(id, OpenMode.ForRead); if (vx.VertexType != Vertex2dType.SplineControlVertex) Add(vx.Position); }
                    cerrada = p2.Closed;
                    break;
                case Polyline3d p3:
                    foreach (ObjectId id in p3) { var vx = (PolylineVertex3d)tr.GetObject(id, OpenMode.ForRead); if (vx.VertexType != Vertex3dType.ControlVertex) Add(vx.Position); }
                    cerrada = p3.Closed;
                    break;
                default: throw new InvalidOperationException("El objeto no es una polilínea.");
            }
            if (v.Count > 2 && Topografia.Distancia(v[0], v[v.Count - 1]) < 1e-6)
            {
                v.RemoveAt(v.Count - 1);
                z?.RemoveAt(z.Count - 1);
                cerrada = true;
            }
            return v;
        }

        /// <summary>Puntos de los objetos seleccionados: COGO (Civil 3D), puntos, vértices, bloques y círculos.</summary>
        public static List<PuntoTopo> Puntos(Transaction tr, IEnumerable<ObjectId> ids)
        {
            var r = new List<PuntoTopo>();
            int n = 1;
            foreach (ObjectId id in ids)
            {
                var e = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (e == null) continue;
                if (e.GetType().Name == "CogoPoint")
                {
                    var t = e.GetType();
                    double Prop(string p) => Convert.ToDouble(t.GetProperty(p)?.GetValue(e, null) ?? 0.0, Inv);
                    double zc = Prop("Elevation");
                    r.Add(new PuntoTopo
                    {
                        Nombre = Convert.ToString(t.GetProperty("PointNumber")?.GetValue(e, null), Inv),
                        X = Prop("Easting"), Y = Prop("Northing"), Z = double.IsNaN(zc) ? 0 : zc,
                        Descripcion = Convert.ToString(t.GetProperty("RawDescription")?.GetValue(e, null), Inv) ?? "",
                    });
                    continue;
                }
                switch (e)
                {
                    case DBPoint p: r.Add(new PuntoTopo { Nombre = "P" + n++, X = p.Position.X, Y = p.Position.Y, Z = p.Position.Z }); break;
                    case Circle ci: r.Add(new PuntoTopo { Nombre = "P" + n++, X = ci.Center.X, Y = ci.Center.Y, Z = ci.Center.Z }); break;
                    case BlockReference br:
                        string nom = null, desc = "";
                        foreach (ObjectId aid in br.AttributeCollection)
                        {
                            var a = (AttributeReference)tr.GetObject(aid, OpenMode.ForRead);
                            string tag = a.Tag.ToUpperInvariant();
                            if (nom == null && (tag.Contains("PUNTO") || tag.Contains("NUM") || tag == "P" || tag == "ID")) nom = a.TextString;
                            else if (tag.Contains("DESC") || tag.Contains("COD")) desc = a.TextString;
                        }
                        r.Add(new PuntoTopo { Nombre = string.IsNullOrWhiteSpace(nom) ? "P" + n++ : nom, X = br.Position.X, Y = br.Position.Y, Z = br.Position.Z, Descripcion = desc });
                        break;
                    case Curve c when c is Polyline || c is Polyline2d || c is Polyline3d:
                        var zs = new List<double>();
                        var vs = Vertices(tr, c, out _, zs);
                        for (int i = 0; i < vs.Count; i++)
                            r.Add(new PuntoTopo { Nombre = ConfigTopo.Actual.PrefijoVertice + (ConfigTopo.Actual.NumeroInicial + i), X = vs[i].X, Y = vs[i].Y, Z = zs[i] });
                        break;
                }
            }
            return r;
        }

        public static ObjectId[] Seleccionar(string mensaje, params string[] tipos)
        {
            var opt = new PromptSelectionOptions { MessageForAdding = mensaje };
            var filtro = new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, string.Join(",", tipos)) });
            var r = Ed.GetSelection(opt, filtro);
            return r.Status == PromptStatus.OK ? r.Value.GetObjectIds() : new ObjectId[0];
        }

        // =====================================================================
        //  Formato de números
        // =====================================================================
        public static string F(double v, int dec) => v.ToString("N" + dec, Inv);    // con separador de miles
        public static string Fx(double v, int dec) => v.ToString("F" + dec, Inv);   // sin separador

        // =====================================================================
        //  Cuadros (Table de AutoCAD)
        // =====================================================================
        /// <summary>Dibuja la tabla con su esquina superior izquierda en <paramref name="pos"/>. Devuelve (ancho, alto).</summary>
        public static (double Ancho, double Alto) DibujarTabla(Transaction tr, BlockTableRecord btr, DatosTabla d, Point3d pos, double h)
        {
            int nc = d.Cabecera.Length;
            int nr = 2 + d.Filas.Count + d.Pies.Count;
            var t = new Table { TableStyle = Db.Tablestyle, Position = pos };
            t.SetSize(nr, nc);
            ObjectId estilo = string.IsNullOrWhiteSpace(d.Fuente) ? Arial(tr) : modEstiloPoligonal.EstiloFuente(tr, d.Fuente);
            double alto = h * 2.2;
            var anchos = new double[nc];
            for (int c = 0; c < nc; c++)
            {
                int largo = d.Cabecera[c].Length;
                foreach (var f in d.Filas) largo = Math.Max(largo, (f[c] ?? "").Length);
                anchos[c] = largo * h * 0.82 + h * 2;
            }
            double total = anchos.Sum();
            double minTitulo = d.Titulo.Length * h * 1.0 + h * 2;
            if (total < minTitulo) { double k = minTitulo / total; for (int c = 0; c < nc; c++) anchos[c] *= k; total = minTitulo; }

            void Celda(int r, int c, string s, short color, bool fondo = false, short colorFondo = 0, double factor = 1)
            {
                var cel = t.Cells[r, c];
                cel.TextString = s ?? "";
                cel.TextHeight = h * factor;
                cel.TextStyleId = estilo;
                cel.Alignment = CellAlignment.MiddleCenter;
                cel.ContentColor = Aci(color);
                if (fondo) { cel.BackgroundColor = Aci(colorFondo); cel.IsBackgroundColorNone = false; }
            }

            t.MergeCells(CellRange.Create(t, 0, 0, 0, nc - 1));
            Celda(0, 0, d.Titulo, 7, true, d.FondoTitulo, 1.15);
            for (int c = 0; c < nc; c++) Celda(1, c, d.Cabecera[c], 7, true, d.FondoCabecera);
            for (int r = 0; r < d.Filas.Count; r++)
                for (int c = 0; c < nc; c++)
                    Celda(2 + r, c, d.Filas[r][c], d.Colores != null && c < d.Colores.Length ? d.Colores[c] : (short)7);
            for (int i = 0; i < d.Pies.Count; i++)
            {
                int r = 2 + d.Filas.Count + i;
                t.MergeCells(CellRange.Create(t, r, 0, r, nc - 1));
                Celda(r, 0, d.Pies[i], 2, true, 251);
            }
            for (int c = 0; c < nc; c++) t.Columns[c].Width = anchos[c];
            for (int r = 0; r < nr; r++) t.Rows[r].Height = r == 0 ? alto * 1.2 : alto;
            Agregar(tr, btr, t, "BR-TOPO-CUADRO");
            t.GenerateLayout();
            return (total, alto * 1.2 + alto * (nr - 1));
        }

        // =====================================================================
        //  Archivos de salida y Excel
        // =====================================================================
        public static string RutaSalida(string sufijo, string extension)
        {
            string carpeta = ConfigTopo.Actual.CarpetaSalida;
            string nombre = "Dibujo";
            try
            {
                string dwg = Doc.Name;
                if (Path.IsPathRooted(dwg) && File.Exists(dwg))
                {
                    nombre = Path.GetFileNameWithoutExtension(dwg);
                    if (string.IsNullOrWhiteSpace(carpeta) || !Directory.Exists(carpeta)) carpeta = Path.GetDirectoryName(dwg);
                }
                else nombre = Path.GetFileNameWithoutExtension(dwg);
            }
            catch { /* sin documento guardado */ }
            if (string.IsNullOrWhiteSpace(carpeta) || !Directory.Exists(carpeta))
                carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "BIM_ROMS");
            Directory.CreateDirectory(carpeta);
            return Path.Combine(carpeta, $"{nombre}_{sufijo}_{DateTime.Now:yyyyMMdd_HHmmss}.{extension}");
        }

        public static void Abrir(string ruta)
        {
            try { Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true }); }
            catch (Exception ex) { Log.Info("No se pudo abrir " + ruta + ": " + ex.Message); }
        }

        /// <summary>Escribe las tablas en un libro Excel (una hoja por tabla) con colores BIM_ROMS.</summary>
        public static void Excel(string ruta, IEnumerable<DatosTabla> tablas)
        {
            using var wb = new XLWorkbook();
            var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in tablas)
            {
                string hoja = new string((d.Hoja ?? "Hoja").Where(ch => "[]*?/\\:".IndexOf(ch) < 0).ToArray());
                if (hoja.Length > 28) hoja = hoja.Substring(0, 28);
                string unico = hoja; int k = 2;
                while (!usados.Add(unico)) unico = hoja + " " + k++;
                var ws = wb.Worksheets.Add(unico);
                int nc = d.Cabecera.Length;
                ws.Cell(1, 1).Value = d.Titulo;
                ws.Range(1, 1, 1, nc).Merge().Style.Font.SetBold().Font.SetFontSize(13).Font.SetFontColor(XLColor.White)
                    .Fill.SetBackgroundColor(XLColor.FromArgb(15, 23, 42)).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                for (int c = 0; c < nc; c++) ws.Cell(2, c + 1).Value = d.Cabecera[c];
                ws.Range(2, 1, 2, nc).Style.Font.SetBold().Font.SetFontColor(XLColor.White)
                    .Fill.SetBackgroundColor(XLColor.FromArgb(30, 64, 175)).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                for (int r = 0; r < d.Filas.Count; r++)
                    for (int c = 0; c < nc; c++)
                    {
                        string s = d.Filas[r][c] ?? "";
                        var cel = ws.Cell(3 + r, c + 1);
                        if (double.TryParse(s.Replace(",", ""), NumberStyles.Float, Inv, out double v) && !s.Contains("°") && s.Length > 0)
                        { cel.Value = v; cel.Style.NumberFormat.Format = s.Contains('.') ? "#,##0." + new string('0', s.Length - s.IndexOf('.') - 1) : "#,##0"; }
                        else cel.Value = s;
                        if (r % 2 == 1) cel.Style.Fill.SetBackgroundColor(XLColor.FromArgb(241, 245, 249));
                    }
                int fila = 3 + d.Filas.Count;
                foreach (var p in d.Pies)
                {
                    ws.Cell(fila, 1).Value = p;
                    ws.Range(fila, 1, fila, nc).Merge().Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromArgb(254, 243, 199));
                    fila++;
                }
                var tabla = ws.Range(2, 1, Math.Max(2, fila - 1), nc);
                tabla.Style.Border.SetOutsideBorder(XLBorderStyleValues.Medium).Border.SetInsideBorder(XLBorderStyleValues.Thin);
                ws.Cell(fila + 1, 1).Value = $"Generado con BIM_ROMS · {Licencia.Autor} · {DateTime.Now:dd/MM/yyyy HH:mm}";
                ws.Cell(fila + 1, 1).Style.Font.SetItalic().Font.SetFontColor(XLColor.Gray);
                ws.Columns().AdjustToContents();
            }
            wb.SaveAs(ruta);
        }
    }
}

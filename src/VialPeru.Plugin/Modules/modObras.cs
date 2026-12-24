// =====================================================================================
//  MÓDULOS 11-14 · OBRAS: canales, gaviones, diques ribereños y muros de contención
//  Dibuja en Civil 3D lo que calcula VialPeru.Normativa.Obras:
//   · Punto de inserción inteligente: si se pica dentro de una VISTA DE SECCIÓN o de PERFIL,
//     lee la cota del punto, la exageración vertical y (con una superficie) la cota del terreno.
//   · Polilíneas por elemento en capas BR-OBRA-*, achurados con su patrón, etiquetas con
//     directriz (MLeader), cotas alineadas, marcadores de nivel, título y cuadro de metrados.
//   · Todo queda en un GRUPO con los parámetros guardados (Xrecord): se puede seleccionar la
//     obra, cambiar un dato (altura de la uña, ancho de corona…) y ACTUALIZARLA en su sitio.
//   · Subensamblaje: lanza CreateSubFromPline de Civil 3D con los contornos ya seleccionados.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.DatabaseServices;
using VialPeru.Normativa.Obras;
using VialPeru.Plugin.Core;
using AcColor = Autodesk.AutoCAD.Colors.Color;
using AcColorMethod = Autodesk.AutoCAD.Colors.ColorMethod;
using Entity = Autodesk.AutoCAD.DatabaseServices.Entity;
using Table = Autodesk.AutoCAD.DatabaseServices.Table;
using Material = VialPeru.Normativa.Obras.Material;

namespace VialPeru.Plugin.Modules
{
    /// <summary>Dónde y cómo se inserta la obra.</summary>
    public sealed class InfoInsercion
    {
        public Point3d Punto;
        public double FactorV = 1.0, FactorH = 1.0;
        public double? Cota, CotaTerreno;
        public string Origen = "modelo";
        public override string ToString() => Origen + (Cota.HasValue ? $" · cota {Cota:0.000}" : "") + (CotaTerreno.HasValue ? $" · terreno {CotaTerreno:0.000}" : "") + (Math.Abs(FactorV - 1) > 1e-6 ? $" · exag. vertical {FactorV:0.##}" : "");
    }

    public static class modObras
    {
        public const string App = "BIM_ROMS_OBRA";
        const string ClaveXrec = "BIM_ROMS_OBRA_PARAMETROS";

        // ------------------------------------------------------------------ inserción
        /// <summary>Pide un punto; si cae en una vista de sección/perfil lee cota, exageración y terreno.</summary>
        public static InfoInsercion PedirInsercion(string mensaje, ObjectId superficieTerreno, bool opcional = false)
        {
            var op = new PromptPointOptions("\n" + mensaje + ": ") { AllowNone = opcional };
            var r = CivilContext.Ed.GetPoint(op);
            if (r.Status == PromptStatus.None && opcional) return null;
            if (r.Status != PromptStatus.OK) throw new OperationCanceledException("Cancelado por el usuario.");
            return Analizar(r.Value, superficieTerreno);
        }

        public static InfoInsercion Analizar(Point3d p, ObjectId superficieTerreno)
        {
            var info = new InfoInsercion { Punto = p };
            CivilContext.Ejecutar("Leer punto de inserción", tr =>
            {
                var ms = CivilContext.EspacioModelo(tr);
                var clsSec = RXObject.GetClass(typeof(SectionView));
                var clsPer = RXObject.GetClass(typeof(ProfileView));
                foreach (ObjectId id in ms)
                {
                    if (id.ObjectClass != clsSec && id.ObjectClass != clsPer) continue;
                    var ent = tr.Abrir<Entity>(id);
                    Extents3d ext;
                    try { ext = ent.GeometricExtents; } catch { continue; }
                    if (p.X < ext.MinPoint.X || p.X > ext.MaxPoint.X || p.Y < ext.MinPoint.Y || p.Y > ext.MaxPoint.Y) continue;

                    if (ent is SectionView sv)
                    {
                        double off = 0, elev = 0, x2 = 0, y2 = 0, x3 = 0, y3 = 0;
                        if (!sv.FindOffsetAndElevationAtXY(p.X, p.Y, ref off, ref elev)) continue;
                        sv.FindXYAtOffsetAndElevation(off, elev + 1.0, ref x2, ref y2);
                        sv.FindXYAtOffsetAndElevation(off + 1.0, elev, ref x3, ref y3);
                        info.Cota = elev; info.FactorV = Math.Abs(y2 - p.Y) > 1e-9 ? Math.Abs(y2 - p.Y) : 1; info.FactorH = Math.Abs(x3 - p.X) > 1e-9 ? Math.Abs(x3 - p.X) : 1;
                        info.Origen = $"vista de sección '{sv.Name}' (desfase {off:0.00})";
                        if (!superficieTerreno.IsNull) info.CotaTerreno = TerrenoEnSeccion(tr, sv, off, superficieTerreno);
                        return;
                    }
                    if (ent is ProfileView pv)
                    {
                        double st = 0, elev = 0, x2 = 0, y2 = 0;
                        if (!pv.FindStationAndElevationAtXY(p.X, p.Y, ref st, ref elev)) continue;
                        pv.FindXYAtStationAndElevation(st, elev + 1.0, ref x2, ref y2);
                        info.Cota = elev; info.FactorV = Math.Abs(y2 - p.Y) > 1e-9 ? Math.Abs(y2 - p.Y) : 1;
                        info.Origen = $"vista de perfil '{pv.Name}' (prog. {st:0+000.00})";
                        return;
                    }
                }
            });
            Log.Info("Punto de inserción: " + info);
            return info;
        }

        static double? TerrenoEnSeccion(Transaction tr, SectionView sv, double desfase, ObjectId supId)
        {
            try
            {
                var sl = tr.Abrir<SampleLine>(sv.SampleLineId);
                var grupo = tr.Abrir<SampleLineGroup>(sl.GroupId);
                var alin = tr.Abrir<Alignment>(grupo.ParentAlignmentId);
                double e = 0, n = 0;
                alin.PointLocation(sl.Station, desfase, ref e, ref n);
                var sup = tr.Abrir<Autodesk.Civil.DatabaseServices.Surface>(supId);
                return sup.FindElevationAtXY(e, n);
            }
            catch { return null; }
        }

        // ------------------------------------------------------------------ dibujo
        public sealed class ResultadoDibujo { public string Grupo = ""; public List<ObjectId> Contornos = new List<ObjectId>(); public int Entidades; }

        public static ResultadoDibujo Dibujar(ParametrosObra p, InfoInsercion ins, bool cuadro = true, string grupoExistente = null)
        {
            var d = p.Generar();
            return CivilContext.Ejecutar("Dibujar " + p.TipoObra, tr =>
            {
                var db = CivilContext.Db;
                RegistrarApp(tr);
                var ms = CivilContext.EspacioModelo(tr);
                var res = new ResultadoDibujo();
                var nuevos = new ObjectIdCollection();
                double fv = ins.FactorV, fh = ins.FactorH, h = p.AlturaTexto;
                Point3d T(P2 q) => new Point3d(ins.Punto.X + q.X * fh, ins.Punto.Y + q.Y * fv, 0);
                ObjectId Agregar(Entity e) { ObjectId id = ms.AppendEntity(e); tr.AddNewlyCreatedDBObject(e, true); nuevos.Add(id); return id; }

                ObjectId lineaDiscontinua = TipoLinea(tr, "DASHED");
                // 1) elementos y achurados (primero los achurados para que las líneas queden encima)
                foreach (var el in d.Elementos.OrderBy(e => e.Material == Material.Agua ? 0 : 1))
                {
                    var est = Materiales.De(el.Material);
                    ObjectId capa = CivilContext.Capa(tr, est.Capa, est.Color);
                    var pl = new Polyline();
                    for (int i = 0; i < el.Puntos.Count; i++) { var q = T(el.Puntos[i]); pl.AddVertexAt(i, new Point2d(q.X, q.Y), 0, 0, 0); }
                    pl.Closed = el.Cerrado;
                    pl.LayerId = capa;
                    if (est.Grosor > 0) pl.LineWeight = Grosor(est.Grosor);
                    if (el.Discontinua && !lineaDiscontinua.IsNull) { pl.LinetypeId = lineaDiscontinua; pl.LinetypeScale = 0.25; }
                    ObjectId plId = Agregar(pl);
                    if (el.EsContorno) res.Contornos.Add(plId);
                    if (el.Cerrado && !string.IsNullOrEmpty(est.Patron) && el.Area > 1e-6)
                    {
                        try
                        {
                            var ha = new Hatch { LayerId = capa };
                            Agregar(ha);
                            ha.SetHatchPattern(HatchPatternType.PreDefined, est.Patron);
                            if (est.Patron != "SOLID") { ha.PatternScale = est.Escala; ha.PatternAngle = est.Angulo * Math.PI / 180; }
                            else ha.Transparency = new Autodesk.AutoCAD.Colors.Transparency((byte)150);
                            ha.Associative = true;
                            ha.AppendLoop(HatchLoopTypes.Outermost, new ObjectIdCollection { plId });
                            ha.EvaluateHatch(true);
                            ha.DrawOrderAuxiliar(tr, ms, plId);
                        }
                        catch (System.Exception ex) { Log.Info($"Achurado de '{el.Nombre}' omitido ({est.Patron}): {ex.Message}"); }
                    }
                }

                ObjectId capaTxt = CivilContext.Capa(tr, "BR-OBRA-TEXTO", 7);
                ObjectId capaCot = CivilContext.Capa(tr, "BR-OBRA-COTAS", 3);
                // 2) etiquetas con directriz
                foreach (var et in d.Etiquetas)
                {
                    try
                    {
                        var ml = new MLeader();
                        ml.SetDatabaseDefaults();
                        ml.LayerId = capaTxt;
                        ml.ContentType = ContentType.MTextContent;
                        var mt = new MText { Contents = et.Contenido, TextHeight = h, Location = T(et.Texto) };
                        mt.SetDatabaseDefaults();
                        mt.TextHeight = h;
                        ml.MText = mt;
                        int li = ml.AddLeader();
                        int ln = ml.AddLeaderLine(li);
                        ml.AddFirstVertex(ln, T(et.Punto));
                        ml.AddLastVertex(ln, T(et.Texto));
                        ml.ArrowSize = h * 0.8;
                        ml.LandingGap = h * 0.3;
                        ml.TextLocation = T(et.Texto);
                        Agregar(ml);
                    }
                    catch (System.Exception ex) { Log.Info("Etiqueta omitida: " + ex.Message); }
                }
                // 3) cotas
                foreach (var c in d.Cotas)
                {
                    var a = T(c.A); var b = T(c.B);
                    var dir = (b - a); if (dir.Length < 1e-9) continue;
                    var n = new Vector3d(-dir.Y, dir.X, 0).GetNormal();
                    double des = Math.Abs(c.Desfase) < 1e-6 ? h * 2 : c.Desfase * (Math.Abs(dir.Y) > Math.Abs(dir.X) ? fh : fv);
                    var lin = a + dir * 0.5 + n * des;
                    var dim = new AlignedDimension(a, b, lin, c.Texto ?? "", db.Dimstyle) { LayerId = capaCot };
                    dim.Dimtxt = h; dim.Dimasz = h * 0.8; dim.Dimexe = h * 0.5; dim.Dimexo = h * 0.4; dim.Dimgap = h * 0.3;
                    Agregar(dim);
                }
                // 4) niveles
                foreach (var nv in d.Niveles)
                {
                    var q = T(nv.Punto);
                    var tri = new Polyline { LayerId = nv.Agua ? CivilContext.Capa(tr, Materiales.De(Material.Agua).Capa, Materiales.De(Material.Agua).Color) : capaTxt, Closed = true };
                    tri.AddVertexAt(0, new Point2d(q.X, q.Y), 0, 0, 0);
                    tri.AddVertexAt(1, new Point2d(q.X - h * 0.6, q.Y + h * 0.9), 0, 0, 0);
                    tri.AddVertexAt(2, new Point2d(q.X + h * 0.6, q.Y + h * 0.9), 0, 0, 0);
                    Agregar(tri);
                    var tx = new DBText { TextString = nv.Texto, Height = h, Position = new Point3d(q.X + h * 0.8, q.Y + h * 1.1, 0), LayerId = capaTxt };
                    Agregar(tx);
                }
                // 5) título
                var (xmin, ymin, xmax, ymax) = d.Limites();
                var tit = new MText { Contents = "{\\L" + d.Titulo + "}\\P{\\fArial|b0;" + $"BIM_ROMS · Ing. Ronald Octavio Muro Sandoval · CIP 292149" + "}", TextHeight = h * 1.6, Location = T(new P2((xmin + xmax) / 2, ymin - 1.2 / Math.Max(1, fv))), Attachment = AttachmentPoint.TopCenter, LayerId = capaTxt };
                tit.SetDatabaseDefaults(); tit.TextHeight = h * 1.6; tit.Attachment = AttachmentPoint.TopCenter; tit.LayerId = capaTxt;
                Agregar(tit);
                // 6) cuadro de metrados y verificaciones
                if (cuadro && d.Metrados.Count > 0) Agregar(Cuadro(d, T(new P2(xmax + 1.5, ymax)), h, capaTxt));

                // 7) grupo + parámetros guardados + XData en cada entidad
                string nombreGrupo = grupoExistente ?? NombreGrupo(tr, p.TipoObra);
                var gd = tr.Abrir<DBDictionary>(db.GroupDictionaryId, OpenMode.ForWrite);
                Group g;
                if (gd.Contains(nombreGrupo)) { g = tr.Abrir<Group>(gd.GetAt(nombreGrupo), OpenMode.ForWrite); }
                else { g = new Group(d.Titulo, true); gd.SetAt(nombreGrupo, g); tr.AddNewlyCreatedDBObject(g, true); }
                g.Append(nuevos);
                GuardarParametros(tr, g, p, ins);
                foreach (ObjectId id in nuevos)
                {
                    var e = tr.Abrir<Entity>(id, OpenMode.ForWrite);
                    e.XData = new ResultBuffer(new TypedValue((int)DxfCode.ExtendedDataRegAppName, App), new TypedValue((int)DxfCode.ExtendedDataAsciiString, nombreGrupo));
                }
                res.Grupo = nombreGrupo; res.Entidades = nuevos.Count;
                Log.Info($"{d.Titulo}: {nuevos.Count} entidades en el grupo '{nombreGrupo}' ({ins}).");
                foreach (var v in d.Verificaciones) Log.Info("   " + v);
                return res;
            });
        }

        static void DrawOrderAuxiliar(this Hatch ha, Transaction tr, BlockTableRecord ms, ObjectId encima)
        {
            try
            {
                var dot = tr.Abrir<DrawOrderTable>(ms.DrawOrderTableId, OpenMode.ForWrite);
                dot.MoveToBottom(new ObjectIdCollection { ha.ObjectId });
            }
            catch { }
        }

        static Table Cuadro(DibujoObra d, Point3d pos, double h, ObjectId capa)
        {
            var filas = d.Metrados.Count + 2 + (d.Verificaciones.Count > 0 ? d.Verificaciones.Count + 1 : 0);
            var tb = new Table { Position = pos, LayerId = capa };
            tb.SetDatabaseDefaults();
            tb.LayerId = capa;
            tb.SetSize(filas, 3);
            tb.SetRowHeight(h * 2.2);
            tb.SetColumnWidth(0, h * 32); tb.SetColumnWidth(1, h * 9); tb.SetColumnWidth(2, h * 6);
            void Celda(int r, int c, string t) { tb.Cells[r, c].TextString = t; tb.Cells[r, c].TextHeight = h; }
            tb.MergeCells(CellRange.Create(tb, 0, 0, 0, 2));
            Celda(0, 0, "CUADRO DE METRADOS POR METRO LINEAL");
            Celda(1, 0, "ELEMENTO"); Celda(1, 1, "CANTIDAD"); Celda(1, 2, "UND");
            int r = 2;
            foreach (var m in d.Metrados) { Celda(r, 0, m.Elemento); Celda(r, 1, m.Cantidad.ToString("0.000")); Celda(r, 2, m.Unidad); r++; }
            if (d.Verificaciones.Count > 0)
            {
                tb.MergeCells(CellRange.Create(tb, r, 0, r, 2)); Celda(r++, 0, "VERIFICACIONES");
                foreach (var v in d.Verificaciones) { tb.MergeCells(CellRange.Create(tb, r, 0, r, 2)); Celda(r++, 0, v.ToString().Replace("✔", "OK").Replace("✖", "NO CUMPLE").Replace("⚠", "AVISO")); }
            }
            tb.GenerateLayout();
            return tb;
        }

        static string NombreGrupo(Transaction tr, string tipo)
        {
            var gd = tr.Abrir<DBDictionary>(CivilContext.Db.GroupDictionaryId);
            int i = 1; string n;
            do n = $"BR_{tipo}_{i++:000}"; while (gd.Contains(n));
            return n;
        }

        static LineWeight Grosor(double mm) => mm >= 0.50 ? LineWeight.LineWeight050 : mm >= 0.35 ? LineWeight.LineWeight035 : mm >= 0.30 ? LineWeight.LineWeight030 : LineWeight.LineWeight025;

        static ObjectId TipoLinea(Transaction tr, string nombre)
        {
            var lt = tr.Abrir<LinetypeTable>(CivilContext.Db.LinetypeTableId);
            if (lt.Has(nombre)) return lt[nombre];
            try { CivilContext.Db.LoadLineTypeFile(nombre, "acad.lin"); } catch { try { CivilContext.Db.LoadLineTypeFile(nombre, "acadiso.lin"); } catch { } }
            lt = tr.Abrir<LinetypeTable>(CivilContext.Db.LinetypeTableId);
            return lt.Has(nombre) ? lt[nombre] : ObjectId.Null;
        }

        static void RegistrarApp(Transaction tr)
        {
            var rat = tr.Abrir<RegAppTable>(CivilContext.Db.RegAppTableId);
            if (rat.Has(App)) return;
            rat.UpgradeOpen();
            var r = new RegAppTableRecord { Name = App };
            rat.Add(r); tr.AddNewlyCreatedDBObject(r, true);
        }

        static void GuardarParametros(Transaction tr, Group g, ParametrosObra p, InfoInsercion ins)
        {
            if (g.ExtensionDictionary.IsNull) g.CreateExtensionDictionary();
            var ext = tr.Abrir<DBDictionary>(g.ExtensionDictionary, OpenMode.ForWrite);
            var xr = new Xrecord
            {
                Data = new ResultBuffer(
                    new TypedValue((int)DxfCode.Text, p.Serializar()),
                    new TypedValue((int)DxfCode.Real, ins.Punto.X), new TypedValue((int)DxfCode.Real, ins.Punto.Y),
                    new TypedValue((int)DxfCode.Real, ins.FactorV), new TypedValue((int)DxfCode.Real, ins.FactorH))
            };
            if (ext.Contains(ClaveXrec)) { var viejo = tr.Abrir<Xrecord>(ext.GetAt(ClaveXrec), OpenMode.ForWrite); viejo.Data = xr.Data; }
            else { ext.SetAt(ClaveXrec, xr); tr.AddNewlyCreatedDBObject(xr, true); }
        }

        // ------------------------------------------------------------------ leer y actualizar
        public sealed class ObraEnDibujo { public string Grupo; public ParametrosObra Parametros; public InfoInsercion Insercion; }

        /// <summary>Pide seleccionar cualquier entidad de una obra BIM_ROMS y devuelve sus parámetros guardados.</summary>
        public static ObraEnDibujo SeleccionarObra(string tipoEsperado = null)
        {
            var op = new PromptEntityOptions("\nSeleccione una obra BIM_ROMS (cualquier línea, achurado o texto): ");
            var r = CivilContext.Ed.GetEntity(op);
            if (r.Status != PromptStatus.OK) throw new OperationCanceledException("Cancelado por el usuario.");
            return LeerObra(r.ObjectId, tipoEsperado);
        }

        public static ObraEnDibujo LeerObra(ObjectId entidad, string tipoEsperado = null)
        {
            return CivilContext.Ejecutar("Leer obra", tr =>
            {
                var e = tr.Abrir<Entity>(entidad);
                var xd = e.GetXDataForApplication(App);
                if (xd == null) throw new InvalidOperationException("La entidad no pertenece a una obra BIM_ROMS (sin datos BIM_ROMS_OBRA).");
                string grupo = xd.AsArray().Skip(1).Select(t => t.Value as string).FirstOrDefault();
                var gd = tr.Abrir<DBDictionary>(CivilContext.Db.GroupDictionaryId);
                if (grupo == null || !gd.Contains(grupo)) throw new InvalidOperationException("No se encontró el grupo de la obra (¿se desagrupó?).");
                var g = tr.Abrir<Group>(gd.GetAt(grupo));
                var ext = tr.Abrir<DBDictionary>(g.ExtensionDictionary);
                var vals = tr.Abrir<Xrecord>(ext.GetAt(ClaveXrec)).Data.AsArray();
                var p = ParametrosObra.Deserializar((string)vals[0].Value) ?? throw new InvalidOperationException("Parámetros de obra no reconocidos.");
                if (tipoEsperado != null && p.TipoObra != tipoEsperado) throw new InvalidOperationException($"La obra seleccionada es {p.TipoObra}, no {tipoEsperado}.");
                var ins = new InfoInsercion { Punto = new Point3d((double)vals[1].Value, (double)vals[2].Value, 0), FactorV = (double)vals[3].Value, FactorH = vals.Length > 4 ? (double)vals[4].Value : 1, Origen = "obra existente " + grupo };
                Log.Info($"Obra '{grupo}' ({p.TipoObra}) leída.");
                return new ObraEnDibujo { Grupo = grupo, Parametros = p, Insercion = ins };
            });
        }

        /// <summary>Borra el contenido del grupo y lo redibuja en el mismo lugar con los parámetros nuevos.</summary>
        public static ResultadoDibujo Actualizar(ObraEnDibujo obra, ParametrosObra nuevos, bool cuadro = true)
        {
            CivilContext.Ejecutar("Borrar obra anterior", tr =>
            {
                var gd = tr.Abrir<DBDictionary>(CivilContext.Db.GroupDictionaryId);
                var g = tr.Abrir<Group>(gd.GetAt(obra.Grupo), OpenMode.ForWrite);
                var ids = g.GetAllEntityIds();
                g.Clear();
                foreach (var id in ids) if (!id.IsErased) tr.Abrir<Entity>(id, OpenMode.ForWrite).Erase();
            });
            var r = Dibujar(nuevos, obra.Insercion, cuadro, obra.Grupo);
            Log.Info($"Obra '{obra.Grupo}' actualizada.");
            return r;
        }

        // ------------------------------------------------------------------ subensamblaje
        /// <summary>
        /// Selecciona los contornos dibujados y lanza el comando de Civil 3D «Crear subensamblaje
        /// desde polilínea» (CreateSubFromPline). Civil 3D pedirá el punto de origen y el nombre.
        /// </summary>
        public static void CrearSubensamblaje(ResultadoDibujo r)
        {
            if (r == null || r.Contornos.Count == 0) throw new InvalidOperationException("Primero dibuje la obra.");
            CivilContext.Ed.SetImpliedSelection(r.Contornos.ToArray());
            Log.Info($"Se seleccionaron {r.Contornos.Count} contornos. Civil 3D pedirá el ORIGEN (use el punto de inserción) y el nombre del subensamblaje; luego agréguelo al ensamblaje.");
            CivilContext.Doc.SendStringToExecute("_CreateSubFromPline ", true, false, true);
        }

        // ------------------------------------------------------------------ gaviones en planta
        public static int GavionesEnPlanta(ParametrosGavion p, bool haciaIzquierda)
        {
            var r = CivilContext.Ed.GetEntity(new PromptEntityOptions("\nSeleccione la polilínea del eje (cara exterior) del muro en planta: "));
            if (r.Status != PromptStatus.OK) throw new OperationCanceledException("Cancelado por el usuario.");
            return CivilContext.Ejecutar("Gaviones en planta", tr =>
            {
                var cur = tr.Abrir<Curve>(r.ObjectId) as Polyline ?? throw new InvalidOperationException("Seleccione una polilínea (LWPOLYLINE).");
                var eje = Enumerable.Range(0, cur.NumberOfVertices).Select(i => { var q = cur.GetPoint2dAt(i); return new P2(q.X, q.Y); }).ToList();
                if (cur.Closed) eje.Add(eje[0]);
                var caja = p.TipoDeCaja;
                var est = Materiales.De(Material.Gavion);
                ObjectId capa = CivilContext.Capa(tr, est.Capa + "-PLANTA", est.Color);
                var ms = CivilContext.EspacioModelo(tr);
                double anchoBase = p.AnchosHileras().FirstOrDefault();
                if (anchoBase <= 0) anchoBase = caja.Ancho;
                int n = 0;
                // una fila de cajas por cada caja del ancho de la hilera de base
                int filas = (int)Math.Round(anchoBase / caja.Ancho);
                for (int f = 0; f < Math.Max(1, filas); f++)
                {
                    var ejeF = f == 0 ? eje : Geo2.Desfase(eje, (haciaIzquierda ? 1 : -1) * f * caja.Ancho);
                    foreach (var rect in ParametrosGavion.DistribuirEnPlanta(ejeF, caja.Largo, caja.Ancho, haciaIzquierda))
                    {
                        var pl = new Polyline { LayerId = capa, Closed = true };
                        for (int i = 0; i < 4; i++) pl.AddVertexAt(i, new Point2d(rect[i].X, rect[i].Y), 0, 0, 0);
                        ms.AppendEntity(pl); tr.AddNewlyCreatedDBObject(pl, true);
                        n++;
                    }
                }
                Log.Info($"Gaviones en planta: {n} cajas {caja.Nombre} ({filas} fila(s) de base) a lo largo de {cur.Length:0.00} m.");
                return n;
            });
        }

        public static string ArchivoMateriales => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BIM_ROMS", "obras_materiales.cfg");
        public static string ArchivoGeotextiles => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BIM_ROMS", "geotextiles.cfg");
    }
}

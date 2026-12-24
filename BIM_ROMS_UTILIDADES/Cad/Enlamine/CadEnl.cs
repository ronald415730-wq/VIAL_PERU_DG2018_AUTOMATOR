// =====================================================================================
//  Utilidades de AutoCAD del Enlamine: documento, capas, estilos de texto, bloques,
//  textos, atributos y sombreados. Autónomo (no depende de BimRomsSanea.Comun).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using BimRomsSanea.Enlamine.Core;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace BimRomsSanea.Enlamine.Cad
{
    public static class CadEnl
    {
        public static Document Doc => AcApp.DocumentManager.MdiActiveDocument;
        public static Database Db => Doc.Database;
        public static Editor Ed => Doc.Editor;
        public static void M(string s) { try { Ed.WriteMessage(s); } catch { } }

        public static Point3d P3(P2 p) => new Point3d(p.X, p.Y, 0);
        public static Point2d Q2(P2 p) => new Point2d(p.X, p.Y);
        public static P2 P(Point3d p) => new P2(p.X, p.Y);

        // ---------------------------------------------------------------- capas
        public static ObjectId Capa(Transaction tr, string nombre, short aci = 7, LineWeight lw = LineWeight.ByLineWeightDefault, bool imprime = true)
        {
            var lt = (LayerTable)tr.GetObject(Db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(nombre)) return lt[nombre];
            lt.UpgradeOpen();
            var l = new LayerTableRecord { Name = nombre, Color = Color.FromColorIndex(ColorMethod.ByAci, aci), LineWeight = lw, IsPlottable = imprime };
            var id = lt.Add(l); tr.AddNewlyCreatedDBObject(l, true);
            return id;
        }

        /// <summary>Crea todas las capas normalizadas del módulo.</summary>
        public static void CapasModulo(Transaction tr)
        {
            foreach (var c in CapasEnlamine.Todas) Capa(tr, c.nombre, c.aci, Grosor(c.grosor), c.imprime);
        }

        public static LineWeight Grosor(int centesimas)
        {
            var validos = Enum.GetValues(typeof(LineWeight)).Cast<LineWeight>().Where(v => (int)v >= 0).OrderBy(v => (int)v).ToList();
            return validos.OrderBy(v => Math.Abs((int)v - centesimas)).First();
        }

        // ---------------------------------------------------------------- estilos de texto
        public static ObjectId EstiloTexto(Transaction tr, string nombre)
        {
            var tt = (TextStyleTable)tr.GetObject(Db.TextStyleTableId, OpenMode.ForRead);
            if (tt.Has(nombre)) return tt[nombre];
            var def = FuentesEnlamine.Estilos.FirstOrDefault(e => e.estilo == nombre);
            if (def.estilo == null) return Db.Textstyle;
            tt.UpgradeOpen();
            var r = new TextStyleTableRecord { Name = nombre, XScale = def.ancho };
            if (def.ttf != null) r.Font = new Autodesk.AutoCAD.GraphicsInterface.FontDescriptor(def.ttf, false, false, 0, 34);
            else r.FileName = def.archivo;
            var id = tt.Add(r); tr.AddNewlyCreatedDBObject(r, true);
            return id;
        }

        public static void EstilosModulo(Transaction tr) { foreach (var e in FuentesEnlamine.Estilos) EstiloTexto(tr, e.estilo); }

        // ---------------------------------------------------------------- entidades
        public static T Agregar<T>(Transaction tr, BlockTableRecord btr, T e, ObjectId capa) where T : Entity
        {
            if (!capa.IsNull) e.LayerId = capa;
            btr.AppendEntity(e); tr.AddNewlyCreatedDBObject(e, true);
            return e;
        }

        public static Polyline Polilinea(IEnumerable<P2> pts, bool cerrada, double ancho = 0)
        {
            var pl = new Polyline(); int i = 0;
            foreach (var p in pts) pl.AddVertexAt(i++, Q2(p), 0, ancho, ancho);
            pl.Closed = cerrada;
            return pl;
        }

        public static Polyline Rect(double x0, double y0, double x1, double y1, double ancho = 0) =>
            Polilinea(new[] { new P2(x0, y0), new P2(x1, y0), new P2(x1, y1), new P2(x0, y1) }, true, ancho);

        public static Polyline Rect(Caja c, double ancho = 0) => Rect(c.X0, c.Y0, c.X1, c.Y1, ancho);

        public static DBText Texto(ObjectId estilo, string s, P2 p, double h, double rot = 0,
            TextHorizontalMode hm = TextHorizontalMode.TextLeft, TextVerticalMode vm = TextVerticalMode.TextBase, double ancho = 1.0)
        {
            var t = new DBText { TextString = s ?? "", Height = h, Rotation = rot, TextStyleId = estilo, WidthFactor = ancho };
            t.Position = P3(p);
            if (hm != TextHorizontalMode.TextLeft || vm != TextVerticalMode.TextBase)
            {
                t.HorizontalMode = hm; t.VerticalMode = vm; t.AlignmentPoint = P3(p);
            }
            return t;
        }

        public static MText TextoM(ObjectId estilo, string s, P2 p, double h, double anchoCaja, AttachmentPoint ap = AttachmentPoint.MiddleCenter, double rot = 0)
        {
            return new MText { Contents = s ?? "", Location = P3(p), TextHeight = h, Width = anchoCaja, Attachment = ap, TextStyleId = estilo, Rotation = rot };
        }

        public static Hatch Solido(Transaction tr, BlockTableRecord btr, ObjectId capa, IEnumerable<P2> contorno, short aci, int transparencia = 0)
        {
            var pl = Agregar(tr, btr, Polilinea(contorno, true), capa);
            var h = new Hatch();
            Agregar(tr, btr, h, capa);
            h.SetHatchPattern(HatchPatternType.PreDefined, "SOLID");
            h.Color = Color.FromColorIndex(ColorMethod.ByAci, aci);
            if (transparencia > 0) h.Transparency = new Transparency((byte)Math.Max(0, Math.Min(255, 255 - transparencia * 255 / 100)));
            h.Associative = false;
            h.AppendLoop(HatchLoopTypes.Outermost, new ObjectIdCollection { pl.ObjectId });
            h.EvaluateHatch(true);
            pl.Erase();
            return h;
        }

        // ---------------------------------------------------------------- bloques
        /// <summary>Devuelve la definición; si existe y regenerar = true se vacía y se vuelve a dibujar.</summary>
        public static BlockTableRecord Definicion(Transaction tr, string nombre, bool regenerar, out bool nueva)
        {
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            nueva = false;
            if (bt.Has(nombre))
            {
                var b = (BlockTableRecord)tr.GetObject(bt[nombre], OpenMode.ForWrite);
                if (regenerar) foreach (ObjectId id in b) tr.GetObject(id, OpenMode.ForWrite).Erase();
                nueva = regenerar;
                return b;
            }
            bt.UpgradeOpen();
            var r = new BlockTableRecord { Name = nombre, Origin = Point3d.Origin };
            bt.Add(r); tr.AddNewlyCreatedDBObject(r, true);
            nueva = true;
            return r;
        }

        public static AttributeDefinition Atributo(ObjectId estilo, string tag, string prompt, string valor, P2 p, double h,
            TextHorizontalMode hm = TextHorizontalMode.TextLeft, bool invisible = false, double anchoMax = 0)
        {
            var a = new AttributeDefinition { Tag = tag, Prompt = prompt, TextString = valor ?? "", Height = h, TextStyleId = estilo, Invisible = invisible, LockPositionInBlock = true };
            a.Position = P3(p);
            a.HorizontalMode = hm; a.VerticalMode = TextVerticalMode.TextVerticalMid; a.AlignmentPoint = P3(p);
            if (anchoMax > 0) { a.HorizontalMode = TextHorizontalMode.TextFit; a.AlignmentPoint = new Point3d(p.X + anchoMax, p.Y, 0); a.Position = new Point3d(p.X, p.Y, 0); a.VerticalMode = TextVerticalMode.TextBase; }
            return a;
        }

        /// <summary>Inserta una referencia de bloque con sus atributos llenos desde el diccionario.</summary>
        public static BlockReference Insertar(Transaction tr, BlockTableRecord destino, ObjectId defId, P2 pos, double escala, double rot,
            ObjectId capa, IDictionary<string, string> valores = null)
        {
            var br = new BlockReference(P3(pos), defId) { ScaleFactors = new Scale3d(escala), Rotation = rot };
            Agregar(tr, destino, br, capa);
            var def = (BlockTableRecord)tr.GetObject(defId, OpenMode.ForRead);
            if (def.HasAttributeDefinitions)
                foreach (ObjectId id in def)
                {
                    if (!(tr.GetObject(id, OpenMode.ForRead) is AttributeDefinition ad) || ad.Constant) continue;
                    var ar = new AttributeReference();
                    ar.SetAttributeFromBlock(ad, br.BlockTransform);
                    br.AttributeCollection.AppendAttribute(ar); tr.AddNewlyCreatedDBObject(ar, true);
                    if (valores != null && valores.TryGetValue(ad.Tag, out var v)) Valor(ar, v);
                    if (ad.HorizontalMode == TextHorizontalMode.TextFit) ar.AdjustAlignment(Db);
                }
            return br;
        }

        public static string NombreBloque(Transaction tr, BlockReference br) =>
            ((BlockTableRecord)tr.GetObject(br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord, OpenMode.ForRead)).Name;

        public static void FijarAtributos(Transaction tr, BlockReference br, IDictionary<string, string> valores)
        {
            foreach (ObjectId id in br.AttributeCollection)
            {
                var a = (AttributeReference)tr.GetObject(id, OpenMode.ForWrite);
                if (valores.TryGetValue(a.Tag, out var v)) Valor(a, v);
            }
        }

        /// <summary>Escribe el valor de un atributo (de una línea o multilínea).</summary>
        public static void Valor(AttributeReference a, string v)
        {
            if (a.IsMTextAttribute) { var mt = a.MTextAttribute; mt.Contents = v ?? ""; a.MTextAttribute = mt; a.UpdateMTextAttribute(); }
            else a.TextString = v ?? "";
        }

        /// <summary>Atributo multilínea (MText) que se ajusta al ancho de la celda.</summary>
        public static AttributeDefinition AtributoM(ObjectId estilo, string tag, string prompt, string valor, P2 centro, double h, double ancho)
        {
            var a = new AttributeDefinition { Tag = tag, Prompt = prompt, TextString = valor ?? "", Height = h, TextStyleId = estilo, LockPositionInBlock = true };
            a.Position = P3(centro);
            a.IsMTextAttributeDefinition = true;
            var mt = a.MTextAttributeDefinition;
            mt.Contents = valor ?? ""; mt.TextHeight = h; mt.Width = ancho; mt.Location = P3(centro); mt.Attachment = AttachmentPoint.MiddleLeft; mt.TextStyleId = estilo;
            a.MTextAttributeDefinition = mt;
            a.UpdateMTextAttributeDefinition();
            return a;
        }

        // ---------------------------------------------------------------- selección
        /// <summary>Polilíneas cerradas (lotes) por selección del usuario o por capas.</summary>
        public static List<ObjectId> SeleccionarLotes(string capas, bool porCapa)
        {
            var filtro = new List<TypedValue> { new TypedValue((int)DxfCode.Operator, "<OR"), new TypedValue(0, "LWPOLYLINE"), new TypedValue(0, "POLYLINE"), new TypedValue((int)DxfCode.Operator, "OR>") };
            if (porCapa && !string.IsNullOrWhiteSpace(capas)) filtro.Add(new TypedValue(8, capas.Replace(" ", "")));
            var sf = new SelectionFilter(filtro.ToArray());
            PromptSelectionResult r = porCapa ? Ed.SelectAll(sf)
                : Ed.GetSelection(new PromptSelectionOptions { MessageForAdding = "\nSeleccione los lotes (polilíneas cerradas): " }, sf);
            if (r.Status != PromptStatus.OK) return new List<ObjectId>();
            return r.Value.GetObjectIds().ToList();
        }

        /// <summary>Vértices de una polilínea (LW, 2D o 3D) proyectados a XY.</summary>
        public static List<P2> Vertices(Transaction tr, ObjectId id)
        {
            var e = tr.GetObject(id, OpenMode.ForRead);
            var r = new List<P2>();
            if (e is Polyline pl) { for (int i = 0; i < pl.NumberOfVertices; i++) r.Add(new P2(pl.GetPoint2dAt(i).X, pl.GetPoint2dAt(i).Y)); }
            else if (e is Polyline2d p2) { foreach (ObjectId v in p2) { var vx = (Vertex2d)tr.GetObject(v, OpenMode.ForRead); r.Add(P(vx.Position)); } }
            else if (e is Polyline3d p3) { foreach (ObjectId v in p3) { var vx = (PolylineVertex3d)tr.GetObject(v, OpenMode.ForRead); r.Add(P(vx.Position)); } }
            return r;
        }

        public static string NombreUnicoLayout(string baseNom)
        {
            var lm = LayoutManager.Current; string n = baseNom; int k = 2;
            while (lm.LayoutExists(n)) n = baseNom + "_" + k++;
            return n;
        }

        // ---------------------------------------------------------------- transformación modelo ↔ papel
        /// <summary>Matriz modelo (WCS) → papel de una ventana gráfica (incluye giro TwistAngle).</summary>
        public static Matrix3d ModeloAPapel(Viewport vp)
        {
            var dcs2wcs = Matrix3d.Rotation(-vp.TwistAngle, vp.ViewDirection, vp.ViewTarget) *
                          Matrix3d.Displacement(vp.ViewTarget - Point3d.Origin) * Matrix3d.PlaneToWorld(vp.ViewDirection);
            var dcs2ps = Matrix3d.Scaling(vp.CustomScale, vp.CenterPoint) *
                         Matrix3d.Displacement(vp.CenterPoint - new Point3d(vp.ViewCenter.X, vp.ViewCenter.Y, 0));
            return dcs2ps * dcs2wcs.Inverse();
        }
    }
}

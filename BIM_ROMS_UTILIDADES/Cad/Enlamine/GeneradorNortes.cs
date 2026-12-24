// =====================================================================================
//  12 nortes como bloques (ROMS_NORTE_01 … ROMS_NORTE_12), dibujados a tamaño unitario
//  (1 = alto total) y escalados al insertar. La rotación del bloque se sincroniza con el
//  TwistAngle de la ventana gráfica principal del layout (ROMS_NORTE_SINCRONIZAR y reactor).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using BimRomsSanea.Enlamine.Core;

namespace BimRomsSanea.Enlamine.Cad
{
    public static class GeneradorNortes
    {
        public const string Prefijo = "ROMS_NORTE_";

        public static ObjectId Definir(Transaction tr, EstiloNorte n, bool regenerar = false)
        {
            var def = CadEnl.Definicion(tr, n.Codigo, regenerar, out bool nueva);
            if (!nueva) return def.ObjectId;
            def.Comments = "Norte " + n.Nombre + " · " + Autor.Marca;
            CadEnl.CapasModulo(tr); CadEnl.EstilosModulo(tr);
            var capa = CadEnl.Capa(tr, CapasEnlamine.Norte);
            var st = CadEnl.EstiloTexto(tr, FuentesEnlamine.EstiloArialBlack);
            var stR = CadEnl.EstiloTexto(tr, FuentesEnlamine.EstiloRomans);

            void Add(Entity e, short aci = 256) { e.LayerId = capa; if (aci != 256) e.Color = Color.FromColorIndex(ColorMethod.ByAci, aci); def.AppendEntity(e); tr.AddNewlyCreatedDBObject(e, true); }
            void Tri(P2 a, P2 b, P2 c, short aci = 256) => Add(new Solid(CadEnl.P3(a), CadEnl.P3(b), CadEnl.P3(c)), aci);
            void Pl(bool cerrada, short aci, params P2[] p) => Add(CadEnl.Polilinea(p, cerrada), aci);
            void Circ(double r, short aci = 256, double cy = 0) => Add(new Circle(new Point3d(0, cy, 0), Vector3d.ZAxis, r), aci);
            void Txt(string s, double x, double y, double h, ObjectId estilo, short aci = 256, double rot = 0) =>
                Add(CadEnl.Texto(estilo, s, new P2(x, y), h, rot, TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid), aci);
            void Ln(double x0, double y0, double x1, double y1, short aci = 256) => Add(new Line(new Point3d(x0, y0, 0), new Point3d(x1, y1, 0)), aci);
            P2 Q(double x, double y) => new P2(x, y);
            void Rosa(int puntas, double r, double ri, short a1, short a2)
            {
                for (int k = 0; k < puntas; k++)
                {
                    double ang = Math.PI / 2 + k * 2 * Math.PI / puntas, rr = k % 2 == 0 || puntas == 4 ? r : r * 0.7;
                    var tip = new P2(Math.Cos(ang) * rr, Math.Sin(ang) * rr);
                    var l = new P2(Math.Cos(ang + Math.PI / puntas) * ri, Math.Sin(ang + Math.PI / puntas) * ri);
                    var rgt = new P2(Math.Cos(ang - Math.PI / puntas) * ri, Math.Sin(ang - Math.PI / puntas) * ri);
                    Tri(new P2(0, 0), tip, l, a1); Pl(true, a2, new P2(0, 0), tip, rgt);
                }
            }

            switch (n.Id)
            {
                case 1: Tri(Q(0, 0.32), Q(-0.12, -0.38), Q(0, -0.25)); Pl(true, 256, Q(0, 0.32), Q(0.12, -0.38), Q(0, -0.25)); Txt("N", 0, 0.43, 0.14, st); break;
                case 2: Rosa(4, 0.36, 0.08, 7, 7); Txt("N", 0, 0.45, 0.12, st); break;
                case 3: Rosa(8, 0.34, 0.07, 7, 8); Txt("N", 0, 0.45, 0.11, st); Txt("S", 0, -0.45, 0.08, stR); Txt("E", 0.45, 0, 0.08, stR); Txt("W", -0.45, 0, 0.08, stR); break;
                case 4: Tri(Q(0, 0.36), Q(-0.1, -0.36), Q(0, -0.36), 7); Pl(true, 7, Q(0, 0.36), Q(0.1, -0.36), Q(0, -0.36)); Tri(Q(0, 0.36), Q(0.1, -0.36), Q(0.05, 0), 1); Txt("N", 0, 0.45, 0.12, st); break;
                case 5:
                    Circ(0.36); Circ(0.3);
                    for (int g = 0; g < 360; g += 10) { double a = Math.PI / 2 - g * Math.PI / 180, l = g % 30 == 0 ? 0.26 : 0.32; Ln(Math.Cos(a) * l, Math.Sin(a) * l, Math.Cos(a) * 0.36, Math.Sin(a) * 0.36); if (g % 90 == 0 && g > 0) Txt(g.ToString(), Math.Cos(a) * 0.43, Math.Sin(a) * 0.43, 0.05, stR); }
                    Tri(Q(0, 0.28), Q(-0.06, -0.2), Q(0.06, -0.2), 1); Txt("N", 0, 0.45, 0.1, st); break;
                case 6: Circ(0.3); Tri(Q(0, 0.42), Q(-0.16, -0.18), Q(0.16, -0.18)); Txt("N", 0, -0.05, 0.12, st, 7); break;
                case 7: Circ(0.3); Circ(0.27); Tri(Q(0, 0.4), Q(-0.07, 0), Q(0.07, 0)); Pl(true, 256, Q(0, -0.4), Q(-0.07, 0), Q(0.07, 0)); Txt("N", 0, 0.47, 0.1, st); Txt("NORTE", 0, -0.47, 0.06, stR); break;
                case 8: Pl(true, 256, Q(0, 0.4), Q(0.14, -0.3), Q(0, -0.18), Q(-0.14, -0.3)); Tri(Q(0, 0.4), Q(-0.14, -0.3), Q(0, -0.18), 2); Txt("N", 0, 0.47, 0.11, st); break;
                case 9:
                    // NC (cuadrícula) vertical y NM (magnético) girado; valores por atributo
                    Ln(0, -0.35, 0, 0.35); Tri(Q(0, 0.4), Q(-0.04, 0.3), Q(0.04, 0.3)); Txt("NC", 0, 0.46, 0.07, st);
                    double am = 8 * Math.PI / 180; Ln(0, -0.35, -Math.Sin(am) * 0.7 * 0.9, -0.35 + Math.Cos(am) * 0.7 * 0.9, 1); Txt("NM", -0.14, 0.42, 0.06, st, 1);
                    def.AppendEntity(Attr(stR, capa, "CONVERGENCIA", "Convergencia de meridianos", "γ = 0.000°", Q(0.08, -0.05), 0.045)); 
                    def.AppendEntity(Attr(stR, capa, "DECLINACION", "Declinación magnética", "δ = 0.000°", Q(0.08, -0.13), 0.045));
                    def.AppendEntity(Attr(stR, capa, "ZONA", "Zona UTM", "UTM 17S", Q(0.08, -0.21), 0.045));
                    break;
                case 10: Circ(0.32, 4); Tri(Q(0, 0.42), Q(-0.12, -0.2), Q(0, -0.08), 4); Pl(true, 4, Q(0, 0.42), Q(0.12, -0.2), Q(0, -0.08)); Txt("N", 0, -0.27, 0.09, st, 4); Txt("BIM_ROMS", 0, -0.45, 0.05, stR, 4); break;
                case 11: Tri(Q(0, 0.3), Q(-0.08, -0.15), Q(0.08, -0.15)); Txt("N", 0, 0.4, 0.12, st); break;
                default: Circ(0.38); Circ(0.34); Rosa(8, 0.32, 0.06, 5, 5); Rosa(4, 0.24, 0.05, 1, 1); Txt("N", 0, 0.46, 0.09, st); break;
            }
            foreach (ObjectId id in def) { var o = tr.GetObject(id, OpenMode.ForRead); if (o.IsNewObject && !o.IsWriteEnabled) { } }
            foreach (var a in _pendientes) tr.AddNewlyCreatedDBObject(a, true);
            _pendientes.Clear();
            return def.ObjectId;
        }

        static readonly List<AttributeDefinition> _pendientes = new List<AttributeDefinition>();
        static AttributeDefinition Attr(ObjectId st, ObjectId capa, string tag, string prompt, string v, P2 p, double h)
        {
            var a = CadEnl.Atributo(st, tag, prompt, v, p, h); a.LayerId = capa; _pendientes.Add(a); return a;
        }

        /// <summary>Rota todos los nortes ROMS de un layout según el TwistAngle de su ventana principal.</summary>
        public static int Sincronizar(Transaction tr, Layout l)
        {
            var btr = (BlockTableRecord)tr.GetObject(l.BlockTableRecordId, OpenMode.ForRead);
            Viewport vp = null; double area = 0;
            var nortes = new List<BlockReference>();
            foreach (ObjectId id in btr)
            {
                var o = tr.GetObject(id, OpenMode.ForRead);
                if (o is Viewport v && v.Number != 1 && v.Width * v.Height > area && !EsSecundaria(v)) { vp = v; area = v.Width * v.Height; }
                else if (o is BlockReference br && CadEnl.NombreBloque(tr, br).StartsWith(Prefijo, StringComparison.OrdinalIgnoreCase)) nortes.Add(br);
            }
            if (vp == null) return 0;
            int n = 0;
            foreach (var br in nortes)
            {
                if (Math.Abs(br.Rotation - vp.TwistAngle) < 1e-9) continue;
                br.UpgradeOpen(); br.Rotation = vp.TwistAngle; n++;
            }
            return n;
        }

        /// <summary>Las ventanas secundarias del plano de ubicación llevan XData para no confundirse con la principal.</summary>
        public const string AppXd = "BIM_ROMS_ENLAMINE";
        public static bool EsSecundaria(Viewport v)
        {
            var xd = v.GetXDataForApplication(AppXd);
            if (xd == null) return false;
            return xd.AsArray().Any(t => t.TypeCode == (int)DxfCode.ExtendedDataAsciiString && (t.Value as string) == "SECUNDARIA");
        }
        public static void MarcarSecundaria(Transaction tr, Database db, Viewport v)
        {
            var rat = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);
            if (!rat.Has(AppXd)) { rat.UpgradeOpen(); var r = new RegAppTableRecord { Name = AppXd }; rat.Add(r); tr.AddNewlyCreatedDBObject(r, true); }
            v.XData = new ResultBuffer(new TypedValue((int)DxfCode.ExtendedDataRegAppName, AppXd), new TypedValue((int)DxfCode.ExtendedDataAsciiString, "SECUNDARIA"));
        }
    }
}

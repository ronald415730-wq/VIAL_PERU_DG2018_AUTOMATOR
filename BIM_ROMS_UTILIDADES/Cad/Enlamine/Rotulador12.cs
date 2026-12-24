// =====================================================================================
//  12 estilos de texto aplicados a un lote en el espacio modelo, con colores propios para
//  números y letras, máscara de fondo y relleno del lote con transparencia regulable.
//  Altura en modelo = altura en papel (mm) × E / 1000.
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
    public static class Rotulador12
    {
        public const string CapaRelleno = "ROMS_RELLENO_LOTE";

        /// <summary>Rotula un lote. twist = giro de la ventana (para textos horizontales respecto a la lámina).</summary>
        public static int Rotular(Transaction tr, BlockTableRecord modelo, Metricas m, string idLote, int escala, double twist, OpcionesEnlamine o)
        {
            CadEnl.CapasModulo(tr); CadEnl.EstilosModulo(tr);
            double k = escala / 1000.0; int n = 0;
            var v = m.Vertices; if (v.Count < 3) return 0;
            bool ccw = Geometria.Antihorario(v);
            double rotHoja = Geometria.AnguloLegible(-twist);

            Entity Pon(Entity e, string capa, short aci)
            {
                CadEnl.Agregar(tr, modelo, e, CadEnl.Capa(tr, capa));
                e.Color = Color.FromColorIndex(ColorMethod.ByAci, aci); n++;
                return e;
            }

            // ---- relleno del lote con transparencia
            if (o.RellenoLotes)
            {
                var h = CadEnl.Solido(tr, modelo, CadEnl.Capa(tr, CapaRelleno, o.AciRelleno), v, o.AciRelleno, o.TransparenciaRelleno);
                AlFondo(tr, modelo, h.ObjectId); n++;
            }

            foreach (int id in o.Textos.Distinct())
            {
                var est = Catalogos.Texto(id);
                double ht = est.AlturaMm * k;
                var st = CadEnl.EstiloTexto(tr, est.Fuente);
                switch (est.Modo)
                {
                    case ModoTexto.CentroideCirculo:
                    {
                        var c = m.Centroide;
                        var t = CadEnl.Texto(st, idLote, c, ht, rotHoja, TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid);
                        Pon(t, est.Capa, o.AciNumeros);
                        double r = Math.Max(ht * 1.2, ht * 0.45 * idLote.Length + ht * 0.4);
                        Pon(new Circle(CadEnl.P3(c), Vector3d.ZAxis, r), est.Capa, o.AciNumeros);
                        break;
                    }
                    case ModoTexto.MLeaderAuto:
                    {
                        var ml = new MLeader();
                        ml.SetDatabaseDefaults();
                        ml.ContentType = ContentType.MTextContent;
                        var mt = new MText { Contents = $"{idLote}\\PA = {Fmt.N3(m.Area)} m²\\PP = {Fmt.N3(m.Perimetro)} m", TextHeight = ht, TextStyleId = st };
                        mt.SetDatabaseDefaults(); mt.TextHeight = ht; mt.TextStyleId = st;
                        ml.MText = mt;
                        int li = ml.AddLeaderLine(CadEnl.P3(m.Centroide));
                        var dir = new P2(Math.Cos(Math.PI / 4 - twist), Math.Sin(Math.PI / 4 - twist));
                        double d = Math.Max(m.Ajuste.Alto * 0.6, ht * 8);
                        ml.AddFirstVertex(li, CadEnl.P3(m.Centroide));
                        ml.SetFirstVertex(li, CadEnl.P3(m.Centroide));
                        ml.SetLastVertex(li, CadEnl.P3(m.Centroide + dir * d));
                        ml.ArrowSize = ht * 0.8; ml.LandingGap = ht * 0.3;
                        Pon(ml, est.Capa, o.AciNumeros);
                        break;
                    }
                    case ModoTexto.CajaTexto:
                    {
                        string s = $"{idLote}\\PÁREA: {Fmt.N3(m.Area)} m²\\P({Fmt.N3(m.AreaHa)} ha)\\PPERÍM.: {Fmt.N3(m.Perimetro)} m";
                        double w = ht * 14;
                        var mt = CadEnl.TextoM(st, s, m.Centroide, ht * 0.8, w, AttachmentPoint.MiddleCenter, rotHoja);
                        mt.BackgroundFill = true; mt.UseBackgroundColor = false; mt.BackgroundFillColor = Color.FromColorIndex(ColorMethod.ByAci, o.AciMascara); mt.BackgroundScaleFactor = 1.3;
                        Pon(mt, est.Capa, o.AciTextos);
                        var marco = CadEnl.Rect(-w / 2, -ht * 2.6, w / 2, ht * 2.6);
                        marco.TransformBy(Matrix3d.Rotation(rotHoja, Vector3d.ZAxis, Point3d.Origin) * Matrix3d.Displacement(CadEnl.P3(m.Centroide) - Point3d.Origin));
                        Pon(marco, est.Capa, o.AciTextos);
                        break;
                    }
                    default:
                        for (int i = 0; i < v.Count; i++)
                        {
                            var a = v[i]; var b = v[(i + 1) % v.Count];
                            double L = a.Dist(b); if (L < 1e-6) continue;
                            double ang = Math.Atan2(b.Y - a.Y, b.X - a.X);
                            var mid = (a + b) * 0.5;
                            var nor = new P2(Math.Sin(ang), -Math.Cos(ang)); if (!ccw) nor = nor * -1;   // normal exterior
                            string lon = Fmt.N3(L) + " m";
                            n += Lado(tr, modelo, est, st, o, ht, a, b, mid, nor, ang, lon, i, v.Count, rotHoja, escala);
                        }
                        break;
                }
            }
            return n;
        }

        static int Lado(Transaction tr, BlockTableRecord modelo, EstiloTexto est, ObjectId st, OpcionesEnlamine o, double ht,
            P2 a, P2 b, P2 mid, P2 nor, double ang, string lon, int i, int total, double rotHoja, int escala)
        {
            var capa = CadEnl.Capa(tr, est.Capa);
            int n = 0;
            DBText T(string s, P2 p, double rot, TextVerticalMode vm = TextVerticalMode.TextVerticalMid, short aci = -1)
            {
                var t = CadEnl.Texto(st, s, p, ht, rot, TextHorizontalMode.TextCenter, vm, est.FactorAncho);
                CadEnl.Agregar(tr, modelo, t, capa); t.Color = Color.FromColorIndex(ColorMethod.ByAci, aci < 0 ? o.AciTextos : aci); n++;
                return t;
            }
            double leg = Geometria.AnguloLegible(ang);
            switch (est.Modo)
            {
                case ModoTexto.Horizontal: T(lon, mid + nor * ht * 1.2, 0); break;
                case ModoTexto.AlineadoLegible:
                case ModoTexto.Compacto080:
                case ModoTexto.Expandido115: T(lon, mid + nor * ht * 0.9, leg); break;
                case ModoTexto.Perpendicular:
                {
                    double ap = Geometria.AnguloLegible(ang + Math.PI / 2);
                    T(lon, mid + nor * (ht * 0.6 + ht * 0.3 * lon.Length), ap); break;
                }
                case ModoTexto.TramoArribaLongitudAbajo:
                {
                    string tramo = Letra(i) + "-" + Letra((i + 1) % total);
                    T(tramo, mid + nor * ht * 0.9, leg, TextVerticalMode.TextVerticalMid, o.AciNumeros);
                    T(lon, mid - nor * ht * 0.9, leg);
                    break;
                }
                case ModoTexto.MascaraFondo:
                {
                    var mt = CadEnl.TextoM(st, lon, mid, ht, 0, AttachmentPoint.MiddleCenter, leg);
                    mt.BackgroundFill = true; mt.UseBackgroundColor = false; mt.BackgroundFillColor = Color.FromColorIndex(ColorMethod.ByAci, o.AciMascara); mt.BackgroundScaleFactor = 1.25;
                    CadEnl.Agregar(tr, modelo, mt, capa); mt.Color = Color.FromColorIndex(ColorMethod.ByAci, o.AciTextos); n++;
                    break;
                }
                case ModoTexto.Anotativo:
                {
                    var t = T(lon, mid + nor * ht * 0.9, leg);
                    try { HacerAnotativo(tr, t, escala, est.AlturaMm); } catch { }
                    break;
                }
                case ModoTexto.AutoAlineadoViewport: T(lon, mid + nor * ht * 1.3, rotHoja); break;
            }
            return n;
        }

        public static string Letra(int i) => i < 26 ? ((char)('A' + i)).ToString() : "A" + (i - 25);

        static void HacerAnotativo(Transaction tr, DBText t, int escala, double alturaPapelMm)
        {
            var db = t.Database;
            var occ = db.ObjectContextManager.GetContextCollection("ACDB_ANNOTATIONSCALES");
            string nombre = "1:" + escala;
            AnnotationScale sc = null;
            foreach (ObjectContext c in occ) if (c is AnnotationScale a && Math.Abs(a.DrawingUnits / a.PaperUnits - escala / 1000.0) < 1e-9) { sc = a; break; }
            if (sc == null)
            {
                sc = new AnnotationScale { Name = nombre + " (m)", PaperUnits = 1, DrawingUnits = escala / 1000.0 };
                occ.AddContext(sc);
            }
            t.Annotative = AnnotativeStates.True;
            t.AddContext(sc);
        }

        public static void AlFondo(Transaction tr, BlockTableRecord btr, ObjectId id)
        {
            try
            {
                var dot = (DrawOrderTable)tr.GetObject(btr.DrawOrderTableId, OpenMode.ForWrite);
                dot.MoveToBottom(new ObjectIdCollection { id });
            }
            catch { }
        }
    }
}

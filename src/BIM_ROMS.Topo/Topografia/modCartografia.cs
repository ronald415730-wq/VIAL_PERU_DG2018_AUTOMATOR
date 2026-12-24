// =====================================================================================
//  Cartografía y láminas ISO:
//  GRILLAUTM  · grilla de coordenadas UTM (líneas o cruces) con rótulos E / N y marco
//  NORTESC    · norte geográfico y magnético (declinación) + escala gráfica
//  LEYENDA    · cuadro de leyenda de las capas usadas (muestra con su color y tipo de línea)
//  MEMBRETE   · marco ISO A0-A4 con membrete del profesional (Reg. CIP) en el modelo, a escala
//  AUTOLAYOUT · layout automático: papel ISO, marco + membrete y ventana gráfica a escala
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;
using static VialPeru.Plugin.Topo.AcadTopo;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.Topo
{
    public static class modCartografia
    {
        private static ConfigTopo C => ConfigTopo.Actual;

        // =====================================================================
        //  GRILLAUTM
        // =====================================================================
        public static void GrillaUtm()
        {
            var ed = Ed;
            var r1 = ed.GetPoint("\nPrimera esquina del área de la grilla: ");
            if (r1.Status != PromptStatus.OK) return;
            var r2 = ed.GetCorner("\nEsquina opuesta: ", r1.Value);
            if (r2.Status != PromptStatus.OK) return;
            double x0 = Math.Min(r1.Value.X, r2.Value.X), x1 = Math.Max(r1.Value.X, r2.Value.X);
            double y0 = Math.Min(r1.Value.Y, r2.Value.Y), y1 = Math.Max(r1.Value.Y, r2.Value.Y);
            double paso = C.IntervaloGrilla, h = C.AlturaTextoGrilla;
            if (paso <= 0) { Log.Info("El intervalo de la grilla debe ser mayor que cero."); return; }
            if ((x1 - x0) / paso > 500 || (y1 - y0) / paso > 500) { Log.Info("Demasiadas líneas: aumente el intervalo de la grilla."); return; }

            int lineas = 0;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var ms = Modelo(tr);
                var arial = Arial(tr);
                var marco = Rectangulo(x0, y0, x1 - x0, y1 - y0);
                Agregar(tr, ms, marco, "BR-CARTO-GRILLA");
                marco.LineWeight = LineWeight.LineWeight050;
                double tic = h * 0.8;
                var xs = new List<double>(); var ys = new List<double>();
                for (double x = Math.Ceiling(x0 / paso) * paso; x <= x1 + 1e-9; x += paso) xs.Add(x);
                for (double y = Math.Ceiling(y0 / paso) * paso; y <= y1 + 1e-9; y += paso) ys.Add(y);

                if (!C.GrillaCruces)
                {
                    foreach (var x in xs) { Agregar(tr, ms, new Line(new Point3d(x, y0, 0), new Point3d(x, y1, 0)), "BR-CARTO-GRILLA"); lineas++; }
                    foreach (var y in ys) { Agregar(tr, ms, new Line(new Point3d(x0, y, 0), new Point3d(x1, y, 0)), "BR-CARTO-GRILLA"); lineas++; }
                }
                else
                {
                    double b = paso * 0.04;
                    foreach (var x in xs)
                        foreach (var y in ys)
                        {
                            Agregar(tr, ms, new Line(new Point3d(x - b, y, 0), new Point3d(x + b, y, 0)), "BR-CARTO-GRILLA");
                            Agregar(tr, ms, new Line(new Point3d(x, y - b, 0), new Point3d(x, y + b, 0)), "BR-CARTO-GRILLA");
                            lineas++;
                        }
                    foreach (var x in xs)
                    {
                        Agregar(tr, ms, new Line(new Point3d(x, y0, 0), new Point3d(x, y0 + tic, 0)), "BR-CARTO-GRILLA");
                        Agregar(tr, ms, new Line(new Point3d(x, y1, 0), new Point3d(x, y1 - tic, 0)), "BR-CARTO-GRILLA");
                    }
                    foreach (var y in ys)
                    {
                        Agregar(tr, ms, new Line(new Point3d(x0, y, 0), new Point3d(x0 + tic, y, 0)), "BR-CARTO-GRILLA");
                        Agregar(tr, ms, new Line(new Point3d(x1, y, 0), new Point3d(x1 - tic, y, 0)), "BR-CARTO-GRILLA");
                    }
                }
                // Rótulos: Este abajo y arriba (vertical), Norte a izquierda y derecha
                foreach (var x in xs)
                {
                    string t = "E " + F(x, 0);
                    Texto(tr, ms, t, new Point3d(x, y0 - h * 0.6, 0), h, arial, "BR-CARTO-GRILLA-TXT", null, Math.PI / 2, AttachmentPoint.MiddleRight);
                    Texto(tr, ms, t, new Point3d(x, y1 + h * 0.6, 0), h, arial, "BR-CARTO-GRILLA-TXT", null, Math.PI / 2, AttachmentPoint.MiddleLeft);
                }
                foreach (var y in ys)
                {
                    string t = "N " + F(y, 0);
                    Texto(tr, ms, t, new Point3d(x0 - h * 0.6, y, 0), h, arial, "BR-CARTO-GRILLA-TXT", null, 0, AttachmentPoint.MiddleRight);
                    Texto(tr, ms, t, new Point3d(x1 + h * 0.6, y, 0), h, arial, "BR-CARTO-GRILLA-TXT", null, 0, AttachmentPoint.MiddleLeft);
                }
                Texto(tr, ms, $"CUADRÍCULA UTM  ·  {modPoligonal.Datum}  ·  INTERVALO {F(paso, 0)} m",
                      new Point3d(x0, y0 - h * 9, 0), h, arial, "BR-CARTO-GRILLA-TXT", null, 0, AttachmentPoint.MiddleLeft);
                tr.Commit();
            }
            Log.Info($"Grilla UTM creada ({(C.GrillaCruces ? lineas + " cruces" : lineas + " líneas")}, intervalo {paso} m).");
        }

        // =====================================================================
        //  NORTESC
        // =====================================================================
        public static void NorteYEscala()
        {
            var ed = Ed;
            var rn = ed.GetPoint(new PromptPointOptions("\nPunto del símbolo de NORTE <omitir>: ") { AllowNone = true });
            if (rn.Status == PromptStatus.Cancel) return;
            if (rn.Status == PromptStatus.OK)
                using (var tr = Doc.TransactionManager.StartTransaction()) { Norte(tr, rn.Value); tr.Commit(); }
            var re = ed.GetPoint(new PromptPointOptions($"\nPunto de la ESCALA GRÁFICA 1:{C.Escala} <omitir>: ") { AllowNone = true });
            if (re.Status == PromptStatus.OK)
                using (var tr = Doc.TransactionManager.StartTransaction()) { EscalaGrafica(tr, re.Value); tr.Commit(); }
        }

        private static void Norte(Transaction tr, Point3d c)
        {
            var ms = Modelo(tr);
            double s = C.TamanoNorte;
            const string capa = "BR-CARTO-NORTE";
            Point2d P(double x, double y) => new Point2d(c.X + x, c.Y + y);
            Agregar(tr, ms, new Circle(c, Vector3d.ZAxis, s * 0.36), capa);
            // Flecha del norte geográfico: mitad izquierda rellena
            var punta = P(0, s * 0.5); var izq = P(-s * 0.16, -s * 0.32); var mue = P(0, -s * 0.14); var der = P(s * 0.16, -s * 0.32);
            var pl = new Polyline();
            pl.AddVertexAt(0, punta, 0, 0, 0); pl.AddVertexAt(1, izq, 0, 0, 0); pl.AddVertexAt(2, mue, 0, 0, 0); pl.AddVertexAt(3, der, 0, 0, 0);
            pl.Closed = true;
            Agregar(tr, ms, pl, capa);
            Achurar(tr, ms, new[] { punta, izq, mue }, null, "SOLID", 1, 256, 0, capa, null);
            Texto(tr, ms, "N", new Point3d(c.X, c.Y + s * 0.66, 0), s * 0.2, ArialBlack(tr), capa);
            Texto(tr, ms, "NG", new Point3d(c.X + s * 0.1, c.Y + s * 0.5, 0), s * 0.07, Arial(tr), capa, null, 0, AttachmentPoint.MiddleLeft);
            // Norte magnético: línea girada según la declinación (este positiva, oeste negativa)
            double dec = C.Declinacion;
            if (Math.Abs(dec) > 1e-6)
            {
                double a = (90 - dec) * Math.PI / 180;
                var fin = new Point3d(c.X + Math.Cos(a) * s * 0.55, c.Y + Math.Sin(a) * s * 0.55, 0);
                Agregar(tr, ms, new Line(c, fin), capa).Color = Aci(5);
                var m = Texto(tr, ms, "NM", new Point3d(fin.X + Math.Cos(a) * s * 0.06, fin.Y + Math.Sin(a) * s * 0.06, 0), s * 0.08, Arial(tr), capa);
                m.Color = Aci(5);
                string lado = dec < 0 ? "W" : "E";
                Texto(tr, ms, $"Declinación magnética {Topografia.GMS(Math.Abs(dec))} {lado} ({DateTime.Today:yyyy})",
                      new Point3d(c.X, c.Y - s * 0.52, 0), s * 0.06, Arial(tr), capa);
            }
        }

        private static double Redondo(double v)
        {
            double e = Math.Pow(10, Math.Floor(Math.Log10(v)));
            foreach (double k in new[] { 1, 2, 2.5, 5, 10 }) if (k * e >= v * 0.75) return k * e;
            return 10 * e;
        }

        private static void EscalaGrafica(Transaction tr, Point3d o)
        {
            var ms = Modelo(tr);
            const string capa = "BR-CARTO-ESCALA";
            double k = C.Escala / 1000.0;                  // metros de modelo por mm de papel
            double tramo = Redondo(k * 100 / 5);           // 5 tramos ≈ 100 mm de papel
            double alto = k * 2.5, ht = k * 2.5;
            var arial = Arial(tr);
            for (int i = 0; i < 5; i++)
            {
                double x = o.X + i * tramo;
                Agregar(tr, ms, Rectangulo(x, o.Y, tramo, alto), capa);
                if (i % 2 == 0)
                    Achurar(tr, ms, new[] { new Point2d(x, o.Y), new Point2d(x + tramo, o.Y), new Point2d(x + tramo, o.Y + alto), new Point2d(x, o.Y + alto) },
                            null, "SOLID", 1, 256, 0, capa, null);
                Texto(tr, ms, F(i * tramo, tramo < 1 ? 1 : 0), new Point3d(x, o.Y - ht * 1.2, 0), ht, arial, capa);
            }
            Texto(tr, ms, F(5 * tramo, tramo < 1 ? 1 : 0) + " m", new Point3d(o.X + 5 * tramo, o.Y - ht * 1.2, 0), ht, arial, capa);
            Texto(tr, ms, $"ESCALA GRÁFICA  1:{C.Escala}", new Point3d(o.X + 2.5 * tramo, o.Y + alto + ht * 1.4, 0), ht * 1.2, ArialBlack(tr), capa);
        }

        // =====================================================================
        //  LEYENDA
        // =====================================================================
        private static readonly Dictionary<string, string> Descripciones = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["BR-TOPO-POLIGONAL"] = "Poligonal / lindero", ["BR-TOPO-VERTICE"] = "Vértice de poligonal",
            ["BR-TOPO-VERTICE-TXT"] = "Nombre de vértice", ["BR-TOPO-DISTANCIA"] = "Distancia (m)",
            ["BR-TOPO-ANGULO"] = "Ángulo interno (G-M-S)", ["BR-TOPO-ACHURADO"] = "Área del polígono",
            ["BR-TOPO-AREA"] = "Resumen de área y perímetro", ["BR-TOPO-CURVA"] = "Curva (R, L, Δ, C)",
            ["BR-TOPO-COMPENSADA"] = "Poligonal compensada (Bowditch)", ["BR-TOPO-REPLANTEO"] = "Radiales de replanteo",
            ["BR-CARTO-GRILLA"] = "Cuadrícula UTM", ["BR-CARTO-NORTE"] = "Norte geográfico / magnético",
            ["BR-PTO"] = "Punto topográfico", ["BR-PTO-NUM"] = "Número de punto", ["BR-PTO-COTA"] = "Cota",
            ["BR-PTO-DESC"] = "Descripción del punto",
        };

        private static readonly HashSet<string> Excluidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "0", "DEFPOINTS", "BR-VIEWPORT", "BR-TOPO-CUADRO", "BR-CARTO-LEYENDA", "BR-CARTO-MARCO", "BR-CARTO-GRILLA-TXT", "BR-CARTO-ESCALA" };

        public static void Leyenda()
        {
            var ed = Ed;
            var ko = new PromptKeywordOptions("\nCapas de la leyenda [Seleccion/Todas] <Todas>: ") { AllowNone = true };
            ko.Keywords.Add("Seleccion"); ko.Keywords.Add("Todas");
            var rk = ed.GetKeywords(ko);
            if (rk.Status == PromptStatus.Cancel) return;
            IEnumerable<ObjectId> ids;
            if (rk.Status == PromptStatus.OK && rk.StringResult == "Seleccion")
            {
                var rs = ed.GetSelection();
                if (rs.Status != PromptStatus.OK) return;
                ids = rs.Value.GetObjectIds();
            }
            else
                using (var tr = Doc.TransactionManager.StartTransaction()) ids = Modelo(tr).Cast<ObjectId>().ToList();

            // Capa → tipo de muestra (0 línea, 1 achurado, 2 círculo, 3 texto)
            var tipos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                foreach (var id in ids)
                {
                    if (tr.GetObject(id, OpenMode.ForRead) is not Entity e || Excluidas.Contains(e.Layer)) continue;
                    int t = e is Hatch ? 1 : e is Circle || e is DBPoint ? 2 : e is DBText || e is MText || e is Dimension ? 3 : 0;
                    if (!tipos.TryGetValue(e.Layer, out int a) || (a == 3 && t != 3) || (a == 0 && (t == 1 || t == 2))) tipos[e.Layer] = t;
                }
            }
            if (tipos.Count == 0) { Log.Info("No hay capas para la leyenda."); return; }
            var rp = ed.GetPoint("\nPunto de inserción de la leyenda (esquina superior izquierda): ");
            if (rp.Status != PromptStatus.OK) return;

            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var ms = Modelo(tr);
                var lt = (LayerTable)tr.GetObject(Db.LayerTableId, OpenMode.ForRead);
                double h = C.AlturaTexto, fila = h * 2.6, x = rp.Value.X, y = rp.Value.Y;
                var filas = tipos.OrderBy(k => k.Key).Select(k =>
                {
                    var ltr = (LayerTableRecord)tr.GetObject(lt[k.Key], OpenMode.ForRead);
                    string d = !string.IsNullOrWhiteSpace(ltr.Description) ? ltr.Description : Descripciones.TryGetValue(k.Key, out var s) ? s : k.Key;
                    return (Capa: k.Key, Tipo: k.Value, Texto: d);
                }).ToList();
                double ancho = Math.Max(h * 14, filas.Max(f => f.Texto.Length) * h * 0.75 + h * 7);
                double alto = fila * (filas.Count + 1.3);
                var arial = Arial(tr);
                Agregar(tr, ms, Rectangulo(x, y - alto, ancho, alto), "BR-CARTO-LEYENDA").LineWeight = LineWeight.LineWeight035;
                Agregar(tr, ms, new Line(new Point3d(x, y - fila * 1.3, 0), new Point3d(x + ancho, y - fila * 1.3, 0)), "BR-CARTO-LEYENDA");
                Texto(tr, ms, "LEYENDA", new Point3d(x + ancho / 2, y - fila * 0.65, 0), h * 1.2, ArialBlack(tr), "BR-CARTO-LEYENDA");
                for (int i = 0; i < filas.Count; i++)
                {
                    double yc = y - fila * 1.3 - fila * (i + 0.5);
                    double mx = x + h, mw = h * 4;
                    var f = filas[i];
                    switch (f.Tipo)
                    {
                        case 1:
                            Agregar(tr, ms, Rectangulo(mx, yc - h * 0.6, mw, h * 1.2), f.Capa);
                            Achurar(tr, ms, new[] { new Point2d(mx, yc - h * 0.6), new Point2d(mx + mw, yc - h * 0.6), new Point2d(mx + mw, yc + h * 0.6), new Point2d(mx, yc + h * 0.6) },
                                    null, "SOLID", 1, 256, 50, f.Capa, null);
                            break;
                        case 2:
                            Agregar(tr, ms, new Circle(new Point3d(mx + mw / 2, yc, 0), Vector3d.ZAxis, h * 0.45), f.Capa);
                            AchurarCirculo(tr, ms, new Point2d(mx + mw / 2, yc), h * 0.45, 256, f.Capa, null);
                            break;
                        case 3:
                            Texto(tr, ms, "Abc", new Point3d(mx + mw / 2, yc, 0), h * 0.9, arial, f.Capa);
                            break;
                        default:
                            Agregar(tr, ms, new Line(new Point3d(mx, yc, 0), new Point3d(mx + mw, yc, 0)), f.Capa).LineWeight = LineWeight.LineWeight035;
                            break;
                    }
                    Texto(tr, ms, f.Texto, new Point3d(mx + mw + h * 1.5, yc, 0), h * 0.85, arial, "BR-CARTO-LEYENDA", null, 0, AttachmentPoint.MiddleLeft);
                }
                tr.Commit();
                Log.Info($"Leyenda con {filas.Count} elementos.");
            }
        }

        // =====================================================================
        //  MEMBRETE: marco ISO + membrete del profesional (bloque en mm)
        // =====================================================================
        public static readonly string[] Formatos = { "ISO A0", "ISO A1", "ISO A2", "ISO A3", "ISO A4" };
        public const string PrefijoMarco = "BR_MARCO_CIP_";

        public static (double W, double H) Hoja(string formato)
        {
            switch ((formato ?? "").ToUpperInvariant().Replace("ISO", "").Trim())
            {
                case "A0": return (1189, 841);
                case "A2": return (594, 420);
                case "A3": return (420, 297);
                case "A4": return (297, 210);
                default: return (841, 594);
            }
        }

        /// <summary>Área de dibujo del marco (mm, relativa a la esquina inferior izquierda de la hoja): márgenes ISO 20 / 10 mm.</summary>
        public static Extents2d AreaDibujo(string formato) { var (w, h) = Hoja(formato); return new Extents2d(20, 10, w - 10, h - 10); }

        private static string Clave(string formato) => (formato ?? "ISO A1").ToUpperInvariant().Replace("ISO", "").Trim();

        public static Dictionary<string, string> Valores(int escala)
        {
            var c = C;
            string ubic = string.Join(" - ", new[] { c.Distrito, c.Provincia, c.Departamento }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return new Dictionary<string, string>
            {
                ["PROYECTO"] = c.Proyecto, ["PLANO"] = "PLANO PERIMÉTRICO Y TOPOGRÁFICO", ["PROPIETARIO"] = c.Propietario,
                ["UBICACION"] = ubic, ["PROFESIONAL"] = c.Profesional, ["CIP"] = c.RegistroCIP,
                ["ESCALA"] = "1/" + escala.ToString(Inv), ["FECHA"] = DateTime.Today.ToString("dd/MM/yyyy", Inv),
                ["DIBUJO"] = Licencia.Empresa, ["LAMINA"] = c.Lamina, ["DATUM"] = modPoligonal.Datum,
            };
        }

        /// <summary>Crea (si no existe) el bloque del marco ISO con membrete. Devuelve su nombre.</summary>
        public static string BloqueMarco(Transaction tr, string formato)
        {
            string nombre = PrefijoMarco + Clave(formato);
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            if (bt.Has(nombre)) return nombre;
            var (W, H) = Hoja(formato);
            var blk = new BlockTableRecord { Name = nombre, Origin = Point3d.Origin };
            bt.UpgradeOpen();
            bt.Add(blk);
            tr.AddNewlyCreatedDBObject(blk, true);
            var arial = Arial(tr); var negra = ArialBlack(tr);
            Capa(tr, "BR-CARTO-MARCO");

            void E(Entity e, LineWeight lw = LineWeight.ByLayer) { e.Layer = "BR-CARTO-MARCO"; e.LineWeight = lw; blk.AppendEntity(e); tr.AddNewlyCreatedDBObject(e, true); }
            void T(string s, double x, double y, double h, ObjectId st, AttachmentPoint j = AttachmentPoint.TopLeft)
            { var t = new DBText { TextString = s, Height = h, TextStyleId = st, Position = new Point3d(x, y, 0), Justify = j, AlignmentPoint = new Point3d(x, y, 0) }; E(t); }
            void A(string tag, string etiqueta, double x, double y, double h)
            {
                var a = new AttributeDefinition(new Point3d(x, y, 0), "", tag, etiqueta, arial)
                { Height = h, Justify = AttachmentPoint.MiddleLeft, AlignmentPoint = new Point3d(x, y, 0) };
                E(a);
            }
            void Celda(double x, double y, double w, double h, string etiqueta, string tag, double hv)
            {
                E(Rectangulo(x, y, w, h), LineWeight.LineWeight025);
                T(etiqueta, x + 1.2, y + h - 1.0, 1.6, arial);
                if (tag != null) A(tag, etiqueta, x + 2, y + (h - 2.4) / 2, hv);
            }

            E(Rectangulo(0, 0, W, H), LineWeight.LineWeight013);                     // borde de la hoja (corte)
            E(Rectangulo(20, 10, W - 30, H - 20), LineWeight.LineWeight070);         // marco ISO 5457
            // Membrete: 180 x 64 mm (A3/A4: 170 mm) en la esquina inferior derecha
            double mw = W <= 420 ? 170 : 180, x0 = W - 10 - mw, y = 10;
            Celda(x0, y, mw * 0.25, 10, "ESCALA", "ESCALA", 2.5);
            Celda(x0 + mw * 0.25, y, mw * 0.25, 10, "FECHA", "FECHA", 2.5);
            Celda(x0 + mw * 0.5, y, mw * 0.25, 10, "DIBUJO", "DIBUJO", 2.5);
            Celda(x0 + mw * 0.75, y, mw * 0.25, 10, "LÁMINA", "LAMINA", 3.5);
            y += 10;
            Celda(x0, y, mw * 0.45, 14, "PROFESIONAL RESPONSABLE", "PROFESIONAL", 2.5);
            Celda(x0 + mw * 0.45, y, mw * 0.25, 14, "REG. CIP N°", "CIP", 2.8);
            Celda(x0 + mw * 0.7, y, mw * 0.3, 14, "FIRMA Y SELLO", null, 0);
            y += 14;
            Celda(x0, y, mw * 0.6, 8, "UBICACIÓN", "UBICACION", 2.2);
            Celda(x0 + mw * 0.6, y, mw * 0.4, 8, "SISTEMA DE COORDENADAS", "DATUM", 2.2);
            y += 8;
            Celda(x0, y, mw, 8, "PROPIETARIO / SOLICITANTE", "PROPIETARIO", 2.5);
            y += 8;
            Celda(x0, y, mw, 10, "PLANO", "PLANO", 3.0);
            y += 10;
            E(Rectangulo(x0, y, mw * 0.25, 14), LineWeight.LineWeight035);
            T(Licencia.Empresa, x0 + mw * 0.125, y + 7, 4, negra, AttachmentPoint.MiddleCenter);
            Celda(x0 + mw * 0.25, y, mw * 0.75, 14, "PROYECTO", "PROYECTO", 3.0);
            return nombre;
        }

        public static ObjectId InsertarMarco(Transaction tr, BlockTableRecord destino, string formato, Point3d punto, double escala, IDictionary<string, string> valores)
        {
            string nombre = BloqueMarco(tr, formato);
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            var def = (BlockTableRecord)tr.GetObject(bt[nombre], OpenMode.ForRead);
            var br = new BlockReference(punto, def.ObjectId) { ScaleFactors = new Scale3d(escala) };
            Agregar(tr, destino, br, "BR-CARTO-MARCO");
            foreach (ObjectId id in def)
            {
                if (tr.GetObject(id, OpenMode.ForRead) is not AttributeDefinition ad || ad.Constant) continue;
                var ar = new AttributeReference();
                ar.SetAttributeFromBlock(ad, br.BlockTransform);
                if (valores != null && valores.TryGetValue(ad.Tag, out var v)) ar.TextString = v ?? "";
                br.AttributeCollection.AppendAttribute(ar);
                tr.AddNewlyCreatedDBObject(ar, true);
            }
            return br.ObjectId;
        }

        public static void Membrete()
        {
            var ed = Ed;
            var c = C;
            var (w, h) = Hoja(c.FormatoHoja);
            double k = c.Escala / 1000.0;
            var rp = ed.GetPoint($"\nEsquina inferior izquierda del marco {c.FormatoHoja} a escala 1:{c.Escala} ({F(w * k, 1)} x {F(h * k, 1)} m): ");
            if (rp.Status != PromptStatus.OK) return;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                InsertarMarco(tr, Modelo(tr), c.FormatoHoja, rp.Value, k, Valores(c.Escala));
                tr.Commit();
            }
            Log.Info($"Marco {c.FormatoHoja} con membrete insertado a escala 1:{c.Escala}. Use AUTOLAYOUT para llevarlo a un layout.");
        }

        // =====================================================================
        //  AUTOLAYOUT
        // =====================================================================
        private static readonly int[] EscalasNormales = { 50, 75, 100, 125, 200, 250, 500, 750, 1000, 1250, 1500, 2000, 2500, 5000, 7500, 10000, 15000, 20000, 25000, 50000, 100000 };

        public static void AutoLayout()
        {
            var ed = Ed;
            var c = C;
            var pe = new PromptEntityOptions("\nSeleccione el marco BR_MARCO_CIP del modelo o [Ventana] <Ventana>: ") { AllowNone = true };
            pe.Keywords.Add("Ventana");
            pe.SetRejectMessage("\nDebe ser un marco insertado con MEMBRETE.");
            pe.AddAllowedClass(typeof(BlockReference), true);
            var re = ed.GetEntity(pe);
            if (re.Status == PromptStatus.Cancel) return;

            string formato = c.FormatoHoja;
            int escala = c.Escala;
            Point2d centro;
            Dictionary<string, string> valores;
            var area = AreaDibujo(formato);

            if (re.Status == PromptStatus.OK)
            {
                using var tr = Doc.TransactionManager.StartTransaction();
                var br = (BlockReference)tr.GetObject(re.ObjectId, OpenMode.ForRead);
                string nom = ((BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead)).Name;
                if (!nom.StartsWith(PrefijoMarco, StringComparison.OrdinalIgnoreCase)) { Log.Info("Ese bloque no es un marco BR_MARCO_CIP. Use MEMBRETE o la opción Ventana."); return; }
                formato = "ISO " + nom.Substring(PrefijoMarco.Length);
                escala = (int)Math.Round(br.ScaleFactors.X * 1000);
                area = AreaDibujo(formato);
                var m = area.MinPoint; var M = area.MaxPoint;
                var pc = new Point3d((m.X + M.X) / 2, (m.Y + M.Y) / 2, 0).TransformBy(br.BlockTransform);
                centro = new Point2d(pc.X, pc.Y);
                valores = new Dictionary<string, string>();
                foreach (ObjectId id in br.AttributeCollection)
                {
                    var a = (AttributeReference)tr.GetObject(id, OpenMode.ForRead);
                    valores[a.Tag] = a.TextString;
                }
            }
            else
            {
                var r1 = ed.GetPoint("\nPrimera esquina del área a mostrar: ");
                if (r1.Status != PromptStatus.OK) return;
                var r2 = ed.GetCorner("\nEsquina opuesta: ", r1.Value);
                if (r2.Status != PromptStatus.OK) return;
                double vw = Math.Abs(r2.Value.X - r1.Value.X), vh = Math.Abs(r2.Value.Y - r1.Value.Y);
                double aw = area.MaxPoint.X - area.MinPoint.X, ah = area.MaxPoint.Y - area.MinPoint.Y - 70;   // libre sobre el membrete
                double necesaria = Math.Max(vw / aw, vh / ah) * 1000;
                if (necesaria > escala)
                {
                    int nueva = EscalasNormales.FirstOrDefault(e => e >= necesaria);
                    if (nueva == 0) nueva = (int)Math.Ceiling(necesaria / 1000) * 1000;
                    Log.Info($"El área no entra a 1:{escala} en {formato}: se usa 1:{nueva}.");
                    escala = nueva;
                }
                centro = new Point2d((r1.Value.X + r2.Value.X) / 2, (r1.Value.Y + r2.Value.Y) / 2);
                valores = Valores(escala);
            }
            valores["ESCALA"] = "1/" + escala.ToString(Inv);

            string nombreLay;
            object lcv = null;
            try { lcv = AcApp.GetSystemVariable("LAYOUTCREATEVIEWPORT"); AcApp.SetSystemVariable("LAYOUTCREATEVIEWPORT", 0); } catch { }
            try
            {
                var lm = LayoutManager.Current;
                int n = 1;
                do nombreLay = $"{(string.IsNullOrWhiteSpace(c.Lamina) ? "PT" : Regex.Replace(c.Lamina, @"[-_ ]?\d+$", ""))}-{n++:00}"; while (lm.LayoutExists(nombreLay));
                using (var tr = Doc.TransactionManager.StartTransaction())
                {
                    var layId = lm.CreateLayout(nombreLay);
                    var lay = (Layout)tr.GetObject(layId, OpenMode.ForWrite);
                    ConfigurarPapel(lay, formato);
                    var ps = (BlockTableRecord)tr.GetObject(lay.BlockTableRecordId, OpenMode.ForWrite);
                    if (valores.ContainsKey("LAMINA")) valores["LAMINA"] = nombreLay;
                    InsertarMarco(tr, ps, formato, Point3d.Origin, 1.0, valores);
                    // Ventana gráfica en el área de dibujo del marco, a escala
                    double w = area.MaxPoint.X - area.MinPoint.X, h = area.MaxPoint.Y - area.MinPoint.Y;
                    var vp = new Viewport
                    {
                        CenterPoint = new Point3d(area.MinPoint.X + w / 2, area.MinPoint.Y + h / 2, 0), Width = w, Height = h,
                    };
                    Agregar(tr, ps, vp, "BR-VIEWPORT");
                    var capaVp = (LayerTableRecord)tr.GetObject(Capa(tr, "BR-VIEWPORT"), OpenMode.ForWrite);
                    capaVp.IsPlottable = false;
                    vp.On = true;
                    vp.ViewCenter = centro;
                    vp.CustomScale = 1000.0 / escala;
                    vp.Locked = true;
                    tr.Commit();
                }
                lm.CurrentLayout = nombreLay;
            }
            finally { try { if (lcv != null) AcApp.SetSystemVariable("LAYOUTCREATEVIEWPORT", lcv); } catch { } }
            Log.Info($"Layout {nombreLay} creado: {formato}, escala 1:{escala}, ventana bloqueada. Para trazar use DWG To PDF.");
        }

        public static void ConfigurarPapelIso(Layout lay, string formato) => ConfigurarPapel(lay, formato);

        /// <summary>Trazador DWG To PDF, papel ISO a sangre completa del formato, en mm, horizontal y 1:1.</summary>
        private static void ConfigurarPapel(Layout lay, string formato)
        {
            try
            {
                var psv = PlotSettingsValidator.Current;
                psv.SetPlotConfigurationName(lay, "DWG To PDF.pc3", null);
                psv.RefreshLists(lay);
                string a = Clave(formato);
                var lista = psv.GetCanonicalMediaNameList(lay).Cast<string>().ToList();
                string media = lista.FirstOrDefault(m => m.StartsWith("ISO_full_bleed_" + a + "_", StringComparison.OrdinalIgnoreCase))
                            ?? lista.FirstOrDefault(m => m.StartsWith("ISO_expand_" + a + "_", StringComparison.OrdinalIgnoreCase))
                            ?? lista.FirstOrDefault(m => m.StartsWith("ISO_" + a + "_", StringComparison.OrdinalIgnoreCase));
                if (media == null) { Log.Info($"El trazador no tiene papel {formato}: configure la página a mano."); return; }
                psv.SetCanonicalMediaName(lay, media);
                psv.SetPlotPaperUnits(lay, PlotPaperUnit.Millimeters);
                var mm = Regex.Match(media, @"\(([\d.]+)_x_([\d.]+)_MM\)", RegexOptions.IgnoreCase);
                bool vertical = mm.Success && double.Parse(mm.Groups[1].Value, Inv) < double.Parse(mm.Groups[2].Value, Inv);
                psv.SetPlotRotation(lay, vertical ? PlotRotation.Degrees090 : PlotRotation.Degrees000);
                psv.SetPlotType(lay, Autodesk.AutoCAD.DatabaseServices.PlotType.Layout);
                psv.SetUseStandardScale(lay, true);
                psv.SetStdScaleType(lay, StdScaleType.StdScale1To1);
                psv.SetPlotCentered(lay, false);
                psv.SetPlotOrigin(lay, new Point2d(0, 0));
            }
            catch (Exception ex) { Log.Info("No se pudo configurar el papel: " + ex.Message); }
        }
    }
}

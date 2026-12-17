// =====================================================================================
//  Poligonales abiertas y cerradas: TOPOPOLIG (suite completa), POLIG, TRAZAPOL y ACOTACURVA
//  - Vértices con círculo achurado (radio y color configurables) y nombre en Arial Black.
//  - Distancias con cotas alineadas de AutoCAD (solo el texto, dentro del polígono).
//  - Ángulos internos con cotas angulares de AutoCAD en grados-minutos-segundos.
//  - Achurado del polígono, resumen de área / perímetro / hectáreas en el centro.
//  - Cuadros de datos técnicos (vértice, tramo, distancia, rumbo, azimut, UTM) en el modelo,
//    en lista horizontal o vertical, cuadro resumen y exportación a Excel.
//  Todo en capas BR-TOPO-* a colores.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;
using static VialPeru.Plugin.Topo.AcadTopo;

namespace VialPeru.Plugin.Topo
{
    /// <summary>Una poligonal ya ordenada y calculada.</summary>
    public sealed class Poligono
    {
        public string Nombre { get; set; }
        public string Handle { get; set; }
        public ObjectId Id { get; set; }
        public List<(double X, double Y)> P { get; set; }
        public bool Cerrado { get; set; }
        public string[] Vertices { get; set; }
        /// <summary>Ángulo en cada vértice (interno si es cerrado); NaN en los extremos de una abierta.</summary>
        public double[] Angulos { get; set; }
        public double Area { get; set; }
        public double Perimetro { get; set; }
        public (double X, double Y) Centro { get; set; }
        public int Tramos => Cerrado ? P.Count : P.Count - 1;
        public (double X, double Y) Sig(int i) => P[(i + 1) % P.Count];
    }

    public static class modPoligonal
    {
        private static ConfigTopo C => ConfigTopo.Actual;

        // =====================================================================
        //  Cálculo
        // =====================================================================
        public static Poligono Preparar(Transaction tr, ObjectId id, string nombre)
        {
            var cur = (Curve)tr.GetObject(id, OpenMode.ForRead);
            var v = Vertices(tr, cur, out bool cerrado);
            if (v.Count < 2) throw new InvalidOperationException("La polilínea necesita al menos 2 vértices.");
            if (cerrado && v.Count < 3) cerrado = false;
            if (cerrado)
            {
                bool antihorario = Topografia.AreaConSigno(v) > 0;
                if (antihorario == C.SentidoHorario)    // invierte el sentido manteniendo el primer vértice
                {
                    var r = new List<(double X, double Y)> { v[0] };
                    for (int i = v.Count - 1; i >= 1; i--) r.Add(v[i]);
                    v = r;
                }
            }
            int n = v.Count;
            double[] ang = new double[n];
            if (cerrado) ang = Topografia.AngulosInternos(v);
            else
            {
                ang[0] = ang[n - 1] = double.NaN;
                for (int i = 1; i < n - 1; i++)
                {
                    double a = Topografia.AnguloAntihorario(v[i - 1], v[i], v[i + 1]);
                    ang[i] = Math.Min(a, 360 - a);
                }
            }
            return new Poligono
            {
                Nombre = nombre, Id = id, Handle = cur.Handle.ToString(), P = v, Cerrado = cerrado,
                Vertices = Enumerable.Range(0, n).Select(i => EstilosTopo.Activo.NombreVertice(i)).ToArray(),
                Angulos = ang,
                Area = cerrado ? Topografia.Area(v) : 0,
                Perimetro = Topografia.Perimetro(v, cerrado),
                Centro = Topografia.Centroide(v),
            };
        }

        // =====================================================================
        //  Estilos de cota
        // =====================================================================
        public static ObjectId CotaDistancia(Transaction tr) => EstiloCota(tr, "BR_TOPO_DISTANCIA", r =>
        {
            r.Dimtxt = C.AlturaCota; r.Dimgap = C.AlturaCota * 0.25; r.Dimasz = C.AlturaCota * 0.5;
            r.Dimdec = Math.Max(0, Math.Min(8, C.DecimalesDistancia)); r.Dimlunit = 2;
            r.Dimse1 = r.Dimse2 = true;     // sin líneas de extensión
            r.Dimsd1 = r.Dimsd2 = true;     // sin línea de cota ni flechas: solo el texto
            r.Dimtad = 0;
        });

        public static ObjectId CotaAngulo(Transaction tr) => EstiloCota(tr, "BR_TOPO_ANGULO", r =>
        {
            r.Dimtxt = C.AlturaCota; r.Dimgap = C.AlturaCota * 0.2; r.Dimasz = C.AlturaCota * 0.6;
            r.Dimaunit = 1;                                              // grados-minutos-segundos
            r.Dimadec = Math.Min(8, 4 + Math.Max(0, C.DecimalesSegundos)); // 4 = 0d00'00"
            r.Dimse1 = r.Dimse2 = true;
            r.Dimtad = 1;
        });

        public static ObjectId CotaArco(Transaction tr) => EstiloCota(tr, "BR_TOPO_ARCO", r =>
        {
            r.Dimtxt = C.AlturaCota; r.Dimgap = C.AlturaCota * 0.2; r.Dimasz = C.AlturaCota * 0.6;
            r.Dimdec = Math.Max(0, Math.Min(8, C.DecimalesDistancia)); r.Dimlunit = 2;
            r.Dimarcsym = 0;                // símbolo de arco antes del texto
            r.Dimtad = 1;
        });

        // =====================================================================
        //  Anotación de una poligonal
        // =====================================================================
        /// <summary>Anota la poligonal con el estilo de poligonal activo (biblioteca A-F y personales).</summary>
        public static void Anotar(Transaction tr, BlockTableRecord ms, Poligono p, bool achurar)
            => modEstiloPoligonal.Anotar(tr, ms, p, EstilosTopo.Activo, achurar);

        // =====================================================================
        //  Cuadros
        // =====================================================================
        public static string Datum => $"WGS84 UTM {C.ZonaUTM}{(C.HemisferioSur ? "S" : "N")}";

        public static DatosTabla Cuadro(Poligono p) => modEstiloPoligonal.Cuadro(p, EstilosTopo.Activo, Datum);

        public static DatosTabla CuadroResumen(IList<Poligono> ps)
        {
            var c = C;
            var d = new DatosTabla
            {
                Hoja = "RESUMEN", Titulo = $"CUADRO RESUMEN DE POLIGONALES  ({Datum})",
                Cabecera = new[] { "POLÍGONO", "TIPO", "VÉRTICES", "PERÍMETRO (m)", "ÁREA (m²)", "ÁREA (ha)" },
                Colores = new short[] { 1, 7, 2, 3, 5, 4 },
            };
            foreach (var p in ps)
                d.Filas.Add(new[]
                {
                    p.Nombre, p.Cerrado ? "CERRADA" : "ABIERTA", p.P.Count.ToString(Inv), Fx(p.Perimetro, c.DecimalesDistancia),
                    p.Cerrado ? Fx(p.Area, c.DecimalesArea) : "", p.Cerrado ? Fx(p.Area / 10000, 4) : "",
                });
            double area = ps.Where(p => p.Cerrado).Sum(p => p.Area);
            d.Pies.Add($"TOTAL: {ps.Count} poligonal(es)  ·  ÁREA = {F(area, c.DecimalesArea)} m²  ·  {F(area / 10000, 4)} ha");
            return d;
        }

        /// <summary>Dibuja los cuadros en lista horizontal o vertical a partir del punto (esquina superior izquierda).</summary>
        public static void DibujarCuadros(Transaction tr, IList<DatosTabla> tablas, Point3d inicio)
        {
            var ms = Modelo(tr);
            double h = C.AlturaTextoTabla, gap = h * 4;
            double x = inicio.X, y = inicio.Y;
            foreach (var d in tablas)
            {
                var (w, alto) = DibujarTabla(tr, ms, d, new Point3d(x, y, 0), h);
                if (C.CuadrosHorizontal) x += w + gap; else y -= alto + gap;
            }
        }

        // =====================================================================
        //  Comandos TOPOPOLIG (suite completa) y POLIG (acotar y cuadro)
        // =====================================================================
        public static void Ejecutar(bool suite)
        {
            var c = C;
            var ids = Seleccionar("\nSeleccione las poligonales (abiertas o cerradas, una o varias): ", "LWPOLYLINE,POLYLINE");
            if (ids.Length == 0) return;
            var lista = new List<Poligono>();
            var doc = Doc;
            using (var tr = doc.TransactionManager.StartTransaction())
            {
                var ms = Modelo(tr);
                int k = 1;
                foreach (var id in ids)
                {
                    try { lista.Add(Preparar(tr, id, $"{c.NombrePoligono} {k++}")); }
                    catch (Exception ex) { Log.Info("Se omite un objeto: " + ex.Message); }
                }
                if (lista.Count == 0) return;
                if (c.ReemplazarAnteriores)
                {
                    int b = BorrarAnotaciones(tr, new HashSet<string>(lista.Select(p => p.Handle)));
                    if (b > 0) Log.Info($"Se reemplazaron {b} anotaciones anteriores.");
                }
                foreach (var p in lista) Anotar(tr, ms, p, achurar: suite);
                tr.Commit();
            }
            foreach (var p in lista)
                Log.Info(p.Cerrado
                    ? $"{p.Nombre}: {p.P.Count} vértices · área {F(p.Area, c.DecimalesArea)} m² ({F(p.Area / 10000, 4)} ha) · perímetro {F(p.Perimetro, 2)} m"
                    : $"{p.Nombre} (abierta): {p.P.Count} vértices · longitud {F(p.Perimetro, 2)} m");

            var tablas = lista.Select(Cuadro).ToList();
            if (c.CuadroResumen && lista.Count > 1) tablas.Add(CuadroResumen(lista));
            if (c.CrearCuadros)
            {
                var op = new PromptPointOptions($"\nPunto de inserción de los cuadros ({(c.CuadrosHorizontal ? "en lista horizontal" : "en lista vertical")}) <omitir>: ") { AllowNone = true };
                var r = Ed.GetPoint(op);
                if (r.Status == PromptStatus.OK)
                    using (var tr = doc.TransactionManager.StartTransaction()) { DibujarCuadros(tr, tablas, r.Value); tr.Commit(); }
            }
            if (suite && c.ExportarExcel)
            {
                string ruta = RutaSalida("Poligonales", "xlsx");
                Excel(ruta, tablas);
                Log.Info("Excel: " + ruta);
                if (c.AbrirExcel) Abrir(ruta);
            }
        }

        // =====================================================================
        //  TRAZAPOL: trazar poligonal por azimut o rumbo y distancia
        // =====================================================================
        public static void Trazar()
        {
            var ed = Ed;
            var r0 = ed.GetPoint("\nPunto inicial de la poligonal (clic o coordenadas E,N): ");
            if (r0.Status != PromptStatus.OK) return;
            var pts = new List<Point3d> { r0.Value };
            ObjectId plId = ObjectId.Null;
            bool cerrar = false;

            void Actualizar()
            {
                using var tr = Doc.TransactionManager.StartTransaction();
                var ms = Modelo(tr);
                Polyline pl;
                if (plId.IsNull) { pl = new Polyline(); Agregar(tr, ms, pl, "BR-TOPO-POLIGONAL"); plId = pl.ObjectId; }
                else pl = (Polyline)tr.GetObject(plId, OpenMode.ForWrite);
                while (pl.NumberOfVertices > 0) pl.RemoveVertexAt(pl.NumberOfVertices - 1);
                for (int i = 0; i < pts.Count; i++) pl.AddVertexAt(i, new Point2d(pts[i].X, pts[i].Y), 0, 0, 0);
                pl.Closed = cerrar;
                tr.Commit();
            }

            while (true)
            {
                var o = new PromptStringOptions($"\nTramo {pts.Count}: azimut o rumbo (45°30'15\" · 45d30'15\" · 45 30 15 · N45d30'15\"E) [Cerrar/Deshacer] <Terminar>: ") { AllowSpaces = true };
                var rs = ed.GetString(o);
                if (rs.Status != PromptStatus.OK) break;
                string s = rs.StringResult.Trim();
                if (s.Length == 0) break;
                string u = s.ToUpperInvariant();
                if (u == "C" || u == "CERRAR") { if (pts.Count >= 3) { cerrar = true; Actualizar(); break; } ed.WriteMessage("\nSe necesitan al menos 3 vértices para cerrar."); continue; }
                if (u == "D" || u == "DESHACER" || u == "U") { if (pts.Count > 1) { pts.RemoveAt(pts.Count - 1); Actualizar(); } continue; }
                double az;
                try { az = Topografia.LeerAngulo(s); }
                catch (FormatException ex) { ed.WriteMessage("\n" + ex.Message); continue; }
                var od = new PromptDistanceOptions("\nDistancia horizontal (m): ") { BasePoint = pts[pts.Count - 1], UseBasePoint = true, AllowNegative = false, AllowZero = false };
                var rd = ed.GetDistance(od);
                if (rd.Status != PromptStatus.OK) continue;
                double rad = az * Math.PI / 180, ult = rd.Value;
                var p = pts[pts.Count - 1];
                pts.Add(new Point3d(p.X + ult * Math.Sin(rad), p.Y + ult * Math.Cos(rad), p.Z));
                Actualizar();
                ed.WriteMessage($"\n  {Topografia.Rumbo(az)}  ·  Az {Topografia.GMS(az)}  ·  {ult:F3} m  →  E {pts[pts.Count - 1].X:F3}  N {pts[pts.Count - 1].Y:F3}");
            }
            if (plId.IsNull) return;
            if (!cerrar && pts.Count > 2)
            {
                double err = pts[0].DistanceTo(pts[pts.Count - 1]);
                ed.WriteMessage($"\nError de cierre respecto al punto inicial: {err:F3} m. Use BOWDITCH para compensar.");
            }
            var ko = new PromptKeywordOptions("\n¿Acotar la poligonal ahora? [Si/No] <Si>: ") { AllowNone = true };
            ko.Keywords.Add("Si"); ko.Keywords.Add("No");
            var rk = ed.GetKeywords(ko);
            if (rk.Status == PromptStatus.None || (rk.Status == PromptStatus.OK && rk.StringResult == "Si"))
            {
                Poligono pol;
                using (var tr = Doc.TransactionManager.StartTransaction())
                {
                    pol = Preparar(tr, plId, $"{C.NombrePoligono} 1");
                    Anotar(tr, Modelo(tr), pol, achurar: true);
                    tr.Commit();
                }
                if (C.CrearCuadros)
                {
                    var rp = ed.GetPoint(new PromptPointOptions("\nPunto de inserción del cuadro <omitir>: ") { AllowNone = true });
                    if (rp.Status == PromptStatus.OK)
                        using (var tr = Doc.TransactionManager.StartTransaction()) { DibujarCuadros(tr, new[] { Cuadro(pol) }, rp.Value); tr.Commit(); }
                }
            }
        }

        // =====================================================================
        //  ACOTACURVA: longitud de arco, radio, delta y cuerda de cada curva
        // =====================================================================
        public static void AcotarCurvas()
        {
            var ids = Seleccionar("\nSeleccione arcos o polilíneas con curvas: ", "ARC,LWPOLYLINE");
            if (ids.Length == 0) return;
            int n = 0;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var ms = Modelo(tr);
                ObjectId est = CotaArco(tr), arial = Arial(tr);
                foreach (var id in ids)
                {
                    var e = tr.GetObject(id, OpenMode.ForRead);
                    if (e is Arc a)
                    {
                        double sweep = a.EndAngle - a.StartAngle; if (sweep <= 0) sweep += 2 * Math.PI;
                        double mid = a.StartAngle + sweep / 2;
                        var m = new Point3d(a.Center.X + a.Radius * Math.Cos(mid), a.Center.Y + a.Radius * Math.Sin(mid), 0);
                        Etiquetar(tr, ms, est, arial, a.Center, a.StartPoint, a.EndPoint, m, a.Radius, sweep, a.Handle.ToString());
                        n++;
                    }
                    else if (e is Polyline pl)
                    {
                        int segs = pl.Closed ? pl.NumberOfVertices : pl.NumberOfVertices - 1;
                        for (int i = 0; i < segs; i++)
                        {
                            double b = pl.GetBulgeAt(i);
                            if (Math.Abs(b) < 1e-9) continue;
                            var s = pl.GetPoint3dAt(i); var f = pl.GetPoint3dAt((i + 1) % pl.NumberOfVertices);
                            double cuerda = s.DistanceTo(f);
                            double sweep = 4 * Math.Atan(Math.Abs(b));
                            double r = cuerda / (2 * Math.Sin(sweep / 2));
                            double dx = (f.X - s.X) / cuerda, dy = (f.Y - s.Y) / cuerda;
                            double rx = dy, ry = -dx;                       // normal derecha de la cuerda
                            double sag = b * cuerda / 2;                    // flecha con signo
                            var mc = new Point3d((s.X + f.X) / 2, (s.Y + f.Y) / 2, 0);
                            var m = new Point3d(mc.X + rx * sag, mc.Y + ry * sag, 0);
                            double dc = r - Math.Abs(sag);                  // del punto medio de la cuerda al centro
                            double sg = Math.Sign(b);
                            var cen = new Point3d(mc.X - sg * rx * dc, mc.Y - sg * ry * dc, 0);
                            Etiquetar(tr, ms, est, arial, cen, s, f, m, r, sweep, pl.Handle.ToString() + ":" + i);
                            n++;
                        }
                    }
                }
                tr.Commit();
            }
            Log.Info($"{n} curva(s) acotada(s) con longitud de arco, radio, delta y cuerda.");
        }

        private static void Etiquetar(Transaction tr, BlockTableRecord ms, ObjectId estilo, ObjectId arial, Point3d cen, Point3d s, Point3d f,
            Point3d m, double r, double sweep, string origen)
        {
            double off = C.AlturaCota * 2.5;
            double ux = (m.X - cen.X) / r, uy = (m.Y - cen.Y) / r;
            var arcoPt = new Point3d(m.X + ux * off, m.Y + uy * off, 0);
            Agregar(tr, ms, new ArcDimension(cen, s, f, arcoPt, "", estilo), "BR-TOPO-CURVA", origen);
            double L = r * sweep, cuerda = s.DistanceTo(f);
            var mt = new MText
            {
                Contents = $"R = {F(r, 2)} m\\PL = {F(L, 2)} m\\PΔ = {Topografia.GMS(sweep * 180 / Math.PI, C.DecimalesSegundos)}\\PC = {F(cuerda, 2)} m",
                TextHeight = C.AlturaCota, TextStyleId = arial, Attachment = AttachmentPoint.MiddleCenter,
                Location = new Point3d(m.X - ux * C.AlturaCota * 4, m.Y - uy * C.AlturaCota * 4, 0),
            };
            Agregar(tr, ms, mt, "BR-TOPO-CURVA", origen);
        }
    }
}

// =====================================================================================
//  PLANO PERIMÉTRICO A3-A2-A1 (comando PLANOPERIMETRICO)
//   · Aplicar  : anota el polígono en el modelo (vértices, marcadores, cotas, ángulos, hatch)
//   · Generar  : layout ISO con viewport perimétrico y de ubicación, grilla de coordenadas,
//                norte, títulos, cuadro de datos técnicos y membrete
//   · Etiquetas: cuadro del centroide y leyenda en el espacio actual
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using VialPeru.Normativa;
using VialPeru.Normativa.Poligonal;
using VialPeru.Plugin.Core;
using static VialPeru.Plugin.Topo.AcadTopo;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.Topo
{
    public static class modPlanoPerimetrico
    {
        private static ConfigPlano P => ConfigPlano.Actual;
        private const string MarcaLayout = "PP-LAYOUT";
        private const string CapaPol = "BR-PLANO-POLIGONO", CapaHatch = "BR-PLANO-HATCH", CapaVert = "BR-PLANO-VERTICES",
                             CapaCota = "BR-PLANO-COTAS", CapaAng = "BR-PLANO-ANGULOS", CapaPapel = "BR-PLANO-PAPEL",
                             CapaMemb = "BR-PLANO-MEMBRETE", CapaVp = "BR-PLANO-VIEWPORT", CapaEtiq = "BR-PLANO-ETIQUETAS";

        /// <summary>Handle de la polilínea con la que se trabaja (se recuerda mientras el dibujo esté abierto).</summary>
        private static string _handle;
        private static string _dibujo;

        // =====================================================================
        //  Selección del polígono
        // =====================================================================
        public static void Seleccionar()
        {
            var pe = new PromptEntityOptions("\nSeleccione la polilínea cerrada del predio: ");
            pe.SetRejectMessage("\nDebe ser una polilínea.");
            pe.AddAllowedClass(typeof(Polyline), true);
            pe.AddAllowedClass(typeof(Polyline2d), true);
            var r = Ed.GetEntity(pe);
            if (r.Status != PromptStatus.OK) return;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var pol = Leer(tr, r.ObjectId);
                if (pol == null) return;
                _handle = r.ObjectId.Handle.ToString(); _dibujo = Db.Filename;
                Log.Info($"Predio seleccionado: {pol.P.Count} vértices · área {F(pol.Area, 2)} m² · perímetro {F(pol.Perimetro, 2)} m.");
                tr.Commit();
            }
        }

        private static Poligono Leer(Transaction tr, ObjectId id)
        {
            var pol = modPoligonal.Preparar(tr, id, "PREDIO");
            if (!pol.Cerrado) { Log.Info("La polilínea debe estar cerrada."); return null; }
            pol.Vertices = PlanoPerimetrico.NombresVertices(pol.P.Count, P.VerticesLetras, P.PrefijoVertice ?? "");
            return pol;
        }

        /// <summary>Polígono recordado o, si no hay, se pide al usuario.</summary>
        private static Poligono Obtener(Transaction tr)
        {
            if (_handle != null && _dibujo == Db.Filename)
            {
                try
                {
                    var id = Db.GetObjectId(false, new Handle(Convert.ToInt64(_handle, 16)), 0);
                    if (!id.IsNull && !id.IsErased) return Leer(tr, id);
                }
                catch { }
            }
            _handle = null;
            Seleccionar();
            if (_handle == null) return null;
            return Obtener(tr);
        }

        private static string Origen(Poligono p) => "PP|" + p.Id.Handle;

        /// <summary>Factor modelo por mm de papel del viewport perimétrico.</summary>
        private static double KModelo => P.TextosSegunEscala ? P.EscalaPerimetrico / 1000.0 : 1.0;

        // =====================================================================
        //  APLICAR: anotaciones del polígono en el modelo
        // =====================================================================
        public static void Aplicar()
        {
            bool hayLayout;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var pol = Obtener(tr);
                if (pol == null) return;
                AjustarEscala(pol);
                Anotar(tr, pol);
                hayLayout = LayoutManager.Current.LayoutExists(NombreLayout());
                tr.Commit();
                Log.Info($"Anotaciones del predio actualizadas (1/{P.EscalaPerimetrico}).");
            }
            if (hayLayout) Generar(false);
        }

        private static void AjustarEscala(Poligono pol)
        {
            if (!P.AjustarAlPoligono) return;
            var g = Geometria(P.Formato);
            var (w, h) = PlanoPerimetrico.TamanoGirado(pol.P, P.GiroPerimetrico);
            P.EscalaPerimetrico = PlanoPerimetrico.EscalaAjustada(w, h, g.Vp.Ancho, g.Vp.Alto, 0.70);
            ConfigPlano.Guardar();
        }

        private static void Anotar(Transaction tr, Poligono pol)
        {
            var ms = Modelo(tr);
            string org = Origen(pol);
            BorrarAnotaciones(tr, new[] { org });
            double k = KModelo;
            var arial = Arial(tr);
            int n = pol.P.Count;
            bool antihorario = Topografia.AreaConSigno(pol.P) > 0;
            var pts = pol.P.Select(q => new Point2d(q.X, q.Y)).ToList();

            // Normal exterior de cada lado
            Vector2d NormalExt(int i)
            {
                var d = (pts[(i + 1) % n] - pts[i]).GetNormal();
                return antihorario ? new Vector2d(d.Y, -d.X) : new Vector2d(-d.Y, d.X);
            }
            Vector2d BisectrizExt(int i) { var v = NormalExt(i) + NormalExt((i - 1 + n) % n); return v.Length < 1e-9 ? NormalExt(i) : v.GetNormal(); }

            // Hatch del predio (al fondo)
            if (P.Hatch)
            {
                var h = Achurar(tr, ms, pts, null, P.HatchRayado ? "ANSI31" : "SOLID", Math.Max(0.05, k * 1.2),
                                P.HatchRayado ? P.ColorRayado : P.ColorRelleno, P.HatchRayado ? 0 : 35, CapaHatch, org);
                try
                {
                    var dot = (DrawOrderTable)tr.GetObject(ms.DrawOrderTableId, OpenMode.ForWrite);
                    dot.MoveToBottom(new ObjectIdCollection { h.ObjectId });
                }
                catch { }
            }

            // Contorno
            if (P.LineaPoligono)
            {
                var pl = new Polyline();
                for (int i = 0; i < n; i++) pl.AddVertexAt(i, pts[i], 0, 0, 0);
                pl.Closed = true;
                Agregar(tr, ms, pl, CapaPol, org);
                pl.Color = Aci(P.ColorPoligono);
                pl.LineWeight = Grosor(P.GrosorPoligono);
            }

            // Ángulos internos
            if (P.Angulos)
            {
                double ht = P.TamAngulo * k, R = ht * 2.6;
                for (int i = 0; i < n; i++)
                {
                    var v = pts[i]; var a = pts[(i - 1 + n) % n]; var b = pts[(i + 1) % n];
                    double ta = Math.Atan2(a.Y - v.Y, a.X - v.X), tb = Math.Atan2(b.Y - v.Y, b.X - v.X);
                    double ini = antihorario ? tb : ta, fin = antihorario ? ta : tb;
                    double barrido = fin - ini; while (barrido <= 0) barrido += 2 * Math.PI;
                    double rr = Math.Min(R, 0.35 * Math.Min(v.GetDistanceTo(a), v.GetDistanceTo(b)));
                    if (P.EstiloArco == 3)
                    {
                        var sector = new List<Point2d> { v };
                        for (int s = 0; s <= 16; s++) { double t = ini + barrido * s / 16; sector.Add(new Point2d(v.X + rr * Math.Cos(t), v.Y + rr * Math.Sin(t))); }
                        Achurar(tr, ms, sector, null, "SOLID", 1, P.ColorRellenoAngulo, 40, CapaAng, org);
                    }
                    if (P.EstiloArco >= 1)
                    {
                        Agregar(tr, ms, new Arc(new Point3d(v.X, v.Y, 0), rr, ini, ini + barrido), CapaAng, org).Color = Aci(P.ColorAngulo);
                        if (P.EstiloArco == 2)
                            Agregar(tr, ms, new Arc(new Point3d(v.X, v.Y, 0), rr * 0.82, ini, ini + barrido), CapaAng, org).Color = Aci(P.ColorAngulo);
                    }
                    double tm = ini + barrido / 2;
                    var pt = new Point3d(v.X + (rr + ht * 2.2) * Math.Cos(tm), v.Y + (rr + ht * 2.2) * Math.Sin(tm), 0);
                    Texto(tr, ms, Topografia.GMS(pol.Angulos[i]), pt, ht, arial, CapaAng, org, Legible(tm + Math.PI / 2)).Color = Aci(P.ColorAngulo);
                }
            }

            // Cotas (longitudes)
            if (P.Cotas)
            {
                double ht = P.TamCota * k;
                for (int i = 0; i < n; i++)
                {
                    var a = pts[i]; var b = pts[(i + 1) % n];
                    var m = new Point2d((a.X + b.X) / 2, (a.Y + b.Y) / 2);
                    var nv = NormalExt(i) * (P.CotasInterior ? -1 : 1);
                    var pt = m + nv * (ht * 0.9);
                    string s = Fx(a.GetDistanceTo(b), 2) + (P.SufijoM ? " m" : "");
                    Texto(tr, ms, s, new Point3d(pt.X, pt.Y, 0), ht, arial, CapaCota, org, Legible(Math.Atan2(b.Y - a.Y, b.X - a.X))).Color = Aci(P.ColorCota);
                }
            }

            // Marcadores y nombres de vértices
            for (int i = 0; i < n; i++)
            {
                var v = pts[i];
                if (P.Marcadores)
                {
                    double r = P.RadioMarcador * k;
                    if (P.MarcadorConHatch) AchurarCirculo(tr, ms, v, r, P.ColorMarcadorHatch, CapaVert, org);
                    Agregar(tr, ms, new Circle(new Point3d(v.X, v.Y, 0), Vector3d.ZAxis, r), CapaVert, org).Color =
                        Aci(P.MarcadorConHatch ? P.ColorMarcadorHatch : P.ColorMarcador);
                }
                if (P.Vertices)
                {
                    double ht = P.TamVertice * k;
                    var pt = v + BisectrizExt(i) * (ht * 1.3 + P.RadioMarcador * k);
                    Texto(tr, ms, pol.Vertices[i], new Point3d(pt.X, pt.Y, 0), ht, arial, CapaVert, org).Color = Aci(P.ColorVertice);
                }
            }

            // Texto en el centro del predio (p. ej. número de lote)
            if (!string.IsNullOrWhiteSpace(P.TextoPredio))
                Texto(tr, ms, P.TextoPredio, new Point3d(pol.Centro.X, pol.Centro.Y, 0), P.TamTextoPredio * k, arial, CapaVert, org).Color = Aci(P.ColorPoligono);
        }

        private static double Legible(double rad)
        {
            double g = Topografia.Normalizar360(rad * 180 / Math.PI);
            if (g > 90 && g <= 270) g -= 180;
            return g * Math.PI / 180;
        }

        private static LineWeight Grosor(double mm)
        {
            var v = (LineWeight[])Enum.GetValues(typeof(LineWeight));
            return v.Where(w => (int)w >= 0).OrderBy(w => Math.Abs((int)w - mm * 100)).FirstOrDefault();
        }

        // =====================================================================
        //  Geometría de la hoja (mm)
        // =====================================================================
        private sealed class Caja { public double X, Y, Ancho, Alto; public double Der => X + Ancho; public double Sup => Y + Alto; public (double X, double Y) Centro => (X + Ancho / 2, Y + Alto / 2); }
        private sealed class Hoja { public double W, H, F; public Caja Marco, Vp, Ub, Col, Memb; }

        private static Hoja Geometria(string formato)
        {
            var (W, H) = modCartografia.Hoja("ISO " + formato);
            if (H > W) (W, H) = (H, W);
            double f = W / 420.0, m = 10 * f, cw = 125 * f, mi = 8 * f;
            var g = new Hoja { W = W, H = H, F = f };
            g.Marco = new Caja { X = m, Y = m, Ancho = W - 2 * m, Alto = H - 2 * m };
            g.Col = new Caja { X = W - m - cw, Y = m, Ancho = cw, Alto = H - 2 * m };
            g.Vp = new Caja { X = m + mi, Y = m + mi, Ancho = g.Col.X - m - 2 * mi, Alto = H - 2 * m - 2 * mi };
            g.Memb = new Caja { X = g.Col.X, Y = m, Ancho = cw, Alto = 95 * f };
            double hu = (H - 2 * m) * 0.36;
            g.Ub = new Caja { X = g.Col.X, Y = H - m - hu, Ancho = cw, Alto = hu };
            return g;
        }

        private static string NombreLayout() => string.IsNullOrWhiteSpace(P.Lamina) ? "PU-01" : P.Lamina.Trim();

        // =====================================================================
        //  GENERAR: layout completo
        // =====================================================================
        public static void Generar() => Generar(true);

        private static void Generar(bool anotar)
        {
            var g = Geometria(P.Formato);
            double f = g.F;
            Poligono pol;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                pol = Obtener(tr);
                if (pol == null) return;
                AjustarEscala(pol);
                if (anotar) Anotar(tr, pol);
                tr.Commit();
            }

            string nombre = NombreLayout();
            var lm = LayoutManager.Current;
            object lcv = null;
            try { lcv = AcApp.GetSystemVariable("LAYOUTCREATEVIEWPORT"); AcApp.SetSystemVariable("LAYOUTCREATEVIEWPORT", 0); } catch { }
            try
            {
                if (lm.LayoutExists(nombre))
                {
                    if (string.Equals(lm.CurrentLayout, nombre, StringComparison.OrdinalIgnoreCase)) lm.CurrentLayout = "Model";
                    lm.DeleteLayout(nombre);
                }
                using (var tr = Doc.TransactionManager.StartTransaction())
                {
                    var layId = lm.CreateLayout(nombre);
                    var lay = (Layout)tr.GetObject(layId, OpenMode.ForWrite);
                    modCartografia.ConfigurarPapelIso(lay, "ISO " + P.Formato);
                    var ps = (BlockTableRecord)tr.GetObject(lay.BlockTableRecordId, OpenMode.ForWrite);
                    var capaVp = (LayerTableRecord)tr.GetObject(Capa(tr, CapaVp, 8), OpenMode.ForWrite);
                    capaVp.IsPlottable = false;
                    Capa(tr, CapaPapel, 7); Capa(tr, CapaMemb, 7);

                    // Marco
                    var marco = Rectangulo(g.Marco.X, g.Marco.Y, g.Marco.Ancho, g.Marco.Alto);
                    Agregar(tr, ps, marco, CapaPapel, MarcaLayout).LineWeight = LineWeight.LineWeight050;
                    Agregar(tr, ps, new Line(new Point3d(g.Col.X, g.Marco.Y, 0), new Point3d(g.Col.X, g.Marco.Sup, 0)), CapaPapel, MarcaLayout).LineWeight = LineWeight.LineWeight035;

                    // Viewport perimétrico
                    Ventana(tr, ps, g.Vp, pol.Centro, P.EscalaPerimetrico, P.GiroPerimetrico);
                    Agregar(tr, ps, Rectangulo(g.Vp.X, g.Vp.Y, g.Vp.Ancho, g.Vp.Alto), CapaPapel, MarcaLayout).LineWeight = LineWeight.LineWeight035;
                    if (P.GrillaPerimetrico.Activa) Grilla(tr, ps, g.Vp, pol.Centro, P.EscalaPerimetrico, P.GiroPerimetrico, P.GrillaPerimetrico, f);
                    if (P.Norte) Norte(tr, ps, new Point2d(g.Vp.X + 12 * f, g.Vp.Sup - 16 * f), P.TamNorte * f, P.GiroPerimetrico);
                    Titulo(tr, ps, new Point2d(g.Vp.X + 40 * f, g.Vp.Y + 11 * f), "PLANO PERIMÉTRICO", P.EscalaPerimetrico, f);

                    double ySig = g.Ub.Y;
                    if (P.Ubicacion)
                    {
                        Ventana(tr, ps, g.Ub, pol.Centro, P.EscalaUbicacion, P.GiroUbicacion);
                        Agregar(tr, ps, Rectangulo(g.Ub.X, g.Ub.Y, g.Ub.Ancho, g.Ub.Alto), CapaPapel, MarcaLayout).LineWeight = LineWeight.LineWeight035;
                        if (P.GrillaUbicacion.Activa) Grilla(tr, ps, g.Ub, pol.Centro, P.EscalaUbicacion, P.GiroUbicacion, P.GrillaUbicacion, f);
                        // Círculo que resalta el predio
                        var (tw, th) = PlanoPerimetrico.TamanoGirado(pol.P, P.GiroUbicacion);
                        double rc = Math.Max(5 * f, 0.75 * Math.Max(tw, th) * 1000.0 / P.EscalaUbicacion);
                        var cc = g.Ub.Centro;
                        var cir = Agregar(tr, ps, new Circle(new Point3d(cc.X, cc.Y, 0), Vector3d.ZAxis, rc), CapaPapel, MarcaLayout);
                        cir.Color = Aci(P.ColorAcento); cir.LineWeight = LineWeight.LineWeight050;
                        if (P.Norte) Norte(tr, ps, new Point2d(g.Ub.Der - 8 * f, g.Ub.Sup - 11 * f), P.TamNorte * 0.6 * f, P.GiroUbicacion);
                        Titulo(tr, ps, new Point2d(g.Ub.Centro.X, g.Ub.Y - 6 * f), "ESQUEMA DE UBICACIÓN", P.EscalaUbicacion, f);
                        ySig = g.Ub.Y - 15 * f;
                    }

                    if (P.Membrete) Membrete(tr, ps, g, pol);
                    if (P.Tabla) Cuadro(tr, ps, pol, new Point2d(g.Col.X + 2 * f, ySig - 2 * f), g.Col.Ancho - 4 * f, ySig - (P.Membrete ? g.Memb.Sup : g.Marco.Y) - 6 * f, f);
                    tr.Commit();
                }
                lm.CurrentLayout = nombre;
            }
            finally { try { if (lcv != null) AcApp.SetSystemVariable("LAYOUTCREATEVIEWPORT", lcv); } catch { } }
            Log.Info($"Plano {nombre} generado: ISO {P.Formato}, perimétrico 1/{P.EscalaPerimetrico}, ubicación 1/{P.EscalaUbicacion}. Use DWG To PDF para trazar.");
        }

        private static void Ventana(Transaction tr, BlockTableRecord ps, Caja c, (double X, double Y) centro, int escala, double giro)
        {
            var vp = new Viewport { CenterPoint = new Point3d(c.Centro.X, c.Centro.Y, 0), Width = c.Ancho, Height = c.Alto };
            Agregar(tr, ps, vp, CapaVp);
            vp.On = true;
            vp.ViewDirection = Vector3d.ZAxis;
            vp.ViewTarget = new Point3d(centro.X, centro.Y, 0);
            vp.ViewCenter = Point2d.Origin;
            vp.TwistAngle = giro * Math.PI / 180.0;
            vp.CustomScale = 1000.0 / escala;
            vp.Locked = true;
        }

        // ------------------------------ Grilla ------------------------------
        private static void Grilla(Transaction tr, BlockTableRecord ps, Caja c, (double X, double Y) centro, int escala, double giro, GrillaPlano gc, double f)
        {
            double pe, pn;
            switch (gc.ModoIntervalo)
            {
                case 1: pe = pn = Math.Max(0.01, gc.Paso); break;
                case 2: pe = Math.Max(0.01, gc.PasoE); pn = Math.Max(0.01, gc.PasoN); break;
                default: pe = pn = PlanoPerimetrico.IntervaloAuto(escala, Math.Max(c.Ancho, c.Alto), 5); break;
            }
            var lineas = PlanoPerimetrico.Grilla(centro, c.Centro, c.Ancho, c.Alto, escala, giro, pe, pn);
            string capa = string.IsNullOrWhiteSpace(gc.Capa) ? "BR-PLANO-GRILLA" : gc.Capa.Trim();
            Capa(tr, capa, gc.ColorLineas);
            ObjectId lt = ObjectId.Null;
            if (gc.Discontinua)
            {
                var ltt = (LinetypeTable)tr.GetObject(Db.LinetypeTableId, OpenMode.ForRead);
                if (!ltt.Has("DASHED")) try { Db.LoadLineTypeFile("DASHED", "acadiso.lin"); } catch { }
                if (ltt.Has("DASHED")) lt = ltt["DASHED"];
            }
            var estilo = gc.Negrita ? ArialBlack(tr) : Arial(tr);
            double h = gc.Tamano * f, tol = 1e-3;
            foreach (var l in lineas)
            {
                var ln = Agregar(tr, ps, new Line(new Point3d(l.X1, l.Y1, 0), new Point3d(l.X2, l.Y2, 0)), capa, MarcaLayout);
                ln.Color = Aci(gc.ColorLineas);
                if (!lt.IsNull) { ln.LinetypeId = lt; ln.LinetypeScale = 0.25 * f; }
                foreach (var (ex, ey, ix, iy) in new[] { (l.X1, l.Y1, l.X2, l.Y2), (l.X2, l.Y2, l.X1, l.Y1) })
                {
                    bool izq = Math.Abs(ex - c.X) < tol, der = Math.Abs(ex - c.Der) < tol, abj = Math.Abs(ey - c.Y) < tol, arr = Math.Abs(ey - c.Sup) < tol;
                    if (!((izq && gc.Izquierda) || (der && gc.Derecha) || (abj && gc.Abajo) || (arr && gc.Arriba))) continue;
                    var dir = new Vector2d(ix - ex, iy - ey).GetNormal();     // hacia dentro de la ventana
                    var p0 = new Point2d(ex, ey);
                    if (gc.Marcas)
                    {
                        var tick = Agregar(tr, ps, new Line(new Point3d(ex, ey, 0), new Point3d(ex + dir.X * 3 * f, ey + dir.Y * 3 * f, 0)), capa, MarcaLayout);
                        tick.Color = Aci(7); tick.LineWeight = LineWeight.LineWeight060;
                    }
                    var dTxt = gc.NumerosFuera ? -dir : dir;
                    double ang = Math.Atan2(dTxt.Y, dTxt.X);
                    double rot = Legible(ang);
                    bool invertido = Math.Abs(Topografia.Normalizar360((rot - ang) * 180 / Math.PI) - 180) < 1;
                    var perp = new Vector2d(-Math.Sin(rot), Math.Cos(rot));
                    var pt = p0 + dTxt * (gc.Marcas && !gc.NumerosFuera ? 4 * f : 1.2 * f) + (gc.NumerosFuera ? new Vector2d(0, 0) : perp * (h * 0.75));
                    var just = invertido ? AttachmentPoint.MiddleRight : AttachmentPoint.MiddleLeft;
                    Texto(tr, ps, PlanoPerimetrico.Rotulo(l.EsEste, l.Valor, gc.Formato), new Point3d(pt.X, pt.Y, 0), h, estilo, capa, MarcaLayout, rot, just)
                        .Color = Aci(gc.ColorNumeros);
                }
            }
        }

        // ------------------------------ Norte ------------------------------
        private static void Norte(Transaction tr, BlockTableRecord ps, Point2d c, double tam, double giro)
        {
            double a = giro * Math.PI / 180.0;
            Point2d R(double x, double y) => new Point2d(c.X + x * Math.Cos(a) - y * Math.Sin(a), c.Y + x * Math.Sin(a) + y * Math.Cos(a));
            double r = tam / 2;
            Agregar(tr, ps, new Circle(new Point3d(c.X, c.Y, 0), Vector3d.ZAxis, r * 0.55), CapaPapel, MarcaLayout);
            var izq = new List<Point2d> { R(0, r), R(-r * 0.28, -r * 0.6), R(0, -r * 0.3) };
            var der = new List<Point2d> { R(0, r), R(r * 0.28, -r * 0.6), R(0, -r * 0.3) };
            Achurar(tr, ps, izq, null, "SOLID", 1, 7, 0, CapaPapel, MarcaLayout);
            var pl = new Polyline();
            for (int i = 0; i < der.Count; i++) pl.AddVertexAt(i, der[i], 0, 0, 0);
            pl.Closed = true;
            Agregar(tr, ps, pl, CapaPapel, MarcaLayout);
            var pn = R(0, r + tam * 0.18);
            Texto(tr, ps, "N", new Point3d(pn.X, pn.Y, 0), tam * 0.22, ArialBlack(tr), CapaPapel, MarcaLayout, a);
        }

        // ------------------------------ Títulos ------------------------------
        private static void Titulo(Transaction tr, BlockTableRecord ps, Point2d c, string texto, int escala, double f)
        {
            double h = 3.0 * f, w = texto.Length * h * 0.95 + 8 * f, alto = h * 2.1;
            var v = new[] { (-w / 2, -alto / 2), (w / 2, -alto / 2), (w / 2 + alto / 2, 0), (w / 2, alto / 2), (-w / 2, alto / 2), (-w / 2 - alto / 2, 0) };
            var pts = v.Select(q => new Point2d(c.X + q.Item1, c.Y + q.Item2)).ToList();
            Achurar(tr, ps, pts, null, "SOLID", 1, P.ColorAcento, 0, CapaPapel, MarcaLayout);
            Texto(tr, ps, texto, new Point3d(c.X, c.Y, 0), h, ArialBlack(tr), CapaPapel, MarcaLayout).Color = Aci(255);
            Texto(tr, ps, "ESCALA: 1/" + escala.ToString(Inv), new Point3d(c.X, c.Y - alto / 2 - h * 0.9, 0), h * 0.7, ArialBlack(tr), CapaPapel, MarcaLayout);
        }

        // ------------------------------ Cuadro de datos técnicos ------------------------------
        private static void Cuadro(Transaction tr, BlockTableRecord ps, Poligono pol, Point2d sup, double anchoMax, double altoMax, double f)
        {
            if (altoMax < 15 * f) { Log.Info("No queda espacio para el cuadro de datos técnicos: desactive la ubicación o el membrete."); return; }
            var d = new DatosTabla
            {
                Titulo = string.IsNullOrWhiteSpace(P.TituloTabla) ? "CUADRO DE DATOS TÉCNICOS" : P.TituloTabla,
                Cabecera = new[] { "VÉRTICE", "LADO", "DIST.", "ÁNG. INT.", "ESTE", "NORTE" },
                Filas = PlanoPerimetrico.FilasCuadro(pol.P, pol.Vertices, pol.Angulos),
                FondoTitulo = P.ColorPrincipal, FondoCabecera = 151,
            };
            string area = $"ÁREA: {F(pol.Area, 2)} m²", per = $"PERÍMETRO: {F(pol.Perimetro, 2)} m";
            if (P.FormatoTabla == 0) d.Pies.Add(area + "     " + per);
            if (P.FormatoTabla == 1) d.Filas.Add(PlanoPerimetrico.FilaTotales(pol.P, pol.Angulos));
            int extra = P.FormatoTabla == 0 ? 0 : 2;

            double h = P.TamTabla * f;
            for (int intento = 0; intento < 4; intento++)
            {
                var antes = new HashSet<ObjectId>(ps.Cast<ObjectId>());
                var (w, alto) = DibujarTabla(tr, ps, d, new Point3d(sup.X, sup.Y, 0), h);
                double altoTotal = alto + extra * h * 1.8;
                if ((w <= anchoMax && altoTotal <= altoMax) || intento == 3)
                {
                    foreach (ObjectId id in ps) if (!antes.Contains(id)) { var e = (Entity)tr.GetObject(id, OpenMode.ForWrite); e.Layer = CapaPapel; MarcarLayout(tr, e); }
                    if (extra > 0)
                    {
                        var arial = Arial(tr);
                        Texto(tr, ps, $"Área = {F(pol.Area, 2)} m²", new Point3d(sup.X + h * 0.5, sup.Y - alto - h * 1.2, 0), h * 1.1, arial, CapaPapel, MarcaLayout, 0, AttachmentPoint.MiddleLeft);
                        Texto(tr, ps, $"Perímetro = {F(pol.Perimetro, 2)} m", new Point3d(sup.X + h * 0.5, sup.Y - alto - h * 2.9, 0), h * 1.1, arial, CapaPapel, MarcaLayout, 0, AttachmentPoint.MiddleLeft);
                    }
                    return;
                }
                foreach (ObjectId id in ps) if (!antes.Contains(id)) ((Entity)tr.GetObject(id, OpenMode.ForWrite)).Erase();
                h *= Math.Min(anchoMax / w, altoMax / altoTotal) * 0.97;
            }
        }

        private static void MarcarLayout(Transaction tr, Entity e)
        {
            RegistrarApp(tr);
            e.XData = new ResultBuffer(new TypedValue((int)DxfCode.ExtendedDataRegAppName, App), new TypedValue((int)DxfCode.ExtendedDataAsciiString, MarcaLayout));
        }

        // ------------------------------ Membrete ------------------------------
        private static void Membrete(Transaction tr, BlockTableRecord ps, Hoja g, Poligono pol)
        {
            double f = g.F, x = g.Memb.X, w = g.Memb.Ancho;
            var arial = Arial(tr); var negra = ArialBlack(tr);
            var t = ConfigTopo.Actual;
            string V(string a, string b) => string.IsNullOrWhiteSpace(a) ? (b ?? "") : a;
            CultureInfo es;
            try { es = new CultureInfo("es-PE"); } catch { es = CultureInfo.InvariantCulture; }
            string fecha = string.IsNullOrWhiteSpace(P.Fecha) ? DateTime.Today.ToString("MMMM yyyy", es).ToUpperInvariant() : P.Fecha;

            void Celda(double cx, double cy, double cw, double ch, string etiqueta, string valor, double hv, short fondo = -1, short colorTxt = 7, bool negrita = true)
            {
                if (fondo >= 0)
                    Achurar(tr, ps, new[] { new Point2d(cx, cy), new Point2d(cx + cw, cy), new Point2d(cx + cw, cy + ch), new Point2d(cx, cy + ch) },
                            null, "SOLID", 1, fondo, 0, CapaMemb, MarcaLayout);
                Agregar(tr, ps, Rectangulo(cx, cy, cw, ch), CapaMemb, MarcaLayout).LineWeight = LineWeight.LineWeight025;
                Texto(tr, ps, etiqueta, new Point3d(cx + 1.0 * f, cy + ch - 1.2 * f, 0), 1.3 * f, negra, CapaMemb, MarcaLayout, 0, AttachmentPoint.MiddleLeft)
                    .Color = Aci(fondo >= 0 ? (short)255 : (short)7);
                if (!string.IsNullOrEmpty(valor))
                {
                    var tx = Texto(tr, ps, valor, new Point3d(cx + cw / 2, cy + (ch - 2.2 * f) / 2, 0), hv, negrita ? negra : arial, CapaMemb, MarcaLayout);
                    tx.Color = Aci(colorTxt);
                    double ancho = tx.GeometricExtents.MaxPoint.X - tx.GeometricExtents.MinPoint.X;
                    if (ancho > cw * 0.94) tx.WidthFactor = Math.Max(0.45, cw * 0.94 / ancho);
                }
            }

            double[] alt = { 16, 13, 13, 12, 13, 16, 12 };
            double y = g.Memb.Y + g.Memb.Alto;
            double Fila(int i) { y -= alt[i] * f; return y; }
            Celda(x, Fila(0), w, alt[0] * f, "PROPIETARIO:", V(P.Propietario, t.Propietario).ToUpperInvariant(), 3.4 * f, P.ColorPrincipal, 255);
            Celda(x, Fila(1), w, alt[1] * f, "PROYECTO:", V(P.Proyecto, t.Proyecto).ToUpperInvariant(), 3.0 * f);
            Celda(x, Fila(2), w, alt[2] * f, "PLANO:", (P.Plano ?? "").ToUpperInvariant(), 3.0 * f);
            Fila(3);
            Celda(x, y, w / 3, alt[3] * f, "REGIÓN:", V(P.Region, t.Departamento).ToUpperInvariant(), 2.2 * f, -1, 7, false);
            Celda(x + w / 3, y, w / 3, alt[3] * f, "PROVINCIA:", V(P.Provincia, t.Provincia).ToUpperInvariant(), 2.2 * f, -1, 7, false);
            Celda(x + 2 * w / 3, y, w / 3, alt[3] * f, "DISTRITO:", V(P.Distrito, t.Distrito).ToUpperInvariant(), 2.2 * f, -1, 7, false);
            Celda(x, Fila(4), w, alt[4] * f, "DIRECCIÓN:", (P.Direccion ?? "").ToUpperInvariant(), 2.2 * f, -1, 7, false);
            double yProf = Fila(5), yForm = Fila(6);
            double wl = w * 0.28;
            Celda(x, yProf, (w - wl) * 0.62, alt[5] * f, "PROFESIONAL:", V(P.Profesional, t.Profesional).ToUpperInvariant(), 2.2 * f, -1, 7, false);
            Celda(x + (w - wl) * 0.62, yProf, (w - wl) * 0.38, alt[5] * f, "UBIGEO:", P.Ubigeo ?? "", 2.2 * f, -1, 7, false);
            Celda(x, yForm, (w - wl) / 3, alt[6] * f, "FORMATO:", P.Formato, 2.2 * f, -1, 7, false);
            Celda(x + (w - wl) / 3, yForm, (w - wl) / 3, alt[6] * f, "ESCALA:", "INDICADA", 2.2 * f, -1, 7, false);
            Celda(x + 2 * (w - wl) / 3, yForm, (w - wl) / 3, alt[6] * f, "FECHA:", fecha, 2.2 * f, -1, 7, false);
            Celda(x + w - wl, yForm, wl, (alt[5] + alt[6]) * f, "LÁMINA:", NombreLayout(), 7.0 * f, P.ColorAcento, 255);
        }

        // =====================================================================
        //  ETIQUETAS: centroide y leyenda (en el espacio actual)
        // =====================================================================
        private static double FactorEspacio(Transaction tr)
        {
            // En el papel 1 unidad = 1 mm; en el modelo se lleva a la escala del perimétrico
            bool papel = Db.TileMode == false && Convert.ToInt32(AcApp.GetSystemVariable("CVPORT")) == 1;
            return papel ? 1.0 : P.EscalaPerimetrico / 1000.0;
        }

        public static void Centroide()
        {
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var pol = Obtener(tr);
                if (pol == null) return;
                tr.Commit();
            }
            var r = Ed.GetPoint("\nEsquina superior izquierda del cuadro del centroide: ");
            if (r.Status != PromptStatus.OK) return;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var pol = Obtener(tr);
                var esp = (BlockTableRecord)tr.GetObject(Db.CurrentSpaceId, OpenMode.ForWrite);
                double k = FactorEspacio(tr), h = P.TamEtiqueta * k, w = 46 * k;
                var o = r.Value; var arial = Arial(tr); var negra = ArialBlack(tr);
                Capa(tr, CapaEtiq, 3);
                Agregar(tr, esp, Rectangulo(o.X, o.Y - 30 * k, w, 30 * k), CapaEtiq).Color = Aci(3);
                Agregar(tr, esp, Rectangulo(o.X, o.Y - 6 * k, w, 6 * k), CapaEtiq).Color = Aci(3);
                Texto(tr, esp, "CENTROIDE", new Point3d(o.X + w / 2, o.Y - 3 * k, 0), h * 1.1, negra, CapaEtiq);
                void Fila(double y, string titulo, string valor, short color)
                {
                    var rombo = new[] { new Point2d(o.X + 3 * k, y + 1.2 * k), new Point2d(o.X + 4.2 * k, y), new Point2d(o.X + 3 * k, y - 1.2 * k), new Point2d(o.X + 1.8 * k, y) };
                    Achurar(tr, esp, rombo, null, "SOLID", 1, color, 0, CapaEtiq, null);
                    Texto(tr, esp, titulo, new Point3d(o.X + 6 * k, y, 0), h * 0.7, negra, CapaEtiq, null, 0, AttachmentPoint.MiddleLeft);
                    Agregar(tr, esp, Rectangulo(o.X + 6 * k, y - 8 * k, w - 12 * k, 5 * k), CapaEtiq);
                    Texto(tr, esp, valor, new Point3d(o.X + w / 2, y - 5.5 * k, 0), h * 0.85, arial, CapaEtiq);
                }
                Fila(o.Y - 9.5 * k, "COORDENADA NORTE (N)", Fx(pol.Centro.Y, 4), 5);
                Fila(o.Y - 21 * k, "COORDENADA ESTE (E)", Fx(pol.Centro.X, 4), 1);
                // Marca del centroide en el modelo
                var ms = Modelo(tr);
                double km = P.EscalaPerimetrico / 1000.0;
                Agregar(tr, ms, new Circle(new Point3d(pol.Centro.X, pol.Centro.Y, 0), Vector3d.ZAxis, 0.8 * km), CapaEtiq, Origen(pol)).Color = Aci(1);
                tr.Commit();
            }
        }

        public static void Leyenda()
        {
            var r = Ed.GetPoint("\nEsquina superior izquierda de la leyenda: ");
            if (r.Status != PromptStatus.OK) return;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var esp = (BlockTableRecord)tr.GetObject(Db.CurrentSpaceId, OpenMode.ForWrite);
                double k = FactorEspacio(tr), h = P.TamEtiqueta * k, w = 50 * k, fila = 6 * k;
                var o = r.Value; var arial = Arial(tr); var negra = ArialBlack(tr);
                Capa(tr, CapaEtiq, 3);
                var items = new List<(string Texto, Action<Point2d> Simbolo)>
                {
                    ("VÉRTICE DEL POLÍGONO", c => { if (P.MarcadorConHatch) AchurarCirculo(tr, esp, c, 1.2 * k, P.ColorMarcadorHatch, CapaEtiq, null);
                                                    Agregar(tr, esp, new Circle(new Point3d(c.X, c.Y, 0), Vector3d.ZAxis, 1.2 * k), CapaEtiq).Color = Aci(P.MarcadorConHatch ? P.ColorMarcadorHatch : P.ColorMarcador); }),
                    ("PERÍMETRO", c => { var l = Agregar(tr, esp, new Line(new Point3d(c.X - 5 * k, c.Y, 0), new Point3d(c.X + 5 * k, c.Y, 0)), CapaEtiq);
                                         l.Color = Aci(P.ColorPoligono); l.LineWeight = Grosor(P.GrosorPoligono); }),
                    ("PREDIO", c => Achurar(tr, esp, new[] { new Point2d(c.X - 4 * k, c.Y - 1.8 * k), new Point2d(c.X + 4 * k, c.Y - 1.8 * k), new Point2d(c.X + 4 * k, c.Y + 1.8 * k), new Point2d(c.X - 4 * k, c.Y + 1.8 * k) },
                                            null, P.HatchRayado ? "ANSI31" : "SOLID", 0.3 * k, P.HatchRayado ? P.ColorRayado : P.ColorRelleno, 0, CapaEtiq, null)),
                    ("NORTE MAGNÉTICO", c => Achurar(tr, esp, new[] { new Point2d(c.X, c.Y + 2.4 * k), new Point2d(c.X + 1.4 * k, c.Y - 2.2 * k), new Point2d(c.X, c.Y - 1.2 * k), new Point2d(c.X - 1.4 * k, c.Y - 2.2 * k) },
                                                     null, "SOLID", 1, 7, 0, CapaEtiq, null)),
                };
                double alto = 7 * k + items.Count * fila;
                Agregar(tr, esp, Rectangulo(o.X, o.Y - alto, w, alto), CapaEtiq).Color = Aci(3);
                Agregar(tr, esp, Rectangulo(o.X, o.Y - 7 * k, w, 7 * k), CapaEtiq).Color = Aci(3);
                Texto(tr, esp, "LEYENDA", new Point3d(o.X + w / 2, o.Y - 3.5 * k, 0), h * 1.1, negra, CapaEtiq).Color = Aci(1);
                for (int i = 0; i < items.Count; i++)
                {
                    double y = o.Y - 7 * k - fila * (i + 0.5);
                    Agregar(tr, esp, new Line(new Point3d(o.X, y - fila / 2, 0), new Point3d(o.X + w, y - fila / 2, 0)), CapaEtiq);
                    Texto(tr, esp, items[i].Texto, new Point3d(o.X + 2 * k, y, 0), h * 0.75, negra, CapaEtiq, null, 0, AttachmentPoint.MiddleLeft);
                    items[i].Simbolo(new Point2d(o.X + w - 8 * k, y));
                }
                Agregar(tr, esp, new Line(new Point3d(o.X + w - 16 * k, o.Y - 7 * k, 0), new Point3d(o.X + w - 16 * k, o.Y - alto, 0)), CapaEtiq);
                tr.Commit();
            }
        }
    }
}

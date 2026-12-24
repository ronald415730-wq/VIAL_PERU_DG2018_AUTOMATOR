// =====================================================================================
//  LÁMINAS DE CARRETERA (comando LAMINAVIAL)
//   Seleccione el eje (polilínea, línea, arco, spline o alineamiento de Civil 3D) y se crean
//   las láminas de planta a lo largo de la vía: un viewport por tramo girado según la vía,
//   progresivas, líneas de corte, grilla, norte, escala gráfica, plano clave o mapa del Perú
//   y membrete con el distrito de cada tramo. Usa las opciones de PLANOPERIMETRICO.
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
using VialPeru.Normativa.Poligonal;
using VialPeru.Plugin.Core;
using static VialPeru.Plugin.Topo.AcadTopo;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.Topo
{
    public static partial class modPlanoPerimetrico
    {
        private const string CapaProg = "BR-VIAL-PROGRESIVAS", CapaCorte = "BR-VIAL-CORTE";

        private sealed class HojaVial { public double W, H, F; public Caja Marco, Vp, Banda, Ub, Datos, Memb; }

        /// <summary>Hoja vial: viewport a todo el ancho y banda inferior con plano clave, datos y membrete.</summary>
        private static HojaVial GeometriaVial(string formato)
        {
            var (W, H) = modCartografia.Hoja("ISO " + formato);
            if (H > W) (W, H) = (H, W);
            double f = W / 420.0, m = 10 * f, hb = 50 * f;
            var g = new HojaVial { W = W, H = H, F = f };
            g.Marco = new Caja { X = m, Y = m, Ancho = W - 2 * m, Alto = H - 2 * m };
            g.Vp = new Caja { X = m + 4 * f, Y = m + hb + 4 * f, Ancho = W - 2 * m - 8 * f, Alto = H - 2 * m - hb - 8 * f };
            g.Banda = new Caja { X = m, Y = m, Ancho = W - 2 * m, Alto = hb };
            g.Ub = new Caja { X = m, Y = m, Ancho = 80 * f, Alto = hb };
            g.Memb = new Caja { X = W - m - 150 * f, Y = m, Ancho = 150 * f, Alto = hb };
            g.Datos = new Caja { X = g.Ub.Der, Y = m, Ancho = g.Memb.X - g.Ub.Der, Alto = hb };
            return g;
        }

        private static string Correlativo(string primera, int n)
        {
            string b = string.IsNullOrWhiteSpace(primera) ? "PP-01" : primera.Trim();
            var m = Regex.Match(b, @"^(.*?)(\d+)$");
            if (!m.Success) return b + "-" + n.ToString("00");
            int ini = int.Parse(m.Groups[2].Value);
            return m.Groups[1].Value + (ini + n - 1).ToString(new string('0', m.Groups[2].Value.Length));
        }

        // =====================================================================
        //  Lectura del eje
        // =====================================================================
        private static List<(double X, double Y)> Muestrear(Curve c)
        {
            double L = c.GetDistanceAtParameter(c.EndParam) - c.GetDistanceAtParameter(c.StartParam);
            double paso = Math.Max(0.25, Math.Min(5.0, L / 20000.0));
            var r = new List<(double X, double Y)>();
            if (c is Polyline pl)
            {
                // Tramos rectos con sus vértices exactos; los arcos se densifican
                for (int i = 0; i < pl.NumberOfVertices - (pl.Closed ? 0 : 1); i++)
                {
                    var a = pl.GetPoint2dAt(i);
                    r.Add((a.X, a.Y));
                    if (Math.Abs(pl.GetBulgeAt(i)) > 1e-9)
                    {
                        double d0 = pl.GetDistanceAtParameter(i), d1 = pl.GetDistanceAtParameter(i + 1);
                        for (double d = d0 + paso; d < d1 - 1e-6; d += paso) { var q = pl.GetPointAtDist(d); r.Add((q.X, q.Y)); }
                    }
                }
                var e = pl.Closed ? pl.GetPoint2dAt(0) : pl.GetPoint2dAt(pl.NumberOfVertices - 1);
                r.Add((e.X, e.Y));
                return r;
            }
            for (double d = 0; d < L; d += paso) { var q = c.GetPointAtDist(d); r.Add((q.X, q.Y)); }
            r.Add((c.EndPoint.X, c.EndPoint.Y));
            return r;
        }

        /// <summary>Puntos del eje y su progresiva inicial. Admite curvas de AutoCAD y alineamientos de Civil 3D.</summary>
        private static (List<(double X, double Y)> Puntos, double Pk, string Nombre) LeerEje(Transaction tr, ObjectId id)
        {
            var e = (Entity)tr.GetObject(id, OpenMode.ForRead);
            if (e is Curve c) return (Muestrear(c), P.VialPkInicial, e.GetType().Name);
            // Alineamiento de Civil 3D (sin referenciar la API de Civil: por reflexión)
            var t = e.GetType();
            var mi = t.GetMethod("GetPolyline", Type.EmptyTypes);
            if (mi == null) throw new InvalidOperationException("El objeto no es una curva ni un alineamiento.");
            var pid = (ObjectId)mi.Invoke(e, null);
            var tmp = (Curve)tr.GetObject(pid, OpenMode.ForWrite);
            var pts = Muestrear(tmp);
            tmp.Erase();
            double pk = P.VialPkInicial;
            try { pk = Convert.ToDouble(t.GetProperty("StartingStation")?.GetValue(e) ?? pk); } catch { }
            string nombre = "";
            try { nombre = Convert.ToString(t.GetProperty("Name")?.GetValue(e)) ?? ""; } catch { }
            return (pts, pk, nombre);
        }

        // =====================================================================
        //  Comando
        // =====================================================================
        public static void GenerarVial()
        {
            var pe = new PromptEntityOptions("\nSeleccione el eje de la vía (polilínea o alineamiento de Civil 3D): ");
            var re = Ed.GetEntity(pe);
            if (re.Status != PromptStatus.OK) return;

            EjeVial eje; string nombreEje;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                try
                {
                    var (pts, pk, nom) = LeerEje(tr, re.ObjectId);
                    eje = new EjeVial(pts, pk); nombreEje = nom;
                }
                catch (Exception ex) { Log.Info("No se pudo leer el eje: " + ex.Message); return; }
                tr.Commit();
            }

            // Opciones en la línea de comandos (se recuerdan)
            bool invertir = false;
            while (true)
            {
                var pk = new PromptKeywordOptions(
                    $"\nEje de {F(eje.Longitud, 2)} m desde {LaminaVial.Progresiva(eje.PkInicial, 2)} · ISO {P.VialFormato} · 1/{P.VialEscala} · láminas {P.VialLamina}…" +
                    "\nOpciones [Formato/Escala/Pk/Lamina/Invertir/Generar] <Generar>: ");
                foreach (var k in new[] { "Formato", "Escala", "Pk", "Lamina", "Invertir", "Generar" }) pk.Keywords.Add(k);
                pk.Keywords.Default = "Generar"; pk.AllowNone = true;
                var r = Ed.GetKeywords(pk);
                if (r.Status == PromptStatus.Cancel) return;
                string op = r.Status == PromptStatus.None ? "Generar" : r.StringResult;
                if (op == "Generar") break;
                if (op == "Formato")
                {
                    var pf = new PromptKeywordOptions("\nFormato [A3/A2/A1]: ");
                    pf.Keywords.Add("A3"); pf.Keywords.Add("A2"); pf.Keywords.Add("A1"); pf.Keywords.Default = P.VialFormato;
                    var rf = Ed.GetKeywords(pf); if (rf.Status == PromptStatus.OK) P.VialFormato = rf.StringResult;
                }
                else if (op == "Escala")
                {
                    var pi = new PromptIntegerOptions("\nEscala de la planta 1/") { DefaultValue = P.VialEscala, UseDefaultValue = true, AllowNegative = false, AllowZero = false, LowerLimit = 50, UpperLimit = 100000 };
                    var ri = Ed.GetInteger(pi); if (ri.Status == PromptStatus.OK) P.VialEscala = ri.Value;
                }
                else if (op == "Pk")
                {
                    var pd = new PromptDoubleOptions("\nProgresiva inicial en metros (1250 = 1+250): ") { DefaultValue = eje.PkInicial, UseDefaultValue = true };
                    var rd = Ed.GetDouble(pd); if (rd.Status == PromptStatus.OK) { eje.PkInicial = rd.Value; P.VialPkInicial = rd.Value; }
                }
                else if (op == "Lamina")
                {
                    var ps0 = new PromptStringOptions("\nNombre de la primera lámina: ") { DefaultValue = P.VialLamina, UseDefaultValue = true };
                    var rs = Ed.GetString(ps0); if (rs.Status == PromptStatus.OK && !string.IsNullOrWhiteSpace(rs.StringResult)) P.VialLamina = rs.StringResult.Trim();
                }
                else if (op == "Invertir")
                {
                    invertir = !invertir;
                    eje = new EjeVial(eje.P.Reverse(), eje.PkInicial);
                    Log.Info("Sentido del eje invertido: la progresiva empieza en el otro extremo.");
                }
            }
            ConfigPlano.Guardar();

            string fmt = LaminaCatastral.Formatos.Contains(P.VialFormato) ? P.VialFormato : "A3";
            int esc = Math.Max(1, P.VialEscala);
            var g = GeometriaVial(fmt);
            var tramos = LaminaVial.Tramos(eje, g.Vp.Ancho, g.Vp.Alto, esc);
            var nombres = tramos.Select(t => Correlativo(P.VialLamina, t.Numero)).ToList();
            string org = "LV|" + re.ObjectId.Handle;

            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                AnotarEje(tr, eje, tramos, nombres, esc, g, org);
                tr.Commit();
            }
            int hechas = 0;
            for (int i = 0; i < tramos.Count; i++)
            {
                try { CrearLayoutVial(eje, tramos[i], nombres, esc, fmt, g, nombreEje); hechas++; }
                catch (Exception ex) { Log.Info($"Lámina {nombres[i]}: {ex.Message}"); }
            }
            try { if (hechas > 0) LayoutManager.Current.CurrentLayout = nombres[0]; } catch { }
            Log.Info($"{hechas} láminas de planta ({nombres[0]} a {nombres[nombres.Count - 1]}): KM {LaminaVial.Progresiva(eje.PkInicial)} al " +
                     $"{LaminaVial.Progresiva(eje.PkInicial + eje.Longitud)}, ISO {fmt}, 1/{esc}. Use PUBLISH o DWG To PDF para trazarlas.");
        }

        // =====================================================================
        //  Anotaciones del eje en el modelo: progresivas y líneas de corte
        // =====================================================================
        private static void AnotarEje(Transaction tr, EjeVial eje, List<TramoVial> tramos, List<string> nombres, int esc, HojaVial g, string org)
        {
            var ms = Modelo(tr);
            BorrarAnotaciones(tr, new[] { org });
            Capa(tr, CapaProg, P.VialColorProgresivas); Capa(tr, CapaCorte, P.ColorAcento);
            double k = esc / 1000.0, h = P.VialTamTexto * k;
            var arial = Arial(tr); var negra = ArialBlack(tr);

            // Marcas y etiquetas de progresiva (texto perpendicular al eje, a la izquierda)
            double pe = P.VialPasoEtiqueta > 0 ? P.VialPasoEtiqueta : 100;
            foreach (double s in LaminaVial.Marcas(eje, P.VialPasoMarca > 0 ? P.VialPasoMarca : 20))
            {
                var q = eje.Punto(s); double a = eje.Direccion(s), nx = -Math.Sin(a), ny = Math.Cos(a);
                double pk = eje.PkInicial + s;
                bool etiqueta = Math.Abs(pk / pe - Math.Round(pk / pe)) < 1e-6;
                double l = (etiqueta ? 2.5 : 1.2) * k;
                var ln = Agregar(tr, ms, new Line(new Point3d(q.X - nx * l, q.Y - ny * l, 0), new Point3d(q.X + nx * l, q.Y + ny * l, 0)), CapaProg, org);
                ln.LineWeight = etiqueta ? LineWeight.LineWeight035 : LineWeight.LineWeight018;
                if (etiqueta)
                {
                    // Perpendicular al eje, empezando junto a la marca y legible en la lámina de ese tramo
                    double rot = LaminaVial.Legible(a + Math.PI / 2, LaminaVial.GiroEn(tramos, s), out bool inv);
                    Texto(tr, ms, LaminaVial.Progresiva(pk), new Point3d(q.X + nx * (l + 0.6 * k), q.Y + ny * (l + 0.6 * k), 0), h, negra, CapaProg, org,
                          rot, inv ? AttachmentPoint.MiddleRight : AttachmentPoint.MiddleLeft);
                }
            }
            // Inicio y fin
            void Extremo(double s, string txt)
            {
                var q = eje.Punto(s); double a = eje.Direccion(s), nx = -Math.Sin(a), ny = Math.Cos(a);
                AchurarCirculo(tr, ms, new Point2d(q.X, q.Y), 1.0 * k, P.ColorAcento, CapaProg, org);
                double rot = LaminaVial.Legible(a + Math.PI / 2, LaminaVial.GiroEn(tramos, s), out bool inv);
                Texto(tr, ms, txt, new Point3d(q.X - nx * 4 * k, q.Y - ny * 4 * k, 0), h * 1.1, negra, CapaProg, org, rot,
                      inv ? AttachmentPoint.MiddleLeft : AttachmentPoint.MiddleRight).Color = Aci(P.ColorAcento);
            }
            Extremo(0, "INICIO " + LaminaVial.Progresiva(eje.PkInicial, 2));
            Extremo(eje.Longitud, "FIN " + LaminaVial.Progresiva(eje.PkInicial + eje.Longitud, 2));

            // Líneas de corte entre láminas
            if (!P.VialLineasCorte) return;
            double medio = g.Vp.Alto * k * 0.42;
            for (int i = 1; i < tramos.Count; i++)
            {
                double s = tramos[i].S0;
                var q = eje.Punto(s); double a = eje.Direccion(s), nx = -Math.Sin(a), ny = Math.Cos(a), tx = Math.Cos(a), ty = Math.Sin(a);
                var ln = Agregar(tr, ms, new Line(new Point3d(q.X - nx * medio, q.Y - ny * medio, 0), new Point3d(q.X + nx * medio, q.Y + ny * medio, 0)), CapaCorte, org);
                ln.LineWeight = LineWeight.LineWeight050; ln.Color = Aci(P.ColorAcento);
                // Los textos de cada lado se leen en la lámina de ese lado
                // Cada texto se lee en la lámina de su lado de la línea
                double rotA = LaminaVial.Legible(a + Math.PI / 2, tramos[i - 1].Giro, out _), rotB = LaminaVial.Legible(a + Math.PI / 2, tramos[i].Giro, out _);
                double rot = rotA, d = 1.8 * k, yTxt = medio * 0.55;
                Texto(tr, ms, "VER LÁMINA " + nombres[i - 1], new Point3d(q.X - tx * d + nx * yTxt, q.Y - ty * d + ny * yTxt, 0), h, negra, CapaCorte, org, rot)
                    .Color = Aci(P.ColorAcento);
                Texto(tr, ms, "VER LÁMINA " + nombres[i], new Point3d(q.X + tx * (d + h) + nx * yTxt, q.Y + ty * (d + h) + ny * yTxt, 0), h, negra, CapaCorte, org, rotB)
                    .Color = Aci(P.ColorAcento);
                Texto(tr, ms, "LÍNEA DE CORTE " + LaminaVial.Progresiva(eje.PkInicial + s, 2), new Point3d(q.X - tx * d - nx * yTxt, q.Y - ty * d - ny * yTxt, 0), h * 0.85, arial, CapaCorte, org, rot)
                    .Color = Aci(P.ColorAcento);
            }
        }

        // =====================================================================
        //  Layout de un tramo
        // =====================================================================
        private static void CrearLayoutVial(EjeVial eje, TramoVial t, List<string> nombres, int esc, string fmt, HojaVial g, string nombreEje)
        {
            double f = g.F;
            string nombre = nombres[t.Numero - 1];
            string pk0 = LaminaVial.Progresiva(eje.PkInicial + t.S0), pk1 = LaminaVial.Progresiva(eje.PkInicial + t.S1);
            var medio = eje.Punto((t.S0 + t.S1) / 2);
            var fi = new Ficha { Formato = fmt, Escala = esc, Lamina = nombre, Giro = t.Giro, Numero = t.Numero, Lote = nombreEje ?? "" };
            Ubicar(fi, medio.X, medio.Y);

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
                    var lay = (Layout)tr.GetObject(lm.CreateLayout(nombre), OpenMode.ForWrite);
                    modCartografia.ConfigurarPapelIso(lay, "ISO " + fmt);
                    var ps = (BlockTableRecord)tr.GetObject(lay.BlockTableRecordId, OpenMode.ForWrite);
                    var capaVp = (LayerTableRecord)tr.GetObject(Capa(tr, CapaVp, 8), OpenMode.ForWrite);
                    capaVp.IsPlottable = false;
                    Capa(tr, CapaPapel, 7); Capa(tr, CapaMemb, 7);
                    var arial = Arial(tr); var negra = ArialBlack(tr);

                    // Marco y banda
                    Agregar(tr, ps, Rectangulo(g.Marco.X, g.Marco.Y, g.Marco.Ancho, g.Marco.Alto), CapaPapel, MarcaLayout).LineWeight = LineWeight.LineWeight050;
                    Agregar(tr, ps, new Line(new Point3d(g.Marco.X, g.Banda.Sup, 0), new Point3d(g.Marco.Der, g.Banda.Sup, 0)), CapaPapel, MarcaLayout).LineWeight = LineWeight.LineWeight035;
                    Agregar(tr, ps, new Line(new Point3d(g.Ub.Der, g.Marco.Y, 0), new Point3d(g.Ub.Der, g.Banda.Sup, 0)), CapaPapel, MarcaLayout).LineWeight = LineWeight.LineWeight025;

                    // Viewport de la planta
                    Ventana(tr, ps, g.Vp, (t.Cx, t.Cy), esc, t.Giro);
                    Agregar(tr, ps, Rectangulo(g.Vp.X, g.Vp.Y, g.Vp.Ancho, g.Vp.Alto), CapaPapel, MarcaLayout).LineWeight = LineWeight.LineWeight035;
                    if (P.GrillaPerimetrico.Activa) Grilla(tr, ps, g.Vp, (t.Cx, t.Cy), esc, t.Giro, P.GrillaPerimetrico, f);
                    if (P.Norte) Norte(tr, ps, Esquina(g.Vp, P.PosNortePerimetrico, P.TamNorte * f, f), P.TamNorte * f, t.Giro);

                    // Plano clave (toda la vía con el tramo resaltado) o mapa del Perú
                    if (P.Ubicacion)
                    {
                        if (P.UbicacionModo == 1) MapaUbicacion(tr, ps, g.Ub, fi, f);
                        else PlanoClave(tr, ps, g.Ub, eje, t, f);
                        if (P.Norte && P.NorteUbicacion) Norte(tr, ps, Esquina(g.Ub, 1, 7 * f, f), 7 * f, 0);
                    }

                    // Datos del tramo
                    var d = g.Datos; double cx = d.Centro.X;
                    Titulo(tr, ps, new Point2d(cx, d.Sup - 8 * f), "PLANO DE PLANTA", esc, f);
                    Texto(tr, ps, $"TRAMO: KM {pk0} AL KM {pk1}", new Point3d(cx, d.Sup - 21 * f, 0), 2.6 * f, negra, CapaPapel, MarcaLayout);
                    Texto(tr, ps, $"LONGITUD DEL TRAMO: {F(t.S1 - t.S0, 2)} m  ·  LÁMINA {t.Numero} DE {nombres.Count}", new Point3d(cx, d.Sup - 26 * f, 0), 1.9 * f, arial, CapaPapel, MarcaLayout);
                    if (P.EscalaGrafica)
                    {
                        var (bt, _) = LaminaCatastral.BarraEscala(esc, 50 * f);
                        double bl = bt * 1000.0 / esc;
                        BarraEscala(tr, ps, new Point2d(cx - bl / 2, d.Y + 12 * f), esc, f);
                    }
                    // Leyenda corta
                    double ly = d.Y + 5 * f;
                    var lc = Agregar(tr, ps, new Line(new Point3d(d.X + 4 * f, ly, 0), new Point3d(d.X + 12 * f, ly, 0)), CapaPapel, MarcaLayout);
                    lc.Color = Aci(P.ColorAcento); lc.LineWeight = LineWeight.LineWeight050;
                    Texto(tr, ps, "LÍNEA DE CORTE", new Point3d(d.X + 14 * f, ly, 0), 1.6 * f, arial, CapaPapel, MarcaLayout, 0, AttachmentPoint.MiddleLeft);
                    Agregar(tr, ps, new Line(new Point3d(d.X + 40 * f, ly - 1.2 * f, 0), new Point3d(d.X + 40 * f, ly + 1.2 * f, 0)), CapaPapel, MarcaLayout);
                    Texto(tr, ps, $"PROGRESIVA CADA {P.VialPasoMarca:0.##} m (TEXTO CADA {P.VialPasoEtiqueta:0.##} m)", new Point3d(d.X + 42 * f, ly, 0), 1.6 * f, arial, CapaPapel, MarcaLayout, 0, AttachmentPoint.MiddleLeft);

                    if (P.Membrete) MembreteVial(tr, ps, g, fi, pk0, pk1);
                    tr.Commit();
                }
            }
            finally { try { if (lcv != null) AcApp.SetSystemVariable("LAYOUTCREATEVIEWPORT", lcv); } catch { } }
        }

        /// <summary>Plano clave: el eje completo a escala dentro del recuadro, con el tramo de la lámina resaltado.</summary>
        private static void PlanoClave(Transaction tr, BlockTableRecord ps, Caja c, EjeVial eje, TramoVial t, double f)
        {
            double x0 = eje.P.Min(q => q.X), x1 = eje.P.Max(q => q.X), y0 = eje.P.Min(q => q.Y), y1 = eje.P.Max(q => q.Y);
            double margen = 5 * f, ancho = c.Ancho - 2 * margen, alto = c.Alto - 2 * margen - 5 * f;
            double k = Math.Min(ancho / Math.Max(x1 - x0, 1e-6), alto / Math.Max(y1 - y0, 1e-6));
            double ox = c.Centro.X - k * (x0 + x1) / 2, oy = c.Y + margen + alto / 2 - k * (y0 + y1) / 2;
            Point2d A((double X, double Y) q) => new Point2d(ox + q.X * k, oy + q.Y * k);
            Polyline Linea(IEnumerable<(double X, double Y)> pts)
            {
                var pl = new Polyline(); int i = 0;
                foreach (var q in pts) pl.AddVertexAt(i++, A(q), 0, 0, 0);
                return pl;
            }
            // Simplifica para no cargar el papel con miles de vértices
            int paso = Math.Max(1, eje.P.Count / 1500);
            var todo = eje.P.Where((q, i) => i % paso == 0 || i == eje.P.Count - 1);
            Agregar(tr, ps, Linea(todo), CapaPapel, MarcaLayout).Color = Aci(8);
            var tramo = Agregar(tr, ps, Linea(eje.Entre(t.S0, t.S1)), CapaPapel, MarcaLayout);
            tramo.Color = Aci(P.ColorAcento); tramo.ConstantWidth = 0.8 * f;
            Texto(tr, ps, "PLANO CLAVE", new Point3d(c.Centro.X, c.Sup - 3 * f, 0), 2.0 * f, ArialBlack(tr), CapaPapel, MarcaLayout);
            AchurarCirculo(tr, ps, A(eje.P[0]), 0.8 * f, 3, CapaPapel, MarcaLayout);
        }

        private static void MembreteVial(Transaction tr, BlockTableRecord ps, HojaVial g, Ficha fi, string pk0, string pk1)
        {
            double f = g.F, x = g.Memb.X, w = g.Memb.Ancho;
            var arial = Arial(tr); var negra = ArialBlack(tr);
            var t = ConfigTopo.Actual;
            string V(string a, string b) => string.IsNullOrWhiteSpace(a) ? (b ?? "") : a;
            CultureInfo es;
            try { es = new CultureInfo("es-PE"); } catch { es = CultureInfo.InvariantCulture; }
            string fecha = string.IsNullOrWhiteSpace(P.Fecha) ? DateTime.Today.ToString("MMMM yyyy", es).ToUpperInvariant() : P.Fecha;
            string plano = (P.VialPlano ?? "").Replace("{PK0}", pk0).Replace("{PK1}", pk1).Replace("{LAMINA}", fi.Lamina);

            void Celda(double cx, double cy, double cw, double ch, string etiqueta, string valor, double hv, short fondo = -1, bool negrita = true)
            {
                if (fondo >= 0)
                    Achurar(tr, ps, new[] { new Point2d(cx, cy), new Point2d(cx + cw, cy), new Point2d(cx + cw, cy + ch), new Point2d(cx, cy + ch) },
                            null, "SOLID", 1, fondo, 0, CapaMemb, MarcaLayout);
                Agregar(tr, ps, Rectangulo(cx, cy, cw, ch), CapaMemb, MarcaLayout).LineWeight = LineWeight.LineWeight025;
                Texto(tr, ps, etiqueta, new Point3d(cx + 1.0 * f, cy + ch - 1.2 * f, 0), 1.2 * f, negra, CapaMemb, MarcaLayout, 0, AttachmentPoint.MiddleLeft)
                    .Color = Aci(fondo >= 0 ? (short)255 : (short)7);
                if (string.IsNullOrEmpty(valor)) return;
                var tx = Texto(tr, ps, valor, new Point3d(cx + cw / 2, cy + (ch - 2.0 * f) / 2, 0), hv, negrita ? negra : arial, CapaMemb, MarcaLayout);
                tx.Color = Aci(fondo >= 0 ? (short)255 : (short)7);
                double ancho = tx.GeometricExtents.MaxPoint.X - tx.GeometricExtents.MinPoint.X;
                if (ancho > cw * 0.94) tx.WidthFactor = Math.Max(0.45, cw * 0.94 / ancho);
            }

            double[] alt = { 12, 10, 9, 9, 10 };
            double y = g.Memb.Sup, wl = 34 * f;
            double Fila(int i) { y -= alt[i] * f; return y; }
            Celda(x, Fila(0), w, alt[0] * f, "PROYECTO:", V(P.Proyecto, t.Proyecto).ToUpperInvariant(), 2.8 * f, P.ColorPrincipal);
            Celda(x, Fila(1), w, alt[1] * f, "PLANO:", plano.ToUpperInvariant(), 2.4 * f);
            Fila(2);
            Celda(x, y, w / 3, alt[2] * f, "REGIÓN:", fi.Region.ToUpperInvariant(), 1.9 * f, -1, false);
            Celda(x + w / 3, y, w / 3, alt[2] * f, "PROVINCIA:", fi.Provincia.ToUpperInvariant(), 1.9 * f, -1, false);
            Celda(x + 2 * w / 3, y, w / 3, alt[2] * f, "DISTRITO:", fi.Distrito.ToUpperInvariant(), 1.9 * f, -1, false);
            double y3 = Fila(3), y4 = Fila(4);
            Celda(x, y3, (w - wl) * 0.65, alt[3] * f, "PROFESIONAL:", V(P.Profesional, t.Profesional).ToUpperInvariant(), 1.9 * f, -1, false);
            Celda(x + (w - wl) * 0.65, y3, (w - wl) * 0.35, alt[3] * f, "UBIGEO:", fi.Ubigeo ?? "", 1.9 * f, -1, false);
            Celda(x, y4, (w - wl) / 3, alt[4] * f, "FORMATO:", fi.Formato, 1.9 * f, -1, false);
            Celda(x + (w - wl) / 3, y4, (w - wl) / 3, alt[4] * f, "ESCALA:", "1/" + fi.Escala.ToString(Inv), 1.9 * f, -1, false);
            Celda(x + 2 * (w - wl) / 3, y4, (w - wl) / 3, alt[4] * f, "FECHA:", fecha, 1.9 * f, -1, false);
            Celda(x + w - wl, y4, wl, (alt[3] + alt[4]) * f, "LÁMINA:", fi.Lamina, 6.0 * f, P.ColorAcento);
        }
    }
}

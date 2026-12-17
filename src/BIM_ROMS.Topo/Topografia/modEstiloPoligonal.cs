// =====================================================================================
//  Motor de estilos de poligonal en AutoCAD (Entrega 2).
//  Dibuja las anotaciones de una poligonal con el EstiloPoligonal activo (biblioteca A-F +
//  personales en %APPDATA%\BIM_ROMS\estilos_poligonal.xml): polilínea, achurado, vértices,
//  ángulos (arco, sector, texto G-M-S), tramos (distancia, rumbo, azimut), resumen y cuadro.
//  La geometría (bisectrices, normales, rotaciones) sale de VialPeru.Normativa.DisenoAnotacion,
//  la misma que usa la vista previa de la ventana: lo que se ve es lo que se dibuja.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;
using VialPeru.Plugin.UI;
using static VialPeru.Plugin.Topo.AcadTopo;
using AcColor = Autodesk.AutoCAD.Colors.Color;
using ColorMethod = Autodesk.AutoCAD.Colors.ColorMethod;
using FontDescriptor = Autodesk.AutoCAD.GraphicsInterface.FontDescriptor;

namespace VialPeru.Plugin.Topo
{
    /// <summary>Biblioteca de estilos de poligonal compartida por los comandos y las ventanas.</summary>
    public static class EstilosTopo
    {
        private static BibliotecaEstilos _b;
        public static string Archivo => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BIM_ROMS", "estilos_poligonal.xml");
        public static BibliotecaEstilos Biblioteca => _b ?? (_b = BibliotecaEstilos.Cargar(Archivo));
        public static EstiloPoligonal Activo => Biblioteca.EstiloActivo;
        public static void Guardar()
        {
            try { Biblioteca.Guardar(Archivo); }
            catch (Exception ex) { Log.Error("Guardar estilos de poligonal", ex); }
        }
    }

    public static class modEstiloPoligonal
    {
        // =====================================================================
        //  Conversión de colores, fuentes, tipos y grosores de línea
        // =====================================================================
        public static AcColor ColorDe(string texto)
        {
            var c = ColorBR.Leer(texto);
            if (c.EsRgb) return AcColor.FromRgb(c.R, c.G, c.B);
            if (c.Aci == 256) return AcColor.FromColorIndex(ColorMethod.ByLayer, 256);
            if (c.Aci == 0) return AcColor.FromColorIndex(ColorMethod.ByBlock, 0);
            return AcColor.FromColorIndex(ColorMethod.ByAci, c.Aci);
        }

        /// <summary>Índice ACI más cercano (para las celdas de tabla, que usan ACI).</summary>
        public static short AciCercano(string texto, short porCapa = 7)
        {
            var c = ColorBR.Leer(texto);
            if (!c.EsRgb) return c.Aci == 256 || c.Aci == 0 ? porCapa : c.Aci;
            short mejor = 7; double dmin = double.MaxValue;
            for (short i = 1; i <= 255; i++)
            {
                var (r, g, b) = ColorBR.AciARgb(i);
                double d = (r - c.R) * (r - c.R) + (g - c.G) * (g - c.G) + (b - c.B) * (b - c.B);
                if (d < dmin) { dmin = d; mejor = i; }
            }
            return mejor;
        }

        /// <summary>Estilo de texto BR_&lt;FUENTE&gt; (SHX con su factor de ancho o TrueType).</summary>
        public static ObjectId EstiloFuente(Transaction tr, string fuente)
        {
            string nombre = CatalogoEstilo.EstiloTexto(fuente);
            var tt = (TextStyleTable)tr.GetObject(Db.TextStyleTableId, OpenMode.ForRead);
            if (tt.Has(nombre)) return tt[nombre];
            var (shx, ttf, ancho) = CatalogoEstilo.DatosFuente(fuente);
            var r = new TextStyleTableRecord { Name = nombre, TextSize = 0, XScale = ancho };
            if (!string.IsNullOrEmpty(shx)) r.FileName = shx;
            else r.Font = new FontDescriptor(ttf, false, false, 0, 0);
            tt.UpgradeOpen();
            ObjectId id = tt.Add(r);
            tr.AddNewlyCreatedDBObject(r, true);
            return id;
        }

        /// <summary>Devuelve el tipo de línea cargándolo de acadiso.lin / acad.lin si hace falta ("Continuous" si no existe).</summary>
        public static string TipoLinea(Transaction tr, string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Equals("Continuous", StringComparison.OrdinalIgnoreCase)) return "Continuous";
            if (nombre.Equals("ByLayer", StringComparison.OrdinalIgnoreCase) || nombre.Equals("PorCapa", StringComparison.OrdinalIgnoreCase)) return "ByLayer";
            var lt = (LinetypeTable)tr.GetObject(Db.LinetypeTableId, OpenMode.ForRead);
            if (lt.Has(nombre)) return nombre;
            foreach (var archivo in new[] { "acadiso.lin", "acad.lin" })
            {
                try { Db.LoadLineTypeFile(nombre, archivo); } catch { /* no está en ese archivo */ }
                lt = (LinetypeTable)tr.GetObject(Db.LinetypeTableId, OpenMode.ForRead);
                if (lt.Has(nombre)) return nombre;
            }
            Log.Info($"Tipo de línea {nombre} no disponible: se usa Continuous.");
            return "Continuous";
        }

        public static LineWeight Grosor(int centesimas)
        {
            if (centesimas < 0) return LineWeight.ByLayer;
            int[] validos = { 0, 5, 9, 13, 15, 18, 20, 25, 30, 35, 40, 50, 53, 60, 70, 80, 90, 100, 106, 120, 140, 158, 200, 211 };
            int v = validos.OrderBy(x => Math.Abs(x - centesimas)).First();
            return (LineWeight)v;
        }

        private static void Formato(Transaction tr, Entity e, string color, string tipoLinea = null, int? grosor = null)
        {
            e.Color = ColorDe(color);
            if (tipoLinea != null) e.Linetype = TipoLinea(tr, tipoLinea);
            if (grosor.HasValue) e.LineWeight = Grosor(grosor.Value);
        }

        private static Hatch Sombrear(Transaction tr, BlockTableRecord ms, IList<Point2d> pts, IList<double> bultos, string patron, double escala,
            double anguloGrados, string color, int transparencia, string capa, string org)
        {
            var p2 = new Point2dCollection(); var b2 = new DoubleCollection();
            for (int i = 0; i < pts.Count; i++) { p2.Add(pts[i]); b2.Add(bultos == null ? 0 : bultos[i]); }
            if (pts[0].GetDistanceTo(pts[pts.Count - 1]) > 1e-9) { p2.Add(pts[0]); b2.Add(0); }
            var h = new Hatch();
            Agregar(tr, ms, h, capa, org);
            string pat = string.IsNullOrWhiteSpace(patron) ? "SOLID" : patron.Trim().ToUpperInvariant();
            if (pat != "SOLID") { h.PatternScale = escala <= 0 ? 1 : escala; h.PatternAngle = anguloGrados * Math.PI / 180; }
            try { h.SetHatchPattern(HatchPatternType.PreDefined, pat); }
            catch { h.SetHatchPattern(HatchPatternType.PreDefined, "SOLID"); Log.Info($"Patrón {pat} no encontrado: se usa SOLID."); }
            h.Associative = false;
            h.Color = ColorDe(color);
            if (transparencia > 0) h.Transparency = new Autodesk.AutoCAD.Colors.Transparency((byte)Math.Round(255 * (1 - Math.Min(90, transparencia) / 100.0)));
            h.AppendLoop(HatchLoopTypes.Polyline | HatchLoopTypes.External, p2, b2);
            h.EvaluateHatch(true);
            return h;
        }

        private static DBText Txt(Transaction tr, BlockTableRecord ms, string s, (double X, double Y) p, double h, string fuente, string color,
            string capa, string org, double rot = 0)
        {
            if (string.IsNullOrEmpty(s) || h <= 0) return null;
            var t = Texto(tr, ms, s, new Point3d(p.X, p.Y, 0), h, EstiloFuente(tr, fuente), capa, org, rot);
            t.Color = ColorDe(color);
            var (_, _, ancho) = CatalogoEstilo.DatosFuente(fuente);
            if (Math.Abs(ancho - 1) > 1e-6) t.WidthFactor = ancho;
            return t;
        }

        // =====================================================================
        //  Anotación completa de una poligonal con un estilo
        // =====================================================================
        public static void Anotar(Transaction tr, BlockTableRecord ms, Poligono p, EstiloPoligonal e, bool achurar)
        {
            string org = p.Handle;
            var d = new DisenoAnotacion(p.P, p.Cerrado);
            int n = p.P.Count;

            // 1) Polilínea
            var pl = (Entity)tr.GetObject(p.Id, OpenMode.ForWrite);
            if (e.Linea.MoverACapa) { Capa(tr, "BR-TOPO-POLIGONAL"); pl.Layer = "BR-TOPO-POLIGONAL"; }
            if (e.Linea.AplicarFormato) Formato(tr, pl, e.Linea.Color, e.Linea.TipoLinea, e.Linea.Grosor);

            // 2) Achurado (primero, queda debajo)
            if (achurar && p.Cerrado && e.Achurado.Ver)
                Sombrear(tr, ms, p.P.Select(q => new Point2d(q.X, q.Y)).ToList(), null, e.Achurado.Patron, e.Achurado.Escala, e.Achurado.Angulo,
                         e.Achurado.Color, e.Achurado.Transparencia, "BR-TOPO-ACHURADO", org);

            // 3) Tramos: distancia, rumbo y azimut sobre la normal (interior o exterior)
            var t = e.Tramo;
            double signo = t.Posicion == PosicionTexto.Exterior ? 1 : -1;
            foreach (var lado in d.Lados)
            {
                if (lado.Longitud < 1e-6) continue;
                var lineas = new List<string>();
                if (t.VerDistancia) lineas.Add(e.TextoDistancia(lado.Longitud));
                if (t.VerRumbo) lineas.Add(Topografia.Rumbo(lado.Azimut, Math.Max(0, e.Angulo.DecimalesSeg), string.IsNullOrWhiteSpace(t.LetraOeste) ? "W" : t.LetraOeste.Trim()));
                if (t.VerAzimut) lineas.Add("Az " + Topografia.GMS(lado.Azimut, Math.Max(0, e.Angulo.DecimalesSeg)));
                for (int k = 0; k < lineas.Count; k++)
                {
                    double off = signo * (t.Separacion * t.Altura + k * t.Altura * 1.5);
                    Txt(tr, ms, lineas[k], lado.Desplazado(off), t.Altura, t.Fuente, t.ColorTexto, "BR-TOPO-DISTANCIA", org, lado.RotacionLegible);
                }
            }

            // 4) Ángulos: sector sombreado, arco y texto G-M-S
            var a = e.Angulo;
            if (a.Ver)
                foreach (var v in d.Vertices.Where(x => x.TieneAngulo))
                {
                    var c = new Point2d(v.P.X, v.P.Y);
                    double ini = v.SectorInicio, fin = v.SectorInicio + v.SectorBarrido, r = Math.Max(1e-3, a.Radio);
                    if (a.VerSector)
                    {
                        var ps = new Point2d(c.X + r * Math.Cos(ini), c.Y + r * Math.Sin(ini));
                        var pe = new Point2d(c.X + r * Math.Cos(fin), c.Y + r * Math.Sin(fin));
                        Sombrear(tr, ms, new[] { c, ps, pe }, new[] { 0, Math.Tan(v.SectorBarrido / 4), 0 }, a.PatronSector, r / 4, 0,
                                 a.ColorSector, a.TransparenciaSector, "BR-TOPO-ANGULO", org);
                    }
                    if (a.VerArco)
                    {
                        var arco = new Arc(new Point3d(c.X, c.Y, 0), Vector3d.ZAxis, r, ini, fin);
                        Agregar(tr, ms, arco, "BR-TOPO-ANGULO", org);
                        Formato(tr, arco, a.ColorArco, a.TipoLineaArco, a.GrosorArco);
                    }
                    if (a.VerTexto)
                    {
                        double dt = r + a.Altura * 1.2;
                        Txt(tr, ms, e.TextoAngulo(v.Angulo), (c.X + dt * Math.Cos(v.Bisectriz), c.Y + dt * Math.Sin(v.Bisectriz)),
                            a.Altura, a.Fuente, a.ColorTexto, "BR-TOPO-ANGULO", org);
                    }
                }

            // 5) Vértices: círculo (relleno) y nombre por fuera, con coordenadas opcionales
            var ev = e.Vertice;
            for (int i = 0; i < n; i++)
            {
                var v = d.Vertices[i];
                if (ev.VerCirculo && ev.Radio > 0)
                {
                    var ci = new Circle(new Point3d(v.P.X, v.P.Y, 0), Vector3d.ZAxis, ev.Radio);
                    Agregar(tr, ms, ci, "BR-TOPO-VERTICE", org);
                    ci.Color = ColorDe(ev.ColorCirculo);
                    if (ev.Relleno)
                        Sombrear(tr, ms, new[] { new Point2d(v.P.X - ev.Radio, v.P.Y), new Point2d(v.P.X + ev.Radio, v.P.Y), new Point2d(v.P.X - ev.Radio, v.P.Y) },
                                 new[] { 1.0, 1.0, 0.0 }, "SOLID", 1, 0, ev.ColorCirculo, 0, "BR-TOPO-VERTICE", org);
                }
                if (ev.VerNombre || ev.VerCoordenadas)
                {
                    double dist = Math.Max(0, ev.Radio) + ev.Altura * 1.1;
                    var pos = (v.P.X - dist * Math.Cos(v.Bisectriz), v.P.Y - dist * Math.Sin(v.Bisectriz));
                    if (ev.VerNombre) Txt(tr, ms, p.Vertices[i], pos, ev.Altura, ev.Fuente, ev.ColorTexto, "BR-TOPO-VERTICE-TXT", org);
                    if (ev.VerCoordenadas)
                    {
                        int dc = Math.Max(0, Math.Min(6, ev.DecimalesCoord));
                        double hc = ev.Altura * 0.55, y0 = pos.Item2 - (ev.VerNombre ? ev.Altura * 0.9 : 0);
                        Txt(tr, ms, "E " + Fx(v.P.X, dc), (pos.Item1, y0 - hc * 0.2), hc, ev.Fuente, ev.ColorTexto, "BR-TOPO-VERTICE-TXT", org);
                        Txt(tr, ms, "N " + Fx(v.P.Y, dc), (pos.Item1, y0 - hc * 1.6), hc, ev.Fuente, ev.ColorTexto, "BR-TOPO-VERTICE-TXT", org);
                    }
                }
            }

            // 6) Resumen en el centroide
            var rs = e.Resumen;
            if (rs.Ver)
            {
                var lineas = new List<string>();
                int da = Math.Max(0, Math.Min(6, rs.DecimalesArea));
                if (rs.VerNombre) lineas.Add("{\\H1.15x;" + p.Nombre + "}");
                if (p.Cerrado)
                {
                    if (rs.VerArea) lineas.Add($"ÁREA = {F(d.Area, da)} m²");
                    if (rs.VerHectareas) lineas.Add($"ÁREA = {F(d.Area / 10000, 4)} ha");
                    if (rs.VerPerimetro) lineas.Add($"PERÍMETRO = {F(d.Perimetro, Math.Max(0, t.Decimales))} m");
                }
                else if (rs.VerPerimetro || rs.VerArea) lineas.Add($"LONGITUD = {F(d.Perimetro, Math.Max(0, t.Decimales))} m");
                if (lineas.Count > 0)
                {
                    var pos = new Point3d(d.Centro.X, d.Centro.Y, 0);
                    if (!p.Cerrado)
                    {
                        int m = (n - 1) / 2;
                        var q1 = p.P[m]; var q2 = p.P[Math.Min(n - 1, m + 1)];
                        pos = new Point3d((q1.X + q2.X) / 2, (q1.Y + q2.Y) / 2 + rs.Altura * 3, 0);
                    }
                    var mt = new MText
                    {
                        Contents = string.Join("\\P", lineas), TextHeight = rs.Altura, TextStyleId = EstiloFuente(tr, rs.Fuente),
                        Attachment = AttachmentPoint.MiddleCenter, Location = pos,
                    };
                    Agregar(tr, ms, mt, "BR-TOPO-AREA", org);
                    mt.Color = ColorDe(rs.Color);
                    if (rs.Fondo) { mt.BackgroundFill = true; mt.UseBackgroundColor = true; mt.BackgroundScaleFactor = 1.4; }
                    if (rs.Marco)
                    {
                        double w = mt.ActualWidth, hh = mt.ActualHeight;
                        if (w <= 0) w = lineas.Max(x => x.Length) * rs.Altura * 0.75;
                        if (hh <= 0) hh = lineas.Count * rs.Altura * 1.7;
                        double mg = rs.Altura * 0.6;
                        var rect = Rectangulo(pos.X - w / 2 - mg, pos.Y - hh / 2 - mg, w + 2 * mg, hh + 2 * mg);
                        Agregar(tr, ms, rect, "BR-TOPO-AREA", org);
                        rect.Color = ColorDe(rs.ColorMarco);
                    }
                }
            }
        }

        // =====================================================================
        //  Cuadro de datos técnicos con las columnas y colores del estilo
        // =====================================================================
        public static DatosTabla Cuadro(Poligono p, EstiloPoligonal e, string datum)
        {
            var q = e.Cuadro;
            int ds = Math.Max(0, e.Angulo.DecimalesSeg), dd = Math.Max(0, e.Tramo.Decimales);
            string oeste = string.IsNullOrWhiteSpace(e.Tramo.LetraOeste) ? "W" : e.Tramo.LetraOeste.Trim();
            var cols = new List<(string Cab, short Color, Func<int, string> Valor)> { ("VÉRTICE", 1, i => p.Vertices[i]) };
            bool Hay(int i) => i < p.Tramos;
            (double X, double Y) A(int i) => p.P[i];
            if (q.ColTramo) cols.Add(("TRAMO", 7, i => Hay(i) ? $"{p.Vertices[i]} - {p.Vertices[(i + 1) % p.P.Count]}" : ""));
            if (q.ColDistancia) cols.Add(("DISTANCIA (m)", 3, i => Hay(i) ? Fx(Topografia.Distancia(A(i), p.Sig(i)), dd) : ""));
            if (q.ColRumbo) cols.Add(("RUMBO", 6, i => Hay(i) ? Topografia.Rumbo(Topografia.Azimut(A(i), p.Sig(i)), ds, oeste) : ""));
            if (q.ColAzimut) cols.Add(("AZIMUT", 4, i => Hay(i) ? Topografia.GMS(Topografia.Azimut(A(i), p.Sig(i)), ds) : ""));
            if (q.ColAngulo) cols.Add((p.Cerrado ? "ÁNG. INTERNO" : "ÁNGULO", 30, i => double.IsNaN(p.Angulos[i]) ? "" : Topografia.GMS(p.Angulos[i], ds)));
            if (q.ColEste) cols.Add(("ESTE (X)", 5, i => Fx(A(i).X, 3)));
            if (q.ColNorte) cols.Add(("NORTE (Y)", 5, i => Fx(A(i).Y, 3)));

            var t = new DatosTabla
            {
                Hoja = p.Nombre, Titulo = $"CUADRO DE DATOS TÉCNICOS - {p.Nombre}  ({datum})",
                Cabecera = cols.Select(c => c.Cab).ToArray(), Colores = cols.Select(c => c.Color).ToArray(),
                FondoTitulo = AciCercano(q.ColorTitulo, 250), FondoCabecera = AciCercano(q.ColorCabecera, 5), Fuente = q.Fuente,
            };
            for (int i = 0; i < p.P.Count; i++) t.Filas.Add(cols.Select(c => c.Valor(i)).ToArray());
            int da = Math.Max(0, e.Resumen.DecimalesArea);
            if (p.Cerrado)
            {
                t.Pies.Add($"PERÍMETRO = {F(p.Perimetro, dd)} m");
                t.Pies.Add($"ÁREA = {F(p.Area, da)} m²  ·  {F(p.Area / 10000, 4)} ha");
                t.Pies.Add($"Σ ÁNGULOS INTERNOS = {Topografia.GMS(p.Angulos.Sum(), ds)}  (teórico {Topografia.GMS((p.P.Count - 2) * 180.0)})");
            }
            else t.Pies.Add($"LONGITUD TOTAL = {F(p.Perimetro, dd)} m");
            return t;
        }

        // =====================================================================
        //  BR_TOPOREAP: vuelve a dibujar todas las poligonales anotadas con el estilo activo
        // =====================================================================
        public static void Reaplicar()
        {
            var e = EstilosTopo.Activo;
            int hechas = 0;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var ms = Modelo(tr);
                var origenes = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);   // handle → tenía achurado
                foreach (ObjectId id in ms)
                {
                    if (id.IsErased) continue;
                    var ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                    var rb = ent?.GetXDataForApplication(App);
                    if (rb == null) continue;
                    var v = rb.AsArray();
                    if (v.Length < 2) continue;
                    string h = Convert.ToString(v[1].Value, Inv);
                    bool ach = ent is Hatch && string.Equals(ent.Layer, "BR-TOPO-ACHURADO", StringComparison.OrdinalIgnoreCase);
                    origenes[h] = (origenes.TryGetValue(h, out bool x) && x) || ach;
                }
                int k = 1;
                foreach (var kv in origenes)
                {
                    ObjectId id;
                    try { id = Db.GetObjectId(false, new Handle(Convert.ToInt64(kv.Key, 16)), 0); }
                    catch { continue; }
                    if (id.IsNull || id.IsErased || !(tr.GetObject(id, OpenMode.ForRead) is Curve)) continue;
                    try
                    {
                        var p = modPoligonal.Preparar(tr, id, $"{ConfigTopo.Actual.NombrePoligono} {k++}");
                        BorrarAnotaciones(tr, new[] { kv.Key });
                        Anotar(tr, ms, p, e, kv.Value);
                        hechas++;
                    }
                    catch (Exception ex) { Log.Info("Se omite una poligonal: " + ex.Message); }
                }
                tr.Commit();
            }
            Log.Info(hechas == 0 ? "No hay poligonales anotadas por BIM_ROMS en el dibujo." : $"Estilo \"{e}\" reaplicado a {hechas} poligonal(es).");
        }

        // =====================================================================
        //  BR_TOPOTOMAR: envía una polilínea a la ventana (vista previa o libreta de campo)
        // =====================================================================
        public static void Tomar()
        {
            var pe = new PromptEntityOptions("\nSeleccione la polilínea para la ventana de estilos/compensación: ");
            pe.SetRejectMessage("\nDebe ser una polilínea.");
            pe.AddAllowedClass(typeof(Polyline), false);
            pe.AddAllowedClass(typeof(Polyline2d), false);
            pe.AddAllowedClass(typeof(Polyline3d), false);
            var r = Ed.GetEntity(pe);
            if (r.Status != PromptStatus.OK) return;
            List<(double X, double Y)> v; bool cerrada;
            using (var tr = Doc.TransactionManager.StartTransaction())
                v = Vertices(tr, (Curve)tr.GetObject(r.ObjectId, OpenMode.ForRead), out cerrada);
            frmPoligonalEstilos.Instancia?.RecibirPolilinea(v, cerrada);
        }

        // =====================================================================
        //  Compensación: cuadro, dibujo de la poligonal compensada y Excel
        // =====================================================================
        public sealed class TrabajoCompensacion
        {
            public ResultadoCompensacion R { get; set; }
            public string[] Nombres { get; set; }
            public double PrecisionMinima { get; set; } = 5000;
            public double KAngular { get; set; } = 10;
            public bool Anotar { get; set; } = true;
            public bool Cuadro { get; set; } = true;
            public bool Excel { get; set; }
        }

        /// <summary>Trabajo preparado por la ventana para el comando BR_COMPDIB.</summary>
        public static TrabajoCompensacion Pendiente { get; set; }

        public static DatosTabla TablaCompensacion(ResultadoCompensacion r, string[] nombres, double precisionMinima, double kAng, int decSeg = 1)
        {
            var d = new DatosTabla
            {
                Hoja = "COMPENSACION", Titulo = $"COMPENSACIÓN DE POLIGONAL - {Compensacion.Nombre(r.Metodo).ToUpperInvariant()}  ({modPoligonal.Datum})",
                Cabecera = new[] { "VÉRTICE", "ÁNG. MEDIDO", "CORR. (\")", "ÁNG. COMP.", "LADO", "AZIMUT", "DIST. (m)", "DIST. COMP.", "ΔE", "ΔN", "CORR. ΔE", "CORR. ΔN", "ESTE", "NORTE" },
                Colores = new short[] { 1, 8, 30, 3, 7, 4, 8, 3, 8, 8, 30, 30, 5, 5 },
            };
            for (int i = 0; i < r.N; i++)
                d.Filas.Add(new[]
                {
                    nombres[i], Topografia.GMS(r.AngulosMedidos[i], decSeg), Fx(r.CorreccionAngularSeg[i], 2), Topografia.GMS(r.AngulosCompensados[i], decSeg),
                    $"{nombres[i]}-{nombres[(i + 1) % r.N]}", Topografia.GMS(r.Azimuts[i], decSeg), Fx(r.Distancias[i], 3), Fx(r.DistanciasCompensadas[i], 3),
                    Fx(r.ProyeccionE[i], 4), Fx(r.ProyeccionN[i], 4), Fx(r.CorreccionE[i], 4), Fx(r.CorreccionN[i], 4), Fx(r.Este[i], 3), Fx(r.Norte[i], 3),
                });
            string okA = r.CumpleAngular(kAng) ? "CUMPLE" : "NO CUMPLE", okL = r.CumpleLineal(precisionMinima) ? "CUMPLE" : "NO CUMPLE";
            d.Pies.Add($"Σ ÁNGULOS = {Topografia.GMS(r.SumaAngulos, decSeg)}  ·  TEÓRICO = {Topografia.GMS(r.SumaTeorica)}  ·  ERROR = {Fx(r.ErrorAngularSeg, 1)}\"  ·  TOLERANCIA {Fx(r.ToleranciaAngularSeg(kAng), 1)}\" ({Fx(kAng, 0)}\"√n): {okA}");
            d.Pies.Add($"ERROR ΔE = {Fx(r.ErrorE, 4)} m  ·  ΔN = {Fx(r.ErrorN, 4)} m  ·  LINEAL = {Fx(r.ErrorLineal, 4)} m  ·  PERÍMETRO = {F(r.Perimetro, 3)} m");
            d.Pies.Add($"PRECISIÓN = {r.TextoPrecision}  ·  MÍNIMA 1/{F(precisionMinima, 0)}: {okL}  ·  ÁREA COMPENSADA = {F(r.Area, 2)} m² ({F(r.Area / 10000, 4)} ha)");
            if (r.Metodo == MetodoCompensacion.MinimosCuadrados)
                d.Pies.Add($"MÍNIMOS CUADRADOS: σ0 a posteriori = {Fx(r.SigmaCero, 3)}  ·  iteraciones = {r.Iteraciones}  ·  3 grados de libertad");
            return d;
        }

        /// <summary>BR_COMPDIB: dibuja la poligonal compensada (y opcionalmente la anota y su cuadro) con el estilo activo.</summary>
        public static void DibujarCompensacion()
        {
            var w = Pendiente;
            if (w?.R == null) { Log.Info("Primero calcule la compensación en la ventana (BOWDITCH)."); return; }
            var r = w.R;
            var tabla = TablaCompensacion(r, w.Nombres, w.PrecisionMinima, w.KAngular);
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var ms = Modelo(tr);
                var pl = new Polyline();
                for (int i = 0; i < r.N; i++) pl.AddVertexAt(i, new Point2d(r.Este[i], r.Norte[i]), 0, 0, 0);
                pl.Closed = true;
                Agregar(tr, ms, pl, "BR-TOPO-COMPENSADA");
                pl.LineWeight = LineWeight.LineWeight035;
                if (w.Anotar)
                {
                    var p = modPoligonal.Preparar(tr, pl.ObjectId, "POLIGONAL COMPENSADA");
                    var copia = EstilosTopo.Activo.Clonar();
                    copia.Linea.MoverACapa = false;     // se queda en BR-TOPO-COMPENSADA
                    Anotar(tr, ms, p, copia, achurar: true);
                }
                tr.Commit();
            }
            Log.Info($"Poligonal compensada ({Compensacion.Nombre(r.Metodo)}) dibujada en la capa BR-TOPO-COMPENSADA · precisión {r.TextoPrecision}.");
            if (w.Cuadro)
            {
                var rt = Ed.GetPoint(new PromptPointOptions("\nPunto de inserción del cuadro de compensación <omitir>: ") { AllowNone = true });
                if (rt.Status == PromptStatus.OK)
                    using (var tr = Doc.TransactionManager.StartTransaction()) { DibujarTabla(tr, Modelo(tr), tabla, rt.Value, ConfigTopo.Actual.AlturaTextoTabla); tr.Commit(); }
            }
            if (w.Excel) ExportarExcel(w);
        }

        public static string ExportarExcel(TrabajoCompensacion w)
        {
            string ruta = RutaSalida("Compensacion_" + w.R.Metodo, "xlsx");
            Excel(ruta, new[] { TablaCompensacion(w.R, w.Nombres, w.PrecisionMinima, w.KAngular) });
            Log.Info("Excel: " + ruta);
            if (ConfigTopo.Actual.AbrirExcel) Abrir(ruta);
            return ruta;
        }
    }
}

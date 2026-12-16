// =====================================================================================
//  GNSS, Google Earth y memorias:
//  IMPORTCSV   · importa puntos de campo (PNEZD, PENZD, NEZ, ENZ...) como puntos COGO
//                (Civil 3D) o como puntos AutoCAD con número, cota y descripción
//  EXPORTGNSS  · exporta puntos y vértices para la colectora GNSS / estación total (CSV)
//  EXPORTKML   · exporta poligonales y puntos a Google Earth (UTM → WGS84)
//  MEMORIAWORD · genera la memoria descriptiva (.docx) con linderos, área y cuadro técnico
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security;
using System.Text;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;
using static VialPeru.Plugin.Topo.AcadTopo;
using AcColor = Autodesk.AutoCAD.Colors.Color;
using ColorMethod = Autodesk.AutoCAD.Colors.ColorMethod;

namespace VialPeru.Plugin.Topo
{
    public static class modGnss
    {
        private static ConfigTopo C => ConfigTopo.Actual;
        public static readonly string[] FormatosPuntos = { "PNEZD", "PENZD", "PNEZ", "PENZ", "NEZD", "ENZD", "NEZ", "ENZ" };
        public static readonly string[] FormatosExportar = { "PENZD", "PNEZD", "GEO" };

        // =====================================================================
        //  IMPORTCSV
        // =====================================================================
        private static char Delimitador(IEnumerable<string> lineas)
        {
            var muestra = lineas.Where(l => !string.IsNullOrWhiteSpace(l)).Take(20).ToList();
            foreach (char d in new[] { '\t', ';', ',' })
                if (muestra.Count > 0 && muestra.Count(l => l.Split(d).Length >= 3) >= muestra.Count * 0.6) return d;
            return ' ';
        }

        private static bool Num(string s, out double v) =>
            double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);

        public static List<PuntoTopo> LeerCsv(string ruta, string formato, out int omitidas)
        {
            omitidas = 0;
            var lineas = File.ReadAllLines(ruta, Encoding.UTF8);
            char d = Delimitador(lineas);
            formato = (formato ?? "PNEZD").ToUpperInvariant();
            var r = new List<PuntoTopo>();
            int auto = 1;
            foreach (var l in lineas)
            {
                if (string.IsNullOrWhiteSpace(l) || l.TrimStart().StartsWith("#")) continue;
                var c = d == ' ' ? l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries) : l.Split(d);
                var p = new PuntoTopo();
                bool ok = true, hayE = false, hayN = false;
                for (int i = 0; i < formato.Length; i++)
                {
                    string v = i < c.Length ? c[i].Trim().Trim('"') : "";
                    switch (formato[i])
                    {
                        case 'P': p.Nombre = v; break;
                        case 'N': ok &= hayN = Num(v, out var n); p.Y = n; break;
                        case 'E': ok &= hayE = Num(v, out var e); p.X = e; break;
                        case 'Z': p.Z = Num(v, out var z) ? z : 0; break;
                        case 'D':
                            p.Descripcion = d == ' ' ? string.Join(" ", c.Skip(i)) : string.Join(d.ToString(), c.Skip(i)).Trim().Trim('"');
                            break;
                    }
                }
                if (!ok || !hayE || !hayN) { omitidas++; continue; }    // encabezado o línea inválida
                if (string.IsNullOrWhiteSpace(p.Nombre)) p.Nombre = (auto).ToString(CultureInfo.InvariantCulture);
                auto++;
                r.Add(p);
            }
            return r;
        }

        /// <summary>Colección de puntos COGO del documento Civil 3D activo (por reflexión), o null en AutoCAD.</summary>
        private static object CogoPoints()
        {
            try
            {
                var t = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("Autodesk.Civil.ApplicationServices.CivilApplication", false))
                    .FirstOrDefault(x => x != null);
                var civDoc = t?.GetProperty("ActiveDocument", BindingFlags.Public | BindingFlags.Static)?.GetValue(null, null);
                return civDoc?.GetType().GetProperty("CogoPoints")?.GetValue(civDoc, null);
            }
            catch { return null; }
        }

        public static void ImportarCsv()
        {
            var c = C;
            string ruta;
            using (var dlg = new System.Windows.Forms.OpenFileDialog
            {
                Title = "BIM_ROMS · Importar puntos de campo",
                Filter = "Puntos (*.csv;*.txt;*.prn)|*.csv;*.txt;*.prn|Todos (*.*)|*.*",
            })
            {
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                ruta = dlg.FileName;
            }
            var ko = new PromptKeywordOptions($"\nFormato del archivo [{string.Join("/", FormatosPuntos)}] <{c.FormatoPuntos}>: ") { AllowNone = true };
            foreach (var f in FormatosPuntos) ko.Keywords.Add(f);
            var rk = Ed.GetKeywords(ko);
            if (rk.Status == PromptStatus.Cancel) return;
            string formato = rk.Status == PromptStatus.OK ? rk.StringResult : c.FormatoPuntos;

            var pts = LeerCsv(ruta, formato, out int omitidas);
            if (pts.Count == 0) { Log.Info($"No se leyeron puntos con el formato {formato}."); return; }

            object cogo = c.PuntosCogo ? CogoPoints() : null;
            MethodInfo add = cogo?.GetType().GetMethod("Add", new[] { typeof(Point3d), typeof(string), typeof(bool) });
            MethodInfo setNum = cogo?.GetType().GetMethod("SetPointNumber", new[] { typeof(ObjectId), typeof(uint) });
            int nCogo = 0, nAcad = 0;

            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var ms = Modelo(tr);
                var arial = Arial(tr);
                double h = c.AlturaTextoPuntos;
                foreach (var p in pts)
                {
                    var pos = new Point3d(p.X, p.Y, p.Z);
                    if (add != null)
                    {
                        try
                        {
                            var id = (ObjectId)add.Invoke(cogo, new object[] { pos, p.Descripcion ?? "", true });
                            if (setNum != null && uint.TryParse(p.Nombre, out uint num))
                                try { setNum.Invoke(cogo, new object[] { id, num }); } catch { /* número ocupado: queda el siguiente libre */ }
                            nCogo++;
                            continue;
                        }
                        catch (Exception ex) { Log.Info("COGO no disponible, se usan puntos AutoCAD: " + (ex.InnerException ?? ex).Message); add = null; }
                    }
                    Agregar(tr, ms, new DBPoint(pos), "BR-PTO");
                    Texto(tr, ms, p.Nombre, new Point3d(p.X + h * 0.6, p.Y + h * 0.3, p.Z), h, arial, "BR-PTO-NUM", null, 0, AttachmentPoint.BottomLeft);
                    Texto(tr, ms, Fx(p.Z, 3), new Point3d(p.X + h * 0.6, p.Y - h * 0.3, p.Z), h * 0.8, arial, "BR-PTO-COTA", null, 0, AttachmentPoint.TopLeft);
                    if (!string.IsNullOrWhiteSpace(p.Descripcion))
                        Texto(tr, ms, p.Descripcion, new Point3d(p.X + h * 0.6, p.Y - h * 1.5, p.Z), h * 0.7, arial, "BR-PTO-DESC", null, 0, AttachmentPoint.TopLeft);
                    nAcad++;
                }
                if (nAcad > 0) { Db.Pdmode = 35; Db.Pdsize = h * 0.8; }
                tr.Commit();
            }
            Log.Info($"Importados {pts.Count} puntos de {Path.GetFileName(ruta)} ({formato})" +
                     (nCogo > 0 ? $": {nCogo} puntos COGO" : "") + (nAcad > 0 ? $": {nAcad} puntos AutoCAD en capas BR-PTO" : "") +
                     (omitidas > 0 ? $". Líneas omitidas: {omitidas}" : "") + ".");
            try { Doc.SendStringToExecute("._ZOOM _E ", true, false, false); } catch { }
        }

        // =====================================================================
        //  EXPORTGNSS
        // =====================================================================
        public static void ExportarGnss()
        {
            var c = C;
            var ids = Seleccionar("\nSeleccione puntos COGO, puntos, bloques, círculos o polilíneas a exportar: ",
                                  "AECC_COGO_POINT,POINT,INSERT,CIRCLE,LWPOLYLINE,POLYLINE");
            if (ids.Length == 0) return;
            var ko = new PromptKeywordOptions($"\nFormato [{string.Join("/", FormatosExportar)}] <{c.FormatoExportar}>: ") { AllowNone = true };
            foreach (var f in FormatosExportar) ko.Keywords.Add(f);
            var rk = Ed.GetKeywords(ko);
            if (rk.Status == PromptStatus.Cancel) return;
            string formato = rk.Status == PromptStatus.OK ? rk.StringResult : c.FormatoExportar;

            List<PuntoTopo> pts;
            using (var tr = Doc.TransactionManager.StartTransaction()) pts = Puntos(tr, ids);
            if (pts.Count == 0) { Log.Info("No hay puntos para exportar."); return; }

            var sb = new StringBuilder();
            string D(PuntoTopo p) => (p.Descripcion ?? "").Replace(",", " ");
            foreach (var p in pts)
            {
                switch (formato)
                {
                    case "PNEZD": sb.AppendLine($"{p.Nombre},{Fx(p.Y, 3)},{Fx(p.X, 3)},{Fx(p.Z, 3)},{D(p)}"); break;
                    case "GEO":
                        var (lat, lon) = Topografia.UtmAGeo(p.X, p.Y, c.ZonaUTM, c.HemisferioSur);
                        sb.AppendLine($"{p.Nombre},{Fx(lat, 9)},{Fx(lon, 9)},{Fx(p.Z, 3)},{D(p)}");
                        break;
                    default: sb.AppendLine($"{p.Nombre},{Fx(p.X, 3)},{Fx(p.Y, 3)},{Fx(p.Z, 3)},{D(p)}"); break;
                }
            }
            string ruta = RutaSalida("GNSS_" + formato, "csv");
            File.WriteAllText(ruta, sb.ToString(), new UTF8Encoding(false));
            Log.Info($"{pts.Count} puntos exportados ({formato}{(formato == "GEO" ? " lat,lon WGS84" : ", " + modPoligonal.Datum)}): {ruta}");
            if (c.AbrirArchivo) Abrir(ruta);
        }

        // =====================================================================
        //  EXPORTKML
        // =====================================================================
        private static string KmlColor(short aci, int opacidad)
        {
            var col = AcColor.FromColorIndex(ColorMethod.ByAci, aci).ColorValue;
            int a = (int)Math.Round(Math.Max(0, Math.Min(100, opacidad)) * 2.55);
            return $"{a:x2}{col.B:x2}{col.G:x2}{col.R:x2}";
        }

        private static string Coordenadas(IEnumerable<(double X, double Y)> pts)
        {
            var c = C;
            return string.Join(" ", pts.Select(p =>
            {
                var (lat, lon) = Topografia.UtmAGeo(p.X, p.Y, c.ZonaUTM, c.HemisferioSur);
                return $"{Fx(lon, 9)},{Fx(lat, 9)},0";
            }));
        }

        private static string X(string s) => SecurityElement.Escape(s ?? "");

        public static void ExportarKml()
        {
            var c = C;
            var ids = Seleccionar("\nSeleccione poligonales y/o puntos para Google Earth: ",
                                  "LWPOLYLINE,POLYLINE,AECC_COGO_POINT,POINT,INSERT,CIRCLE");
            if (ids.Length == 0) return;
            var kml = new StringBuilder();
            string nombreDoc = Path.GetFileNameWithoutExtension(Doc.Name);
            kml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            kml.AppendLine("<kml xmlns=\"http://www.opengis.net/kml/2.2\"><Document>");
            kml.AppendLine($"<name>{X(c.Proyecto)} - {X(nombreDoc)}</name>");
            kml.AppendLine($"<description>{X(Licencia.Empresa)} · {X(modPoligonal.Datum)}</description>");
            kml.AppendLine($"<Style id=\"pol\"><LineStyle><color>{KmlColor(c.ColorKml, 100)}</color><width>3</width></LineStyle>" +
                           $"<PolyStyle><color>{KmlColor(c.ColorKml, c.OpacidadKml)}</color></PolyStyle></Style>");
            kml.AppendLine("<Style id=\"pto\"><IconStyle><scale>0.8</scale><Icon><href>http://maps.google.com/mapfiles/kml/shapes/placemark_circle.png</href></Icon></IconStyle>" +
                           "<LabelStyle><scale>0.8</scale></LabelStyle></Style>");
            int nPol = 0, nPto = 0;
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var sueltos = new List<ObjectId>();
                kml.AppendLine("<Folder><name>Poligonales</name>");
                foreach (var id in ids)
                {
                    if (!(tr.GetObject(id, OpenMode.ForRead) is Curve cur) || !(cur is Polyline || cur is Polyline2d || cur is Polyline3d)) { sueltos.Add(id); continue; }
                    Poligono p;
                    try { p = modPoligonal.Preparar(tr, id, $"{c.NombrePoligono} {nPol + 1}"); } catch { continue; }
                    nPol++;
                    string desc = p.Cerrado
                        ? $"Área: {F(p.Area, c.DecimalesArea)} m² ({F(p.Area / 10000, 4)} ha) · Perímetro: {F(p.Perimetro, 2)} m"
                        : $"Longitud: {F(p.Perimetro, 2)} m";
                    var anillo = p.Cerrado ? p.P.Concat(new[] { p.P[0] }) : p.P;
                    kml.AppendLine($"<Placemark><name>{X(p.Nombre)}</name><description>{X(desc)}</description><styleUrl>#pol</styleUrl>");
                    kml.AppendLine(p.Cerrado
                        ? $"<Polygon><tessellate>1</tessellate><outerBoundaryIs><LinearRing><coordinates>{Coordenadas(anillo)}</coordinates></LinearRing></outerBoundaryIs></Polygon>"
                        : $"<LineString><tessellate>1</tessellate><coordinates>{Coordenadas(anillo)}</coordinates></LineString>");
                    kml.AppendLine("</Placemark>");
                    if (c.KmlVertices)
                        for (int i = 0; i < p.P.Count; i++)
                            kml.AppendLine($"<Placemark><name>{X(p.Vertices[i])}</name><description>E {Fx(p.P[i].X, 3)}  N {Fx(p.P[i].Y, 3)}</description>" +
                                           $"<styleUrl>#pto</styleUrl><Point><coordinates>{Coordenadas(new[] { p.P[i] })}</coordinates></Point></Placemark>");
                }
                kml.AppendLine("</Folder>");
                if (sueltos.Count > 0)
                {
                    kml.AppendLine("<Folder><name>Puntos</name>");
                    foreach (var p in Puntos(tr, sueltos))
                    {
                        nPto++;
                        kml.AppendLine($"<Placemark><name>{X(p.Nombre)}</name><description>{X(p.Descripcion)} · E {Fx(p.X, 3)}  N {Fx(p.Y, 3)}  Z {Fx(p.Z, 3)}</description>" +
                                       $"<styleUrl>#pto</styleUrl><Point><coordinates>{Coordenadas(new[] { (p.X, p.Y) })}</coordinates></Point></Placemark>");
                    }
                    kml.AppendLine("</Folder>");
                }
            }
            kml.AppendLine("</Document></kml>");
            string ruta = RutaSalida("GoogleEarth", "kml");
            File.WriteAllText(ruta, kml.ToString(), new UTF8Encoding(false));
            Log.Info($"KML con {nPol} poligonal(es) y {nPto} punto(s) en {modPoligonal.Datum}: {ruta}");
            if (c.AbrirArchivo) Abrir(ruta);
        }

        // =====================================================================
        //  MEMORIAWORD
        // =====================================================================
        /// <summary>Linderos de un polígono cerrado agrupados por orientación de la normal exterior de cada tramo.</summary>
        public static List<(string Lado, List<int> Tramos)> Linderos(Poligono p)
        {
            bool antihorario = Topografia.AreaConSigno(p.P) > 0;
            var r = new List<(string, List<int>)>();
            for (int i = 0; i < p.Tramos; i++)
            {
                double az = Topografia.Azimut(p.P[i], p.Sig(i));
                string lado = Topografia.Orientacion(Topografia.Normalizar360(az + (antihorario ? 90 : -90)));
                if (r.Count > 0 && r[r.Count - 1].Item1 == lado) r[r.Count - 1].Item2.Add(i);
                else r.Add((lado, new List<int> { i }));
            }
            // une el último grupo con el primero si comparten lado (el recorrido es cíclico)
            if (r.Count > 1 && r[0].Item1 == r[r.Count - 1].Item1)
            {
                r[r.Count - 1].Item2.AddRange(r[0].Item2);
                r.RemoveAt(0);
            }
            return r;
        }

        private static W.Paragraph Par(string texto, bool negrita = false, int puntos = 11, W.JustificationValues? alin = null, string color = null)
        {
            var rp = new W.RunProperties(new W.RunFonts { Ascii = "Arial", HighAnsi = "Arial", ComplexScript = "Arial" },
                                         new W.FontSize { Val = (puntos * 2).ToString(CultureInfo.InvariantCulture) });
            if (negrita) rp.Append(new W.Bold());
            if (color != null) rp.Append(new W.Color { Val = color });
            var pp = new W.ParagraphProperties(new W.SpacingBetweenLines { After = "120", Line = "276", LineRule = W.LineSpacingRuleValues.Auto });
            pp.Append(new W.Justification { Val = alin ?? W.JustificationValues.Both });
            return new W.Paragraph(pp, new W.Run(rp, new W.Text(texto ?? "") { Space = SpaceProcessingModeValues.Preserve }));
        }

        private static W.Table Tabla(DatosTabla d)
        {
            var t = new W.Table();
            var borde = new W.TableBorders(
                new W.TopBorder { Val = W.BorderValues.Single, Size = 4 }, new W.BottomBorder { Val = W.BorderValues.Single, Size = 4 },
                new W.LeftBorder { Val = W.BorderValues.Single, Size = 4 }, new W.RightBorder { Val = W.BorderValues.Single, Size = 4 },
                new W.InsideHorizontalBorder { Val = W.BorderValues.Single, Size = 4 }, new W.InsideVerticalBorder { Val = W.BorderValues.Single, Size = 4 });
            t.Append(new W.TableProperties(borde, new W.TableWidth { Type = W.TableWidthUnitValues.Pct, Width = "5000" }));
            W.TableCell Celda(string s, bool cab)
            {
                var tc = new W.TableCell();
                if (cab) tc.Append(new W.TableCellProperties(new W.Shading { Val = W.ShadingPatternValues.Clear, Fill = "1F3864", Color = "auto" }));
                var p = Par(s, cab, 8, W.JustificationValues.Center, cab ? "FFFFFF" : null);
                tc.Append(p);
                return tc;
            }
            t.Append(new W.TableRow(d.Cabecera.Select(h => Celda(h, true))));
            foreach (var f in d.Filas) t.Append(new W.TableRow(f.Select(s => Celda(s, false))));
            return t;
        }

        public static void MemoriaWord()
        {
            var c = C;
            var ids = Seleccionar("\nSeleccione la(s) poligonal(es) CERRADA(S) del predio: ", "LWPOLYLINE,POLYLINE");
            if (ids.Length == 0) return;
            var lista = new List<Poligono>();
            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                int k = 1;
                foreach (var id in ids)
                {
                    try
                    {
                        var p = modPoligonal.Preparar(tr, id, $"{c.NombrePoligono} {k}");
                        if (p.Cerrado) { lista.Add(p); k++; } else Log.Info("Se omite una poligonal abierta: la memoria describe predios cerrados.");
                    }
                    catch (Exception ex) { Log.Info("Se omite un objeto: " + ex.Message); }
                }
            }
            if (lista.Count == 0) { Log.Info("No hay poligonales cerradas."); return; }

            string ruta = RutaSalida("Memoria_Descriptiva", "docx");
            string ubic = string.Join(", ", new[] { c.Distrito, c.Provincia, c.Departamento }.Where(s => !string.IsNullOrWhiteSpace(s)));
            int dec = c.DecimalesDistancia;
            using (var docx = WordprocessingDocument.Create(ruta, WordprocessingDocumentType.Document))
            {
                var main = docx.AddMainDocumentPart();
                var body = new W.Body();
                main.Document = new W.Document(body);
                void P(string s, bool b = false, int pt = 11, W.JustificationValues? j = null, string col = null) => body.Append(Par(s, b, pt, j, col));

                P("MEMORIA DESCRIPTIVA", true, 16, W.JustificationValues.Center, "1F3864");
                P(c.Proyecto?.ToUpperInvariant(), true, 12, W.JustificationValues.Center);
                P("");
                P("1. GENERALIDADES", true, 12, null, "1F3864");
                P($"La presente memoria descriptiva corresponde al levantamiento topográfico del predio " +
                  $"{(string.IsNullOrWhiteSpace(c.Propietario) ? "" : "de propiedad de " + c.Propietario + ", ")}" +
                  $"realizado para el proyecto \"{c.Proyecto}\". Se describen sus linderos, medidas perimétricas, área y coordenadas de los vértices.");
                P("2. UBICACIÓN", true, 12, null, "1F3864");
                P(string.IsNullOrWhiteSpace(ubic) ? "Ubicación: (completar distrito, provincia y departamento en las opciones de BIM_ROMS Topografía)." :
                  $"El predio se ubica en el distrito de {c.Distrito}, provincia de {c.Provincia}, departamento de {c.Departamento}.");
                P("3. SISTEMA DE REFERENCIA", true, 12, null, "1F3864");
                P($"Las coordenadas están referidas al sistema {modPoligonal.Datum} (Datum WGS84, proyección UTM, zona {c.ZonaUTM} " +
                  $"{(c.HemisferioSur ? "Sur" : "Norte")}). Las distancias son horizontales en metros y los ángulos en grados sexagesimales.");

                int seccion = 4;
                foreach (var p in lista)
                {
                    string sufijo = lista.Count > 1 ? " - " + p.Nombre : "";
                    P($"{seccion++}. LINDEROS Y MEDIDAS PERIMÉTRICAS{sufijo}", true, 12, null, "1F3864");
                    foreach (var (lado, tramos) in Linderos(p))
                    {
                        double total = tramos.Sum(i => Topografia.Distancia(p.P[i], p.Sig(i)));
                        string detalle = string.Join("; ", tramos.Select(i =>
                            $"tramo {p.Vertices[i]}-{p.Vertices[(i + 1) % p.P.Count]} de {Fx(Topografia.Distancia(p.P[i], p.Sig(i)), dec)} m " +
                            $"(rumbo {Topografia.Rumbo(Topografia.Azimut(p.P[i], p.Sig(i)), c.DecimalesSegundos, c.LetraOeste)})"));
                        P($"Por el {lado}: colinda con {c.Colindante}, en {(tramos.Count == 1 ? "línea recta de 1 tramo" : $"línea quebrada de {tramos.Count} tramos")}: " +
                          $"{detalle}. Total {Fx(total, dec)} m.");
                    }
                    P($"{seccion++}. ÁREA Y PERÍMETRO{sufijo}", true, 12, null, "1F3864");
                    P($"Área: {F(p.Area, c.DecimalesArea)} m² ({F(p.Area / 10000, 4)} ha).   Perímetro: {F(p.Perimetro, dec)} m.", true);
                    P($"{seccion++}. CUADRO DE DATOS TÉCNICOS{sufijo}", true, 12, null, "1F3864");
                    var d = modPoligonal.Cuadro(p);
                    body.Append(Tabla(d));
                    foreach (var pie in d.Pies) P(pie, false, 9);
                }
                if (lista.Count > 1)
                {
                    double tot = lista.Sum(p => p.Area);
                    P($"{seccion++}. RESUMEN", true, 12, null, "1F3864");
                    body.Append(Tabla(modPoligonal.CuadroResumen(lista)));
                    P($"Área total: {F(tot, c.DecimalesArea)} m² ({F(tot / 10000, 4)} ha).", true);
                }
                P("");
                P($"{(string.IsNullOrWhiteSpace(c.Distrito) ? "" : c.Distrito + ", ")}{DateTime.Today.ToString("d 'de' MMMM 'de' yyyy", new CultureInfo("es-PE"))}", false, 11, W.JustificationValues.Right);
                P(""); P(""); P("");
                P("____________________________________", false, 11, W.JustificationValues.Center);
                P(c.Profesional, true, 11, W.JustificationValues.Center);
                if (!string.IsNullOrWhiteSpace(c.RegistroCIP)) P("Reg. CIP N° " + c.RegistroCIP, false, 11, W.JustificationValues.Center);
                P(Licencia.Empresa, false, 9, W.JustificationValues.Center, "7F7F7F");
                body.Append(new W.SectionProperties(
                    new W.PageSize { Width = 11906, Height = 16838 },
                    new W.PageMargin { Top = 1418, Bottom = 1418, Left = 1701, Right = 1418, Header = 709, Footer = 709 }));
                main.Document.Save();
            }
            Log.Info($"Memoria descriptiva ({lista.Count} predio(s)): {ruta}");
            if (c.AbrirArchivo) Abrir(ruta);
        }
    }
}

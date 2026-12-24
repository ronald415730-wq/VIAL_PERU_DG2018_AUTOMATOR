// =====================================================================================
//  MEMORIA DESCRIPTIVA COMPLETA (.docx) y MEMORIA DE CÁLCULO
//   Portada · índice automático · encabezado y pie con página X de Y
//   1 Generalidades (definición, objetivos, alcance, base legal) · 2 Antecedentes
//   3 Ubicación (política, geográfica, croquis con grilla UTM, norte geográfico y magnético,
//     barra de escala, accesos, terreno) · 4 Sistema de referencia y control geodésico
//   5 Metodología · 6 Equipos de precisión · 7 Materiales · 8 Personal
//   9 Descripción del predio (linderos, área, perímetro, cuadro técnico) · 10 Conclusiones · firma
//   Anexo 1 Certificados de calibración · Anexo 2 Panel fotográfico
//   Anexo 3 Memoria de cálculo detallada · Anexo 4 Relación de planos
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using VialPeru.Normativa;
using VialPeru.Normativa.Poligonal;
using VialPeru.Plugin.Core;
using static VialPeru.Plugin.Topo.AcadTopo;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace VialPeru.Plugin.Topo
{
    /// <summary>Constructor sencillo de documentos Word con estilos, índice, tablas e imágenes.</summary>
    internal sealed class DocWord : IDisposable
    {
        public const string Azul = "1F3864", AzulClaro = "D9E2F3";
        private readonly WordprocessingDocument _doc;
        private readonly MainDocumentPart _main;
        public readonly W.Body Body;
        private uint _idImagen = 1;
        private int _figura, _tabla;

        public DocWord(string ruta, string encabezado, string pie)
        {
            _doc = WordprocessingDocument.Create(ruta, WordprocessingDocumentType.Document);
            _main = _doc.AddMainDocumentPart();
            Body = new W.Body();
            _main.Document = new W.Document(Body);
            Estilos();
            var st = _main.AddNewPart<DocumentSettingsPart>();
            st.Settings = new W.Settings(new W.UpdateFieldsOnOpen { Val = true });   // Word actualiza el índice al abrir
            Encabezado(encabezado); PiePagina(pie);
        }

        private string _idEnc, _idPie;

        private void Estilos()
        {
            var sp = _main.AddNewPart<StyleDefinitionsPart>();
            W.Style Est(string id, string nombre, int pt, bool negrita, string color, int? nivel, int antes = 0, int despues = 120, string basado = "Normal")
            {
                var rp = new W.StyleRunProperties(new W.RunFonts { Ascii = "Arial", HighAnsi = "Arial", ComplexScript = "Arial" });
                if (negrita) rp.Append(new W.Bold());
                if (color != null) rp.Append(new W.Color { Val = color });
                rp.Append(new W.FontSize { Val = (pt * 2).ToString(CultureInfo.InvariantCulture) });
                var pp = new W.StyleParagraphProperties();
                if (nivel.HasValue) pp.Append(new W.KeepNext());
                pp.Append(new W.SpacingBetweenLines { Before = antes.ToString(CultureInfo.InvariantCulture), After = despues.ToString(CultureInfo.InvariantCulture), Line = "288", LineRule = W.LineSpacingRuleValues.Auto });
                if (nivel.HasValue) pp.Append(new W.OutlineLevel { Val = nivel.Value });
                var s = new W.Style { Type = W.StyleValues.Paragraph, StyleId = id, CustomStyle = false };
                s.Append(new W.StyleName { Val = nombre });
                if (id != "Normal") s.Append(new W.BasedOn { Val = basado });
                s.Append(new W.PrimaryStyle());
                s.Append(pp); s.Append(rp);
                return s;
            }
            sp.Styles = new W.Styles(
                Est("Normal", "Normal", 11, false, null, null),
                Est("Heading1", "heading 1", 13, true, Azul, 0, 240, 120),
                Est("Heading2", "heading 2", 11, true, Azul, 1, 160, 80),
                Est("Title", "Title", 22, true, Azul, null, 0, 200),
                Est("Caption", "caption", 9, true, "404040", null, 60, 160),
                Est("TOC1", "toc 1", 11, true, null, null, 60, 40),
                Est("TOC2", "toc 2", 10, false, null, null, 0, 20));
        }

        private void Encabezado(string texto)
        {
            var hp = _main.AddNewPart<HeaderPart>();
            hp.Header = new W.Header(Parrafo(texto, false, 8, W.JustificationValues.Right, "7F7F7F", borde: true));
            _idEnc = _main.GetIdOfPart(hp);
        }

        private void PiePagina(string texto)
        {
            var fp = _main.AddNewPart<FooterPart>();
            var p = new W.Paragraph(new W.ParagraphProperties(new W.Justification { Val = W.JustificationValues.Center }));
            W.Run R(string t) => new W.Run(RunProps(8, false, "7F7F7F"), new W.Text(t) { Space = SpaceProcessingModeValues.Preserve });
            p.Append(R(texto + "   ·   Página "));
            p.Append(Campo("PAGE", "1", 8)); p.Append(R(" de ")); p.Append(Campo("NUMPAGES", "1", 8));
            fp.Footer = new W.Footer(p);
            _idPie = _main.GetIdOfPart(fp);
        }

        private static IEnumerable<OpenXmlElement> CampoElementos(string instr, string mostrado, int pt)
        {
            yield return new W.Run(RunProps(pt, false, "7F7F7F"), new W.FieldChar { FieldCharType = W.FieldCharValues.Begin });
            yield return new W.Run(RunProps(pt, false, "7F7F7F"), new W.FieldCode(" " + instr + " ") { Space = SpaceProcessingModeValues.Preserve });
            yield return new W.Run(RunProps(pt, false, "7F7F7F"), new W.FieldChar { FieldCharType = W.FieldCharValues.Separate });
            yield return new W.Run(RunProps(pt, false, "7F7F7F"), new W.Text(mostrado));
            yield return new W.Run(RunProps(pt, false, "7F7F7F"), new W.FieldChar { FieldCharType = W.FieldCharValues.End });
        }
        private static W.SimpleField Campo(string instr, string mostrado, int pt) =>
            new W.SimpleField(new W.Run(RunProps(pt, false, "7F7F7F"), new W.Text(mostrado))) { Instruction = " " + instr + " " };

        public static W.RunProperties RunProps(int pt, bool negrita, string color, bool cursiva = false)
        {
            var rp = new W.RunProperties(new W.RunFonts { Ascii = "Arial", HighAnsi = "Arial", ComplexScript = "Arial" });
            if (negrita) rp.Append(new W.Bold());
            if (cursiva) rp.Append(new W.Italic());
            if (color != null) rp.Append(new W.Color { Val = color });
            rp.Append(new W.FontSize { Val = (pt * 2).ToString(CultureInfo.InvariantCulture) });
            return rp;
        }

        public static W.Paragraph Parrafo(string texto, bool negrita = false, int pt = 11, W.JustificationValues? alin = null, string color = null, string estilo = null, bool borde = false, int sangria = 0, bool compacto = false)
        {
            var pp = new W.ParagraphProperties();
            if (estilo != null) pp.Append(new W.ParagraphStyleId { Val = estilo });
            if (borde) pp.Append(new W.ParagraphBorders(new W.BottomBorder { Val = W.BorderValues.Single, Size = 4, Color = "A6A6A6" }));
            if (compacto) pp.Append(new W.SpacingBetweenLines { Before = "20", After = "20", Line = "240", LineRule = W.LineSpacingRuleValues.Auto });
            if (sangria > 0) pp.Append(new W.Indentation { Left = sangria.ToString(CultureInfo.InvariantCulture), Hanging = "284" });
            pp.Append(new W.Justification { Val = alin ?? W.JustificationValues.Both });
            var p = new W.Paragraph(pp);
            var lineas = (texto ?? "").Replace("\r", "").Split('\n');
            for (int i = 0; i < lineas.Length; i++)
            {
                var r = new W.Run(estilo == null ? RunProps(pt, negrita, color) : new W.RunProperties());
                if (i > 0) r.Append(new W.Break());
                r.Append(new W.Text(lineas[i]) { Space = SpaceProcessingModeValues.Preserve });
                p.Append(r);
            }
            return p;
        }

        public void P(string t, bool b = false, int pt = 11, W.JustificationValues? j = null, string col = null) => Body.Append(Parrafo(t, b, pt, j, col));
        public void T1(string t) => Body.Append(Parrafo(t, estilo: "Heading1", alin: W.JustificationValues.Left));
        public void T2(string t) => Body.Append(Parrafo(t, estilo: "Heading2", alin: W.JustificationValues.Left));
        public void Vineta(string t) => Body.Append(Parrafo("•\t" + t, sangria: 567));
        public void Vinetas(IEnumerable<string> items) { foreach (var i in items) Vineta(i); }
        public void Salto() => Body.Append(new W.Paragraph(new W.Run(new W.Break { Type = W.BreakValues.Page })));
        public void Leyenda(string t) => Body.Append(Parrafo(t, estilo: "Caption", alin: W.JustificationValues.Center));
        public string NumTabla(string t) => $"Cuadro N° {++_tabla}: {t}";
        public string NumFigura(string t) => $"Figura N° {++_figura}: {t}";

        /// <summary>Par etiqueta/valor (negrita la etiqueta).</summary>
        public void Dato(string etiqueta, string valor)
        {
            var p = new W.Paragraph(new W.ParagraphProperties(new W.Indentation { Left = "284" }, new W.Justification { Val = W.JustificationValues.Left }));
            p.Append(new W.Run(RunProps(11, true, null), new W.Text(etiqueta + ": ") { Space = SpaceProcessingModeValues.Preserve }));
            p.Append(new W.Run(RunProps(11, false, null), new W.Text(valor ?? "") { Space = SpaceProcessingModeValues.Preserve }));
            Body.Append(p);
        }

        public void Indice()
        {
            var p = new W.Paragraph();
            p.Append(CampoElementos("TOC \\o \"1-2\" \\h \\z \\u", "Índice: abra el documento en Word y acepte actualizar los campos (o clic derecho → Actualizar campo).", 10));
            Body.Append(p);
        }

        public void Tabla(string[] cab, IEnumerable<string[]> filas, int pt = 8, int[] anchosPct = null, string titulo = null)
        {
            if (titulo != null) Leyenda(NumTabla(titulo));
            var t = new W.Table();
            var b = new W.TableBorders(
                new W.TopBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" }, new W.LeftBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" },
                new W.BottomBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" }, new W.RightBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" },
                new W.InsideHorizontalBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" }, new W.InsideVerticalBorder { Val = W.BorderValues.Single, Size = 4, Color = "808080" });
            t.Append(new W.TableProperties(new W.TableWidth { Type = W.TableWidthUnitValues.Pct, Width = "5000" }, b, new W.TableLayout { Type = W.TableLayoutValues.Autofit }));
            const int anchoTexto = 8787;   // twips útiles en A4 con los márgenes del documento
            var grilla = new W.TableGrid();
            for (int i = 0; i < cab.Length; i++)
            {
                double pct = anchosPct != null && i < anchosPct.Length ? anchosPct[i] : 100.0 / cab.Length;
                grilla.Append(new W.GridColumn { Width = ((int)(anchoTexto * pct / 100)).ToString(CultureInfo.InvariantCulture) });
            }
            t.Append(grilla);
            W.TableCell Celda(string s, bool c, int col, bool par)
            {
                var tcp = new W.TableCellProperties();
                if (anchosPct != null && col < anchosPct.Length) tcp.Append(new W.TableCellWidth { Type = W.TableWidthUnitValues.Pct, Width = (anchosPct[col] * 50).ToString(CultureInfo.InvariantCulture) });
                if (c) tcp.Append(new W.Shading { Val = W.ShadingPatternValues.Clear, Fill = Azul, Color = "auto" });
                else if (par) tcp.Append(new W.Shading { Val = W.ShadingPatternValues.Clear, Fill = "F2F2F2", Color = "auto" });
                tcp.Append(new W.TableCellVerticalAlignment { Val = W.TableVerticalAlignmentValues.Center });
                var tc = new W.TableCell(tcp);
                tc.Append(Parrafo(s, c, pt, W.JustificationValues.Center, c ? "FFFFFF" : null, compacto: true));
                return tc;
            }
            var cabFila = new W.TableRow(new W.TableRowProperties(new W.TableHeader()));
            for (int i = 0; i < cab.Length; i++) cabFila.Append(Celda(cab[i], true, i, false));
            t.Append(cabFila);
            int k = 0;
            foreach (var f in filas)
            {
                var tr = new W.TableRow(new W.TableRowProperties(new W.CantSplit()));
                for (int i = 0; i < f.Length; i++) tr.Append(Celda(f[i], false, i, k % 2 == 1));
                t.Append(tr); k++;
            }
            Body.Append(t);
            Body.Append(Parrafo("", pt: 4));
        }

        /// <summary>Inserta una imagen ajustada al ancho (cm) sin pasar el alto máximo (cm).</summary>
        public bool Imagen(string ruta, double anchoCm, double altoMaxCm, string leyenda = null)
        {
            try
            {
                var (wpx, hpx) = TamanoImagen(ruta);
                double w = anchoCm, h = anchoCm * hpx / Math.Max(1, wpx);
                if (h > altoMaxCm) { w *= altoMaxCm / h; h = altoMaxCm; }
                string ext = Path.GetExtension(ruta).ToLowerInvariant();
                var tipo = ext == ".png" ? ImagePartType.Png : ext == ".bmp" ? ImagePartType.Bmp : ext == ".gif" ? ImagePartType.Gif : ImagePartType.Jpeg;
                var ip = _main.AddImagePart(tipo);
                using (var f = File.OpenRead(ruta)) ip.FeedData(f);
                Body.Append(new W.Paragraph(new W.ParagraphProperties(new W.KeepNext(), new W.Justification { Val = W.JustificationValues.Center }),
                    new W.Run(Dibujo(_main.GetIdOfPart(ip), (long)(w * 360000), (long)(h * 360000), Path.GetFileName(ruta)))));
                if (leyenda != null) Leyenda(NumFigura(leyenda));
                return true;
            }
            catch (Exception ex) { P($"[No se pudo insertar la imagen {Path.GetFileName(ruta)}: {ex.Message}]", false, 9, W.JustificationValues.Center, "C00000"); return false; }
        }

        /// <summary>Ancho y alto en píxeles leídos de la cabecera PNG, JPEG, GIF o BMP (sin bloquear el archivo).</summary>
        public static (int W, int H) TamanoImagen(string ruta)
        {
            using var f = File.OpenRead(ruta);
            var br = new BinaryReader(f);
            byte[] h = br.ReadBytes(26);
            int BE(int i) => (h[i] << 24) | (h[i + 1] << 16) | (h[i + 2] << 8) | h[i + 3];
            if (h.Length >= 24 && h[0] == 0x89 && h[1] == 'P' && h[2] == 'N' && h[3] == 'G') return (BE(16), BE(20));
            if (h.Length >= 10 && h[0] == 'G' && h[1] == 'I' && h[2] == 'F') return (h[6] | h[7] << 8, h[8] | h[9] << 8);
            if (h.Length >= 26 && h[0] == 'B' && h[1] == 'M') return (BitConverter.ToInt32(h, 18), Math.Abs(BitConverter.ToInt32(h, 22)));
            if (h.Length >= 2 && h[0] == 0xFF && h[1] == 0xD8)
            {
                f.Position = 2;
                while (f.Position < f.Length)
                {
                    int b = f.ReadByte(); if (b != 0xFF) continue;
                    int marca = f.ReadByte(); while (marca == 0xFF) marca = f.ReadByte();
                    if (marca == 0xD8 || marca == 0x01 || (marca >= 0xD0 && marca <= 0xD7)) continue;
                    int len = (f.ReadByte() << 8) | f.ReadByte();
                    if ((marca >= 0xC0 && marca <= 0xC3) || (marca >= 0xC5 && marca <= 0xC7) || (marca >= 0xC9 && marca <= 0xCB) || (marca >= 0xCD && marca <= 0xCF))
                    {
                        f.ReadByte();
                        int alto = (f.ReadByte() << 8) | f.ReadByte(), ancho = (f.ReadByte() << 8) | f.ReadByte();
                        return (ancho, alto);
                    }
                    f.Position += len - 2;
                }
            }
            throw new InvalidDataException("Formato de imagen no reconocido (use JPG, PNG, GIF o BMP).");
        }

        private W.Drawing Dibujo(string relId, long cx, long cy, string nombre)
        {
            uint id = _idImagen++;
            return new W.Drawing(new DW.Inline(
                new DW.Extent { Cx = cx, Cy = cy },
                new DW.EffectExtent { LeftEdge = 0, TopEdge = 0, RightEdge = 0, BottomEdge = 0 },
                new DW.DocProperties { Id = id, Name = "Imagen " + id, Description = nombre },
                new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                new A.Graphic(new A.GraphicData(
                    new PIC.Picture(
                        new PIC.NonVisualPictureProperties(new PIC.NonVisualDrawingProperties { Id = id, Name = nombre }, new PIC.NonVisualPictureDrawingProperties()),
                        new PIC.BlipFill(new A.Blip { Embed = relId }, new A.Stretch(new A.FillRectangle())),
                        new PIC.ShapeProperties(new A.Transform2D(new A.Offset { X = 0, Y = 0 }, new A.Extents { Cx = cx, Cy = cy }), new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle }))
                ) { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
            { DistanceFromTop = 0, DistanceFromBottom = 0, DistanceFromLeft = 0, DistanceFromRight = 0 });
        }

        public void Dispose()
        {
            Body.Append(new W.SectionProperties(
                new W.HeaderReference { Type = W.HeaderFooterValues.Default, Id = _idEnc },
                new W.FooterReference { Type = W.HeaderFooterValues.Default, Id = _idPie },
                new W.PageSize { Width = 11906, Height = 16838 },
                new W.PageMargin { Top = 1418, Bottom = 1418, Left = 1701, Right = 1418, Header = 709, Footer = 709 },
                new W.TitlePage()));   // la portada no lleva encabezado ni pie
            _main.Document.Save();
            _doc.Dispose();
        }
    }

    public static class modMemoria
    {
        private static ConfigTopo C => ConfigTopo.Actual;
        private static readonly CultureInfo Pe = new CultureInfo("es-PE");
        private static readonly string[] ExtImagen = { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };

        private static string Reemplazar(string t, IDictionary<string, string> v)
        {
            foreach (var kv in v) t = (t ?? "").Replace("{" + kv.Key + "}", kv.Value);
            return t;
        }

        private static IEnumerable<string> Lineas(string t) => (t ?? "").Replace("\r", "").Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0);

        // =====================================================================
        //  Croquis de ubicación: predio, vértices, grilla UTM, norte y barra de escala
        // =====================================================================
        public static string CroquisPredio(IList<Poligono> lista, string ruta, double declinacion, int zona, bool sur)
        {
            const int W0 = 2000, H0 = 1500, M = 170;   // px (a 300 ppp ≈ 17 × 12.7 cm)
            var pts = lista.SelectMany(p => p.P).ToList();
            double xmin = pts.Min(q => q.X), xmax = pts.Max(q => q.X), ymin = pts.Min(q => q.Y), ymax = pts.Max(q => q.Y);
            double ext = Math.Max(xmax - xmin, ymax - ymin), marg = ext * 0.12 + 1;
            xmin -= marg; xmax += marg; ymin -= marg; ymax += marg;
            const int Franja = 400;   // franja derecha reservada para el norte y su leyenda
            double anchoUtil = W0 - 2 * M - Franja;
            // amplía la ventana para que la grilla llene el área útil (sin deformar)
            double sx = anchoUtil / (xmax - xmin), sy = (H0 - 2 * M) / (ymax - ymin);
            if (sx > sy) { double extra = anchoUtil / sy - (xmax - xmin); xmin -= extra / 2; xmax += extra / 2; }
            else { double extra = (H0 - 2 * M) / sx - (ymax - ymin); ymin -= extra / 2; ymax += extra / 2; }
            double esc = Math.Min(anchoUtil / (xmax - xmin), (H0 - 2 * M) / (ymax - ymin));
            double ox = M, oy = H0 - M;
            PointF T(double x, double y) => new PointF((float)(ox + (x - xmin) * esc), (float)(oy - (y - ymin) * esc));

            using var bmp = new Bitmap(W0, H0);
            bmp.SetResolution(300, 300);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.White);
            using var fChica = new Font("Arial", 30f, GraphicsUnit.Pixel); using var fMed = new Font("Arial", 38f, FontStyle.Bold, GraphicsUnit.Pixel); using var fGr = new Font("Arial", 54f, FontStyle.Bold, GraphicsUnit.Pixel);
            var marco = new RectangleF(M - 60, M - 60, W0 - 2 * M + 120, H0 - 2 * M + 120);

            // --- grilla UTM con intervalo "redondo"
            double[] pasos = { 1, 2, 5, 10, 20, 25, 50, 100, 200, 250, 500, 1000, 2000, 2500, 5000, 10000 };
            double paso = pasos.FirstOrDefault(s => (xmax - xmin) / s <= 6) ; if (paso <= 0) paso = 10000;
            using (var pg = new Pen(Color.FromArgb(160, 170, 190), 1.4f) { DashStyle = DashStyle.Dash })
            using (var br = new SolidBrush(Color.FromArgb(60, 70, 90)))
            {
                var sv = new StringFormat { Alignment = StringAlignment.Center };
                for (double x = Math.Ceiling(xmin / paso) * paso; x <= xmax; x += paso)
                {
                    if (T(x, ymin).X > marco.Right - Franja + 20) continue;
                    var a = T(x, ymin); var b = T(x, ymax);
                    g.DrawLine(pg, a, b);
                    g.DrawString("E " + x.ToString("N0", Pe), fChica, br, a.X, marco.Bottom + 6, sv);
                    g.DrawString("E " + x.ToString("N0", Pe), fChica, br, a.X, marco.Top - 40, sv);
                }
                for (double y = Math.Ceiling(ymin / paso) * paso; y <= ymax; y += paso)
                {
                    var a = T(xmin, y); var b = new PointF(marco.Right - Franja + 30, a.Y);
                    g.DrawLine(pg, a, b);
                    var st = g.Save();
                    g.TranslateTransform(marco.Left - 12, a.Y); g.RotateTransform(-90);
                    g.DrawString("N " + y.ToString("N0", Pe), fChica, br, 0, -36, sv);
                    g.Restore(st);
                    st = g.Save();
                    g.TranslateTransform(marco.Right + 12, a.Y); g.RotateTransform(90);
                    g.DrawString("N " + y.ToString("N0", Pe), fChica, br, 0, -36, sv);
                    g.Restore(st);
                }
            }
            using (var pm = new Pen(Color.FromArgb(31, 56, 100), 3f)) g.DrawRectangle(pm, marco.X, marco.Y, marco.Width, marco.Height);

            // --- predios
            Color[] rel = { Color.FromArgb(70, 120, 200, 120), Color.FromArgb(70, 250, 190, 90), Color.FromArgb(70, 120, 160, 250) };
            int k = 0;
            foreach (var p in lista)
            {
                var poly = p.P.Select(q => T(q.X, q.Y)).ToArray();
                using (var b = new SolidBrush(rel[k++ % rel.Length])) g.FillPolygon(b, poly);
                using (var pp = new Pen(Color.FromArgb(200, 30, 30), 4f)) g.DrawPolygon(pp, poly);
                for (int i = 0; i < poly.Length; i++)
                {
                    g.FillEllipse(Brushes.White, poly[i].X - 9, poly[i].Y - 9, 18, 18);
                    g.DrawEllipse(new Pen(Color.Black, 2.5f), poly[i].X - 9, poly[i].Y - 9, 18, 18);
                    // etiqueta hacia afuera del centroide
                    var cc = T(p.Centro.X, p.Centro.Y);
                    float dx = poly[i].X - cc.X, dy = poly[i].Y - cc.Y, L = (float)Math.Sqrt(dx * dx + dy * dy) + 1e-3f;
                    g.DrawString(p.Vertices[i], fMed, Brushes.Black, poly[i].X + dx / L * 40 - 20, poly[i].Y + dy / L * 40 - 18);
                }
                var c2 = T(p.Centro.X, p.Centro.Y);
                string txt = $"{p.Nombre}\nA = {p.Area.ToString("N2", Pe)} m²\nP = {p.Perimetro.ToString("N2", Pe)} m";
                var sz = g.MeasureString(txt, fMed);
                g.DrawString(txt, fMed, Brushes.DarkBlue, c2.X - sz.Width / 2, c2.Y - sz.Height / 2);
            }

            // --- norte geográfico y magnético
            float nx = marco.Right - Franja / 2f + 10, ny = marco.Top + 260;
            g.FillRectangle(Brushes.White, marco.Right - Franja + 30, marco.Top + 2, Franja - 32, marco.Height - 4);
            using (var pl = new Pen(Color.FromArgb(31, 56, 100), 2f)) g.DrawLine(pl, marco.Right - Franja + 30, marco.Top, marco.Right - Franja + 30, marco.Bottom);
            void Flecha(float angGrad, float largo, Color col, string letra, bool rellena, float desplazaX = 0)
            {
                double a = angGrad * Math.PI / 180;
                var punta = new PointF(nx + (float)(Math.Sin(a) * largo), ny - (float)(Math.Cos(a) * largo));
                var izq = new PointF(nx + (float)(Math.Sin(a - 2.7) * largo * 0.35f), ny - (float)(Math.Cos(a - 2.7) * largo * 0.35f));
                var der = new PointF(nx + (float)(Math.Sin(a + 2.7) * largo * 0.35f), ny - (float)(Math.Cos(a + 2.7) * largo * 0.35f));
                using var b = new SolidBrush(col); using var pen = new Pen(col, 3f);
                if (rellena) g.FillPolygon(b, new[] { punta, izq, new PointF(nx, ny), der });
                else { g.DrawLine(pen, nx, ny, punta.X, punta.Y); g.DrawLine(pen, punta, new PointF(punta.X - (float)Math.Sin(a - 0.4) * 30, punta.Y + (float)Math.Cos(a - 0.4) * 30)); }
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(letra, rellena ? fGr : fMed, b, punta.X + (float)Math.Sin(a) * 38 + desplazaX, punta.Y - (float)Math.Cos(a) * 38 - (rellena ? 40 : 10), sf);
            }
            g.FillEllipse(Brushes.White, nx - 135, ny - 135, 270, 270);
            g.DrawEllipse(new Pen(Color.FromArgb(31, 56, 100), 2f), nx - 135, ny - 135, 270, 270);
            Flecha(0, 120, Color.FromArgb(31, 56, 100), "N", true);
            Flecha((float)declinacion, 110, Color.FromArgb(200, 30, 30), "NM", false, declinacion < 0 ? -62 : 62);
            var sfc = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString($"N  : norte geográfico\nNM : norte magnético\nDeclinación magnética\n{Topografia.GMS(Math.Abs(declinacion))} {(declinacion < 0 ? "W" : "E")}", fChica, Brushes.Black, nx, ny + 150, sfc);

            // --- barra de escala gráfica
            double metrosPx = 1 / esc;
            double[] largos = { 1, 2, 5, 10, 20, 25, 50, 100, 200, 250, 500, 1000, 2000, 5000 };
            double largo = largos.LastOrDefault(l => l * esc <= Franja - 110); if (largo <= 0) largo = 1;
            float bw = (float)(largo * esc), bx = marco.Right - Franja / 2f + 10 - bw / 2, by = marco.Bottom - 230;
            for (int i = 0; i < 4; i++)
            {
                var r = new RectangleF(bx + i * bw / 4, by, bw / 4, 22);
                g.FillRectangle(i % 2 == 0 ? Brushes.Black : Brushes.White, r);
                g.DrawRectangle(Pens.Black, r.X, r.Y, r.Width, r.Height);
                g.DrawString((largo * i / 4).ToString("0.##", Pe), fChica, Brushes.Black, r.X, by - 36, sfc);
            }
            g.DrawString(largo.ToString("0.##", Pe) + " m", fChica, Brushes.Black, bx + bw, by - 36, sfc);
            int escNum = (int)(Math.Round(metrosPx / 0.0000847 / 50) * 50);   // 1 px a 300 ppp = 0.0847 mm
            g.DrawString($"ESCALA GRÁFICA\naprox. 1:{escNum.ToString("N0", Pe)}\nGrilla UTM cada {paso.ToString("N0", Pe)} m\nWGS84 · zona {zona}{(sur ? " S" : " N")}", fChica, Brushes.Black, bx + bw / 2, by + 34, sfc);

            bmp.Save(ruta, ImageFormat.Png);
            return ruta;
        }

        // =====================================================================
        //  Documento completo
        // =====================================================================
        public static string Generar(IList<Poligono> lista, string ruta, bool soloCalculo = false)
        {
            var c = C;
            int dec = c.DecimalesDistancia, decA = c.DecimalesArea;
            string ubic = string.Join(", ", new[] { c.Distrito, c.Provincia, c.Departamento }.Where(s => !string.IsNullOrWhiteSpace(s)));
            double areaTot = lista.Sum(p => p.Area), perTot = lista.Sum(p => p.Perimetro);
            var calc = lista.Select(p => MemoriaCalculo.Calcular(p.P, p.Vertices, c.ZonaUTM, c.HemisferioSur, c.Altitud)).ToList();
            string fecha = DateTime.Today.ToString("d 'de' MMMM 'de' yyyy", Pe);
            var v = new Dictionary<string, string>
            {
                ["PROYECTO"] = c.Proyecto ?? "", ["PROPIETARIO"] = string.IsNullOrWhiteSpace(c.Propietario) ? "(propietario)" : c.Propietario,
                ["UBICACION"] = string.IsNullOrWhiteSpace(ubic) ? "(ubicación)" : ubic, ["TIPO"] = (c.TipoTrabajo ?? "").ToLower(Pe),
                ["FINALIDAD"] = c.Finalidad ?? "", ["AREA"] = $"{areaTot.ToString("N" + decA, Pe)} m² ({(areaTot / 10000).ToString("N4", Pe)} ha)",
                ["PERIMETRO"] = $"{perTot.ToString("N" + dec, Pe)} m", ["FECHA"] = fecha, ["PROFESIONAL"] = c.Profesional ?? "",
            };
            string titulo = soloCalculo ? "MEMORIA DE CÁLCULO" : "MEMORIA DESCRIPTIVA";
            string carpetaTmp = Path.Combine(Path.GetTempPath(), "BIM_ROMS_memoria_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(carpetaTmp);
            try
            {
                using (var d = new DocWord(ruta, $"{titulo} · {c.Proyecto}", Licencia.Empresa))
                {
                    Portada(d, c, titulo, ubic, fecha);
                    d.Salto();
                    d.Body.Append(DocWord.Parrafo("ÍNDICE", true, 14, W.JustificationValues.Center, DocWord.Azul));
                    d.Indice();
                    d.Salto();
                    if (!soloCalculo)
                    {
                        Cuerpo(d, c, lista, calc, v, ubic, carpetaTmp);
                        Firma(d, c, fecha);
                        Anexos(d, c, lista, calc);
                    }
                    else
                    {
                        d.T1("1. OBJETO");
                        d.P($"La presente memoria de cálculo sustenta las coordenadas, ángulos, distancias, área y perímetro del {v["TIPO"]} del proyecto «{c.Proyecto}», ubicado en {v["UBICACION"]}.");
                        for (int i = 0; i < lista.Count; i++) Calculo(d, c, lista[i], calc[i], lista.Count > 1 ? " – " + lista[i].Nombre : "", 2 + i);
                        Firma(d, c, fecha);
                    }
                }
            }
            finally { try { Directory.Delete(carpetaTmp, true); } catch { } }
            return ruta;
        }

        private static void Portada(DocWord d, ConfigTopo c, string titulo, string ubic, string fecha)
        {
            for (int i = 0; i < 4; i++) d.P("");
            d.Body.Append(DocWord.Parrafo("EXPEDIENTE TÉCNICO", true, 14, W.JustificationValues.Center, "7F7F7F"));
            d.Body.Append(DocWord.Parrafo(titulo, false, 26, W.JustificationValues.Center, DocWord.Azul, estilo: "Title"));
            d.Body.Append(DocWord.Parrafo(c.TipoTrabajo, true, 15, W.JustificationValues.Center, DocWord.Azul, borde: true));
            d.P(""); d.P("");
            d.Body.Append(DocWord.Parrafo("PROYECTO", true, 10, W.JustificationValues.Center, "7F7F7F"));
            d.Body.Append(DocWord.Parrafo((c.Proyecto ?? "").ToUpperInvariant(), true, 14, W.JustificationValues.Center));
            if (!string.IsNullOrWhiteSpace(c.Propietario))
            {
                d.Body.Append(DocWord.Parrafo("PROPIETARIO / SOLICITANTE", true, 10, W.JustificationValues.Center, "7F7F7F"));
                d.Body.Append(DocWord.Parrafo(c.Propietario.ToUpperInvariant(), true, 13, W.JustificationValues.Center));
            }
            d.Body.Append(DocWord.Parrafo("UBICACIÓN", true, 10, W.JustificationValues.Center, "7F7F7F"));
            d.Body.Append(DocWord.Parrafo(string.IsNullOrWhiteSpace(ubic) ? "(distrito, provincia, departamento)" : ("Distrito de " + c.Distrito + " · Provincia de " + c.Provincia + " · Departamento de " + c.Departamento).ToUpperInvariant(), true, 12, W.JustificationValues.Center));
            for (int i = 0; i < 5; i++) d.P("");
            d.Body.Append(DocWord.Parrafo("PROFESIONAL RESPONSABLE", true, 10, W.JustificationValues.Center, "7F7F7F"));
            d.Body.Append(DocWord.Parrafo(c.Profesional + (string.IsNullOrWhiteSpace(c.RegistroCIP) ? "" : "  ·  CIP N° " + c.RegistroCIP), true, 12, W.JustificationValues.Center));
            d.Body.Append(DocWord.Parrafo(Licencia.Empresa, false, 11, W.JustificationValues.Center, "7F7F7F"));
            d.P("");
            d.Body.Append(DocWord.Parrafo(fecha.ToUpper(Pe), true, 11, W.JustificationValues.Center));
        }

        private static void Cuerpo(DocWord d, ConfigTopo c, IList<Poligono> lista, List<MemoriaCalculo> calc, Dictionary<string, string> v, string ubic, string tmp)
        {
            int dec = c.DecimalesDistancia, decA = c.DecimalesArea;
            var m0 = calc[0];

            // 1. GENERALIDADES ------------------------------------------------
            d.T1("1. GENERALIDADES");
            d.T2("1.1. Definición");
            d.P($"El {v["TIPO"]} es el conjunto de operaciones de campo y gabinete que permite determinar la posición relativa y absoluta de los puntos que definen un predio sobre la superficie terrestre, representándolos en un plano con sus linderos, medidas perimétricas, ángulos, área y coordenadas.");
            d.P("La memoria descriptiva es el documento técnico que acompaña a los planos y describe de forma literal y ordenada las características del predio: ubicación, linderos y colindancias, medidas perimétricas, área, sistema de referencia, metodología empleada y equipos utilizados, sirviendo de sustento técnico para trámites administrativos, notariales y registrales.");
            d.T2("1.2. Objetivo general");
            d.P($"Determinar con precisión la ubicación, linderos, medidas perimétricas, área y coordenadas UTM del predio del proyecto «{c.Proyecto}», con la finalidad de {c.Finalidad}.");
            d.T2("1.3. Objetivos específicos");
            d.Vinetas(new[]
            {
                "Materializar y georreferenciar los vértices del predio en el sistema UTM WGS84 enlazado a la red geodésica nacional.",
                "Determinar las medidas perimétricas, ángulos internos, área y perímetro del predio.",
                "Identificar los linderos y colindancias por cada frente (Norte, Este, Sur y Oeste).",
                "Elaborar los planos de ubicación, perimétrico y topográfico, y el cuadro de datos técnicos.",
                "Sustentar los resultados con la memoria de cálculo, los certificados de calibración y el panel fotográfico.",
            });
            d.T2("1.4. Alcance");
            d.P($"El trabajo comprende el reconocimiento del terreno, el enlace geodésico, el levantamiento de los vértices y detalles del predio, el procesamiento de la información, la elaboración de planos y la presente memoria. Comprende {lista.Count} predio(s) con un área total de {v["AREA"]} y un perímetro total de {v["PERIMETRO"]}.");
            d.T2("1.5. Base legal y normativa");
            d.Vinetas(Lineas(c.BaseLegal));

            // 2. ANTECEDENTES -------------------------------------------------
            d.T1("2. ANTECEDENTES");
            foreach (var par in Lineas(c.Antecedentes)) d.P(Reemplazar(par, v));

            // 3. UBICACIÓN -----------------------------------------------------
            d.T1("3. UBICACIÓN");
            d.T2("3.1. Ubicación política");
            d.Tabla(new[] { "Departamento", "Provincia", "Distrito", "Sector / dirección" },
                new[] { new[] { Nz(c.Departamento), Nz(c.Provincia), Nz(c.Distrito), "—" } }, 9, null, "Ubicación política del predio");
            d.T2("3.2. Ubicación geográfica");
            d.P("Las coordenadas del centroide del predio son:");
            d.Tabla(new[] { "Sistema", "Este (m)", "Norte (m)", "Latitud", "Longitud", "Altitud" },
                new[] { new[] { $"UTM WGS84 {c.ZonaUTM}{(c.HemisferioSur ? "S" : "N")}", m0.CentroE.ToString("N3", Pe), m0.CentroN.ToString("N3", Pe), GeoGms(m0.CentroLat, true), GeoGms(m0.CentroLon, false), c.Altitud.ToString("N0", Pe) + " m s.n.m." } },
                9, null, "Coordenadas del centroide");
            d.T2("3.3. Croquis de ubicación del predio");
            try
            {
                string img = CroquisPredio(lista, Path.Combine(tmp, "croquis.png"), c.Declinacion, c.ZonaUTM, c.HemisferioSur);
                d.Imagen(img, 15.5, 12, "Croquis del predio con grilla UTM, norte geográfico y magnético, y escala gráfica");
            }
            catch (Exception ex) { d.P("[No se pudo generar el croquis: " + ex.Message + "]", false, 9, null, "C00000"); }
            d.T2("3.4. Accesos");
            foreach (var par in Lineas(c.Accesos)) d.P(Reemplazar(par, v));
            d.T2("3.5. Descripción del terreno");
            foreach (var par in Lineas(c.DescripcionTerreno)) d.P(Reemplazar(par, v));

            // 4. SISTEMA DE REFERENCIA ---------------------------------------
            d.T1("4. SISTEMA DE REFERENCIA Y CONTROL GEODÉSICO");
            d.Tabla(new[] { "Parámetro", "Valor" }, new[]
            {
                new[] { "Datum horizontal", "WGS84 (World Geodetic System 1984)" },
                new[] { "Elipsoide", "WGS84 · a = 6 378 137.000 m · 1/f = 298.257223563" },
                new[] { "Proyección", "Universal Transversa de Mercator (UTM)" },
                new[] { "Zona / hemisferio", $"{c.ZonaUTM} {(c.HemisferioSur ? "Sur" : "Norte")}" },
                new[] { "Meridiano central", $"{((c.ZonaUTM - 1) * 6 - 180 + 3)}°" },
                new[] { "Factor de escala en el meridiano central (k0)", "0.9996" },
                new[] { "Falso Este / Falso Norte", $"500 000 m / {(c.HemisferioSur ? "10 000 000 m" : "0 m")}" },
                new[] { "Datum vertical", "Nivel medio del mar (altitudes referidas al geoide)" },
                new[] { "Unidades", "Distancias en metros, áreas en m² y ha, ángulos sexagesimales" },
            }, 9, new[] { 45, 55 }, "Parámetros del sistema de referencia");
            foreach (var par in Lineas(c.PuntosControl)) d.P(Reemplazar(par, v));
            d.P($"Las distancias y áreas del cuadro técnico son de cuadrícula UTM. En la memoria de cálculo (Anexo 3) se presentan además las distancias y el área topográficas (en el terreno), obtenidas con el factor combinado de escala y elevación (K = {m0.FactorCombinado.ToString("0.00000000", CultureInfo.InvariantCulture)}).");

            // 5. METODOLOGÍA ---------------------------------------------------
            d.T1("5. METODOLOGÍA DE TRABAJO");
            d.T2("5.1. Trabajos preliminares");
            d.Vinetas(new[] { "Recopilación y revisión de la documentación técnica y legal del predio.", "Reconocimiento del terreno, identificación de linderos y colindantes con presencia del propietario.", "Planificación de las estaciones, puntos de control y monumentación de hitos." });
            d.T2("5.2. Trabajo de campo");
            d.Vinetas(new[]
            {
                "Monumentación de los puntos de control y de los vértices del predio con hitos de concreto, estacas o marcas de pintura.",
                "Enlace geodésico mediante receptores GNSS en modo estático diferencial y/o RTK.",
                "Levantamiento de vértices, cercos, construcciones y detalles con estación total por radiación desde las estaciones de control.",
                (string.IsNullOrWhiteSpace(c.FechaCampo) ? "Registro" : $"Registro (trabajo de campo realizado el {c.FechaCampo})") + " de datos en la libreta electrónica, croquis de campo y toma de fotografías.",
            });
            d.T2("5.3. Trabajo de gabinete");
            d.Vinetas(new[]
            {
                "Descarga y post-proceso de la información GNSS; ajuste y verificación de las estaciones de control.",
                "Cálculo de coordenadas, ángulos internos, distancias, área y perímetro (ver memoria de cálculo).",
                "Generación del modelo digital del terreno y curvas de nivel en Civil 3D.",
                "Elaboración de planos, cuadro de datos técnicos, memoria descriptiva y anexos.",
            });

            // 6. EQUIPOS -------------------------------------------------------
            d.T1("6. EQUIPOS DE PRECISIÓN");
            d.P("Para la ejecución del trabajo se emplearon los siguientes equipos, todos con certificado de calibración vigente a la fecha del levantamiento (ver Anexo 1):");
            d.Tabla(new[] { "N°", "Equipo", "Marca", "Modelo", "N° serie", "Precisión", "Cant." },
                c.Equipos.Select((e, i) => new[] { (i + 1).ToString(), e.Equipo, e.Marca, e.Modelo, Nz(e.Serie), e.Precision, e.Cantidad.ToString() }), 8,
                new[] { 5, 20, 12, 13, 13, 30, 7 }, "Equipos de precisión utilizados");
            d.T2("6.1. Software");
            d.Vinetas(Lineas(c.Software));

            // 7. MATERIALES / 8. PERSONAL ---------------------------------------
            d.T1("7. MATERIALES Y RECURSOS");
            d.Vinetas(Lineas(c.Materiales));
            d.T1("8. PERSONAL");
            d.Vinetas(Lineas(c.Personal));

            // 9. DESCRIPCIÓN DEL PREDIO ---------------------------------------
            d.T1("9. DESCRIPCIÓN TÉCNICA DEL PREDIO");
            int sub = 1;
            for (int k = 0; k < lista.Count; k++)
            {
                var p = lista[k]; var m = calc[k];
                string suf = lista.Count > 1 ? " – " + p.Nombre : "";
                d.T2($"9.{sub++}. Linderos y medidas perimétricas{suf}");
                foreach (var (lado, tramos) in modGnss.Linderos(p))
                {
                    double total = tramos.Sum(i => Topografia.Distancia(p.P[i], p.Sig(i)));
                    string det = string.Join("; ", tramos.Select(i =>
                        $"tramo {p.Vertices[i]}-{p.Vertices[(i + 1) % p.P.Count]} de {Fx(Topografia.Distancia(p.P[i], p.Sig(i)), dec)} m (rumbo {Topografia.Rumbo(Topografia.Azimut(p.P[i], p.Sig(i)), c.DecimalesSegundos, c.LetraOeste)})"));
                    d.Body.Append(DocWord.Parrafo($"Por el {lado}: colinda con {c.Colindante}, en {(tramos.Count == 1 ? "línea recta de un tramo" : $"línea quebrada de {tramos.Count} tramos")}: {det}. Total {Fx(total, dec)} m.", sangria: 284));
                }
                d.T2($"9.{sub++}. Área y perímetro{suf}");
                d.Tabla(new[] { "Concepto", "Cuadrícula UTM", "Topográfico (terreno)" }, new[]
                {
                    new[] { "Área", $"{p.Area.ToString("N" + decA, Pe)} m²  ({(p.Area / 10000).ToString("N4", Pe)} ha)", $"{m.AreaTopo.ToString("N" + decA, Pe)} m²  ({(m.AreaTopo / 10000).ToString("N4", Pe)} ha)" },
                    new[] { "Perímetro", $"{p.Perimetro.ToString("N" + dec, Pe)} m", $"{m.PerimetroTopo.ToString("N" + dec, Pe)} m" },
                    new[] { "N° de vértices", p.P.Count.ToString(), p.P.Count.ToString() },
                }, 9, new[] { 30, 35, 35 }, "Área y perímetro" + suf);
                d.T2($"9.{sub++}. Cuadro de datos técnicos{suf}");
                var dt = modPoligonal.Cuadro(p);
                d.Tabla(dt.Cabecera, dt.Filas, 8, null, "Cuadro de datos técnicos" + suf);
                foreach (var pie in dt.Pies) d.P(pie, false, 8);
            }
            if (lista.Count > 1)
            {
                var r = modPoligonal.CuadroResumen(lista);
                d.T2($"9.{sub++}. Resumen de áreas");
                d.Tabla(r.Cabecera, r.Filas, 9, null, "Resumen de áreas");
            }

            // 10. CONCLUSIONES -------------------------------------------------
            d.T1("10. CONCLUSIONES Y RECOMENDACIONES");
            d.Vinetas(Lineas(c.Conclusiones).Select(s => Reemplazar(s, v)));
        }

        private static void Firma(DocWord d, ConfigTopo c, string fecha)
        {
            d.P("");
            d.P($"{(string.IsNullOrWhiteSpace(c.Distrito) ? "" : c.Distrito + ", ")}{fecha}", false, 11, W.JustificationValues.Right);
            d.P(""); d.P(""); d.P("");
            d.P("____________________________________", false, 11, W.JustificationValues.Center);
            d.P(c.Profesional, true, 11, W.JustificationValues.Center);
            if (!string.IsNullOrWhiteSpace(c.RegistroCIP)) d.P("Reg. CIP N° " + c.RegistroCIP, false, 11, W.JustificationValues.Center);
            d.P(Licencia.Empresa, false, 9, W.JustificationValues.Center, "7F7F7F");
        }

        private static void Anexos(DocWord d, ConfigTopo c, IList<Poligono> lista, List<MemoriaCalculo> calc)
        {
            // ANEXO 1 · CERTIFICADOS -------------------------------------------
            d.Salto();
            d.T1("ANEXO 1: CERTIFICADOS DE CALIBRACIÓN DE EQUIPOS");
            d.P("Relación de certificados de calibración de los equipos de precisión empleados, emitidos por laboratorio acreditado y vigentes a la fecha del trabajo de campo:");
            d.Tabla(new[] { "N°", "Equipo", "Marca / modelo", "N° serie", "Certificado N°", "Laboratorio", "Calibración", "Vigente hasta" },
                c.Equipos.Select((e, i) => new[] { (i + 1).ToString(), e.Equipo, $"{e.Marca} {e.Modelo}".Trim(), Nz(e.Serie), Nz(e.Certificado), Nz(e.Laboratorio), Nz(e.FechaCalibracion), Nz(e.Vencimiento) }),
                8, new[] { 5, 16, 16, 12, 13, 14, 12, 12 }, "Certificados de calibración");
            var certs = Archivos(c.CarpetaCertificados);
            var pdfs = Directory.Exists(c.CarpetaCertificados ?? "") ? Directory.GetFiles(c.CarpetaCertificados, "*.pdf").OrderBy(s => s).ToList() : new List<string>();
            foreach (var img in certs) { d.Salto(); d.Imagen(img, 16, 22, "Certificado de calibración – " + Leyenda(img)); }
            if (pdfs.Count > 0)
            {
                d.P("Se adjuntan en formato PDF los siguientes certificados:", true);
                d.Vinetas(pdfs.Select(Path.GetFileName));
            }
            if (certs.Count == 0 && pdfs.Count == 0)
                d.P("(Adjuntar aquí los certificados escaneados. Indique la carpeta en «16 Carpeta de certificados de calibración» para insertarlos automáticamente.)", false, 10, null, "7F7F7F");

            // ANEXO 2 · PANEL FOTOGRÁFICO ---------------------------------------
            d.Salto();
            d.T1("ANEXO 2: PANEL FOTOGRÁFICO");
            var fotos = Archivos(c.CarpetaFotos);
            var leyendas = LeerLeyendas(c.CarpetaFotos);
            if (fotos.Count == 0)
                d.P("(Indique la carpeta en «15 Carpeta del panel fotográfico» para insertar las fotos automáticamente. El nombre de cada archivo se usa como leyenda; también puede usar un archivo leyendas.txt con líneas «archivo.jpg|leyenda».)", false, 10, null, "7F7F7F");
            int porPag = Math.Max(1, Math.Min(4, c.FotosPorPagina));
            double alto = porPag == 1 ? 18 : porPag == 2 ? 9.6 : 6.2;
            for (int i = 0; i < fotos.Count; i++)
            {
                if (i > 0 && i % porPag == 0) d.Salto();
                string ley = leyendas.TryGetValue(Path.GetFileName(fotos[i]), out var l) ? l : Leyenda(fotos[i]);
                d.Imagen(fotos[i], 15, alto, $"Foto {i + 1}. {ley}");
            }

            // ANEXO 3 · MEMORIA DE CÁLCULO ---------------------------------------
            if (c.IncluirMemoriaCalculo)
            {
                d.Salto();
                d.T1("ANEXO 3: MEMORIA DE CÁLCULO");
                for (int i = 0; i < lista.Count; i++) Calculo(d, c, lista[i], calc[i], lista.Count > 1 ? " – " + lista[i].Nombre : "", 3, i + 1);
            }

            // ANEXO 4 · PLANOS -------------------------------------------------
            d.Salto();
            d.T1("ANEXO 4: RELACIÓN DE PLANOS");
            string lam = string.IsNullOrWhiteSpace(c.Lamina) ? "PT-01" : c.Lamina;
            string pre = new string(lam.TakeWhile(ch => !char.IsDigit(ch)).ToArray());
            d.Tabla(new[] { "N°", "Lámina", "Descripción", "Escala" }, new[]
            {
                new[] { "1", pre + "01", "Plano de ubicación y localización", "Indicada" },
                new[] { "2", pre + "02", "Plano perimétrico con cuadro de datos técnicos", "1:" + c.Escala.ToString("N0", Pe) },
                new[] { "3", pre + "03", "Plano topográfico con curvas de nivel", "1:" + c.Escala.ToString("N0", Pe) },
            }, 9, new[] { 8, 15, 57, 20 }, "Relación de planos");
        }

        /// <summary>Capítulo de memoria de cálculo de un predio (n = número del capítulo o anexo).</summary>
        private static void Calculo(DocWord d, ConfigTopo c, Poligono p, MemoriaCalculo m, string suf, int n, int sub = 0)
        {
            var inv = CultureInfo.InvariantCulture;
            int dec = c.DecimalesDistancia;
            string h = sub > 0 ? $"{n}.{sub}" : n.ToString();
            int s2 = 1;
            if (sub > 0) d.T2($"{h}. {p.Nombre}");
            else d.T1($"{n}. CÁLCULOS{suf.ToUpperInvariant()}");
            string T(string t) => $"{h}.{s2++}. {t}";

            d.T2(T("Datos y criterios de cálculo"));
            d.Vinetas(new[]
            {
                $"Sistema: UTM WGS84, zona {m.Zona} {(m.Sur ? "Sur" : "Norte")}. Altitud media del predio h = {c.Altitud.ToString("N1", Pe)} m.",
                "Coordenadas de los vértices obtenidas del levantamiento (dibujo georreferenciado en Civil 3D).",
                $"Sentido de recorrido de los vértices: {(m.Antihorario ? "antihorario" : "horario")}.",
                "Distancia de cuadrícula: d = √(ΔE² + ΔN²). Azimut: Az = atan2(ΔE, ΔN), medido desde el norte en sentido horario.",
                "Área por el método de las coordenadas (Gauss): A = ½·|Σ(Eᵢ·Nᵢ₊₁ − Eᵢ₊₁·Nᵢ)|.",
                "Factor de escala UTM: k = k0·(1 + x²/2R² + x⁴/24R⁴), con x = (E − 500 000)/k0 y R = √(M·N). Para cada lado se usa la media de Simpson (kA + 4kM + kB)/6.",
                "Factor de elevación: Fe = R/(R + h). Factor combinado: K = k·Fe. Distancia topográfica = d / K. Área topográfica = A / K².",
            });

            d.T2(T("Coordenadas de los vértices"));
            d.Tabla(new[] { "Vértice", "Este (m)", "Norte (m)", "Latitud", "Longitud" },
                m.Filas.Select(f => new[] { f.Vertice, f.Este.ToString("N3", Pe), f.Norte.ToString("N3", Pe), GeoGms(f.Latitud, true), GeoGms(f.Longitud, false) }),
                8, null, "Coordenadas UTM y geográficas" + suf);

            d.T2(T("Ángulos internos y comprobación angular"));
            d.Tabla(new[] { "Vértice", "Ángulo interno (G°M'S\")", "Ángulo interno (°)" },
                m.Filas.Select(f => new[] { f.Vertice, Topografia.GMS(f.AnguloInterno, Math.Max(1, c.DecimalesSegundos)), f.AnguloInterno.ToString("0.000000", inv) })
                    .Concat(new[] { new[] { "Σ", Topografia.GMS(m.SumaAngulos, 1), m.SumaAngulos.ToString("0.000000", inv) } }),
                8, new[] { 25, 40, 35 }, "Ángulos internos" + suf);
            d.P($"Suma teórica: (n − 2)·180° = ({m.Filas.Count} − 2)·180° = {m.SumaTeorica.ToString("0.000000", inv)}°.  Suma calculada: {m.SumaAngulos.ToString("0.000000", inv)}°.  Error angular: {(m.ErrorAngular * 3600).ToString("0.00", inv)}\" → {(Math.Abs(m.ErrorAngular * 3600) < 1 ? "CONFORME" : "REVISAR")}.");

            d.T2(T("Azimuts, rumbos, distancias y proyecciones"));
            d.Tabla(new[] { "Lado", "Azimut", "Rumbo", "Dist. UTM (m)", "k lado", "Dist. topo (m)", "ΔE (m)", "ΔN (m)" },
                m.Filas.Select(f => new[] { f.Lado, Topografia.GMS(f.Azimut, c.DecimalesSegundos), Topografia.Rumbo(f.Azimut, c.DecimalesSegundos, c.LetraOeste),
                    f.DistanciaUtm.ToString("N" + (dec + 1), Pe), f.FactorEscala.ToString("0.0000000", inv), f.DistanciaTopo.ToString("N" + (dec + 1), Pe),
                    f.DeltaE.ToString("N3", Pe), f.DeltaN.ToString("N3", Pe) })
                    .Concat(new[] { new[] { "Σ", "", "", m.PerimetroUtm.ToString("N" + (dec + 1), Pe), "", m.PerimetroTopo.ToString("N" + (dec + 1), Pe), m.SumaDeltaE.ToString("N3", Pe), m.SumaDeltaN.ToString("N3", Pe) } }),
                7, new[] { 13, 14, 15, 12, 11, 12, 11, 12 }, "Distancias y proyecciones" + suf);
            d.P($"Cierre lineal: ΣΔE = {m.SumaDeltaE.ToString("0.000", inv)} m, ΣΔN = {m.SumaDeltaN.ToString("0.000", inv)} m, error = {m.ErrorCierreLineal.ToString("0.000", inv)} m → " +
                (double.IsInfinity(m.PrecisionRelativa) ? "polígono cerrado (precisión relativa 1/∞) → CONFORME." : $"precisión relativa 1/{m.PrecisionRelativa.ToString("N0", Pe)}."));

            d.T2(T("Cálculo del área por el método de Gauss"));
            d.Tabla(new[] { "Vértice", "Eᵢ (m)", "Nᵢ (m)", "Eᵢ·Nᵢ₊₁", "Eᵢ₊₁·Nᵢ" },
                m.Filas.Select(f => new[] { f.Vertice, f.Este.ToString("N3", Pe), f.Norte.ToString("N3", Pe), f.ProductoXiYj.ToString("N3", Pe), f.ProductoXjYi.ToString("N3", Pe) })
                    .Concat(new[] { new[] { "Σ", "", "", m.SumaXiYj.ToString("N3", Pe), m.SumaXjYi.ToString("N3", Pe) } }),
                7, new[] { 12, 19, 19, 25, 25 }, "Productos cruzados de Gauss" + suf);
            d.P($"A = ½·|{m.SumaXiYj.ToString("N3", Pe)} − {m.SumaXjYi.ToString("N3", Pe)}| = {m.AreaUtm.ToString("N4", Pe)} m² = {(m.AreaUtm / 10000).ToString("N4", Pe)} ha.");

            d.T2(T("Factores de escala, elevación y resultados topográficos"));
            d.Tabla(new[] { "Concepto", "Valor" }, new[]
            {
                new[] { "Centroide (E, N)", $"{m.CentroE.ToString("N3", Pe)} ; {m.CentroN.ToString("N3", Pe)}" },
                new[] { "Radio medio de curvatura R = √(M·N)", m.RadioTerrestre.ToString("N3", Pe) + " m" },
                new[] { "Factor de escala UTM medio (k)", m.FactorEscalaMedio.ToString("0.00000000", inv) },
                new[] { "Factor de elevación Fe = R/(R+h)", m.FactorElevacion.ToString("0.00000000", inv) },
                new[] { "Factor combinado K = k·Fe", m.FactorCombinado.ToString("0.00000000", inv) },
                new[] { "Perímetro UTM / topográfico", $"{m.PerimetroUtm.ToString("N3", Pe)} m / {m.PerimetroTopo.ToString("N3", Pe)} m" },
                new[] { "Área UTM / topográfica", $"{m.AreaUtm.ToString("N4", Pe)} m² / {m.AreaTopo.ToString("N4", Pe)} m²" },
                new[] { "Diferencia de área (topo − UTM)", $"{(m.AreaTopo - m.AreaUtm).ToString("N4", Pe)} m² ({((m.AreaTopo / m.AreaUtm - 1) * 100).ToString("0.000", inv)} %)" },
            }, 8, new[] { 50, 50 }, "Factores y resultados" + suf);
        }

        // ---------------------------------------------------------------- utilidades
        private static string Nz(string s) => string.IsNullOrWhiteSpace(s) ? "—" : s;

        private static string GeoGms(double g, bool lat)
        {
            string h = lat ? (g < 0 ? "S" : "N") : (g < 0 ? "W" : "E");
            return Topografia.GMS(Math.Abs(g), 3) + " " + h;
        }

        private static List<string> Archivos(string carpeta) =>
            string.IsNullOrWhiteSpace(carpeta) || !Directory.Exists(carpeta) ? new List<string>() :
            Directory.GetFiles(carpeta).Where(f => ExtImagen.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase).ToList();

        private static Dictionary<string, string> LeerLeyendas(string carpeta)
        {
            var r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string f = Path.Combine(carpeta ?? "", "leyendas.txt");
                if (File.Exists(f))
                    foreach (var l in File.ReadAllLines(f))
                    {
                        int i = l.IndexOf('|');
                        if (i > 0) r[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim();
                    }
            }
            catch { }
            return r;
        }

        private static string Leyenda(string archivo)
        {
            string n = Path.GetFileNameWithoutExtension(archivo).Replace('_', ' ').Replace('-', ' ').Trim();
            n = System.Text.RegularExpressions.Regex.Replace(n, @"^\d+\s*", "");   // quita numeración inicial "01 "
            return n.Length == 0 ? Path.GetFileName(archivo) : char.ToUpper(n[0], Pe) + n.Substring(1);
        }
    }
}

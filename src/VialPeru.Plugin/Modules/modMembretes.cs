// =====================================================================================
//  MÓDULO 7 - MEMBRETES (BIM_ROMS · Ploteo y membretes, versión .NET)
//  Porta a C# el sistema VBA BIM_ROMS_PloteoMembretes:
//   - 20 estilos de membrete x 15 formatos de hoja (ISO A4-A0, ANSI A-E, ARCH A-E),
//     horizontales o verticales, dibujados en mm a escala 1:1 para el espacio papel.
//   - Bloques MBT_Exx_FORMATO_H|V con atributos PROYECTO, PLANO, LAMINA, ESCALA, FECHA,
//     DIBUJO, REVISO, APROBO, CODIGO, UBICACION.
//   - Catálogo visual, bloques del dibujo, bloques de una plantilla .dwg/.dwt externa.
//   - Inserción en layouts, numeración automática de láminas, bloques dinámicos y
//     ventana gráfica dentro del área útil del membrete.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.GraphicsInterface;
using VialPeru.Plugin.Core;
using Polyline = Autodesk.AutoCAD.DatabaseServices.Polyline;
using Viewport = Autodesk.AutoCAD.DatabaseServices.Viewport;

namespace VialPeru.Plugin.Modules
{
    /// <summary>Uno de los 20 estilos de membrete.</summary>
    public sealed class EstiloMembrete
    {
        public int Indice { get; init; }
        public string Nombre { get; init; }
        /// <summary>R = cajetín inferior derecho, B = franja inferior completa, V = franja vertical derecha.</summary>
        public char Disposicion { get; init; }
        public bool DobleMarco { get; init; }
        public bool Zonas { get; init; }
        public bool Logo { get; init; }
        public int FilasRevision { get; init; }
        /// <summary>true = margen de encuadernación de 20 mm a la izquierda (ISO 5457).</summary>
        public bool MargenIso { get; init; }
        public override string ToString() => Nombre;
    }

    public static class modMembretes
    {
        public const string Prefijo = "MBT_";
        public const string EstiloTexto = "MBT_ARIAL";

        public static readonly string[] Tags = { "PROYECTO", "PLANO", "LAMINA", "ESCALA", "FECHA", "DIBUJO", "REVISO", "APROBO", "CODIGO", "UBICACION" };

        public static readonly string[] Formatos =
        {
            "ISO A4", "ISO A3", "ISO A2", "ISO A1", "ISO A0",
            "ANSI A", "ANSI B", "ANSI C", "ANSI D", "ANSI E",
            "ARCH A", "ARCH B", "ARCH C", "ARCH D", "ARCH E"
        };

        private static readonly string[] Definiciones =
        {
            "E01 Clásico ISO|R|0|0|0|0|1",
            "E02 Clásico doble marco|R|1|0|0|0|1",
            "E03 Clásico con zonas|R|0|1|0|0|1",
            "E04 Clásico con logo|R|0|0|1|0|1",
            "E05 Clásico con revisiones|R|0|0|0|3|1",
            "E06 Corporativo (logo + 5 revisiones)|R|1|0|1|5|1",
            "E07 Ingeniería vial completo|R|1|1|1|3|1",
            "E08 Margen uniforme simple|R|0|0|0|0|0",
            "E09 Margen uniforme con logo|R|0|0|1|0|0",
            "E10 Margen uniforme zonas + revisiones|R|0|1|0|5|0",
            "E11 Franja inferior simple|B|0|0|0|0|1",
            "E12 Franja inferior doble + logo|B|1|0|1|0|1",
            "E13 Franja inferior con zonas|B|0|1|0|0|1",
            "E14 Franja inferior con revisiones|B|0|0|0|3|1",
            "E15 Franja inferior completa|B|1|1|1|3|1",
            "E16 Franja vertical simple|V|0|0|0|0|1",
            "E17 Franja vertical con logo|V|0|0|1|0|1",
            "E18 Franja vertical con revisiones|V|0|0|0|5|1",
            "E19 Franja vertical doble + zonas|V|1|1|0|0|1",
            "E20 Franja vertical completa|V|1|1|1|5|1"
        };

        public static IReadOnlyList<EstiloMembrete> Estilos { get; } = Definiciones.Select((d, i) =>
        {
            var p = d.Split('|');
            return new EstiloMembrete
            {
                Indice = i + 1, Nombre = p[0], Disposicion = p[1][0], DobleMarco = p[2] == "1", Zonas = p[3] == "1",
                Logo = p[4] == "1", FilasRevision = int.Parse(p[5], CultureInfo.InvariantCulture), MargenIso = p[6] == "1"
            };
        }).ToList();

        // ---------------------------------------------------------------------------
        //  Formatos y nombres
        // ---------------------------------------------------------------------------

        /// <summary>Ancho y alto de la hoja (mm) según la orientación.</summary>
        public static bool DimensionesHoja(string formato, bool horizontal, out double w, out double h)
        {
            double a, b;
            switch ((formato ?? "").Trim().ToUpperInvariant())
            {
                case "ISO A4": a = 297; b = 210; break;
                case "ISO A3": a = 420; b = 297; break;
                case "ISO A2": a = 594; b = 420; break;
                case "ISO A1": a = 841; b = 594; break;
                case "ISO A0": a = 1189; b = 841; break;
                case "ANSI A": a = 279.4; b = 215.9; break;
                case "ANSI B": a = 431.8; b = 279.4; break;
                case "ANSI C": a = 558.8; b = 431.8; break;
                case "ANSI D": a = 863.6; b = 558.8; break;
                case "ANSI E": a = 1117.6; b = 863.6; break;
                case "ARCH A": a = 304.8; b = 228.6; break;
                case "ARCH B": a = 457.2; b = 304.8; break;
                case "ARCH C": a = 609.6; b = 457.2; break;
                case "ARCH D": a = 914.4; b = 609.6; break;
                case "ARCH E": a = 1219.2; b = 914.4; break;
                default: w = h = 0; return false;
            }
            if (horizontal) { w = a; h = b; } else { w = b; h = a; }
            return true;
        }

        /// <summary>Ej.: MBT_E07_ISO-A1_H</summary>
        public static string NombreBloque(int idx, string formato, bool horizontal)
            => $"{Prefijo}E{idx:00}_{formato.Trim().ToUpperInvariant().Replace(' ', '-')}_{(horizontal ? "H" : "V")}";

        public static bool ParsearNombre(string nombre, out int idx, out string formato, out bool horizontal)
        {
            idx = 0; formato = null; horizontal = true;
            if (string.IsNullOrEmpty(nombre) || !nombre.StartsWith(Prefijo, StringComparison.OrdinalIgnoreCase)) return false;
            var p = nombre.Split('_');
            if (p.Length < 4 || p[1].Length < 2 || !int.TryParse(p[1].Substring(1), out idx)) return false;
            formato = p[2].Replace('-', ' ');
            horizontal = p[3].Equals("H", StringComparison.OrdinalIgnoreCase);
            return idx >= 1 && idx <= 20;
        }

        /// <summary>Escala de textos y celdas: 1 hasta A3 y crece suavemente para hojas grandes (A0 ≈ 1.68).</summary>
        private static double FactorEscala(double w, double h) => Math.Max(1, Math.Pow(w * h / (420.0 * 297.0), 0.25));

        private static void Margenes(bool iso, out double mL, out double mR, out double mB, out double mT)
        { mR = 10; mB = 10; mT = 10; mL = iso ? 20 : 10; }

        // ---------------------------------------------------------------------------
        //  Generación de bloques
        // ---------------------------------------------------------------------------

        /// <summary>Contexto de dibujo de un bloque (evita pasar muchos parámetros).</summary>
        private sealed class Lienzo
        {
            public Transaction Tr;
            public BlockTableRecord Blk;
            public ObjectId Estilo;
            public double K;
            public double AltoFila => 7 * K;
            public double AltoRevision(int filas) => filas <= 0 ? 0 : (filas + 1) * 5 * K;

            private T Agregar<T>(T e, string capa) where T : Entity
            {
                e.Layer = capa;
                Blk.AppendEntity(e);
                Tr.AddNewlyCreatedDBObject(e, true);
                return e;
            }

            public void Caja(double x, double y, double w, double h, string capa, LineWeight grosor)
            {
                var pl = new Polyline();
                pl.AddVertexAt(0, new Point2d(x, y), 0, 0, 0);
                pl.AddVertexAt(1, new Point2d(x + w, y), 0, 0, 0);
                pl.AddVertexAt(2, new Point2d(x + w, y + h), 0, 0, 0);
                pl.AddVertexAt(3, new Point2d(x, y + h), 0, 0, 0);
                pl.Closed = true;
                Agregar(pl, capa).LineWeight = grosor;
            }

            public void Linea(double x1, double y1, double x2, double y2, string capa)
                => Agregar(new Line(new Point3d(x1, y1, 0), new Point3d(x2, y2, 0)), capa);

            public void Texto(string s, double x, double y, double h, AttachmentPoint just, string capa)
            {
                var t = new DBText { TextString = s, Height = h, Position = new Point3d(x, y, 0), TextStyleId = Estilo };
                if (just != AttachmentPoint.BaseLeft) { t.Justify = just; t.AlignmentPoint = new Point3d(x, y, 0); }
                Agregar(t, capa);
            }

            public void Atributo(string tag, string prompt, string valor, double x, double y, double h)
            {
                var a = new AttributeDefinition(new Point3d(x, y, 0), valor, tag, prompt, Estilo) { Height = h, Justify = AttachmentPoint.MiddleLeft, AlignmentPoint = new Point3d(x, y, 0) };
                Agregar(a, "MBT-ATRIB");
            }

            public void Celda(double x, double y, double w, double h, string etiqueta, string tag, double hValor)
            {
                double hLbl = Math.Min(1.5 * K, h * 0.3);
                Caja(x, y, w, h, "MBT-LINEAS", LineWeight.LineWeight025);
                Texto(etiqueta, x + 1.2 * K, y + h - 0.8 * K, hLbl, AttachmentPoint.TopLeft, "MBT-TEXTO");
                Atributo(tag, etiqueta, ValorPorDefecto(tag), x + 2 * K, y + (h - hLbl) / 2, Math.Min(hValor, h * 0.5));
            }

            public void CeldaLogo(double x, double y, double w, double h)
            {
                Caja(x, y, w, h, "MBT-LINEAS", LineWeight.LineWeight025);
                Caja(x + 3 * K, y + 3 * K, w - 6 * K, h - 6 * K, "MBT-TEXTO", LineWeight.LineWeight013);
                Texto(Licencia.Empresa, x + w / 2, y + h / 2, 4 * K, AttachmentPoint.MiddleCenter, "MBT-TEXTO");
            }

            public void TablaRevisiones(double x, double y, double w, int filas)
            {
                double fh = 5 * K, c1 = w * 0.1, c3 = w * 0.18, c4 = w * 0.14, c2 = w - c1 - c3 - c4;
                for (int i = 0; i <= filas; i++)
                {
                    double yy = y + i * fh;
                    Caja(x, yy, c1, fh, "MBT-LINEAS", LineWeight.LineWeight018);
                    Caja(x + c1, yy, c2, fh, "MBT-LINEAS", LineWeight.LineWeight018);
                    Caja(x + c1 + c2, yy, c3, fh, "MBT-LINEAS", LineWeight.LineWeight018);
                    Caja(x + c1 + c2 + c3, yy, c4, fh, "MBT-LINEAS", LineWeight.LineWeight018);
                }
                double yt = y + filas * fh + fh / 2;
                Texto("REV", x + c1 / 2, yt, 1.8 * K, AttachmentPoint.MiddleCenter, "MBT-TEXTO");
                Texto("DESCRIPCIÓN", x + c1 + c2 / 2, yt, 1.8 * K, AttachmentPoint.MiddleCenter, "MBT-TEXTO");
                Texto("FECHA", x + c1 + c2 + c3 / 2, yt, 1.8 * K, AttachmentPoint.MiddleCenter, "MBT-TEXTO");
                Texto("POR", x + c1 + c2 + c3 + c4 / 2, yt, 1.8 * K, AttachmentPoint.MiddleCenter, "MBT-TEXTO");
            }
        }

        private static string ValorPorDefecto(string tag) => tag switch
        {
            "PROYECTO" => "NOMBRE DEL PROYECTO",
            "PLANO" => "TÍTULO DEL PLANO",
            "LAMINA" => "01",
            "ESCALA" => "INDICADA",
            "FECHA" => DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            "CODIGO" => "COD-000",
            "UBICACION" => "UBICACIÓN",
            _ => "-"
        };

        /// <summary>Genera (o reutiliza) el bloque de un estilo para un formato y orientación. Devuelve su nombre.</summary>
        public static string GenerarMembrete(int idx, string formato, bool horizontal, bool regenerar = false)
        {
            string nombre = NombreBloque(idx, formato, horizontal);
            if (!DimensionesHoja(formato, horizontal, out double W, out double H))
                throw new ArgumentException("Formato desconocido: " + formato);
            return CivilContext.Ejecutar("Generar membrete", tr =>
            {
                var db = CivilContext.Db;
                var bt = tr.Abrir<BlockTable>(db.BlockTableId);
                BlockTableRecord blk;
                if (bt.Has(nombre))
                {
                    if (!regenerar) return nombre;
                    blk = tr.Abrir<BlockTableRecord>(bt[nombre], OpenMode.ForWrite);
                    foreach (ObjectId id in blk) tr.GetObject(id, OpenMode.ForWrite).Erase();
                }
                else
                {
                    bt.UpgradeOpen();
                    blk = new BlockTableRecord { Name = nombre, Origin = Point3d.Origin };
                    bt.Add(blk);
                    tr.AddNewlyCreatedDBObject(blk, true);
                }
                var lz = new Lienzo { Tr = tr, Blk = blk, Estilo = PrepararCapasYEstilo(tr), K = FactorEscala(W, H) };
                DibujarEstilo(lz, Estilos[idx - 1], W, H);
                Log.Info($"Membrete generado: {nombre} ({W:0.0} x {H:0.0} mm).");
                return nombre;
            });
        }

        public static int GenerarLos20(string formato, bool horizontal, bool regenerar = false)
        {
            int n = 0;
            for (int i = 1; i <= 20; i++)
                try { GenerarMembrete(i, formato, horizontal, regenerar); n++; }
                catch (Exception ex) { Log.Info($"Estilo E{i:00}: {ex.Message}"); }
            Log.Info($"{n} estilos de membrete disponibles para {formato} {(horizontal ? "horizontal" : "vertical")}.");
            return n;
        }

        /// <summary>Inserta los 20 estilos (ISO A3 horizontal) en el espacio modelo como catálogo visual.</summary>
        public static int InsertarCatalogo()
        {
            var nombres = Enumerable.Range(1, 20).Select(i => GenerarMembrete(i, "ISO A3", true)).ToList();
            return CivilContext.Ejecutar("Catálogo de membretes", tr =>
            {
                var ms = CivilContext.EspacioModelo(tr);
                var bt = tr.Abrir<BlockTable>(CivilContext.Db.BlockTableId);
                ObjectId estilo = PrepararCapasYEstilo(tr);
                for (int i = 0; i < 20; i++)
                {
                    double x = (i % 5) * 480, y = -(i / 5) * 360;
                    var br = new BlockReference(new Point3d(x, y, 0), bt[nombres[i]]);
                    ms.AppendEntity(br);
                    tr.AddNewlyCreatedDBObject(br, true);
                    var t = new DBText { TextString = Estilos[i].Nombre, Height = 10, Position = new Point3d(x, y - 18, 0), TextStyleId = estilo, Layer = "MBT-TEXTO" };
                    ms.AppendEntity(t);
                    tr.AddNewlyCreatedDBObject(t, true);
                }
                Log.Info("Catálogo de 20 membretes insertado en el espacio modelo (use ZOOM E).");
                return 20;
            });
        }

        private static void DibujarEstilo(Lienzo lz, EstiloMembrete e, double W, double H)
        {
            Margenes(e.MargenIso, out double mL, out double mR, out double mB, out double mT);
            double xi = mL, yi = mB, wi = W - mL - mR, hi = H - mB - mT, K = lz.K;
            lz.Caja(0, 0, W, H, "MBT-CORTE", LineWeight.LineWeight013);                 // línea de corte = tamaño de papel
            lz.Caja(xi, yi, wi, hi, "MBT-MARCO", LineWeight.LineWeight050);
            if (e.DobleMarco) lz.Caja(xi + 2 * K, yi + 2 * K, wi - 4 * K, hi - 4 * K, "MBT-LINEAS", LineWeight.LineWeight018);
            if (e.Zonas) DibujarZonas(lz, W, H, xi, yi, wi, hi);
            switch (e.Disposicion)
            {
                case 'R': CajetinDerecho(lz, xi + wi, yi, wi, e.Logo, e.FilasRevision); break;
                case 'B': FranjaInferior(lz, xi, yi, wi, e.Logo, e.FilasRevision); break;
                default: FranjaVertical(lz, xi + wi, yi, wi, hi, e.Logo, e.FilasRevision); break;
            }
        }

        private static void CajetinDerecho(Lienzo lz, double xDer, double y0, double wi, bool logo, int rev)
        {
            double K = lz.K, cw = Math.Min(180 * K, wi), rh = lz.AltoFila, x0 = xDer - cw, c3 = cw / 3, y = y0;
            lz.Celda(x0, y, c3, rh, "DIBUJÓ", "DIBUJO", 2.5 * K);
            lz.Celda(x0 + c3, y, c3, rh, "REVISÓ", "REVISO", 2.5 * K);
            lz.Celda(x0 + 2 * c3, y, c3, rh, "APROBÓ", "APROBO", 2.5 * K);
            y += rh;
            lz.Celda(x0, y, c3, rh, "ESCALA", "ESCALA", 2.5 * K);
            lz.Celda(x0 + c3, y, c3, rh, "FECHA", "FECHA", 2.5 * K);
            lz.Celda(x0 + 2 * c3, y, c3, rh, "LÁMINA", "LAMINA", 3 * K);
            y += rh;
            lz.Celda(x0, y, cw * 0.6, rh, "UBICACIÓN", "UBICACION", 2.5 * K);
            lz.Celda(x0 + cw * 0.6, y, cw * 0.4, rh, "CÓDIGO", "CODIGO", 2.5 * K);
            y += rh;
            double lw = 0;
            if (logo) { lw = 40 * K; lz.CeldaLogo(x0, y, lw, 4 * rh); }
            lz.Celda(x0 + lw, y, cw - lw, 2 * rh, "PLANO", "PLANO", 3.5 * K);
            y += 2 * rh;
            lz.Celda(x0 + lw, y, cw - lw, 2 * rh, "PROYECTO", "PROYECTO", 3.5 * K);
            y += 2 * rh;
            if (rev > 0) lz.TablaRevisiones(x0, y, cw, rev);
        }

        private static void FranjaInferior(Lienzo lz, double x0, double y0, double wi, bool logo, int rev)
        {
            double K = lz.K, rh = lz.AltoFila, lw = logo ? 45 * K : 0;
            if (logo) lz.CeldaLogo(x0, y0, lw, 4 * rh);
            double resto = wi - lw, wp = resto * 0.4, wc = resto * 0.3, x = x0 + lw;
            lz.Celda(x, y0 + 2 * rh, wp, 2 * rh, "PROYECTO", "PROYECTO", 3.5 * K);
            lz.Celda(x, y0, wp, 2 * rh, "PLANO", "PLANO", 3.5 * K);
            x += wp;
            string[] colA = { "UBICACION", "CODIGO", "ESCALA", "FECHA" }, lblA = { "UBICACIÓN", "CÓDIGO", "ESCALA", "FECHA" };
            string[] colB = { "DIBUJO", "REVISO", "APROBO", "LAMINA" }, lblB = { "DIBUJÓ", "REVISÓ", "APROBÓ", "LÁMINA" };
            for (int i = 0; i < 4; i++)
            {
                lz.Celda(x, y0 + (3 - i) * rh, wc, rh, lblA[i], colA[i], 2.5 * K);
                lz.Celda(x + wc, y0 + (3 - i) * rh, wc, rh, lblB[i], colB[i], (i == 3 ? 3 : 2.5) * K);
            }
            if (rev > 0)
            {
                double rw = Math.Min(150 * K, wi * 0.5);
                lz.TablaRevisiones(x0 + wi - rw, y0 + 4 * rh, rw, rev);
            }
        }

        private static void FranjaVertical(Lienzo lz, double xDer, double y0, double wi, double hi, bool logo, int rev)
        {
            double K = lz.K, vw = Math.Min(65 * K, wi * 0.33), x0 = xDer - vw;
            string[] tags = { "LAMINA", "APROBO", "REVISO", "DIBUJO", "FECHA", "ESCALA", "CODIGO", "UBICACION", "PLANO", "PROYECTO" };
            string[] lbls = { "LÁMINA", "APROBÓ", "REVISÓ", "DIBUJÓ", "FECHA", "ESCALA", "CÓDIGO", "UBICACIÓN", "PLANO", "PROYECTO" };
            int[] altos = { 2, 1, 1, 1, 1, 1, 1, 2, 3, 3 };
            double unidades = 16 + (logo ? 4 : 0), fijo = lz.AltoRevision(rev) + 12 * K, ch = 9 * K;
            if (unidades * ch + fijo > hi) ch = (hi - fijo) / unidades;   // comprimir en hojas bajas
            double y = y0;
            for (int i = 0; i < 10; i++)
            {
                double hTxt = tags[i] == "LAMINA" ? 0.45 * ch * altos[i] : 0.3 * ch;
                lz.Celda(x0, y, vw, ch * altos[i], lbls[i], tags[i], hTxt);
                y += ch * altos[i];
            }
            if (logo) { lz.CeldaLogo(x0, y, vw, 4 * ch); y += 4 * ch; }
            if (rev > 0) { lz.TablaRevisiones(x0, y, vw, rev); y += lz.AltoRevision(rev); }
            if (y0 + hi - y > 1)
            {
                lz.Caja(x0, y, vw, y0 + hi - y, "MBT-LINEAS", LineWeight.LineWeight025);
                lz.Texto("NOTAS:", x0 + 1.5 * K, y0 + hi - 1.5 * K, 1.8 * K, AttachmentPoint.TopLeft, "MBT-TEXTO");
            }
        }

        private static void DibujarZonas(Lienzo lz, double W, double H, double xi, double yi, double wi, double hi)
        {
            int nc = Math.Max(4, (int)Math.Round(W / 105)), nf = Math.Max(3, (int)Math.Round(H / 105));
            double ht = Math.Min(3 * lz.K, 3.5), paso = wi / nc;
            for (int i = 0; i < nc; i++)
            {
                double x = xi + i * paso;
                if (i > 0) { lz.Linea(x, yi + hi, x, H - 0.5, "MBT-LINEAS"); lz.Linea(x, yi, x, 0.5, "MBT-LINEAS"); }
                lz.Texto((i + 1).ToString(), x + paso / 2, (yi + hi + H) / 2, ht, AttachmentPoint.MiddleCenter, "MBT-TEXTO");
                lz.Texto((i + 1).ToString(), x + paso / 2, yi / 2, ht, AttachmentPoint.MiddleCenter, "MBT-TEXTO");
            }
            paso = hi / nf;
            for (int i = 0; i < nf; i++)
            {
                double y = yi + hi - (i + 1) * paso;
                if (i < nf - 1) { lz.Linea(0.5, y, xi, y, "MBT-LINEAS"); lz.Linea(xi + wi, y, W - 0.5, y, "MBT-LINEAS"); }
                string letra = ((char)('A' + i)).ToString();
                lz.Texto(letra, xi / 2, y + paso / 2, ht, AttachmentPoint.MiddleCenter, "MBT-TEXTO");
                lz.Texto(letra, (xi + wi + W) / 2, y + paso / 2, ht, AttachmentPoint.MiddleCenter, "MBT-TEXTO");
            }
        }

        /// <summary>Capas MBT-* y estilo de texto MBT_ARIAL. Devuelve el Id del estilo.</summary>
        private static ObjectId PrepararCapasYEstilo(Transaction tr)
        {
            var db = CivilContext.Db;
            void Capa(string n, short color, LineWeight lw)
            {
                var lt = tr.Abrir<LayerTable>(db.LayerTableId);
                if (lt.Has(n)) return;
                lt.UpgradeOpen();
                var c = new LayerTableRecord { Name = n, Color = Color.FromColorIndex(ColorMethod.ByAci, color), LineWeight = lw };
                lt.Add(c);
                tr.AddNewlyCreatedDBObject(c, true);
            }
            Capa("MBT-CORTE", 8, LineWeight.LineWeight013);
            Capa("MBT-MARCO", 7, LineWeight.LineWeight050);
            Capa("MBT-LINEAS", 7, LineWeight.LineWeight025);
            Capa("MBT-TEXTO", 4, LineWeight.LineWeight018);
            Capa("MBT-ATRIB", 2, LineWeight.LineWeight025);

            var ts = tr.Abrir<TextStyleTable>(db.TextStyleTableId);
            if (ts.Has(EstiloTexto)) return ts[EstiloTexto];
            ts.UpgradeOpen();
            var r = new TextStyleTableRecord { Name = EstiloTexto, Font = new FontDescriptor("Arial", false, false, 0, 34) };
            ObjectId id = ts.Add(r);
            tr.AddNewlyCreatedDBObject(r, true);
            return id;
        }

        /// <summary>Área útil para ventanas gráficas (dentro del marco y fuera del cajetín), en coordenadas del bloque.</summary>
        public static Extents2d AreaUtil(int idx, string formato, bool horizontal)
        {
            var e = Estilos[idx - 1];
            DimensionesHoja(formato, horizontal, out double W, out double H);
            double K = FactorEscala(W, H);
            Margenes(e.MargenIso, out double mL, out double mR, out double mB, out double mT);
            double x = mL + 3, y = mB + 3, w = W - mL - mR - 6, h = H - mB - mT - 6;
            if (e.Disposicion == 'V') w -= Math.Min(65 * K, (W - mL - mR) * 0.33);
            else
            {
                double alto = (e.Disposicion == 'R' ? 7 : 4) * 7 * K + (e.FilasRevision <= 0 ? 0 : (e.FilasRevision + 1) * 5 * K);
                y += alto; h -= alto;
            }
            return new Extents2d(x, y, x + w, y + h);
        }

        // ---------------------------------------------------------------------------
        //  Bloques del dibujo y de plantillas externas
        // ---------------------------------------------------------------------------

        private static bool TieneAtributos(Transaction tr, BlockTableRecord b)
            => b.HasAttributeDefinitions;

        /// <summary>Bloques con atributos del dibujo actual (candidatos a membrete).</summary>
        public static List<string> BloquesDelDibujo()
        {
            return CivilContext.Ejecutar("Bloques del dibujo", tr =>
            {
                var bt = tr.Abrir<BlockTable>(CivilContext.Db.BlockTableId);
                return bt.Cast<ObjectId>().Select(id => tr.Abrir<BlockTableRecord>(id))
                    .Where(b => !b.IsLayout && !b.IsFromExternalReference && !b.IsAnonymous && TieneAtributos(tr, b))
                    .Select(b => b.Name).OrderBy(n => n).ToList();
            });
        }

        /// <summary>Bloques con atributos de una plantilla .dwg/.dwt (se lee sin abrirla en pantalla).</summary>
        public static List<string> BloquesDePlantilla(string ruta)
        {
            using var db = new Database(false, true);
            db.ReadDwgFile(ruta, FileOpenMode.OpenForReadAndAllShare, true, "");
            using var tr = db.TransactionManager.StartTransaction();
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            var res = bt.Cast<ObjectId>().Select(id => (BlockTableRecord)tr.GetObject(id, OpenMode.ForRead))
                .Where(b => !b.IsLayout && !b.IsFromExternalReference && !b.IsAnonymous && b.HasAttributeDefinitions)
                .Select(b => b.Name).OrderBy(n => n).ToList();
            tr.Commit();
            return res;
        }

        /// <summary>Copia la definición de un bloque desde la plantilla al dibujo actual (con sus capas y estilos).</summary>
        public static bool ImportarBloqueDePlantilla(string ruta, string nombre)
        {
            bool existe = CivilContext.Ejecutar("Buscar bloque", tr => tr.Abrir<BlockTable>(CivilContext.Db.BlockTableId).Has(nombre));
            if (existe) { Log.Info($"El bloque '{nombre}' ya existe en el dibujo; se usa el existente."); return true; }
            using (CivilContext.Doc.LockDocument())
            using (var src = new Database(false, true))
            {
                src.ReadDwgFile(ruta, FileOpenMode.OpenForReadAndAllShare, true, "");
                ObjectId idBloque;
                using (var tr = src.TransactionManager.StartTransaction())
                {
                    var bt = (BlockTable)tr.GetObject(src.BlockTableId, OpenMode.ForRead);
                    if (!bt.Has(nombre)) throw new InvalidOperationException($"La plantilla no tiene el bloque '{nombre}'.");
                    idBloque = bt[nombre];
                    tr.Commit();
                }
                var ids = new ObjectIdCollection { idBloque };
                var mapa = new IdMapping();
                src.WblockCloneObjects(ids, CivilContext.Db.BlockTableId, mapa, DuplicateRecordCloning.Ignore, false);
            }
            Log.Info($"Bloque '{nombre}' importado desde {Path.GetFileName(ruta)}.");
            return true;
        }

        // ---------------------------------------------------------------------------
        //  Inserción, búsqueda y atributos
        // ---------------------------------------------------------------------------

        public static bool EsMembrete(Transaction tr, BlockReference br)
        {
            string n = NombreEfectivo(tr, br).ToUpperInvariant();
            if (n.StartsWith(Prefijo)) return true;
            int cuenta = 0;
            foreach (ObjectId id in br.AttributeCollection)
                if (Tags.Contains(tr.Abrir<AttributeReference>(id).Tag.ToUpperInvariant())) cuenta++;
            return cuenta >= 3;
        }

        public static string NombreEfectivo(Transaction tr, BlockReference br)
            => tr.Abrir<BlockTableRecord>(br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord).Name;

        /// <summary>El membrete del layout (el más grande si hay varios) o ObjectId.Null.</summary>
        public static ObjectId BuscarMembrete(Transaction tr, Layout lay, string nombreBloque = null)
        {
            var btr = tr.Abrir<BlockTableRecord>(lay.BlockTableRecordId);
            ObjectId mejor = ObjectId.Null;
            double max = 0;
            foreach (ObjectId id in btr)
            {
                if (tr.GetObject(id, OpenMode.ForRead) is not BlockReference br) continue;
                bool coincide = !string.IsNullOrEmpty(nombreBloque) && NombreEfectivo(tr, br).Equals(nombreBloque, StringComparison.OrdinalIgnoreCase);
                if (!coincide && !EsMembrete(tr, br)) continue;
                try
                {
                    var ext = br.GeometricExtents;
                    double area = (ext.MaxPoint.X - ext.MinPoint.X) * (ext.MaxPoint.Y - ext.MinPoint.Y);
                    if (area > max) { max = area; mejor = id; }
                }
                catch { /* sin extensión */ }
            }
            return mejor;
        }

        public static string LeerAtributo(Transaction tr, ObjectId refId, string tag)
        {
            if (refId.IsNull) return "";
            var br = tr.Abrir<BlockReference>(refId);
            foreach (ObjectId id in br.AttributeCollection)
            {
                var a = tr.Abrir<AttributeReference>(id);
                if (a.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase)) return a.TextString;
            }
            return "";
        }

        public static void LlenarAtributos(Transaction tr, BlockReference br, IDictionary<string, string> valores)
        {
            if (valores == null) return;
            foreach (ObjectId id in br.AttributeCollection)
            {
                var a = tr.Abrir<AttributeReference>(id, OpenMode.ForWrite);
                if (valores.TryGetValue(a.Tag.ToUpperInvariant(), out var v) && !string.IsNullOrEmpty(v)) a.TextString = v;
            }
        }

        /// <summary>Inserta el membrete en el espacio papel del layout, en (0,0), con sus atributos.</summary>
        public static ObjectId InsertarEnLayout(Transaction tr, Layout lay, string nombre, string formato, bool horizontal,
            bool reemplazar, IDictionary<string, string> valores)
        {
            var db = CivilContext.Db;
            var bt = tr.Abrir<BlockTable>(db.BlockTableId);
            if (!bt.Has(nombre)) throw new InvalidOperationException($"No existe el bloque '{nombre}'.");
            var btr = tr.Abrir<BlockTableRecord>(lay.BlockTableRecordId, OpenMode.ForWrite);
            if (reemplazar)
                foreach (ObjectId id in btr.Cast<ObjectId>().ToList())
                    if (tr.GetObject(id, OpenMode.ForRead) is BlockReference b && EsMembrete(tr, b)) { b.UpgradeOpen(); b.Erase(); }

            var def = tr.Abrir<BlockTableRecord>(bt[nombre]);
            var br = new BlockReference(Point3d.Origin, def.ObjectId);
            ObjectId refId = btr.AppendEntity(br);
            tr.AddNewlyCreatedDBObject(br, true);
            foreach (ObjectId id in def)
            {
                if (tr.GetObject(id, OpenMode.ForRead) is not AttributeDefinition ad || ad.Constant) continue;
                var ar = new AttributeReference();
                ar.SetAttributeFromBlock(ad, br.BlockTransform);
                br.AttributeCollection.AppendAttribute(ar);
                tr.AddNewlyCreatedDBObject(ar, true);
            }
            AplicarPropiedadesDinamicas(br, formato, horizontal);
            LlenarAtributos(tr, br, valores);
            return refId;
        }

        /// <summary>Bloque dinámico: ajusta Tamaño/Formato/Visibilidad y Orientación según la hoja elegida.</summary>
        public static int AplicarPropiedadesDinamicas(BlockReference br, string formato, bool horizontal)
        {
            if (!br.IsDynamicBlock || string.IsNullOrEmpty(formato)) return 0;
            string clave = formato.Replace("ISO ", "").Replace(" ", "").ToUpperInvariant();
            string[] ori = horizontal ? new[] { "HORIZ", "LANDS", "APAIS", "H" } : new[] { "VERT", "PORTR", "V" };
            int n = 0;
            foreach (DynamicBlockReferenceProperty p in br.DynamicBlockReferencePropertyCollection)
            {
                if (p.ReadOnly) continue;
                string nom = p.PropertyName.ToUpperInvariant();
                object[] vals;
                try { vals = p.GetAllowedValues(); } catch { continue; }
                if (vals == null || vals.Length == 0) continue;
                object elegido = null; int mejor = 0;
                foreach (var v in vals)
                {
                    string s = Convert.ToString(v, CultureInfo.InvariantCulture).ToUpperInvariant();
                    int puntos = 0;
                    if (nom.Contains("ORIENT")) { if (Coincide(s, ori)) puntos = 2; }
                    else if (Coincide(nom, "TAMA", "FORMAT", "HOJA", "SIZE", "VISIB", "LOOKUP", "CONSULTA", "PAPEL") && s.Replace(" ", "").Contains(clave))
                        puntos = Coincide(s, ori) ? 3 : 2;
                    if (puntos > mejor) { mejor = puntos; elegido = v; }
                }
                if (elegido == null) continue;
                try { p.Value = elegido; n++; } catch { }
            }
            if (n > 0) Log.Info($"Bloque dinámico ajustado: {n} propiedad(es).");
            return n;
        }

        private static bool Coincide(string texto, params string[] patrones)
        {
            foreach (var p in patrones)
            {
                if (p.Length == 1) { if (texto == p || texto.EndsWith(" " + p) || texto.EndsWith("_" + p)) return true; }
                else if (texto.Contains(p)) return true;
            }
            return false;
        }

        /// <summary>Crea una ventana gráfica en el área útil del membrete si el layout no tiene ninguna, con zoom a la extensión del modelo.</summary>
        public static bool CrearViewport(Transaction tr, Layout lay, ObjectId refId)
        {
            var btr = tr.Abrir<BlockTableRecord>(lay.BlockTableRecordId, OpenMode.ForWrite);
            int cuenta = btr.Cast<ObjectId>().Count(id => id.ObjectClass.DxfName == "VIEWPORT");
            if (cuenta > 1) return true;   // la primera es la del propio papel
            var br = tr.Abrir<BlockReference>(refId);
            Extents2d a;
            if (ParsearNombre(NombreEfectivo(tr, br), out int idx, out string formato, out bool hz))
            {
                var u = AreaUtil(idx, formato, hz);
                a = new Extents2d(u.MinPoint.X + br.Position.X, u.MinPoint.Y + br.Position.Y, u.MaxPoint.X + br.Position.X, u.MaxPoint.Y + br.Position.Y);
            }
            else
            {
                var e = br.GeometricExtents;
                a = new Extents2d(e.MinPoint.X + 15, e.MinPoint.Y + 15, e.MaxPoint.X - 15, e.MaxPoint.Y - 15);
            }
            double w = a.MaxPoint.X - a.MinPoint.X, h = a.MaxPoint.Y - a.MinPoint.Y;
            if (w <= 0 || h <= 0) return false;
            var vp = new Viewport { CenterPoint = new Point3d(a.MinPoint.X + w / 2, a.MinPoint.Y + h / 2, 0), Width = w, Height = h };
            btr.AppendEntity(vp);
            tr.AddNewlyCreatedDBObject(vp, true);
            vp.On = true;
            // Zoom a la extensión del espacio modelo
            var db = CivilContext.Db;
            Point3d mn = db.Extmin, mx = db.Extmax;
            if (mx.X > mn.X && mx.Y > mn.Y)
            {
                double mw = mx.X - mn.X, mh = mx.Y - mn.Y;
                vp.ViewCenter = new Point2d((mn.X + mx.X) / 2, (mn.Y + mx.Y) / 2);
                vp.ViewHeight = Math.Max(mh, mw * h / w) * 1.05;
            }
            return true;
        }

        /// <summary>Valores de los 10 atributos; si <paramref name="laminaAuto"/>, LAMINA = 01/NN.</summary>
        public static Dictionary<string, string> Valores(IDictionary<string, string> baseValores, int numero, int total, bool laminaAuto)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in baseValores) d[kv.Key.ToUpperInvariant()] = kv.Value;
            if (laminaAuto && numero > 0) d["LAMINA"] = $"{numero:00}/{total:00}";
            return d;
        }
    }
}

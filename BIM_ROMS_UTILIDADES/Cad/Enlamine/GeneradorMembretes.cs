// =====================================================================================
//  12 estilos de membrete × ISO A0–A4 (horizontal y vertical) generados por código.
//  Cada combinación es un bloque con atributos: ROMS_MBR_<estilo>_<formato><H|V>  (p. ej. ROMS_MBR_01_A1H).
//  Columna derecha (de arriba a abajo): ubicación · escala gráfica · cuadro resumen · leyenda · rótulo.
//  Nota técnica: la API .NET de AutoCAD no permite crear parámetros dinámicos (visibilidad, estiramiento);
//  el "estado de visibilidad" se elige con el estilo y el "estiramiento" se resuelve generando el bloque
//  exacto para cada formato. El bloque puede convertirse en dinámico en BEDIT si se desea.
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
    public static class GeneradorMembretes
    {
        public static string NombreBloque(EstiloMembrete e, FormatoIso f) => $"{e.Codigo}_{f.Codigo}";

        /// <summary>Crea (o regenera) la definición del bloque membrete y devuelve su Id.</summary>
        public static ObjectId Definir(Transaction tr, EstiloMembrete e, FormatoIso f, bool regenerar = false)
        {
            string nombre = NombreBloque(e, f);
            var def = CadEnl.Definicion(tr, nombre, regenerar, out bool nueva);
            if (!nueva) return def.ObjectId;
            def.Comments = $"{e.Nombre} · {f} · {Autor.Marca} · {Autor.Firma}";

            CadEnl.CapasModulo(tr); CadEnl.EstilosModulo(tr);
            var capaM = CadEnl.Capa(tr, CapasEnlamine.Membrete);
            var capaMarco = CadEnl.Capa(tr, CapasEnlamine.Marco);
            var stTit = CadEnl.EstiloTexto(tr, e.FuenteTitulo);
            var stTxt = CadEnl.EstiloTexto(tr, e.FuenteTexto);
            double h = DisenoLamina.AlturaBase(f) * (e.Compacto ? 0.8 : 1.0);
            var z = DisenoLamina.Zonas(f);

            void Add(Entity ent, ObjectId capa, short aci = 256)
            {
                ent.LayerId = capa;
                if (aci != 256) ent.Color = Color.FromColorIndex(ColorMethod.ByAci, aci);
                def.AppendEntity(ent); tr.AddNewlyCreatedDBObject(ent, true);
            }
            void Relleno(Caja c, short aci)
            {
                var pl = CadEnl.Rect(c); Add(pl, capaM);
                var ht = new Hatch(); Add(ht, capaM, aci);
                ht.SetHatchPattern(HatchPatternType.PreDefined, "SOLID"); ht.Associative = false;
                ht.AppendLoop(HatchLoopTypes.Outermost, new ObjectIdCollection { pl.ObjectId }); ht.EvaluateHatch(true);
                pl.Erase();
            }
            void Titulo(Caja c, string texto)
            {
                double hb = Math.Min(h * 2.0, c.Alto * 0.9);
                var banda = new Caja(c.X0, c.Y1 - hb, c.X1, c.Y1);
                if (e.RellenoCabeceras) Relleno(banda, e.AciPrincipal);
                Add(CadEnl.Rect(banda), capaM);
                Add(CadEnl.Texto(stTit, texto, banda.Centro, Math.Min(h * 0.95, hb * 0.6), 0, TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid),
                    capaM, e.RellenoCabeceras ? (short)7 : e.AciPrincipal);
            }

            // ---- marco de la lámina
            Add(CadEnl.Rect(0, 0, f.Ancho, f.Alto), capaMarco, 8);                                       // borde de corte
            Add(CadEnl.Rect(f.MarcoX0, f.MarcoY0, f.MarcoX1, f.MarcoY1, e.MarcoDoble ? 0 : 0.5), capaMarco);
            if (e.MarcoDoble) Add(CadEnl.Rect(f.MarcoX0 + 1.5, f.MarcoY0 + 1.5, f.MarcoX1 - 1.5, f.MarcoY1 - 1.5, 0.35), capaMarco);
            // marcas de centrado en el borde
            foreach (var (a, b) in new[] { (new P2(f.Ancho / 2, 0), new P2(f.Ancho / 2, f.MarcoY0)), (new P2(f.Ancho / 2, f.Alto), new P2(f.Ancho / 2, f.MarcoY1)),
                                           (new P2(0, f.Alto / 2), new P2(f.MarcoX0, f.Alto / 2)), (new P2(f.Ancho, f.Alto / 2), new P2(f.MarcoX1, f.Alto / 2)) })
                Add(new Line(CadEnl.P3(a), CadEnl.P3(b)), capaMarco, 8);

            // ---- zonas de información
            foreach (var k in new[] { DisenoLamina.Ubicacion, DisenoLamina.Escala, DisenoLamina.Cuadro, DisenoLamina.Leyenda, DisenoLamina.Rotulo })
                Add(CadEnl.Rect(z[k], 0.35), capaM, e.AciPrincipal);
            Titulo(z[DisenoLamina.Ubicacion], "PLANO DE UBICACIÓN");
            Titulo(z[DisenoLamina.Escala], "ESCALA GRÁFICA");
            Add(CadEnl.Atributo(stTxt, "ESCALA_TXT", "Escala (texto)", "ESC. 1/500", new P2(z[DisenoLamina.Escala].Centro.X, z[DisenoLamina.Escala].Y0 + h * 0.9),
                h * 0.8, TextHorizontalMode.TextCenter), capaM);

            Cuadro(tr, def, e, z[DisenoLamina.Cuadro], h, stTit, stTxt, capaM, Titulo, Add);
            Leyenda(e, z[DisenoLamina.Leyenda], h, stTxt, capaM, Titulo, Add, Relleno);
            Rotulo(e, z[DisenoLamina.Rotulo], h, stTit, stTxt, capaM, Add, Relleno);
            return def.ObjectId;
        }

        static void Cuadro(Transaction tr, BlockTableRecord def, EstiloMembrete e, Caja c, double h, ObjectId stTit, ObjectId stTxt, ObjectId capa,
            Action<Caja, string> titulo, Action<Entity, ObjectId, short> add)
        {
            titulo(c, "CUADRO RESUMEN DE LA POLIGONAL");
            double hb = Math.Min(h * 2.0, c.Alto * 0.9);
            var campos = DisenoLamina.CamposCuadro;
            double fila = (c.Alto - hb) / campos.Length, xm = c.X0 + c.Ancho * 0.52;
            double ht = Math.Min(h * 0.75, fila * 0.55);
            for (int i = 0; i < campos.Length; i++)
            {
                double y1 = c.Y1 - hb - i * fila, y0 = y1 - fila, ym = (y0 + y1) / 2;
                add(new Line(new Point3d(c.X0, y0, 0), new Point3d(c.X1, y0, 0)), capa, (short)256);
                add(CadEnl.Texto(stTxt, campos[i].etiqueta, new P2(c.X0 + 1.5, ym), ht, 0, TextHorizontalMode.TextLeft, TextVerticalMode.TextVerticalMid), capa, (short)256);
                add(CadEnl.Atributo(stTit, campos[i].tag, campos[i].etiqueta, "0.000", new P2(c.X1 - 1.5, ym), ht, TextHorizontalMode.TextRight), capa, (short)256);
            }
            add(new Line(new Point3d(xm, c.Y0, 0), new Point3d(xm, c.Y1 - hb, 0)), capa, (short)256);
        }

        static void Leyenda(EstiloMembrete e, Caja c, double h, ObjectId stTxt, ObjectId capa, Action<Caja, string> titulo,
            Action<Entity, ObjectId, short> add, Action<Caja, short> relleno)
        {
            titulo(c, "LEYENDA");
            double hb = Math.Min(h * 2.0, c.Alto * 0.9);
            var items = new (short aci, string txt)[]
            {
                (7, "Lindero / poligonal"), (1, "Numeración de lotes y vértices"), (3, "Acotación interior"),
                (8, "Grilla UTM (0.13 mm)"), (e.AciPrincipal, "Membrete y cuadros"),
            };
            int filas = items.Length + 1;
            double fila = (c.Alto - hb) / filas, ht = Math.Min(h * 0.7, fila * 0.55), lado = Math.Min(fila * 0.6, h * 1.6);
            for (int i = 0; i < items.Length; i++)
            {
                double ym = c.Y1 - hb - (i + 0.5) * fila;
                relleno(new Caja(c.X0 + 2, ym - lado / 2, c.X0 + 2 + lado * 1.6, ym + lado / 2), items[i].aci);
                add(CadEnl.Texto(stTxt, $"ACI {items[i].aci} · {items[i].txt}", new P2(c.X0 + 4 + lado * 1.6, ym), ht, 0, TextHorizontalMode.TextLeft, TextVerticalMode.TextVerticalMid), capa, (short)256);
            }
            double yc = c.Y0 + fila * 0.5;
            add(CadEnl.Texto(stTxt, "Estilo de ploteo (CTB):", new P2(c.X0 + 2, yc), ht, 0, TextHorizontalMode.TextLeft, TextVerticalMode.TextVerticalMid), capa, (short)256);
            add(CadEnl.Atributo(stTxt, "CTB", "Estilo de ploteo CTB", "monochrome.ctb", new P2(c.X1 - 2, yc), ht, TextHorizontalMode.TextRight), capa, (short)256);
        }

        static void Rotulo(EstiloMembrete e, Caja c, double h, ObjectId stTit, ObjectId stTxt, ObjectId capa,
            Action<Entity, ObjectId, short> add, Action<Caja, short> relleno)
        {
            // Filas: (peso de altura, celdas: tag o constante, fracción de ancho)
            var filas = new List<(double peso, (string tag, double fr)[] celdas)>
            {
                (1.4, new[] { ("#CABECERA", 1.0) }),
                (1.7, new[] { ("PROYECTO", 1.0) }),
                (1.0, new[] { ("PROPIETARIO", 1.0) }),
                (1.0, new[] { ("UBICACION", 1.0) }),
                (1.3, new[] { ("PLANO", 1.0) }),
                (1.0, new[] { ("ESCALA", 0.40), ("FECHA", 0.40), ("REVISION", 0.20) }),
                (1.1, new[] { ("LAMINA", 0.45), ("LAMINA_XY", 0.55) }),
                (1.7, new[] { ("PROFESIONAL", 1.0) }),
                (1.0, new[] { ("CIP", 0.5), ("DIBUJO", 0.5) }),
                (0.8, new[] { ("#CONTACTO", 1.0) }),
            };
            double total = filas.Sum(f => f.peso), y = c.Y1;
            var etiquetas = DisenoLamina.CamposRotulo.ToDictionary(x => x.tag, x => x.etiqueta);
            var defecto = new Dictionary<string, string>
            {
                ["PROYECTO"] = "PROYECTO", ["PROPIETARIO"] = "PROPIETARIO", ["UBICACION"] = "DISTRITO - PROVINCIA - DEPARTAMENTO",
                ["PLANO"] = "PLANO PERIMÉTRICO", ["ESCALA"] = "1/500", ["FECHA"] = DateTime.Today.ToString("dd/MM/yyyy"), ["REVISION"] = "0",
                ["LAMINA"] = "LT-01", ["LAMINA_XY"] = "1 de 1", ["PROFESIONAL"] = Autor.Nombre, ["CIP"] = Autor.Cip, ["DIBUJO"] = Autor.Marca,
            };
            foreach (var (peso, celdas) in filas)
            {
                double alto = c.Alto * peso / total, x = c.X0, y0 = y - alto;
                foreach (var (tag, fr) in celdas)
                {
                    double ancho = c.Ancho * fr; var celda = new Caja(x, y0, x + ancho, y);
                    add(CadEnl.Rect(celda), capa, (short)256);
                    if (tag == "#CABECERA")
                    {
                        if (e.FranjaSuperiorTitulo) relleno(celda.Reducir(0.4), e.AciPrincipal);
                        short col = e.FranjaSuperiorTitulo ? (short)7 : e.AciPrincipal;
                        double xt = celda.X0 + 2;
                        if (e.LogoCirculo)
                        {
                            double r = alto * 0.38; var cc = new P2(celda.X0 + r + 2, celda.Centro.Y);
                            add(new Circle(CadEnl.P3(cc), Vector3d.ZAxis, r), capa, e.AciAcento);
                            add(CadEnl.Texto(stTit, "BR", cc, r * 0.8, 0, TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid), capa, col);
                            xt = cc.X + r + 2;
                        }
                        add(CadEnl.Texto(stTit, Autor.Marca + " | " + Autor.Empresa, new P2(xt, celda.Centro.Y + alto * 0.12), Math.Min(h * 0.95, alto * 0.3), 0,
                            TextHorizontalMode.TextLeft, TextVerticalMode.TextVerticalMid), capa, col);
                        add(CadEnl.Texto(stTxt, Autor.Linea + " · " + e.Nombre.ToUpperInvariant(), new P2(xt, celda.Centro.Y - alto * 0.22), Math.Min(h * 0.6, alto * 0.2), 0,
                            TextHorizontalMode.TextLeft, TextVerticalMode.TextVerticalMid), capa, col);
                    }
                    else if (tag == "#CONTACTO")
                    {
                        add(CadEnl.Texto(stTxt, Autor.Firma + " · " + Autor.Contacto, celda.Centro, Math.Min(h * 0.5, alto * 0.42), 0,
                            TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid, 0.9), capa, (short)256);
                    }
                    else
                    {
                        double he = Math.Min(h * 0.55, alto * 0.24);
                        add(CadEnl.Texto(stTxt, etiquetas[tag] + ":", new P2(celda.X0 + 1.2, y - he * 1.3), he, 0, TextHorizontalMode.TextLeft, TextVerticalMode.TextVerticalMid), capa, e.AciAcento);
                        double hv = Math.Min(h * (tag == "PROYECTO" ? 1.15 : 0.95), alto * 0.36);
                        var centroValor = new P2(celda.X0 + 1.5, (y0 + y - he * 2.2) / 2);
                        if (fr >= 1.0 && tag != "PROFESIONAL")
                            add(CadEnl.AtributoM(tag == "PROYECTO" || tag == "PLANO" ? stTit : stTxt, tag, etiquetas[tag], defecto[tag], centroValor, hv, ancho - 3), capa, (short)256);
                        else
                            add(CadEnl.Atributo(tag == "LAMINA" ? stTit : stTxt, tag, etiquetas[tag], defecto[tag], centroValor, hv), capa, (short)256);
                        if (tag == "PROFESIONAL")
                        {
                            // línea de firma a la derecha
                            double xf = celda.X0 + ancho * 0.58;
                            add(new Line(new Point3d(xf, y0 + alto * 0.22, 0), new Point3d(celda.X1 - 2, y0 + alto * 0.22, 0)), capa, (short)256);
                            add(CadEnl.Texto(stTxt, "FIRMA Y SELLO · " + Autor.Cip, new P2((xf + celda.X1 - 2) / 2, y0 + alto * 0.1), he * 0.9, 0,
                                TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid), capa, (short)256);
                        }
                    }
                    x += ancho;
                }
                y = y0;
            }
        }

        /// <summary>Valores de atributos del membrete y del cuadro resumen.</summary>
        public static Dictionary<string, string> Valores(DatosProyecto d, Metricas m, int escala, string ctb = "monochrome.ctb")
        {
            var v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["PROYECTO"] = d.Proyecto, ["PROPIETARIO"] = d.Propietario,
                ["UBICACION"] = string.IsNullOrWhiteSpace(d.Ubicacion) ? string.Join(" - ", new[] { d.Distrito, d.Provincia, d.Departamento }.Where(s => !string.IsNullOrWhiteSpace(s))) : d.Ubicacion,
                ["PLANO"] = d.Plano, ["ESCALA"] = "1/" + escala, ["ESCALA_TXT"] = "ESC. 1/" + escala, ["FECHA"] = d.Fecha, ["REVISION"] = d.Revision,
                ["LAMINA"] = d.Lamina, ["LAMINA_XY"] = d.LaminaXdeY, ["PROFESIONAL"] = d.Profesional, ["CIP"] = d.Cip, ["DIBUJO"] = d.Dibujo, ["CTB"] = ctb,
            };
            if (m != null)
            {
                v["AREA_M2"] = Fmt.N3Miles(m.Area); v["AREA_HA"] = Fmt.N3(m.AreaHa); v["PERIMETRO"] = Fmt.N3Miles(m.Perimetro);
                v["VERTICES"] = m.NumVertices.ToString(); v["CENTROIDE_E"] = Fmt.N3(m.Centroide.X); v["CENTROIDE_N"] = Fmt.N3(m.Centroide.Y);
                v["DATUM_ZONA"] = $"{d.Datum} / UTM {d.ZonaUtm}S";
                v["FACTOR_K"] = ProyeccionUtm.EsteValido(m.Centroide.X) ? Fmt.N6(ProyeccionUtm.FactorEscala(m.Centroide.X, m.Centroide.Y, d.ZonaUtm)) : "1.000000";
            }
            return v;
        }
    }
}

// =====================================================================================
//  MÓDULO 2 - DISEÑO GEOMÉTRICO HORIZONTAL Y PERALTE (DG-2018)
//  1. Crear alineamiento desde cero (clics en pantalla) o desde una polilínea existente.
//  2. Criterios DG-2018: velocidad, clasificación, orografía, Rmin, espirales, sobreancho, emax.
//  3. Insertar curvas en cada PI (espiral-curva-espiral o circular) cumpliendo la norma,
//     verificarlas y etiquetar el alineamiento con el conjunto de etiquetas de la plantilla.
//  4. Calcular y aplicar las estaciones críticas del peralte.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.Civil;
using Autodesk.Civil.DatabaseServices;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;

namespace VialPeru.Plugin.Modules
{
    /// <summary>Tipo de curva horizontal que se crea en un PI.</summary>
    public enum TipoCurvaPI { EspiralCurvaEspiral, Circular, EspiralEspiral, SinCurva }

    /// <summary>Valores de creación de la curva en un PI (fila de la grilla de PIs).</summary>
    public sealed class CurvaPI
    {
        public int PI { get; set; }
        public TipoCurvaPI Tipo { get; set; } = TipoCurvaPI.EspiralCurvaEspiral;
        /// <summary>Radio (m). 0 = mayor entre Rmín DG-2018 y el radio por defecto.</summary>
        public double Radio { get; set; }
        /// <summary>Longitud de la espiral de entrada (m). 0 = Le mínima DG-2018.</summary>
        public double LeEntrada { get; set; }
        /// <summary>Longitud de la espiral de salida (m). 0 = igual a la de entrada.</summary>
        public double LeSalida { get; set; }
        public double Deflexion { get; set; }      // solo lectura informativa (grados)
        public string CurvaActual { get; set; }    // solo lectura informativa
    }

    /// <summary>Parámetros de diseño que el usuario fija en la pestaña 2.</summary>
    public sealed class ParametrosDisenoHorizontal
    {
        public ClasificacionVia Clasificacion { get; set; } = ClasificacionVia.CarreteraSegundaClase;
        public Orografia Orografia { get; set; } = Orografia.Ondulado;
        public ZonaPeralte Zona { get; set; } = ZonaPeralte.RuralPlanoOnduladoAccidentado;
        public double Velocidad { get; set; } = 60;
        public double AnchoCarril { get; set; } = 3.60;
        public int CarrilesQueGiran { get; set; } = 1;     // carriles entre el eje de giro y el borde
        public int CarrilesTotales { get; set; } = 2;
        public bool UsarEspirales { get; set; } = true;
        /// <summary>Radio a usar en cada PI; 0 = el mayor entre Rmin y <see cref="RadioPorDefecto"/>.</summary>
        public List<double> RadiosPorPI { get; set; } = new List<double>();
        /// <summary>Tipo, radio y espirales por PI (grilla). Si un PI no está aquí se usa el valor por defecto.</summary>
        public List<CurvaPI> CurvasPorPI { get; set; } = new List<CurvaPI>();
        /// <summary>Borra las curvas existentes antes de insertar las nuevas.</summary>
        public bool ReemplazarCurvas { get; set; }
        public double RadioPorDefecto { get; set; } = 0;
        public double PeralteMaximo(DG2018 n) => n.PeralteMaximo(Zona);
    }

    /// <summary>Fila de la tabla de verificación de curvas (se muestra en el DataGridView y se exporta).</summary>
    public sealed class FilaCurva
    {
        public int PI { get; set; }
        public string Tipo { get; set; }
        public double ProgresivaPI { get; set; }
        public double Inicio { get; set; }        // TS o PC
        public double InicioCircular { get; set; } // SC o PC
        public double FinCircular { get; set; }    // CS o PT
        public double Fin { get; set; }           // ST o PT
        public double Radio { get; set; }
        public double RadioMinimo { get; set; }
        public double LongEspiral { get; set; }
        public double LongEspiralMinima { get; set; }
        public double Peralte { get; set; }
        public double Sobreancho { get; set; }
        public bool GiroDerecha { get; set; }
        public bool Cumple { get; set; }
        public string Observaciones { get; set; }
    }

    public static class modAlineamientoDG2018
    {
        private static readonly DG2018 Norma = DG2018.Cargar();
        public static DG2018 Normativa => Norma;

        // ---------------------------------------------------------------------------
        //  1. Creación del alineamiento
        // ---------------------------------------------------------------------------

        /// <summary>Opciones del cuadro "Create Alignment - Layout" de Civil 3D.</summary>
        public sealed class OpcionesAlineamiento
        {
            /// <summary>Admite el contador de Civil 3D "&lt;[Next Counter(CP)]&gt;" o "{n}".</summary>
            public string Nombre { get; set; } = "EJE PRINCIPAL";
            public AlignmentType Tipo { get; set; } = AlignmentType.Centerline;
            public string Descripcion { get; set; } = "";
            public double ProgresivaInicial { get; set; }
            /// <summary>Vacío o "&lt;Ninguno&gt;" = sin sitio.</summary>
            public string Sitio { get; set; } = "";
            public string Estilo { get; set; } = "";
            public string Capa { get; set; } = "C-ALIN-EJE";
            public string ConjuntoEtiquetas { get; set; } = "";
            public bool UsarVelocidad { get; set; } = true;
            public double Velocidad { get; set; }
            public bool UsarCriterios { get; set; }
            public string ArchivoCriterios { get; set; } = "";
            public bool UsarVerificaciones { get; set; }
        }

        public const string SinSitio = "<Ninguno>";
        public static readonly string[] Tipos = { "Centerline (eje)", "Offset", "Curb Return (borde de giro)", "Miscellaneous / Utility (varios)", "Rail (ferroviario)" };
        public static AlignmentType TipoDeIndice(int i) => i switch
        {
            1 => AlignmentType.Offset, 2 => AlignmentType.CurbReturn, 3 => AlignmentType.Utility, 4 => AlignmentType.Rail, _ => AlignmentType.Centerline,
        };

        public static List<string> Sitios() => CivilContext.Ejecutar("Listar sitios", tr =>
        {
            var r = new List<string> { SinSitio };
            foreach (ObjectId id in CivilContext.CivDoc.GetSiteIds()) r.Add(tr.Abrir<Site>(id).Name);
            return r;
        });

        /// <summary>Busca el archivo de criterios de diseño métrico que instala Civil 3D (ProgramData\Autodesk\C3D 20xx\...).</summary>
        public static string ArchivoCriteriosPorDefecto()
        {
            try
            {
                string raiz = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Autodesk");
                if (!Directory.Exists(raiz)) return "";
                foreach (var c3d in Directory.GetDirectories(raiz, "C3D*").OrderByDescending(x => x))
                    foreach (var f in Directory.GetFiles(c3d, "*.xml", SearchOption.AllDirectories))
                        if (f.IndexOf("Corridor Design Standards", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            f.IndexOf("Metric", StringComparison.OrdinalIgnoreCase) >= 0) return f;
            }
            catch { }
            return "";
        }

        private static string ResolverNombre(Transaction tr, string plantilla)
        {
            plantilla = string.IsNullOrWhiteSpace(plantilla) ? "Alineamiento - {n}" : plantilla.Trim();
            plantilla = System.Text.RegularExpressions.Regex.Replace(plantilla, @"<\[\s*Next Counter[^\]]*\]>", "{n}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!plantilla.Contains("{n}")) return NombreLibre(tr, plantilla);
            var usados = new HashSet<string>(CivilContext.CivDoc.GetAlignmentIds().Cast<ObjectId>()
                .Select(id => tr.Abrir<Alignment>(id).Name), StringComparer.OrdinalIgnoreCase);
            for (int n = 1; ; n++) { string x = plantilla.Replace("{n}", n.ToString(CultureInfo.InvariantCulture)); if (!usados.Contains(x)) return x; }
        }

        /// <summary>Crea el alineamiento vacío con todas las opciones del cuadro Create Alignment.</summary>
        private static ObjectId CrearVacio(Transaction tr, OpcionesAlineamiento op, ConfiguracionEstilos estilos, out string nombre)
        {
            var st = CivilContext.CivDoc.Styles;
            nombre = ResolverNombre(tr, op.Nombre);
            ObjectId sitio = ObjectId.Null;
            if (!string.IsNullOrWhiteSpace(op.Sitio) && op.Sitio != SinSitio)
                foreach (ObjectId sid in CivilContext.CivDoc.GetSiteIds())
                    if (string.Equals(tr.Abrir<Site>(sid).Name, op.Sitio, StringComparison.OrdinalIgnoreCase)) { sitio = sid; break; }
            ObjectId capa = CivilContext.Capa(tr, string.IsNullOrWhiteSpace(op.Capa) ? "C-ALIN-EJE" : op.Capa.Trim(), 1);
            ObjectId estilo = string.IsNullOrWhiteSpace(op.Estilo) ? estilos.Id(tr, CategoriaEstilo.Alineamiento)
                                                                  : CivilContext.EstiloPorNombre(tr, st.AlignmentStyles, op.Estilo);
            ObjectId etiq = string.IsNullOrWhiteSpace(op.ConjuntoEtiquetas) ? estilos.Id(tr, CategoriaEstilo.ConjuntoEtiquetasAlineamiento)
                                                                           : CivilContext.EstiloPorNombre(tr, st.LabelSetStyles.AlignmentLabelSetStyles, op.ConjuntoEtiquetas);
            return Alignment.Create(CivilContext.CivDoc, nombre, sitio, capa, estilo, etiq, op.Tipo);
        }

        /// <summary>Progresiva inicial, descripción, velocidad de diseño y criterios (pestaña Design Criteria).</summary>
        private static void Completar(Transaction tr, ObjectId id, OpcionesAlineamiento op)
        {
            var al = tr.Abrir<Alignment>(id, OpenMode.ForWrite);
            if (!string.IsNullOrWhiteSpace(op.Descripcion)) al.Description = op.Descripcion;
            try { al.ReferencePointStation = op.ProgresivaInicial; }
            catch (Exception ex) { Log.Info("Progresiva inicial: " + ex.Message); }
            if (op.UsarVelocidad && op.Velocidad > 0)
                try { al.UseDesignSpeed = true; al.DesignSpeeds.Add(al.StartingStation, op.Velocidad); }
                catch (Exception ex) { Log.Info("Velocidad de diseño: " + ex.Message); }
            if (op.UsarCriterios)
            {
                if (File.Exists(op.ArchivoCriterios))
                    try { al.CriteriaFileName = op.ArchivoCriterios; al.UseDesignCriteriaFile = true; }
                    catch (Exception ex) { Log.Info("Archivo de criterios: " + ex.Message); }
                else Log.Info("No se encontró el archivo de criterios de diseño: " + op.ArchivoCriterios);
                try { al.UseDesignCheckSet = op.UsarVerificaciones; } catch (Exception ex) { Log.Info("Conjunto de verificaciones: " + ex.Message); }
            }
        }

        private static string TextoTipo(AlignmentType t) => t switch
        {
            AlignmentType.Offset => "Offset", AlignmentType.CurbReturn => "Curb Return", AlignmentType.Utility => "Miscellaneous", AlignmentType.Rail => "Rail", _ => "Centerline",
        };

        /// <summary>Crea el alineamiento a partir de una polilínea y luego inserta las curvas DG-2018.</summary>
        public static ObjectId CrearDesdePolilinea(ObjectId polilineaId, OpcionesAlineamiento op, ConfiguracionEstilos estilos, ParametrosDisenoHorizontal par)
        {
            string nombre = op.Nombre;
            ObjectId id = CivilContext.Ejecutar("Crear alineamiento desde polilínea", tr =>
            {
                ObjectId aid;
                if (op.Tipo == AlignmentType.Centerline)
                {
                    // Conserva los arcos que tenga la polilínea
                    var po = new PolylineOptions { PlineId = polilineaId, AddCurvesBetweenTangents = false, EraseExistingEntities = false };
                    var st = CivilContext.CivDoc.Styles;
                    nombre = ResolverNombre(tr, op.Nombre);
                    ObjectId capa = CivilContext.Capa(tr, string.IsNullOrWhiteSpace(op.Capa) ? "C-ALIN-EJE" : op.Capa.Trim(), 1);
                    ObjectId estilo = string.IsNullOrWhiteSpace(op.Estilo) ? estilos.Id(tr, CategoriaEstilo.Alineamiento) : CivilContext.EstiloPorNombre(tr, st.AlignmentStyles, op.Estilo);
                    ObjectId etiq = string.IsNullOrWhiteSpace(op.ConjuntoEtiquetas) ? estilos.Id(tr, CategoriaEstilo.ConjuntoEtiquetasAlineamiento)
                                                                                   : CivilContext.EstiloPorNombre(tr, st.LabelSetStyles.AlignmentLabelSetStyles, op.ConjuntoEtiquetas);
                    ObjectId sitio = ObjectId.Null;
                    if (!string.IsNullOrWhiteSpace(op.Sitio) && op.Sitio != SinSitio)
                        foreach (ObjectId sid in CivilContext.CivDoc.GetSiteIds())
                            if (string.Equals(tr.Abrir<Site>(sid).Name, op.Sitio, StringComparison.OrdinalIgnoreCase)) { sitio = sid; break; }
                    aid = Alignment.Create(CivilContext.CivDoc, po, nombre, sitio, capa, estilo, etiq);
                }
                else
                {
                    // Otros tipos: tangentes por los vértices de la polilínea
                    var pts = VerticesPolilinea(tr, polilineaId);
                    if (pts.Count < 2) throw new InvalidOperationException("La polilínea necesita al menos 2 vértices.");
                    aid = CrearVacio(tr, op, estilos, out nombre);
                    var al = tr.Abrir<Alignment>(aid, OpenMode.ForWrite);
                    int previo = -1;
                    for (int i = 0; i < pts.Count - 1; i++)
                        previo = (previo < 0 ? al.Entities.AddFixedLine(pts[i], pts[i + 1]) : al.Entities.AddFixedLine(previo, pts[i], pts[i + 1])).EntityId;
                }
                Completar(tr, aid, op);
                return aid;
            });
            InsertarCurvas(id, par);
            Log.Info($"Alineamiento '{nombre}' ({TextoTipo(op.Tipo)}) creado desde la polilínea, progresiva inicial {op.ProgresivaInicial:0.000}.");
            return id;
        }

        private static List<Point3d> VerticesPolilinea(Transaction tr, ObjectId id)
        {
            var r = new List<Point3d>();
            switch (tr.GetObject(id, OpenMode.ForRead))
            {
                case Autodesk.AutoCAD.DatabaseServices.Polyline pl:
                    for (int i = 0; i < pl.NumberOfVertices; i++) r.Add(pl.GetPoint3dAt(i));
                    if (pl.Closed) r.Add(pl.GetPoint3dAt(0));
                    break;
                case Polyline2d p2: foreach (ObjectId v in p2) r.Add(((Vertex2d)tr.GetObject(v, OpenMode.ForRead)).Position); break;
                case Polyline3d p3: foreach (ObjectId v in p3) r.Add(((PolylineVertex3d)tr.GetObject(v, OpenMode.ForRead)).Position); break;
                default: throw new InvalidOperationException("Seleccione una polilínea.");
            }
            return r;
        }

        /// <summary>Pide los PI en pantalla (Enter para terminar), crea las tangentes y luego las curvas.</summary>
        public static ObjectId CrearDesdeCero(OpcionesAlineamiento op, ConfiguracionEstilos estilos, ParametrosDisenoHorizontal par, bool sinCurvas = false)
        {
            var ed = CivilContext.Ed;
            var pts = new List<Point3d>();
            var r = ed.GetPoint(new PromptPointOptions("\nPunto de inicio del alineamiento: "));
            if (r.Status != PromptStatus.OK) return ObjectId.Null;
            pts.Add(r.Value);
            while (true)
            {
                var o = new PromptPointOptions($"\nSiguiente PI ({pts.Count}) o Enter para terminar: ")
                { UseBasePoint = true, BasePoint = pts[^1], AllowNone = true };
                var rr = ed.GetPoint(o);
                if (rr.Status != PromptStatus.OK) break;
                pts.Add(rr.Value);
            }
            if (pts.Count < 2) { Log.Info("Se necesitan al menos 2 puntos."); return ObjectId.Null; }

            string nombre = op.Nombre;
            ObjectId id = CivilContext.Ejecutar("Crear alineamiento", tr =>
            {
                ObjectId aid = CrearVacio(tr, op, estilos, out nombre);
                var al = tr.Abrir<Alignment>(aid, OpenMode.ForWrite);
                int previo = -1;
                for (int i = 0; i < pts.Count - 1; i++)
                    previo = (previo < 0 ? al.Entities.AddFixedLine(pts[i], pts[i + 1]) : al.Entities.AddFixedLine(previo, pts[i], pts[i + 1])).EntityId;
                Completar(tr, aid, op);
                return aid;
            });
            if (!sinCurvas) InsertarCurvas(id, par);
            Log.Info($"Alineamiento '{nombre}' ({TextoTipo(op.Tipo)}) creado con {pts.Count - 2} PI.");
            return id;
        }

        /// <summary>Compatibilidad: crea un eje (Centerline) con el nombre indicado.</summary>
        public static ObjectId CrearDesdeCero(string nombre, ConfiguracionEstilos estilos, ParametrosDisenoHorizontal par, bool sinCurvas = false)
            => CrearDesdeCero(new OpcionesAlineamiento { Nombre = nombre, Velocidad = par?.Velocidad ?? 0 }, estilos, par, sinCurvas);

        // ---------------------------------------------------------------------------
        //  2 y 3. Curvas en los PI según DG-2018
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Inserta una curva en cada PI (entre dos tangentes consecutivas): espiral-curva-espiral
        /// con longitud de espiral ≥ mínima DG-2018, o curva circular si no se usan espirales.
        /// Si la tangente no alcanza, intenta con la curva circular y lo registra.
        /// </summary>
        public static int InsertarCurvas(ObjectId alineamientoId, ParametrosDisenoHorizontal par)
        {
            return CivilContext.Ejecutar("Insertar curvas DG-2018", tr =>
            {
                var al = tr.Abrir<Alignment>(alineamientoId, OpenMode.ForWrite);
                double v = par.Velocidad, emax = par.PeralteMaximo(Norma);
                double rmin = Norma.RadioMinimo(v, emax);

                // Velocidad de diseño (requisito de Civil 3D para el peralte).
                if (al.DesignSpeeds.Count == 0) al.DesignSpeeds.Add(al.StartingStation, v);

                if (par.ReemplazarCurvas)
                {
                    int borradas = 0;
                    for (int i = al.Entities.Count - 1; i >= 0; i--)
                    {
                        AlignmentEntity e = al.Entities.GetEntityByOrder(i);
                        if (e.EntityType == AlignmentEntityType.Line) continue;
                        try { al.Entities.Remove(e); borradas++; }
                        catch (Exception ex) { Log.Info($"No se pudo borrar una curva existente: {ex.Message}"); }
                    }
                    if (borradas > 0) Log.Info($"{borradas} curvas existentes borradas.");
                }

                // Pares de tangentes consecutivas (se capturan antes de modificar el alineamiento).
                var tangentes = new List<AlignmentLine>();
                for (int i = 0; i < al.Entities.Count; i++)
                    if (al.Entities.GetEntityByOrder(i) is AlignmentLine ln) tangentes.Add(ln);

                int creadas = 0;
                for (int i = 0; i < tangentes.Count - 1; i++)
                {
                    AlignmentLine a = tangentes[i], b = tangentes[i + 1];
                    if (a.EntityAfter != b.EntityId) continue;   // ya hay una curva entre ellas
                    CurvaPI c = par.CurvasPorPI.FirstOrDefault(x => x.PI == i + 1) ?? new CurvaPI
                    {
                        PI = i + 1,
                        Tipo = par.UsarEspirales ? TipoCurvaPI.EspiralCurvaEspiral : TipoCurvaPI.Circular,
                        Radio = i < par.RadiosPorPI.Count ? par.RadiosPorPI[i] : 0
                    };
                    if (c.Tipo == TipoCurvaPI.SinCurva) { Log.Info($"PI {c.PI}: sin curva (indicado en la grilla)."); continue; }
                    double radio = c.Radio > 0 ? c.Radio : Math.Max(rmin, par.RadioPorDefecto);
                    if (radio < rmin) Log.Info($"PI {c.PI}: R = {radio:F1} m es menor que Rmín = {rmin:F0} m (DG-2018). Se respeta el valor indicado, pero no cumple.");
                    double p = Norma.PeralteDiseno(v, radio, emax);
                    double leMin = Norma.EspiralMinima(v, radio, p, par.AnchoCarril * par.CarrilesQueGiran).L;
                    double le1 = c.LeEntrada > 0 ? c.LeEntrada : leMin;
                    double le2 = c.LeSalida > 0 ? c.LeSalida : le1;
                    try
                    {
                        switch (c.Tipo)
                        {
                            case TipoCurvaPI.EspiralCurvaEspiral:
                                al.Entities.AddFreeSCS(a.EntityId, b.EntityId, le1, le2, SpiralParamType.Length, radio, false, SpiralType.Clothoid);
                                Log.Info($"PI {c.PI}: espiral-curva-espiral R = {radio:F1} m, Le = {le1:F1} / {le2:F1} m, p = {p:F1}%.");
                                break;
                            case TipoCurvaPI.EspiralEspiral:
                                al.Entities.AddFreeSSBetweenTangents(a.EntityId, b.EntityId, le1, le2, SpiralParamType.Length, false, SpiralType.Clothoid);
                                Log.Info($"PI {c.PI}: espiral-espiral Le = {le1:F1} / {le2:F1} m.");
                                break;
                            default:
                                al.Entities.AddFreeCurve(a.EntityId, b.EntityId, radio, CurveParamType.Radius, false, CurveType.Compound);
                                Log.Info($"PI {c.PI}: curva circular R = {radio:F1} m, p = {p:F1}%.");
                                break;
                        }
                        creadas++;
                    }
                    catch (Exception ex)
                    {
                        Log.Info($"PI {c.PI}: no cabe la curva {c.Tipo} ({ex.Message}). Se intenta curva circular R = {radio:F1} m.");
                        try { al.Entities.AddFreeCurve(a.EntityId, b.EntityId, radio, CurveParamType.Radius, false, CurveType.Compound); creadas++; }
                        catch (Exception ex2) { Log.Info($"PI {c.PI}: tampoco cabe la curva circular ({ex2.Message}). Reduzca el radio o alargue las tangentes."); }
                    }
                }
                Log.Info($"{creadas} curvas insertadas.");
                return creadas;
            });
        }

        /// <summary>
        /// Lee los PI del alineamiento (uno por cada par de tangentes consecutivas) con su deflexión,
        /// la curva que ya tiene y valores de creación sugeridos (Rmín y Le mín DG-2018).
        /// </summary>
        public static List<CurvaPI> LeerPIs(ObjectId alineamientoId, ParametrosDisenoHorizontal par)
        {
            return CivilContext.Ejecutar("Leer PIs", tr =>
            {
                var al = tr.Abrir<Alignment>(alineamientoId);
                double v = par.Velocidad, emax = par.PeralteMaximo(Norma);
                double rmin = Math.Max(Norma.RadioMinimo(v, emax), par.RadioPorDefecto);
                double p = Norma.PeralteDiseno(v, rmin, emax);
                double le = Norma.EspiralMinima(v, rmin, p, par.AnchoCarril * par.CarrilesQueGiran).L;

                var tang = new List<AlignmentLine>();
                var entre = new List<string>();
                for (int i = 0; i < al.Entities.Count; i++)
                {
                    var e = al.Entities.GetEntityByOrder(i);
                    if (e is AlignmentLine ln) { tang.Add(ln); entre.Add(null); }
                    else if (entre.Count > 0) entre[^1] = e.EntityType.ToString();
                }
                var lista = new List<CurvaPI>();
                for (int i = 0; i < tang.Count - 1; i++)
                {
                    Vector2d d1 = tang[i].EndPoint - tang[i].StartPoint, d2 = tang[i + 1].EndPoint - tang[i + 1].StartPoint;
                    double defl = Math.Abs(d1.GetAngleTo(d2)) * 180.0 / Math.PI;
                    lista.Add(new CurvaPI
                    {
                        PI = i + 1,
                        Tipo = par.UsarEspirales ? TipoCurvaPI.EspiralCurvaEspiral : TipoCurvaPI.Circular,
                        Radio = Math.Ceiling(rmin),
                        LeEntrada = par.UsarEspirales ? Math.Ceiling(le) : 0,
                        LeSalida = par.UsarEspirales ? Math.Ceiling(le) : 0,
                        Deflexion = Math.Round(defl, 4),
                        CurvaActual = entre[i] ?? "Ninguna"
                    });
                }
                Log.Info($"{lista.Count} PI leídos del alineamiento (Rmín {rmin:F0} m, Le mín {le:F0} m).");
                return lista;
            });
        }

        // ---------------------------------------------------------------------------
        //  Offsets, estilos y etiquetas
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Crea alineamientos desplazados (offsets) a la izquierda y a la derecha del eje.
        /// Las distancias se dan en metros (positivas); a la izquierda se aplican con signo negativo.
        /// </summary>
        public static int CrearOffsets(ObjectId alineamientoId, IEnumerable<double> izquierda, IEnumerable<double> derecha, string estiloOffset)
        {
            return CivilContext.Ejecutar("Offsets de alineamiento", tr =>
            {
                var al = tr.Abrir<Alignment>(alineamientoId);
                ObjectId estilo = CivilContext.EstiloPorNombre(tr, CivilContext.CivDoc.Styles.AlignmentStyles, estiloOffset);
                var nombres = new HashSet<string>(CivilContext.CivDoc.GetAlignmentIds().Cast<ObjectId>()
                    .Select(id => tr.Abrir<Alignment>(id).Name), StringComparer.OrdinalIgnoreCase);
                int n = 0;
                foreach (var (lado, dist) in izquierda.Select(d => ("IZQ", -Math.Abs(d))).Concat(derecha.Select(d => ("DER", Math.Abs(d)))))
                {
                    if (Math.Abs(dist) < 1e-6) continue;
                    string nombre = CivilContext.NombreUnico($"{al.Name} - {lado} {Math.Abs(dist):0.00}", nombres.Contains);
                    try
                    {
                        Alignment.CreateOffsetAlignment(nombre, alineamientoId, dist, estilo);
                        nombres.Add(nombre);
                        n++;
                        Log.Info($"Offset '{nombre}' creado ({dist:+0.00;-0.00} m).");
                    }
                    catch (Exception ex) { Log.Info($"Offset {lado} {Math.Abs(dist):0.00} m: {ex.Message}"); }
                }
                return n;
            });
        }

        /// <summary>Cambia el estilo del alineamiento y, si se indica, aplica un conjunto de etiquetas.</summary>
        public static void AplicarEstilo(ObjectId alineamientoId, string estilo, string conjuntoEtiquetas)
        {
            CivilContext.Ejecutar("Estilo de alineamiento", tr =>
            {
                var al = tr.Abrir<Alignment>(alineamientoId, OpenMode.ForWrite);
                var st = CivilContext.CivDoc.Styles;
                if (!string.IsNullOrWhiteSpace(estilo)) al.StyleId = CivilContext.EstiloPorNombre(tr, st.AlignmentStyles, estilo);
                if (!string.IsNullOrWhiteSpace(conjuntoEtiquetas))
                    al.ImportLabelSet(CivilContext.EstiloPorNombre(tr, st.LabelSetStyles.AlignmentLabelSetStyles, conjuntoEtiquetas));
                Log.Info($"Alineamiento '{al.Name}': estilo '{estilo}'" + (string.IsNullOrWhiteSpace(conjuntoEtiquetas) ? "." : $", etiquetas '{conjuntoEtiquetas}'."));
            });
        }

        /// <summary>Handle del objeto (para preseleccionarlo antes de un comando de Civil 3D).</summary>
        public static string Handle(ObjectId id) => CivilContext.Ejecutar("Handle", tr => tr.GetObject(id, OpenMode.ForRead).Handle.ToString());

        /// <summary>Lee las curvas del alineamiento y las verifica contra el DG-2018.</summary>
        public static List<FilaCurva> VerificarAlineamiento(ObjectId alineamientoId, ParametrosDisenoHorizontal par)
        {
            return CivilContext.Ejecutar("Verificar alineamiento", tr =>
            {
                var al = tr.Abrir<Alignment>(alineamientoId);
                var filas = new List<FilaCurva>();
                double v = par.Velocidad, emax = par.PeralteMaximo(Norma);
                int nro = 0;
                for (int i = 0; i < al.Entities.Count; i++)
                {
                    AlignmentEntity e = al.Entities.GetEntityByOrder(i);
                    FilaCurva f = null;
                    if (e.EntityType == AlignmentEntityType.Arc && e[0] is AlignmentSubEntityArc arc)
                    {
                        f = new FilaCurva
                        {
                            Tipo = "Circular", ProgresivaPI = arc.PIStation, Radio = arc.Radius, GiroDerecha = arc.Clockwise,
                            Inicio = arc.StartStation, InicioCircular = arc.StartStation, FinCircular = arc.EndStation, Fin = arc.EndStation
                        };
                    }
                    else if (e.EntityType == AlignmentEntityType.SpiralCurveSpiral && e.SubEntityCount == 3 && e[1] is AlignmentSubEntityArc sarc)
                    {
                        f = new FilaCurva
                        {
                            Tipo = "Espiral-Circular-Espiral", ProgresivaPI = sarc.PIStation, Radio = sarc.Radius, GiroDerecha = sarc.Clockwise,
                            Inicio = e[0].StartStation, InicioCircular = e[1].StartStation, FinCircular = e[1].EndStation, Fin = e[2].EndStation,
                            LongEspiral = e[0].Length
                        };
                    }
                    if (f == null) continue;
                    f.PI = ++nro;
                    var res = Norma.VerificarCurva(v, f.Radio, emax, par.AnchoCarril, par.CarrilesQueGiran, par.CarrilesTotales, f.LongEspiral > 0);
                    f.RadioMinimo = res.RadioMinimo; f.Peralte = res.Peralte; f.Sobreancho = res.Sobreancho;
                    f.LongEspiralMinima = res.LongitudEspiralMinima;
                    var obs = new List<string>(res.Observaciones);
                    bool cumpleEspiral = f.LongEspiral <= 0 || f.LongEspiral + 1e-3 >= f.LongEspiralMinima;
                    if (!cumpleEspiral) obs.Add($"Le = {f.LongEspiral:F1} m < Le mín = {f.LongEspiralMinima:F1} m.");
                    if (f.LongEspiral <= 0 && par.UsarEspirales) obs.Add("Curva sin espirales de transición.");
                    f.Cumple = res.CumpleRadio && cumpleEspiral;
                    f.Observaciones = string.Join(" ", obs);
                    filas.Add(f);
                }
                Log.Info($"Verificación DG-2018: {filas.Count(x => x.Cumple)} de {filas.Count} curvas cumplen.");
                return filas;
            });
        }

        /// <summary>Exporta la tabla de verificación a CSV (separador ';' para Excel en español).</summary>
        public static void ExportarVerificacion(IEnumerable<FilaCurva> filas, string archivo)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("PI;Tipo;Prog PI;Inicio (TS/PC);SC;CS;Fin (ST/PT);R (m);Rmin (m);Le (m);Le min (m);Peralte (%);Sobreancho (m);Giro;Cumple;Observaciones\n");
            foreach (var f in filas)
                sb.AppendLine(string.Join(";", f.PI, f.Tipo, f.ProgresivaPI.ToString("F3", ci), f.Inicio.ToString("F3", ci),
                    f.InicioCircular.ToString("F3", ci), f.FinCircular.ToString("F3", ci), f.Fin.ToString("F3", ci),
                    f.Radio.ToString("F2", ci), f.RadioMinimo.ToString("F0", ci), f.LongEspiral.ToString("F2", ci),
                    f.LongEspiralMinima.ToString("F2", ci), f.Peralte.ToString("F1", ci), f.Sobreancho.ToString("F2", ci),
                    f.GiroDerecha ? "Derecha" : "Izquierda", f.Cumple ? "SÍ" : "NO", f.Observaciones));
            File.WriteAllText(archivo, sb.ToString(), new UTF8Encoding(true));
            Log.Info($"Verificación exportada a {archivo}.");
        }

        /// <summary>Aplica el conjunto de etiquetas (progresivas, PC, PT, PI, TS, SC, CS, ST) elegido en la pestaña 0.</summary>
        public static void EtiquetarAlineamiento(ObjectId alineamientoId, ConfiguracionEstilos estilos)
        {
            CivilContext.Ejecutar("Etiquetar alineamiento", tr =>
            {
                var al = tr.Abrir<Alignment>(alineamientoId, OpenMode.ForWrite);
                ObjectId set = estilos.Id(tr, CategoriaEstilo.ConjuntoEtiquetasAlineamiento);
                if (set.IsNull) { Log.Info("La plantilla no tiene conjuntos de etiquetas de alineamiento."); return; }
                al.ImportLabelSet(set);
                Log.Info("Etiquetas de alineamiento aplicadas.");
            });
        }

        // ---------------------------------------------------------------------------
        //  4. Peralte
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Calcula con el DG-2018 las estaciones críticas de peralte de cada curva y las escribe
        /// en el alineamiento (reemplaza las existentes). Devuelve las estaciones aplicadas.
        /// </summary>
        public static List<EstacionPeralte> AplicarPeralte(ObjectId alineamientoId, ParametrosDisenoHorizontal par)
        {
            var curvas = VerificarAlineamiento(alineamientoId, par);
            double b = par.AnchoCarril * par.CarrilesQueGiran;
            var todas = new List<EstacionPeralte>();
            foreach (var c in curvas)
                todas.AddRange(Norma.EstacionesPeralte(par.Velocidad, c.Peralte, b, c.Inicio, c.InicioCircular, c.FinCircular, c.Fin, c.GiroDerecha));

            CivilContext.Ejecutar("Aplicar peralte", tr =>
            {
                var al = tr.Abrir<Alignment>(alineamientoId, OpenMode.ForWrite);
                if (al.DesignSpeeds.Count == 0) al.DesignSpeeds.Add(al.StartingStation, par.Velocidad);
                var col = al.SuperelevationCriticalStations;
                for (int i = col.Count - 1; i >= 0; i--)
                {
                    try { col.RemoveAt(i); } catch { /* las estaciones de inicio/fin del alineamiento no se pueden borrar */ }
                }
                int aplicadas = 0;
                foreach (var e in todas)
                {
                    if (e.Progresiva <= al.StartingStation || e.Progresiva >= al.EndingStation) continue;
                    var tipo = (SuperelevationCriticalStationType)Enum.Parse(typeof(SuperelevationCriticalStationType), e.Tipo);
                    try
                    {
                        col.Add(e.Progresiva, tipo, SuperelevationAttainmentRegionType.AutoAttainmentRegionType);
                        SuperelevationCriticalStation cs = col.GetCriticalStationAt(e.Progresiva, 0.001);
                        // Pendientes en decimales (−0.02 = 2% cayendo hacia el borde).
                        foreach (var (seg, pend) in new[]
                        {
                            (SuperelevationCrossSegmentType.LeftInLaneCrossSlope, e.PendienteIzquierda),
                            (SuperelevationCrossSegmentType.LeftOutLaneCrossSlope, e.PendienteIzquierda),
                            (SuperelevationCrossSegmentType.RightInLaneCrossSlope, e.PendienteDerecha),
                            (SuperelevationCrossSegmentType.RightOutLaneCrossSlope, e.PendienteDerecha),
                        })
                        {
                            try { cs.SetSlope(seg, pend / 100.0); } catch { /* segmento no aplicable a este tipo de sección */ }
                        }
                        aplicadas++;
                    }
                    catch (Exception ex) { Log.Info($"Peralte en {e.Progresiva:F2} ({e.Tipo}): {ex.Message}"); }
                }
                Log.Info($"Peralte DG-2018: {aplicadas} estaciones críticas aplicadas en {curvas.Count} curvas.");
            });
            return todas;
        }

        /// <summary>Devuelve el nombre si no existe otro alineamiento con ese nombre; si existe, agrega " (2)", " (3)"...</summary>
        public static string NombreLibre(Transaction tr, string nombre)
        {
            var usados = new HashSet<string>(CivilContext.CivDoc.GetAlignmentIds().Cast<ObjectId>()
                .Select(id => tr.Abrir<Alignment>(id).Name), StringComparer.OrdinalIgnoreCase);
            return CivilContext.NombreUnico(nombre, usados.Contains);
        }

        public static List<ItemEstilo> Alineamientos()
        {
            return CivilContext.Ejecutar("Listar alineamientos", tr =>
                CivilContext.CivDoc.GetAlignmentIds().Cast<ObjectId>()
                    .Select(id => new ItemEstilo(tr.Abrir<Alignment>(id).Name, id)).OrderBy(x => x.Nombre).ToList());
        }
    }
}

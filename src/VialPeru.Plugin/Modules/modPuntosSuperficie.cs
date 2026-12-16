// =====================================================================================
//  MÓDULO 1 - PUNTOS COGO Y SUPERFICIE TOPOGRÁFICA
//  1. Importar puntos (PNEZD / PENZD / CSV / TXT) a un grupo y exportar un grupo a CSV/TXT.
//  2. Crear la superficie TIN desde un grupo de puntos con el estilo elegido.
//  3. Limpieza de triangulación: longitud máxima de triángulo automática + contorno
//     envolvente (shrinkwrap) extraído del propio TIN y aplicado como borde exterior.
//  4. Etiquetado automático de curvas de nivel mayores y menores.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.Civil;
using Autodesk.Civil.DatabaseServices;
using Autodesk.Civil.DatabaseServices.Styles;
using VialPeru.Plugin.Core;
using Entity = Autodesk.AutoCAD.DatabaseServices.Entity;

namespace VialPeru.Plugin.Modules
{
    public static class modPuntosSuperficie
    {
        // ---------------------------------------------------------------------------
        //  1. Importación / exportación de puntos
        // ---------------------------------------------------------------------------

        /// <summary>Formatos de archivo de puntos disponibles en el dibujo (para el ComboBox).</summary>
        public static List<string> FormatosPuntos()
        {
            return CivilContext.Ejecutar("Listar formatos de puntos", tr =>
                PointFileFormatCollection.GetPointFileFormats(CivilContext.Db).Cast<PointFileFormat>()
                    .Select(f => f.Name).OrderBy(n => n).ToList());
        }

        /// <summary>
        /// Importa el archivo al grupo de puntos indicado (lo crea si no existe).
        /// <paramref name="formato"/> es el nombre exacto del formato de Civil 3D,
        /// por ejemplo "PNEZD (comma delimited)" o "PENZD (space delimited)".
        /// </summary>
        public static int ImportarPuntos(string archivo, string formato, string grupo, ConfiguracionEstilos estilos)
        {
            if (!File.Exists(archivo)) throw new FileNotFoundException("No existe el archivo de puntos.", archivo);
            return CivilContext.Ejecutar("Importar puntos", tr =>
            {
                var civ = CivilContext.CivDoc;
                PointFileFormat fmt = PointFileFormatCollection.GetPointFileFormats(CivilContext.Db)[formato];
                ObjectId grupoId = ObtenerOCrearGrupo(tr, grupo);
                // ImportPoints(archivo, formato, elevaciónAjustada, transformarCoordenadas, expandirCoordenadas, grupo)
                int importados = (int)CogoPointCollection.ImportPoints(archivo, fmt, false, false, false, grupoId);

                var pg = tr.Abrir<PointGroup>(grupoId, OpenMode.ForWrite);
                ObjectId estiloPunto = estilos.Id(tr, CategoriaEstilo.Punto);
                ObjectId etiquetaPunto = estilos.Id(tr, CategoriaEstilo.EtiquetaPunto);
                if (!estiloPunto.IsNull) { pg.PointStyleId = estiloPunto; pg.IsPointStyleOverridden = true; }
                if (!etiquetaPunto.IsNull) { pg.PointLabelStyleId = etiquetaPunto; pg.IsPointLabelStyleOverridden = true; }
                pg.Update();
                Log.Info($"Importados {importados} puntos de {Path.GetFileName(archivo)} al grupo '{grupo}'.");
                return importados;
            });
        }

        /// <summary>Devuelve el grupo de puntos con ese nombre; si no existe lo crea con la consulta de los puntos importados.</summary>
        public static ObjectId ObtenerOCrearGrupo(Transaction tr, string nombre)
        {
            var grupos = CivilContext.CivDoc.PointGroups;
            if (grupos.Contains(nombre)) return grupos[nombre];
            ObjectId id = grupos.Add(nombre);
            var pg = tr.Abrir<PointGroup>(id, OpenMode.ForWrite);
            pg.Description = "Creado por VIAL_PERU_DG2018_AUTOMATOR";
            return id;
        }

        public static List<string> GruposDePuntos()
        {
            return CivilContext.Ejecutar("Listar grupos de puntos", tr =>
                CivilContext.Ids(CivilContext.CivDoc.PointGroups)
                    .Select(id => tr.Abrir<PointGroup>(id).Name).OrderBy(n => n).ToList());
        }

        /// <summary>
        /// Exporta los puntos de un grupo (o la selección actual si <paramref name="seleccion"/> no es nula)
        /// a CSV/TXT con el orden P,N,E,Z,D o P,E,N,Z,D.
        /// </summary>
        public static int ExportarPuntos(string archivo, string grupo, bool ordenPENZD, char separador, IEnumerable<ObjectId> seleccion = null)
        {
            return CivilContext.Ejecutar("Exportar puntos", tr =>
            {
                IEnumerable<ObjectId> ids;
                if (seleccion != null) ids = seleccion;
                else
                {
                    var pg = tr.Abrir<PointGroup>(CivilContext.CivDoc.PointGroups[grupo]);
                    var cogo = CivilContext.CivDoc.CogoPoints;
                    ids = pg.GetPointNumbers().Select(n => cogo.GetPointByPointNumber(n));
                }
                var sb = new StringBuilder();
                var ci = CultureInfo.InvariantCulture;
                int n = 0;
                foreach (ObjectId id in ids)
                {
                    if (tr.GetObject(id, OpenMode.ForRead) is not CogoPoint p) continue;
                    string a = p.Northing.ToString("F4", ci), b = p.Easting.ToString("F4", ci);
                    if (ordenPENZD) (a, b) = (b, a);
                    sb.Append(p.PointNumber).Append(separador).Append(a).Append(separador).Append(b).Append(separador)
                      .Append(p.Elevation.ToString("F4", ci)).Append(separador).AppendLine(p.RawDescription);
                    n++;
                }
                File.WriteAllText(archivo, sb.ToString(), Encoding.UTF8);
                Log.Info($"Exportados {n} puntos a {archivo}.");
                return n;
            });
        }

        // ---------------------------------------------------------------------------
        //  2 y 3. Superficie TIN + limpieza de triangulación
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Crea la superficie TIN desde el grupo de puntos y aplica la limpieza:
        /// longitud máxima de triángulo = factor × espaciamiento medio entre puntos vecinos
        /// (si <paramref name="longitudMaxima"/> ≤ 0) y contorno envolvente como borde exterior.
        /// </summary>
        public static ObjectId CrearSuperficieTin(string nombre, string grupo, ConfiguracionEstilos estilos,
            double intervaloMenor, double intervaloMayor, bool limpiarTriangulacion, double longitudMaxima = 0, double factorEspaciamiento = 3.0)
        {
            ObjectId supId = CivilContext.Ejecutar("Crear superficie TIN", tr =>
            {
                ObjectId estilo = estilos.Id(tr, CategoriaEstilo.Superficie);
                ObjectId id = TinSurface.Create(nombre, estilo);
                var tin = tr.Abrir<TinSurface>(id, OpenMode.ForWrite);
                ObjectId grupoId = CivilContext.CivDoc.PointGroups[grupo];
                tin.PointGroupsDefinition.AddPointGroup(grupoId);

                // Intervalos de curvas de nivel en el estilo elegido (afecta a todas las superficies que lo usan).
                if (!estilo.IsNull && intervaloMenor > 0 && intervaloMayor > intervaloMenor)
                {
                    var st = tr.Abrir<SurfaceStyle>(estilo, OpenMode.ForWrite);
                    st.ContourStyle.MinorContourInterval = intervaloMenor;
                    st.ContourStyle.MajorContourInterval = intervaloMayor;
                }

                if (limpiarTriangulacion)
                {
                    double lmax = longitudMaxima > 0 ? longitudMaxima : factorEspaciamiento * EspaciamientoMedio(tr, grupoId);
                    tin.BuildOptions.MaximumTriangleLength = lmax;
                    tin.BuildOptions.UseMaximumTriangleLength = true;
                    Log.Info($"Longitud máxima de triángulo: {lmax:F2} m.");
                }
                tin.Rebuild();
                return id;
            });

            if (limpiarTriangulacion) AplicarContornoEnvolvente(supId);
            Log.Info($"Superficie TIN '{nombre}' creada desde el grupo '{grupo}'.");
            return supId;
        }

        /// <summary>
        /// Contorno envolvente (shrinkwrap): extrae el borde del TIN ya depurado por la longitud
        /// máxima de triángulo, toma el polígono de mayor área y lo agrega como borde exterior
        /// no destructivo. El polígono auxiliar se borra.
        /// </summary>
        public static void AplicarContornoEnvolvente(ObjectId superficieId)
        {
            CivilContext.Ejecutar("Contorno envolvente", tr =>
            {
                var tin = tr.Abrir<TinSurface>(superficieId, OpenMode.ForWrite);
                ObjectIdCollection bordes = tin.ExtractBorder(SurfaceExtractionSettingsType.Plan);
                Point2dCollection mejor = null; double mejorArea = 0;
                foreach (ObjectId id in bordes)
                {
                    var ent = tr.Abrir<Entity>(id, OpenMode.ForWrite);
                    Point2dCollection pts = VerticesEnPlanta(tr, ent);
                    double area = AreaPoligono(pts);
                    if (area > mejorArea) { mejorArea = area; mejor = pts; }
                    ent.Erase();
                }
                if (mejor == null || mejor.Count < 3) { Log.Info("No se pudo extraer el contorno de la superficie."); return; }
                tin.BoundariesDefinition.AddBoundaries(mejor, 0.1, SurfaceBoundaryType.Outer, true);
                tin.Rebuild();
                Log.Info($"Contorno envolvente aplicado ({mejor.Count} vértices, {mejorArea:F1} m²).");
            });
        }

        /// <summary>Distancia media al vecino más cercano (rejilla espacial, O(n)).</summary>
        private static double EspaciamientoMedio(Transaction tr, ObjectId grupoId)
        {
            var pg = tr.Abrir<PointGroup>(grupoId);
            var cogo = CivilContext.CivDoc.CogoPoints;
            var pts = new List<(double X, double Y)>();
            foreach (uint num in pg.GetPointNumbers())
                if (tr.GetObject(cogo.GetPointByPointNumber(num), OpenMode.ForRead) is CogoPoint cp)
                    pts.Add((cp.Easting, cp.Northing));
            return VialPeru.Normativa.Geometria.DistanciaMediaVecino(pts);
        }

        private static Point2dCollection VerticesEnPlanta(Transaction tr, Entity ent)
        {
            var res = new Point2dCollection();
            switch (ent)
            {
                case Polyline pl:
                    for (int i = 0; i < pl.NumberOfVertices; i++) res.Add(pl.GetPoint2dAt(i));
                    break;
                case Polyline3d p3:
                    foreach (ObjectId vid in p3)
                        if (tr.GetObject(vid, OpenMode.ForRead) is PolylineVertex3d v) res.Add(new Point2d(v.Position.X, v.Position.Y));
                    break;
                case Polyline2d p2:
                    foreach (ObjectId vid in p2)
                        if (tr.GetObject(vid, OpenMode.ForRead) is Vertex2d v) res.Add(new Point2d(v.Position.X, v.Position.Y));
                    break;
            }
            return res;
        }

        private static double AreaPoligono(Point2dCollection p)
        {
            double a = 0;
            for (int i = 0; i < p.Count; i++)
            {
                Point2d u = p[i], w = p[(i + 1) % p.Count];
                a += u.X * w.Y - w.X * u.Y;
            }
            return Math.Abs(a) / 2.0;
        }

        // ---------------------------------------------------------------------------
        //  4. Etiquetas de curvas de nivel
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Coloca grupos de etiquetas de curvas de nivel (mayores y menores) a lo largo de líneas
        /// paralelas que cruzan la superficie cada <paramref name="separacion"/> metros.
        /// </summary>
        public static int EtiquetarCurvasNivel(ObjectId superficieId, ConfiguracionEstilos estilos, string estiloMayor, string estiloMenor, double separacion)
        {
            return CivilContext.Ejecutar("Etiquetar curvas de nivel", tr =>
            {
                var sup = tr.Abrir<TinSurface>(superficieId);
                GeneralSurfaceProperties gp = sup.GetGeneralProperties();
                var coleccion = CivilContext.CivDoc.Styles.LabelStyles.SurfaceLabelStyles.ContourLabelStyles;
                ObjectId idMayor = CivilContext.EstiloPorNombre(tr, coleccion, estiloMayor ?? estilos[CategoriaEstilo.EtiquetaCurvaNivel]);
                ObjectId idMenor = CivilContext.EstiloPorNombre(tr, coleccion, estiloMenor ?? estilos[CategoriaEstilo.EtiquetaCurvaNivel]);

                // Línea base diagonal sobre la extensión de la superficie: CreateMultipleAtInterval crea
                // líneas de etiqueta perpendiculares a esa línea cada 'separacion' metros.
                var p1 = new Point2d(gp.MinimumCoordinateX, gp.MinimumCoordinateY);
                var p2 = new Point2d(gp.MaximumCoordinateX, gp.MaximumCoordinateY);
                int antes = SurfaceContourLabelGroup.GetAvailableLabelGroupIds(superficieId).Count;
                var opciones = new SurfaceContourLabelGroupCreateOption
                {
                    ShowMajorContourlabelgroup = !idMayor.IsNull,
                    MajorContourlabelStyleId = idMayor,
                    ShowMinorContourlabelgroup = !idMenor.IsNull,
                    MinorContourlabelStyleId = idMenor,
                    ShowUserDefinedContourlabelgroup = false,
                    ShowLabelLine = false
                };
                SurfaceContourLabelGroup.CreateMultipleAtInterval(superficieId, p1, p2, separacion, opciones);
                int creados = SurfaceContourLabelGroup.GetAvailableLabelGroupIds(superficieId).Count - antes;
                Log.Info($"Se crearon {creados} grupos de etiquetas de curvas de nivel.");
                return creados;
            });
        }

        /// <summary>
        /// Etiqueta las curvas de nivel a lo largo de un alineamiento de recorrido: el eje se muestrea cada
        /// <paramref name="paso"/> m y esa poligonal se usa como línea de etiquetas. Cada curva que cruza el
        /// recorrido recibe su texto de elevación con el estilo mayor o menor elegido.
        /// </summary>
        public static int EtiquetarCurvasPorRecorrido(ObjectId superficieId, ObjectId recorridoId, string estiloMayor, string estiloMenor,
            double paso, bool mostrarLinea)
        {
            if (paso <= 0) paso = 5;
            return CivilContext.Ejecutar("Etiquetar curvas por recorrido", tr =>
            {
                var al = tr.Abrir<Alignment>(recorridoId);
                var coleccion = CivilContext.CivDoc.Styles.LabelStyles.SurfaceLabelStyles.ContourLabelStyles;
                ObjectId idMayor = CivilContext.EstiloPorNombre(tr, coleccion, estiloMayor);
                ObjectId idMenor = CivilContext.EstiloPorNombre(tr, coleccion, estiloMenor);

                var pts = new Point2dCollection();
                for (double sta = al.StartingStation; ; sta += paso)
                {
                    if (sta > al.EndingStation) sta = al.EndingStation;
                    double x = 0, y = 0;
                    al.PointLocation(sta, 0, ref x, ref y);
                    pts.Add(new Point2d(x, y));
                    if (sta >= al.EndingStation - 1e-9) break;
                }
                if (pts.Count < 2) throw new InvalidOperationException("El recorrido es demasiado corto.");
                ObjectId grupo = SurfaceContourLabelGroup.Create(superficieId, pts, idMayor, idMenor, ObjectId.Null);
                try
                {
                    var g = tr.Abrir<SurfaceContourLabelGroup>(grupo, OpenMode.ForWrite);
                    g.IsLabelLineVisible = mostrarLinea;
                }
                catch (Exception ex) { Log.Info($"(Línea de etiquetas: {ex.Message})"); }
                Log.Info($"Curvas de nivel etiquetadas a lo largo de '{al.Name}' ({pts.Count} vértices, cada {paso:0.##} m).");
                return 1;
            });
        }

        public static List<ItemEstilo> Superficies()
        {
            return CivilContext.Ejecutar("Listar superficies", tr =>
                CivilContext.CivDoc.GetSurfaceIds().Cast<ObjectId>()
                    .Select(id => new ItemEstilo(tr.Abrir<Autodesk.Civil.DatabaseServices.Surface>(id).Name, id)).OrderBy(x => x.Nombre).ToList());
        }
    }
}

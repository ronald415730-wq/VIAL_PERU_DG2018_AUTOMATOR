// =====================================================================================
//  MÓDULO 5 - LÍNEAS DE MUESTREO Y SECCIONES TRANSVERSALES
//  1. Grupo de líneas de muestreo: rango de progresivas, ancho izquierdo/derecho, incremento
//     en tangentes y en curvas, y secciones obligatorias en inicio/fin, puntos de curva
//     horizontal (PC, PT, TS, SC, CS, ST), vertical (PCV, PIV, PTV) y de transición de peralte.
//  2. Fuentes de datos: terreno natural, corredor, superficies TOP y DATUM con su estilo.
//  3. Vistas de sección en láminas (producción, con plantilla de lámina) o en borrador.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.Civil;
using Autodesk.Civil.DatabaseServices;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;

namespace VialPeru.Plugin.Modules
{
    public sealed class ParametrosMuestreo
    {
        public string Nombre { get; set; } = "LM DG-2018";
        public ObjectId AlineamientoId { get; set; }
        public ObjectId RasanteId { get; set; }          // para PCV/PIV/PTV
        public bool TodoElAlineamiento { get; set; } = true;
        public double ProgresivaInicial { get; set; }
        public double ProgresivaFinal { get; set; }
        public double AnchoIzquierdo { get; set; } = 30;
        public double AnchoDerecho { get; set; } = 30;
        public double IncrementoTangente { get; set; } = 20;
        public double IncrementoCurva { get; set; } = 10;
        public bool IncluirInicioFin { get; set; } = true;
        public bool IncluirPuntosCurvaHorizontal { get; set; } = true;
        public bool IncluirPuntosCurvaVertical { get; set; } = true;
        public bool IncluirPuntosPeralte { get; set; } = true;
        /// <summary>Fuentes a muestrear (terreno, corredor, TOP, DATUM).</summary>
        public List<ObjectId> Fuentes { get; } = new List<ObjectId>();
    }

    public static class modSeccionesTransversales
    {
        // ---------------------------------------------------------------------------
        //  1. Líneas de muestreo
        // ---------------------------------------------------------------------------

        /// <summary>Progresivas de muestreo según los parámetros (se pueden mostrar antes de crear).</summary>
        public static List<double> CalcularProgresivas(ParametrosMuestreo p)
        {
            return CivilContext.Ejecutar("Calcular progresivas", tr =>
            {
                var al = tr.Abrir<Alignment>(p.AlineamientoId);
                double ini = p.TodoElAlineamiento ? al.StartingStation : Math.Max(p.ProgresivaInicial, al.StartingStation);
                double fin = p.TodoElAlineamiento ? al.EndingStation : Math.Min(p.ProgresivaFinal, al.EndingStation);

                // Tramos en curva (circular o espiral) para usar el incremento de curvas.
                var tramos = new List<(double, double)>();
                var obligatorias = new List<double>();
                for (int i = 0; i < al.Entities.Count; i++)
                {
                    AlignmentEntity e = al.Entities.GetEntityByOrder(i);
                    if (e.EntityType == AlignmentEntityType.Line) continue;
                    double a = e[0].StartStation, b = e[e.SubEntityCount - 1].EndStation;
                    tramos.Add((a, b));
                    if (p.IncluirPuntosCurvaHorizontal)
                        for (int k = 0; k < e.SubEntityCount; k++) { obligatorias.Add(e[k].StartStation); obligatorias.Add(e[k].EndStation); }
                }
                if (p.IncluirInicioFin) { obligatorias.Add(al.StartingStation); obligatorias.Add(al.EndingStation); }
                if (p.IncluirPuntosCurvaVertical && !p.RasanteId.IsNull)
                {
                    var perfil = tr.Abrir<Profile>(p.RasanteId);
                    foreach (ProfilePVI pvi in perfil.PVIs)
                    {
                        obligatorias.Add(pvi.RawStation);
                        if (pvi.VerticalCurve != null)
                        {
                            obligatorias.Add(pvi.VerticalCurve.StartStation);   // PCV
                            obligatorias.Add(pvi.VerticalCurve.EndStation);     // PTV
                        }
                    }
                }
                if (p.IncluirPuntosPeralte)
                    foreach (SuperelevationCriticalStation cs in al.SuperelevationCriticalStations)
                        obligatorias.Add(cs.Station);

                return Muestreo.GenerarProgresivas(ini, fin, p.IncrementoTangente, p.IncrementoCurva, tramos, obligatorias);
            });
        }

        /// <summary>Crea el grupo de líneas de muestreo y una línea por progresiva, con el ancho indicado.</summary>
        public static ObjectId CrearLineasMuestreo(ParametrosMuestreo p, ConfiguracionEstilos estilos)
        {
            List<double> progresivas = CalcularProgresivas(p);
            return CivilContext.Ejecutar("Crear líneas de muestreo", tr =>
            {
                var al = tr.Abrir<Alignment>(p.AlineamientoId);
                string nombre = CivilContext.NombreUnico(p.Nombre, n => al.GetSampleLineGroupIds().Cast<ObjectId>()
                    .Any(id => tr.Abrir<SampleLineGroup>(id).Name == n));
                ObjectId grupoId = SampleLineGroup.Create(nombre, p.AlineamientoId);
                var grupo = tr.Abrir<SampleLineGroup>(grupoId, OpenMode.ForWrite);
                ObjectId est = estilos.Id(tr, CategoriaEstilo.LineaMuestreo), lab = estilos.Id(tr, CategoriaEstilo.EtiquetaLineaMuestreo);
                if (!est.IsNull) grupo.DefaultSamplineStyleId = est;
                if (!lab.IsNull) grupo.DefaultSamplineLabelStyleId = lab;

                int n = 0;
                foreach (double s in progresivas)
                {
                    double xi = 0, yi = 0, xd = 0, yd = 0;
                    al.PointLocation(s, -Math.Abs(p.AnchoIzquierdo), ref xi, ref yi);
                    al.PointLocation(s, Math.Abs(p.AnchoDerecho), ref xd, ref yd);
                    var pts = new Point2dCollection { new Point2d(xi, yi), new Point2d(xd, yd) };
                    SampleLine.Create(Muestreo.FormatoProgresiva(s), grupoId, pts);
                    n++;
                }
                Log.Info($"Grupo '{nombre}': {n} líneas de muestreo (ancho {p.AnchoIzquierdo} m izq. / {p.AnchoDerecho} m der.).");
                ConfigurarFuentes(tr, grupo, p.Fuentes, estilos);
                return grupoId;
            });
        }

        // ---------------------------------------------------------------------------
        //  2. Fuentes de las secciones
        // ---------------------------------------------------------------------------

        private static void ConfigurarFuentes(Transaction tr, SampleLineGroup grupo, IList<ObjectId> fuentes, ConfiguracionEstilos estilos)
        {
            ObjectId estiloSeccion = estilos.Id(tr, CategoriaEstilo.Seccion);
            int n = 0;
            foreach (SectionSource src in grupo.GetSectionSources())
            {
                bool usar = fuentes.Count == 0 || fuentes.Contains(src.SourceId) || CorredorDeSuperficie(tr, src, fuentes);
                if (!usar) continue;
                src.IsSampled = true;
                if (!estiloSeccion.IsNull && src.SourceType != SectionSourceType.Corridor) src.StyleId = estiloSeccion;
                n++;
            }
            Log.Info($"Fuentes de sección muestreadas: {n}.");
        }

        /// <summary>Las superficies TOP/DATUM de un corredor aparecen como fuentes "CorridorSurface" del mismo corredor.</summary>
        private static bool CorredorDeSuperficie(Transaction tr, SectionSource src, IList<ObjectId> fuentes)
        {
            if (src.SourceType != SectionSourceType.CorridorSurface) return false;
            return fuentes.Any(f => tr.GetObject(f, OpenMode.ForRead) is TinSurface t && t.Name == src.SourceName);
        }

        // ---------------------------------------------------------------------------
        //  3. Vistas de sección
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Crea las vistas de sección de todo el grupo. Con <paramref name="plantillaLaminas"/> y
        /// <paramref name="presentacion"/> usa la colocación de producción (láminas listas para plotear);
        /// si no, la colocación en borrador en el espacio modelo.
        /// </summary>
        public static int CrearVistasSeccion(ObjectId grupoId, ConfiguracionEstilos estilos, string plantillaLaminas = null, string presentacion = null)
        {
            var r = CivilContext.Ed.GetPoint(new PromptPointOptions("\nPunto de inserción de las vistas de sección: "));
            if (r.Status != PromptStatus.OK) return 0;
            return CivilContext.Ejecutar("Vistas de sección", tr =>
            {
                var grupo = tr.Abrir<SampleLineGroup>(grupoId, OpenMode.ForWrite);
                var al = tr.Abrir<Alignment>(grupo.ParentAlignmentId);
                var rango = new SectionViewGroupCreationRangeOptions(grupoId);
                var colocacion = new SectionViewGroupCreationPlacementOptions();
                if (!string.IsNullOrWhiteSpace(plantillaLaminas) && !string.IsNullOrWhiteSpace(presentacion))
                    colocacion.UseProductionPlacement(plantillaLaminas, presentacion);
                else
                    colocacion.UseDraftPlacement();

                var opcionesVisualizacion = new SectionDisplayOptionCollection(grupoId);
                ObjectId labelSet = estilos.Id(tr, CategoriaEstilo.ConjuntoEtiquetasSeccion);
                if (!labelSet.IsNull) opcionesVisualizacion.SetLabelSet(labelSet);

                SectionViewGroup svg = grupo.SectionViewGroups.Add(r.Value, al.StartingStation, al.EndingStation, rango, colocacion,
                    opcionesVisualizacion, estilos.Id(tr, CategoriaEstilo.VistaSeccion), estilos.Id(tr, CategoriaEstilo.ConjuntoBandasSeccion));
                int n = svg.GetSectionViewIds().Count;
                Log.Info($"Se crearon {n} vistas de sección ({(colocacion.PlacementOption.ToString())}).");
                return n;
            });
        }

        public static List<ItemEstilo> GruposMuestreo(ObjectId alineamientoId)
        {
            return CivilContext.Ejecutar("Listar grupos de muestreo", tr =>
                tr.Abrir<Alignment>(alineamientoId).GetSampleLineGroupIds().Cast<ObjectId>()
                    .Select(id => new ItemEstilo(tr.Abrir<SampleLineGroup>(id).Name, id)).ToList());
        }

        /// <summary>Nombres de presentación (láminas) disponibles en una plantilla, para el ComboBox.</summary>
        public static string[] PresentacionesDePlantilla(string plantilla)
            => new SectionViewGroupCreationPlacementOptions().GetAvailableLayoutNames(plantilla);
    }
}

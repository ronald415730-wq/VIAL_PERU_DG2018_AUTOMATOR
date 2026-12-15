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

        /// <summary>Crea el alineamiento a partir de una polilínea (solo tangentes) y luego inserta las curvas DG-2018.</summary>
        public static ObjectId CrearDesdePolilinea(ObjectId polilineaId, string nombre, ConfiguracionEstilos estilos, ParametrosDisenoHorizontal par)
        {
            ObjectId id = CivilContext.Ejecutar("Crear alineamiento desde polilínea", tr =>
            {
                var op = new PolylineOptions { PlineId = polilineaId, AddCurvesBetweenTangents = false, EraseExistingEntities = false };
                ObjectId capa = CivilContext.Capa(tr, "C-ALIN-EJE", 1);
                ObjectId aid = Alignment.Create(CivilContext.CivDoc, op, nombre, ObjectId.Null, capa,
                    estilos.Id(tr, CategoriaEstilo.Alineamiento), estilos.Id(tr, CategoriaEstilo.ConjuntoEtiquetasAlineamiento));
                return aid;
            });
            InsertarCurvas(id, par);
            Log.Info($"Alineamiento '{nombre}' creado desde la polilínea.");
            return id;
        }

        /// <summary>Pide los PI en pantalla (Enter para terminar), crea las tangentes y luego las curvas.</summary>
        public static ObjectId CrearDesdeCero(string nombre, ConfiguracionEstilos estilos, ParametrosDisenoHorizontal par)
        {
            var ed = CivilContext.Ed;
            var pts = new List<Point3d>();
            var opIni = new PromptPointOptions("\nPunto de inicio del alineamiento: ");
            var r = ed.GetPoint(opIni);
            if (r.Status != PromptStatus.OK) return ObjectId.Null;
            pts.Add(r.Value);
            while (true)
            {
                var op = new PromptPointOptions($"\nSiguiente PI ({pts.Count}) o Enter para terminar: ")
                { UseBasePoint = true, BasePoint = pts[^1], AllowNone = true };
                var rr = ed.GetPoint(op);
                if (rr.Status != PromptStatus.OK) break;
                pts.Add(rr.Value);
            }
            if (pts.Count < 2) { Log.Info("Se necesitan al menos 2 puntos."); return ObjectId.Null; }

            ObjectId id = CivilContext.Ejecutar("Crear alineamiento", tr =>
            {
                ObjectId capa = CivilContext.Capa(tr, "C-ALIN-EJE", 1);
                ObjectId aid = Alignment.Create(CivilContext.CivDoc, nombre, ObjectId.Null, capa,
                    estilos.Id(tr, CategoriaEstilo.Alineamiento), estilos.Id(tr, CategoriaEstilo.ConjuntoEtiquetasAlineamiento));
                var al = tr.Abrir<Alignment>(aid, OpenMode.ForWrite);
                int previo = -1;
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    AlignmentLine ln = previo < 0 ? al.Entities.AddFixedLine(pts[i], pts[i + 1])
                                                  : al.Entities.AddFixedLine(previo, pts[i], pts[i + 1]);
                    previo = ln.EntityId;
                }
                return aid;
            });
            InsertarCurvas(id, par);
            Log.Info($"Alineamiento '{nombre}' creado con {pts.Count - 2} PI.");
            return id;
        }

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

                // Velocidad de diseño (requisito de Civil 3D para el peralte) y archivo de criterios.
                if (al.DesignSpeeds.Count == 0) al.DesignSpeeds.Add(al.StartingStation, v);

                // Pares de tangentes consecutivas (se capturan antes de modificar el alineamiento).
                var tangentes = new List<AlignmentLine>();
                for (int i = 0; i < al.Entities.Count; i++)
                    if (al.Entities.GetEntityByOrder(i) is AlignmentLine ln) tangentes.Add(ln);

                int creadas = 0;
                for (int i = 0; i < tangentes.Count - 1; i++)
                {
                    AlignmentLine a = tangentes[i], b = tangentes[i + 1];
                    if (a.EntityAfter != b.EntityId) continue;   // ya hay una curva entre ellas
                    double radio = i < par.RadiosPorPI.Count && par.RadiosPorPI[i] > 0
                        ? par.RadiosPorPI[i]
                        : Math.Max(rmin, par.RadioPorDefecto);
                    if (radio < rmin) Log.Info($"PI {i + 1}: R = {radio:F1} m es menor que Rmin = {rmin:F0} m (DG-2018). Se respeta el valor indicado, pero no cumple.");
                    double p = Norma.PeralteDiseno(v, radio, emax);
                    try
                    {
                        if (par.UsarEspirales)
                        {
                            var (ls, _) = Norma.EspiralMinima(v, radio, p, par.AnchoCarril * par.CarrilesQueGiran);
                            al.Entities.AddFreeSCS(a.EntityId, b.EntityId, ls, ls, SpiralParamType.Length, radio, false, SpiralType.Clothoid);
                            Log.Info($"PI {i + 1}: espiral-curva-espiral R = {radio:F1} m, Le = {ls:F1} m, p = {p:F1}%.");
                        }
                        else
                        {
                            al.Entities.AddFreeCurve(a.EntityId, b.EntityId, radio, CurveParamType.Radius, false, CurveType.Compound);
                            Log.Info($"PI {i + 1}: curva circular R = {radio:F1} m, p = {p:F1}%.");
                        }
                        creadas++;
                    }
                    catch (Exception ex)
                    {
                        Log.Info($"PI {i + 1}: no cabe la curva con espirales ({ex.Message}). Se intenta curva circular.");
                        try { al.Entities.AddFreeCurve(a.EntityId, b.EntityId, radio, CurveParamType.Radius, false, CurveType.Compound); creadas++; }
                        catch (Exception ex2) { Log.Info($"PI {i + 1}: tampoco cabe la curva circular ({ex2.Message}). Reduzca el radio o alargue las tangentes."); }
                    }
                }
                return creadas;
            });
        }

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

        public static List<ItemEstilo> Alineamientos()
        {
            return CivilContext.Ejecutar("Listar alineamientos", tr =>
                CivilContext.CivDoc.GetAlignmentIds().Cast<ObjectId>()
                    .Select(id => new ItemEstilo(tr.Abrir<Alignment>(id).Name, id)).OrderBy(x => x.Nombre).ToList());
        }
    }
}

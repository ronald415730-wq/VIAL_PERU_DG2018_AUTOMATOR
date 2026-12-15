// =====================================================================================
//  MÓDULO 6 - CÓMPUTO DE MATERIALES, METRADOS Y MOVIMIENTO DE TIERRAS
//  1. Listas de materiales (QTO): Corte/Relleno (Terreno Natural vs DATUM) y capas
//     estructurales desde los códigos de forma (shapes) de los .pkt.
//  2. Tablas de metrados en cada vista de sección con los estilos de la plantilla.
//  3. Áreas en planta y 3D de superficies; longitudes horizontales e inclinadas.
//  4. Reporte consolidado en un clic: tablas en el espacio modelo + Excel (.xlsx) y CSV.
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
using ClosedXML.Excel;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;
using CadTable = Autodesk.AutoCAD.DatabaseServices.Table;
using CivilSurface = Autodesk.Civil.DatabaseServices.Surface;

namespace VialPeru.Plugin.Modules
{
    public sealed class ParametrosMetrados
    {
        public ObjectId GrupoMuestreoId { get; set; }
        public ObjectId CorredorId { get; set; }
        public ObjectId TerrenoId { get; set; }
        public ObjectId DatumId { get; set; }
        /// <summary>Códigos de forma (shape codes) a cuantificar como capas: ej. Pave1, Base, SubBase, Cuneta.</summary>
        public List<string> CodigosForma { get; set; } = new List<string>();
        public string NombreLista { get; set; } = "Metrados DG-2018";
        public double FactorEsponjamiento { get; set; } = 1.0;   // factor de corte (expansión)
        public double FactorCompactacion { get; set; } = 1.0;    // factor de relleno
    }

    /// <summary>Resultado de área / longitud para el reporte.</summary>
    public sealed class FilaMedicion
    {
        public string Objeto { get; set; }
        public string Tipo { get; set; }
        public double Plano { get; set; }       // área 2D (m²) o longitud horizontal (m)
        public double Inclinado { get; set; }   // área 3D (m²) o longitud inclinada (m)
    }

    public sealed class FilaCapa
    {
        public string Material { get; set; }
        public double Progresiva { get; set; }
        public double Area { get; set; }
        public double Volumen { get; set; }
        public double Acumulado { get; set; }
    }

    public static class modMetradosReportes
    {
        private const string MaterialCorteRelleno = "Corte y Relleno";

        // ---------------------------------------------------------------------------
        //  1. Listas de materiales
        // ---------------------------------------------------------------------------

        public static Guid CrearListaMateriales(ParametrosMetrados p, ConfiguracionEstilos estilos)
        {
            return CivilContext.Ejecutar("Lista de materiales", tr =>
            {
                var grupo = tr.Abrir<SampleLineGroup>(p.GrupoMuestreoId, OpenMode.ForWrite);
                var listas = grupo.MaterialLists;
                listas.VolumeCalculationMethodType = MaterialVolumeCalculationMethodType.AverageEndArea;
                if (listas.Count > 0 && Enumerable.Range(0, listas.Count).Any(i => listas[i].Name == p.NombreLista))
                    listas.Remove(p.NombreLista);
                QTOMaterialList lista = listas.Add(p.NombreLista);

                // Movimiento de tierras: Terreno Natural (base) vs DATUM (comparación).
                QTOMaterial tierras = lista.Add(MaterialCorteRelleno);
                tierras.QuantityType = MaterialQuantityType.CutFill;
                tierras.Add(p.TerrenoId).Condition = MaterialConditionType.Base;
                tierras.Add(p.DatumId).Condition = MaterialConditionType.Compare;
                if (tierras.IsFactorApplicable(MaterialFactorType.Cut)) tierras.SetFactor(MaterialFactorType.Cut, p.FactorEsponjamiento);
                if (tierras.IsFactorApplicable(MaterialFactorType.Fill)) tierras.SetFactor(MaterialFactorType.Fill, p.FactorCompactacion);

                // Capas estructurales desde las formas (shapes) del corredor.
                ObjectId estiloForma = estilos.Id(tr, CategoriaEstilo.Forma);
                var disponibles = tr.Abrir<Corridor>(p.CorredorId).GetShapeCodes();
                foreach (string codigo in p.CodigosForma)
                {
                    string real = disponibles.FirstOrDefault(d => string.Equals(d, codigo, StringComparison.OrdinalIgnoreCase));
                    if (real == null) { Log.Info($"La forma '{codigo}' no existe en el corredor. Disponibles: {string.Join(", ", disponibles)}."); continue; }
                    QTOMaterial capa = lista.Add(real);
                    capa.QuantityType = MaterialQuantityType.Structure;
                    capa.Add(p.CorredorId, real);
                    if (!estiloForma.IsNull) capa.ShapeStyleId = estiloForma;
                }
                if (!listas.Validate(MaterialVolumeCalculationMethodType.AverageEndArea)) listas.Fix(MaterialVolumeCalculationMethodType.AverageEndArea);
                Log.Info($"Lista de materiales '{p.NombreLista}' creada: corte/relleno + {lista.Count - 1} capas estructurales.");
                return lista.Guid;
            });
        }

        // ---------------------------------------------------------------------------
        //  2. Tablas en las vistas de sección
        // ---------------------------------------------------------------------------

        public static int InsertarTablasEnSecciones(ObjectId grupoMuestreoId, Guid listaGuid, ConfiguracionEstilos estilos, bool tablaVolumenTotal, bool tablaMateriales)
        {
            return CivilContext.Ejecutar("Tablas en secciones", tr =>
            {
                var grupo = tr.Abrir<SampleLineGroup>(grupoMuestreoId);
                ObjectId estiloTotal = estilos.Id(tr, CategoriaEstilo.TablaVolumenTotalSeccion);
                ObjectId estiloMat = estilos.Id(tr, CategoriaEstilo.TablaMaterialSeccion);
                int n = 0;
                foreach (ObjectId slId in grupo.GetSampleLineIds())
                {
                    var sl = tr.Abrir<SampleLine>(slId);
                    foreach (ObjectId svId in sl.GetSectionViewIds())
                    {
                        var sv = tr.Abrir<SectionView>(svId, OpenMode.ForWrite);
                        sv.VolumeTables.TableLayoutType = SectionViewVolumeTableLayoutType.Vertical;
                        sv.VolumeTables.TableAnchorType = SectionViewVolumeTableAnchorType.TopLeft;
                        sv.VolumeTables.SectionViewAnchorType = SectionViewVolumeTableAnchorType.TopRight;
                        if (tablaVolumenTotal) { AplicarEstilo(tr, sv.VolumeTables.CreateVolumeTable(VolumeTableType.TotalVolume, listaGuid), estiloTotal); n++; }
                        if (tablaMateriales) { AplicarEstilo(tr, sv.VolumeTables.CreateVolumeTable(VolumeTableType.Material, listaGuid), estiloMat); n++; }
                    }
                }
                Log.Info($"Se insertaron {n} tablas de metrados en las vistas de sección.");
                return n;
            });
        }

        private static void AplicarEstilo(Transaction tr, ObjectId tablaId, ObjectId estilo)
        {
            if (estilo.IsNull || tablaId.IsNull) return;
            if (tr.GetObject(tablaId, OpenMode.ForWrite) is Autodesk.Civil.DatabaseServices.Entity e) e.StyleId = estilo;
        }

        // ---------------------------------------------------------------------------
        //  3. Áreas y longitudes
        // ---------------------------------------------------------------------------

        /// <summary>Área en planta (2D) y área inclinada (3D) de cada superficie TIN indicada.</summary>
        public static List<FilaMedicion> AreasSuperficies(IEnumerable<ObjectId> superficies)
        {
            return CivilContext.Ejecutar("Áreas de superficies", tr =>
            {
                var filas = new List<FilaMedicion>();
                foreach (ObjectId id in superficies)
                {
                    if (tr.GetObject(id, OpenMode.ForRead) is not TinSurface tin) continue;
                    TerrainSurfaceProperties tp = tin.GetTerrainProperties();
                    filas.Add(new FilaMedicion { Objeto = tin.Name, Tipo = "Superficie (m²)", Plano = tp.SurfaceArea2D, Inclinado = tp.SurfaceArea3D });
                }
                return filas;
            });
        }

        /// <summary>Longitud horizontal del alineamiento y longitud inclinada siguiendo la rasante (muestreo cada 1 m).</summary>
        public static FilaMedicion LongitudRasante(ObjectId alineamientoId, ObjectId rasanteId)
        {
            return CivilContext.Ejecutar("Longitud de rasante", tr =>
            {
                var al = tr.Abrir<Alignment>(alineamientoId);
                var pr = tr.Abrir<Profile>(rasanteId);
                double ini = Math.Max(al.StartingStation, pr.StartingStation), fin = Math.Min(al.EndingStation, pr.EndingStation);
                var pts = new List<(double, double, double)>();
                for (double s = ini; s < fin; s += 1.0) pts.Add((s, 0, pr.ElevationAt(s)));
                pts.Add((fin, 0, pr.ElevationAt(fin)));
                var (h, l) = Metrados.Longitudes(pts);
                return new FilaMedicion { Objeto = $"{al.Name} / {pr.Name}", Tipo = "Rasante (m)", Plano = h, Inclinado = l };
            });
        }

        /// <summary>Pide polilíneas 2D/3D o líneas (taludes, bordes) y devuelve sus longitudes horizontal e inclinada.</summary>
        public static List<FilaMedicion> LongitudesSeleccion()
        {
            var filtro = new SelectionFilter(new[] { new TypedValue((int)DxfCode.Start, "LWPOLYLINE,POLYLINE,LINE,AECC_FEATURE_LINE") });
            var sel = CivilContext.Ed.GetSelection(new PromptSelectionOptions { MessageForAdding = "\nSeleccione polilíneas, líneas o líneas características: " }, filtro);
            if (sel.Status != PromptStatus.OK) return new List<FilaMedicion>();
            return CivilContext.Ejecutar("Longitudes", tr =>
            {
                var filas = new List<FilaMedicion>();
                foreach (ObjectId id in sel.Value.GetObjectIds())
                {
                    var c = tr.GetObject(id, OpenMode.ForRead) as Curve;
                    if (c == null) continue;
                    var pts = new List<(double, double, double)>();
                    double paso = Math.Max(c.GetDistanceAtParameter(c.EndParam) / 500.0, 0.25);
                    double total = c.GetDistanceAtParameter(c.EndParam);
                    for (double d = 0; d < total; d += paso) { var q = c.GetPointAtDist(d); pts.Add((q.X, q.Y, q.Z)); }
                    var e = c.EndPoint; pts.Add((e.X, e.Y, e.Z));
                    var (h, l) = Metrados.Longitudes(pts);
                    filas.Add(new FilaMedicion { Objeto = $"{c.GetType().Name} {id.Handle}", Tipo = "Longitud (m)", Plano = h, Inclinado = l });
                }
                return filas;
            });
        }

        // ---------------------------------------------------------------------------
        //  4. Reporte consolidado
        // ---------------------------------------------------------------------------

        /// <summary>Corte / relleno por progresiva leídos del QTO de Civil 3D (áreas) y volúmenes por áreas medias.</summary>
        public static List<FilaMovimientoTierras> MovimientoTierras(ObjectId grupoMuestreoId, string nombreLista)
        {
            return CivilContext.Ejecutar("Movimiento de tierras", tr =>
            {
                var grupo = tr.Abrir<SampleLineGroup>(grupoMuestreoId);
                Guid mapeo = grupo.GetMappingGuid(nombreLista);
                QuantityTakeoffResult res = grupo.GetTotalVolumeResultDataForMaterialList(mapeo);
                var secciones = res.GetResultsAlongSampleLines()
                    .Select(r => (r.Station, r.AreaResult.FactoredCutArea, r.AreaResult.FactoredFillArea)).ToList();
                return Metrados.AreasMedias(secciones);
            });
        }

        /// <summary>Área de cada capa estructural por progresiva (polígono de la sección de material) y volumen por áreas medias.</summary>
        public static List<FilaCapa> CapasEstructurales(ObjectId grupoMuestreoId, string nombreLista)
        {
            return CivilContext.Ejecutar("Capas estructurales", tr =>
            {
                var grupo = tr.Abrir<SampleLineGroup>(grupoMuestreoId);
                Guid lista = grupo.GetMappingGuid(nombreLista);
                var filas = new List<FilaCapa>();
                foreach (string material in grupo.GetMaterialNamesInMapping(lista).Where(m => m != MaterialCorteRelleno))
                {
                    Guid matGuid = grupo.GetMaterialGuid(lista, material);
                    var areas = new List<(double est, double area)>();
                    foreach (ObjectId slId in grupo.GetSampleLineIds())
                    {
                        var sl = tr.Abrir<SampleLine>(slId);
                        ObjectId secId = sl.GetMaterialSectionId(lista, matGuid);
                        double area = 0;
                        if (!secId.IsNull && tr.GetObject(secId, OpenMode.ForRead) is Autodesk.Civil.DatabaseServices.Section sec)
                            area = Metrados.AreaPoligono(sec.SectionPoints.Cast<SectionPoint>().Select(sp => (sp.Location.X, sp.Location.Y)).ToList());
                        areas.Add((sl.Station, area));
                    }
                    double acc = 0;
                    var orden = areas.OrderBy(a => a.est).ToList();
                    for (int i = 0; i < orden.Count; i++)
                    {
                        double v = i == 0 ? 0 : (orden[i].area + orden[i - 1].area) / 2.0 * (orden[i].est - orden[i - 1].est);
                        acc += v;
                        filas.Add(new FilaCapa { Material = material, Progresiva = orden[i].est, Area = orden[i].area, Volumen = v, Acumulado = acc });
                    }
                }
                return filas;
            });
        }

        /// <summary>
        /// Reporte completo en un clic: movimiento de tierras, capas estructurales y mediciones,
        /// como tablas de AutoCAD en el espacio modelo y como Excel (.xlsx) + CSV.
        /// </summary>
        public static string ReporteConsolidado(ParametrosMetrados p, IEnumerable<FilaMedicion> mediciones, string archivoXlsx, bool dibujarTablas)
        {
            var mt = MovimientoTierras(p.GrupoMuestreoId, p.NombreLista);
            var capas = CapasEstructurales(p.GrupoMuestreoId, p.NombreLista);
            var med = (mediciones ?? Enumerable.Empty<FilaMedicion>()).ToList();

            ExportarExcel(archivoXlsx, mt, capas, med);
            ExportarCsv(Path.ChangeExtension(archivoXlsx, ".csv"), mt);

            if (dibujarTablas)
            {
                var r = CivilContext.Ed.GetPoint(new PromptPointOptions("\nPunto de inserción de las tablas del reporte: "));
                if (r.Status == PromptStatus.OK) DibujarTablas(r.Value, mt, capas, med);
            }
            var ult = mt.LastOrDefault();
            string resumen = ult == null ? "Sin secciones con resultados de QTO." :
                $"Corte total {ult.CorteAcumulado:N2} m³, relleno total {ult.RellenoAcumulado:N2} m³, neto {ult.NetoAcumulado:N2} m³.";
            Log.Info($"Reporte consolidado: {resumen} Archivo: {archivoXlsx}");
            return resumen;
        }

        private static void ExportarExcel(string archivo, List<FilaMovimientoTierras> mt, List<FilaCapa> capas, List<FilaMedicion> med)
        {
            using var wb = new XLWorkbook();
            var h1 = wb.Worksheets.Add("Movimiento de tierras");
            string[] cab = { "Progresiva", "Área corte (m²)", "Área relleno (m²)", "Vol. corte (m³)", "Vol. relleno (m³)", "Vol. neto (m³)", "Corte acum. (m³)", "Relleno acum. (m³)", "Neto acum. (m³)" };
            for (int c = 0; c < cab.Length; c++) h1.Cell(1, c + 1).Value = cab[c];
            int f = 2;
            foreach (var x in mt)
            {
                h1.Cell(f, 1).Value = Muestreo.FormatoProgresiva(x.Progresiva);
                h1.Cell(f, 2).Value = x.AreaCorte; h1.Cell(f, 3).Value = x.AreaRelleno;
                h1.Cell(f, 4).Value = x.VolumenCorte; h1.Cell(f, 5).Value = x.VolumenRelleno; h1.Cell(f, 6).Value = x.VolumenNeto;
                h1.Cell(f, 7).Value = x.CorteAcumulado; h1.Cell(f, 8).Value = x.RellenoAcumulado; h1.Cell(f, 9).Value = x.NetoAcumulado;
                f++;
            }
            h1.Cell(f, 1).Value = "TOTAL";
            h1.Cell(f, 4).FormulaA1 = $"SUM(D2:D{f - 1})";
            h1.Cell(f, 5).FormulaA1 = $"SUM(E2:E{f - 1})";
            h1.Cell(f, 6).FormulaA1 = $"D{f}-E{f}";
            h1.Row(f).Style.Font.Bold = true;
            Formatear(h1, cab.Length, f);

            var h2 = wb.Worksheets.Add("Capas estructurales");
            string[] cab2 = { "Material", "Progresiva", "Área (m²)", "Volumen (m³)", "Acumulado (m³)" };
            for (int c = 0; c < cab2.Length; c++) h2.Cell(1, c + 1).Value = cab2[c];
            f = 2;
            foreach (var x in capas)
            {
                h2.Cell(f, 1).Value = x.Material; h2.Cell(f, 2).Value = Muestreo.FormatoProgresiva(x.Progresiva);
                h2.Cell(f, 3).Value = x.Area; h2.Cell(f, 4).Value = x.Volumen; h2.Cell(f, 5).Value = x.Acumulado; f++;
            }
            Formatear(h2, cab2.Length, f - 1);

            var h3 = wb.Worksheets.Add("Resumen");
            h3.Cell(1, 1).Value = "Concepto"; h3.Cell(1, 2).Value = "Cantidad"; h3.Cell(1, 3).Value = "Unidad";
            f = 2;
            var ult = mt.LastOrDefault();
            void Fila(string concepto, double valor, string unidad) { h3.Cell(f, 1).Value = concepto; h3.Cell(f, 2).Value = valor; h3.Cell(f, 3).Value = unidad; f++; }
            if (ult != null)
            {
                Fila("Corte total", ult.CorteAcumulado, "m³");
                Fila("Relleno total", ult.RellenoAcumulado, "m³");
                Fila("Volumen neto (corte − relleno)", ult.NetoAcumulado, "m³");
            }
            foreach (var g in capas.GroupBy(c => c.Material)) Fila($"Capa {g.Key}", g.Sum(x => x.Volumen), "m³");
            foreach (var m in med) { Fila($"{m.Objeto} - {m.Tipo} en planta", m.Plano, ""); Fila($"{m.Objeto} - {m.Tipo} inclinada", m.Inclinado, ""); }
            Formatear(h3, 3, f - 1);

            wb.SaveAs(archivo);
        }

        private static void Formatear(IXLWorksheet h, int columnas, int ultimaFila)
        {
            var cab = h.Range(1, 1, 1, columnas);
            cab.Style.Font.Bold = true;
            cab.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
            cab.Style.Font.FontColor = XLColor.White;
            if (ultimaFila >= 2)
            {
                h.Range(2, 2, ultimaFila, columnas).Style.NumberFormat.Format = "#,##0.00";
                h.Range(1, 1, ultimaFila, columnas).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                h.Range(1, 1, ultimaFila, columnas).Style.Border.InsideBorder = XLBorderStyleValues.Hair;
            }
            h.SheetView.FreezeRows(1);
            h.Columns().AdjustToContents();
        }

        private static void ExportarCsv(string archivo, List<FilaMovimientoTierras> mt)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("Progresiva;AreaCorte;AreaRelleno;VolCorte;VolRelleno;VolNeto;CorteAcum;RellenoAcum;NetoAcum\n");
            foreach (var x in mt)
                sb.AppendLine(string.Join(";", Muestreo.FormatoProgresiva(x.Progresiva), x.AreaCorte.ToString("F2", ci), x.AreaRelleno.ToString("F2", ci),
                    x.VolumenCorte.ToString("F2", ci), x.VolumenRelleno.ToString("F2", ci), x.VolumenNeto.ToString("F2", ci),
                    x.CorteAcumulado.ToString("F2", ci), x.RellenoAcumulado.ToString("F2", ci), x.NetoAcumulado.ToString("F2", ci)));
            File.WriteAllText(archivo, sb.ToString(), new UTF8Encoding(true));
        }

        /// <summary>Dibuja las tablas del reporte en el espacio modelo, una al lado de la otra.</summary>
        private static void DibujarTablas(Point3d origen, List<FilaMovimientoTierras> mt, List<FilaCapa> capas, List<FilaMedicion> med)
        {
            CivilContext.Ejecutar("Tablas del reporte", tr =>
            {
                var ms = CivilContext.EspacioModelo(tr);
                var t1 = new List<string[]> { new[] { "Progresiva", "A. corte", "A. relleno", "V. corte", "V. relleno", "Corte acum.", "Relleno acum.", "Neto acum." } };
                t1.AddRange(mt.Select(x => new[] { Muestreo.FormatoProgresiva(x.Progresiva), F(x.AreaCorte), F(x.AreaRelleno), F(x.VolumenCorte), F(x.VolumenRelleno), F(x.CorteAcumulado), F(x.RellenoAcumulado), F(x.NetoAcumulado) }));
                double ancho1 = Tabla(tr, ms, origen, "RESUMEN DE MOVIMIENTO DE TIERRAS (m², m³)", t1);

                var t2 = new List<string[]> { new[] { "Material", "Volumen total (m³)" } };
                t2.AddRange(capas.GroupBy(c => c.Material).Select(g => new[] { g.Key, F(g.Sum(x => x.Volumen)) }));
                double ancho2 = Tabla(tr, ms, origen + new Vector3d(ancho1 + 10, 0, 0), "METRADO DE CAPAS ESTRUCTURALES", t2);

                var t3 = new List<string[]> { new[] { "Objeto", "Tipo", "En planta", "Inclinado" } };
                t3.AddRange(med.Select(m => new[] { m.Objeto, m.Tipo, F(m.Plano), F(m.Inclinado) }));
                Tabla(tr, ms, origen + new Vector3d(ancho1 + ancho2 + 20, 0, 0), "ÁREAS Y LONGITUDES", t3);
            });
        }

        private static string F(double v) => v.ToString("N2", CultureInfo.CurrentCulture);

        private static double Tabla(Transaction tr, BlockTableRecord ms, Point3d pos, string titulo, List<string[]> filas)
        {
            int cols = filas[0].Length;
            var t = new CadTable { Position = pos, TableStyle = CivilContext.Db.Tablestyle };
            t.SetSize(filas.Count + 1, cols);
            t.SetRowHeight(3.0);
            t.SetColumnWidth(22.0);
            t.Cells[0, 0].TextString = titulo;
            for (int r = 0; r < filas.Count; r++)
                for (int c = 0; c < cols; c++)
                {
                    t.Cells[r + 1, c].TextString = filas[r][c] ?? "";
                    t.Cells[r + 1, c].TextHeight = 1.8;
                }
            t.GenerateLayout();
            ms.AppendEntity(t);
            tr.AddNewlyCreatedDBObject(t, true);
            return cols * 22.0;
        }
    }
}

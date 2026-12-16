// =====================================================================================
//  MÓDULO 0 - CONFIGURACIÓN INICIAL Y PLANTILLA (.DWT)
//  - Crear un dibujo nuevo a partir de una plantilla .dwt personalizada.
//  - Importar los estilos de la plantilla al dibujo actual (StyleBase.ExportTo).
//  - Listar por categoría todos los estilos para asignarlos desde ComboBoxes.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.Civil;
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.DatabaseServices.Styles;
using VialPeru.Plugin.Core;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.Modules
{
    /// <summary>Categorías de estilo que el usuario asigna en la pestaña 0.</summary>
    public enum CategoriaEstilo
    {
        Punto, EtiquetaPunto, Superficie, EtiquetaCurvaNivel,
        Alineamiento, ConjuntoEtiquetasAlineamiento,
        Perfil, ConjuntoEtiquetasPerfil, VistaPerfil, ConjuntoBandasPerfil,
        EtiquetaCurvaVertical, EtiquetaTangenteVertical, EtiquetaQuiebrePendiente,
        BandaDatosPerfil, BandaGeometriaHorizontal, BandaGeometriaVertical,
        LineaMuestreo, EtiquetaLineaMuestreo, Seccion, ConjuntoEtiquetasSeccion,
        VistaSeccion, ConjuntoBandasSeccion,
        Ensamblaje, Corredor, ConjuntoCodigos, Forma,
        TablaMaterialSeccion, TablaVolumenTotalSeccion, TablaMaterialQTO
    }

    /// <summary>Estilos elegidos por el usuario (nombre por categoría). Se resuelven a ObjectId al usarlos.</summary>
    public sealed class ConfiguracionEstilos
    {
        public Dictionary<CategoriaEstilo, string> Seleccion { get; } = new Dictionary<CategoriaEstilo, string>();

        public string this[CategoriaEstilo c]
        {
            get => Seleccion.TryGetValue(c, out var n) ? n : null;
            set => Seleccion[c] = value;
        }

        /// <summary>ObjectId del estilo elegido (o el primero disponible si no se eligió ninguno).</summary>
        public ObjectId Id(Transaction tr, CategoriaEstilo c)
            => CivilContext.EstiloPorNombre(tr, modPlantillaEstilos.Coleccion(CivilContext.CivDoc, c), this[c]);
    }

    public static class modPlantillaEstilos
    {
        /// <summary>Colección de Civil 3D que corresponde a cada categoría.</summary>
        public static object Coleccion(CivilDocument d, CategoriaEstilo c)
        {
            StylesRoot s = d.Styles;
            return c switch
            {
                CategoriaEstilo.Punto => s.PointStyles,
                CategoriaEstilo.EtiquetaPunto => s.LabelStyles.PointLabelStyles.LabelStyles,
                CategoriaEstilo.Superficie => s.SurfaceStyles,
                CategoriaEstilo.EtiquetaCurvaNivel => s.LabelStyles.SurfaceLabelStyles.ContourLabelStyles,
                CategoriaEstilo.Alineamiento => s.AlignmentStyles,
                CategoriaEstilo.ConjuntoEtiquetasAlineamiento => s.LabelSetStyles.AlignmentLabelSetStyles,
                CategoriaEstilo.Perfil => s.ProfileStyles,
                CategoriaEstilo.ConjuntoEtiquetasPerfil => s.LabelSetStyles.ProfileLabelSetStyles,
                CategoriaEstilo.VistaPerfil => s.ProfileViewStyles,
                CategoriaEstilo.ConjuntoBandasPerfil => s.ProfileViewBandSetStyles,
                CategoriaEstilo.EtiquetaCurvaVertical => s.LabelStyles.ProfileLabelStyles.CurveLabelStyles,
                CategoriaEstilo.EtiquetaTangenteVertical => s.LabelStyles.ProfileLabelStyles.LineLabelStyles,
                CategoriaEstilo.EtiquetaQuiebrePendiente => s.LabelStyles.ProfileLabelStyles.GradeBreakLabelStyles,
                CategoriaEstilo.BandaDatosPerfil => s.BandStyles.ProfileViewProfileDataBandStyles,
                CategoriaEstilo.BandaGeometriaHorizontal => s.BandStyles.ProfileViewHorizontalGeometryBandStyles,
                CategoriaEstilo.BandaGeometriaVertical => s.BandStyles.ProfileViewVerticalGeometryBandStyles,
                CategoriaEstilo.LineaMuestreo => s.SampleLineStyles,
                CategoriaEstilo.EtiquetaLineaMuestreo => s.LabelStyles.SampleLineLabelStyles.LabelStyles,
                CategoriaEstilo.Seccion => s.SectionStyles,
                CategoriaEstilo.ConjuntoEtiquetasSeccion => s.LabelSetStyles.SectionLabelSetStyles,
                CategoriaEstilo.VistaSeccion => s.SectionViewStyles,
                CategoriaEstilo.ConjuntoBandasSeccion => s.SectionViewBandSetStyles,
                CategoriaEstilo.Ensamblaje => s.AssemblyStyles,
                CategoriaEstilo.Corredor => s.CorridorStyles,
                CategoriaEstilo.ConjuntoCodigos => s.CodeSetStyles,
                CategoriaEstilo.Forma => s.ShapeStyles,
                CategoriaEstilo.TablaMaterialSeccion => s.TableStyles.SectionViewMaterialTableStyles,
                CategoriaEstilo.TablaVolumenTotalSeccion => s.TableStyles.SectionViewTotalVolumeTableStyles,
                CategoriaEstilo.TablaMaterialQTO => s.TableStyles.QuantityTakeoffMaterialTableStyles,
                _ => throw new ArgumentOutOfRangeException(nameof(c))
            };
        }

        /// <summary>Texto mostrado en la interfaz para cada categoría.</summary>
        public static string Descripcion(CategoriaEstilo c) => c switch
        {
            CategoriaEstilo.Punto => "Estilo de puntos",
            CategoriaEstilo.EtiquetaPunto => "Etiqueta de puntos",
            CategoriaEstilo.Superficie => "Estilo de superficie (curvas mayores/menores)",
            CategoriaEstilo.EtiquetaCurvaNivel => "Etiqueta de curvas de nivel",
            CategoriaEstilo.Alineamiento => "Estilo de alineamiento",
            CategoriaEstilo.ConjuntoEtiquetasAlineamiento => "Etiquetas de alineamiento (progresivas, PC/PT/PI)",
            CategoriaEstilo.Perfil => "Estilo de perfil / rasante",
            CategoriaEstilo.ConjuntoEtiquetasPerfil => "Etiquetas de perfil (PIV, PCV, PTV, K)",
            CategoriaEstilo.VistaPerfil => "Estilo de vista de perfil",
            CategoriaEstilo.ConjuntoBandasPerfil => "Bandas / guitarra del perfil",
            CategoriaEstilo.EtiquetaCurvaVertical => "Etiqueta de curvas verticales (cóncava/convexa)",
            CategoriaEstilo.EtiquetaTangenteVertical => "Etiqueta de tangentes de rasante (pendiente)",
            CategoriaEstilo.EtiquetaQuiebrePendiente => "Etiqueta de quiebres de pendiente (PIV)",
            CategoriaEstilo.BandaDatosPerfil => "Banda de datos de perfil (cotas, corte/relleno)",
            CategoriaEstilo.BandaGeometriaHorizontal => "Banda de geometría horizontal (curvas)",
            CategoriaEstilo.BandaGeometriaVertical => "Banda de geometría vertical (tangentes/curvas)",
            CategoriaEstilo.LineaMuestreo => "Estilo de línea de muestreo",
            CategoriaEstilo.EtiquetaLineaMuestreo => "Etiqueta de línea de muestreo",
            CategoriaEstilo.Seccion => "Estilo de sección (terreno / superficies)",
            CategoriaEstilo.ConjuntoEtiquetasSeccion => "Etiquetas de sección",
            CategoriaEstilo.VistaSeccion => "Estilo de vista de sección",
            CategoriaEstilo.ConjuntoBandasSeccion => "Bandas de vista de sección",
            CategoriaEstilo.Ensamblaje => "Estilo de ensamblaje",
            CategoriaEstilo.Corredor => "Estilo de corredor",
            CategoriaEstilo.ConjuntoCodigos => "Conjunto de códigos (Code Set)",
            CategoriaEstilo.Forma => "Estilo de forma (materiales)",
            CategoriaEstilo.TablaMaterialSeccion => "Tabla de materiales en sección",
            CategoriaEstilo.TablaVolumenTotalSeccion => "Tabla de volumen total en sección",
            CategoriaEstilo.TablaMaterialQTO => "Tabla de materiales (QTO)",
            _ => c.ToString()
        };

        /// <summary>Crea un dibujo nuevo desde la plantilla y lo deja activo.</summary>
        public static void NuevoDibujoDesdePlantilla(string rutaDwt)
        {
            if (!File.Exists(rutaDwt)) throw new FileNotFoundException("No existe la plantilla.", rutaDwt);
            var doc = AcApp.DocumentManager.Add(rutaDwt);
            AcApp.DocumentManager.MdiActiveDocument = doc;
            Log.Info($"Dibujo nuevo creado desde la plantilla {Path.GetFileName(rutaDwt)}.");
        }

        /// <summary>
        /// Importa al dibujo actual todos los estilos de las categorías desde la plantilla.
        /// Los estilos con el mismo nombre se sobrescriben con los de la plantilla.
        /// </summary>
        public static int ImportarEstilosDesdePlantilla(string rutaDwt)
        {
            if (!File.Exists(rutaDwt)) throw new FileNotFoundException("No existe la plantilla.", rutaDwt);
            int total = 0;
            Database destino = CivilContext.Db;
            using (CivilContext.Doc.LockDocument())
            using (var origen = new Database(false, true))
            {
                origen.ReadDwgFile(rutaDwt, FileOpenMode.OpenForReadAndAllShare, true, null);
                origen.CloseInput(true);
                CivilDocument civOrigen = CivilDocument.GetCivilDocument(origen);
                using (Transaction tr = origen.TransactionManager.StartTransaction())
                {
                    foreach (CategoriaEstilo c in Enum.GetValues(typeof(CategoriaEstilo)))
                    {
                        var ids = new ObjectIdCollection();
                        foreach (var item in CivilContext.ListarEstilos(tr, Coleccion(civOrigen, c)))
                            ids.Add(item.Id);
                        if (ids.Count == 0) continue;
                        try
                        {
                            StyleBase.ExportTo(ids, destino, StyleConflictResolverType.Override);
                            total += ids.Count;
                        }
                        catch (Exception ex) { Log.Info($"No se pudieron importar estilos de '{Descripcion(c)}': {ex.Message}"); }
                    }
                    tr.Commit();
                }
            }
            Log.Info($"Se importaron {total} estilos desde {Path.GetFileName(rutaDwt)}.");
            return total;
        }

        /// <summary>Lista los estilos del dibujo actual agrupados por categoría.</summary>
        public static Dictionary<CategoriaEstilo, List<ItemEstilo>> ListarEstilosDibujo()
        {
            return CivilContext.Ejecutar("Listar estilos", tr =>
            {
                var res = new Dictionary<CategoriaEstilo, List<ItemEstilo>>();
                foreach (CategoriaEstilo c in Enum.GetValues(typeof(CategoriaEstilo)))
                {
                    try { res[c] = CivilContext.ListarEstilos(tr, Coleccion(CivilContext.CivDoc, c)); }
                    catch (Exception ex) { res[c] = new List<ItemEstilo>(); Log.Info($"{Descripcion(c)}: {ex.Message}"); }
                }
                Log.Info($"Estilos listados: {res.Sum(k => k.Value.Count)} en {res.Count(k => k.Value.Count > 0)} categorías.");
                return res;
            });
        }
    }
}

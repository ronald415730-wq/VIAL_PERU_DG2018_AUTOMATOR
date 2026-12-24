// =====================================================================================
//  MÓDULO 3b - ESTILOS, ETIQUETAS, BANDAS Y ACHURADOS DEL PERFIL (BIM_ROMS_CARRETERAS)
//  1. Estilo del perfil / rasante y de la vista de perfil.
//  2. Etiquetas de curvas verticales convexas (cresta) y cóncavas (columpio) y de tangentes.
//  3. Bandas (guitarra): cotas de terreno, cotas de rasante, altura de corte/relleno
//     (rasante - terreno), geometría horizontal (curvas del alineamiento) y geometría
//     vertical (tangentes y curvas de la rasante).
//  4. Achurados (hatch) entre perfiles: corte, relleno, personalizados con varios
//     límites y combinaciones de superficies (estratos).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.Civil;
using Autodesk.Civil.DatabaseServices;
using Autodesk.Civil.DatabaseServices.Styles;
using VialPeru.Plugin.Core;

namespace VialPeru.Plugin.Modules
{
    /// <summary>Qué bandas agregar a la vista de perfil y con qué estilo (nombre; vacío = el primero disponible).</summary>
    public sealed class OpcionesBandas
    {
        public bool Reemplazar { get; set; } = true;
        public bool CotasTerreno { get; set; } = true;
        public bool CotasRasante { get; set; } = true;
        public bool CorteRelleno { get; set; } = true;
        public bool GeometriaHorizontal { get; set; } = true;
        public bool GeometriaVertical { get; set; } = true;
        public string EstiloDatos { get; set; }
        public string EstiloCorteRelleno { get; set; }
        public string EstiloGeoHorizontal { get; set; }
        public string EstiloGeoVertical { get; set; }
        public double IntervaloMayor { get; set; } = 20;
        public double IntervaloMenor { get; set; } = 10;
    }

    /// <summary>Un límite de achurado personalizado.</summary>
    public sealed class LimiteAchurado
    {
        public ObjectId PerfilId { get; set; }
        public bool Superior { get; set; }
    }

    public static class modPerfilBandasAchurado
    {
        private static StylesRoot Estilos => CivilContext.CivDoc.Styles;

        // ---------------------------------------------------------------------------
        //  1. Estilos
        // ---------------------------------------------------------------------------

        public static void AplicarEstiloPerfil(ObjectId perfilId, string estilo)
        {
            CivilContext.Ejecutar("Estilo de perfil", tr =>
            {
                var p = tr.Abrir<Profile>(perfilId, OpenMode.ForWrite);
                p.StyleId = CivilContext.EstiloPorNombre(tr, Estilos.ProfileStyles, estilo);
                Log.Info($"Perfil '{p.Name}': estilo '{estilo}'.");
            });
        }

        public static void AplicarEstiloVista(ObjectId vistaId, string estilo)
        {
            CivilContext.Ejecutar("Estilo de vista de perfil", tr =>
            {
                var v = tr.Abrir<ProfileView>(vistaId, OpenMode.ForWrite);
                v.StyleId = CivilContext.EstiloPorNombre(tr, Estilos.ProfileViewStyles, estilo);
                Log.Info($"Vista '{v.Name}': estilo '{estilo}'.");
            });
        }

        // ---------------------------------------------------------------------------
        //  2. Etiquetas de curvas verticales y tangentes
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Etiqueta la rasante en la vista: curvas convexas (cresta), cóncavas (columpio) y, si se indica, tangentes
        /// (pendiente). Los estilos salen de Profile Label Styles &gt; Curve / Line.
        /// </summary>
        public static int EtiquetarCurvasVerticales(ObjectId vistaId, ObjectId rasanteId, string estiloConvexa, string estiloConcava, string estiloTangente)
        {
            return CivilContext.Ejecutar("Etiquetas de curvas verticales", tr =>
            {
                var pl = Estilos.LabelStyles.ProfileLabelStyles;
                int n = 0;
                if (!string.IsNullOrWhiteSpace(estiloConvexa))
                { ProfileCrestCurveLabelGroup.Create(vistaId, rasanteId, CivilContext.EstiloPorNombre(tr, pl.CurveLabelStyles, estiloConvexa)); n++; }
                if (!string.IsNullOrWhiteSpace(estiloConcava))
                { ProfileSagCurveLabelGroup.Create(vistaId, rasanteId, CivilContext.EstiloPorNombre(tr, pl.CurveLabelStyles, estiloConcava)); n++; }
                if (!string.IsNullOrWhiteSpace(estiloTangente))
                { ProfileLineLabelGroup.Create(vistaId, rasanteId, CivilContext.EstiloPorNombre(tr, pl.LineLabelStyles, estiloTangente)); n++; }
                Log.Info($"{n} grupos de etiquetas creados (convexas / cóncavas / tangentes).");
                return n;
            });
        }

        // ---------------------------------------------------------------------------
        //  3. Bandas
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Configura las bandas inferiores de la vista de perfil:
        ///  - Cotas de terreno   (Datos de perfil, Perfil 1 = TN)
        ///  - Cotas de rasante   (Datos de perfil, Perfil 1 = rasante)
        ///  - Corte / relleno    (Datos de perfil, Perfil 1 = TN, Perfil 2 = rasante: el estilo de banda
        ///                        debe mostrar la diferencia de cotas, p. ej. "Cut/Fill" o "Elevations and Stations")
        ///  - Geometría horizontal (curvas del alineamiento)
        ///  - Geometría vertical (tangentes y curvas de la rasante)
        /// </summary>
        public static int ConfigurarBandas(ObjectId vistaId, ObjectId terrenoId, ObjectId rasanteId, OpcionesBandas op)
        {
            return CivilContext.Ejecutar("Bandas de perfil", tr =>
            {
                var pv = tr.Abrir<ProfileView>(vistaId, OpenMode.ForWrite);
                var bs = Estilos.BandStyles;
                ProfileViewBandItemCollection col = op.Reemplazar
                    ? new ProfileViewBandItemCollection(vistaId, BandLocationType.Bottom)
                    : pv.Bands.GetBottomBandItems();

                int n = 0;
                void Agregar(BandType tipo, object coleccion, string estilo, string clave, Action<ProfileViewBandItem> ajustar)
                {
                    string nombre = NombreEstilo(tr, coleccion, estilo, clave);
                    if (nombre == null) { Log.Info($"No hay estilos de banda {tipo} en el dibujo (importe la plantilla)."); return; }
                    col.Add(tipo, nombre);
                    var item = col[col.Count - 1];
                    item.Gap = 0;
                    item.ShowLabels = true;
                    item.MajorInterval = op.IntervaloMayor;
                    item.MinorInterval = op.IntervaloMenor;
                    ajustar?.Invoke(item);
                    n++;
                }

                var datos = bs.ProfileViewProfileDataBandStyles;
                if (op.CotasTerreno && !terrenoId.IsNull)
                    Agregar(BandType.ProfileData, datos, op.EstiloDatos, "elev", i => { i.Profile1Id = terrenoId; i.Profile2Id = terrenoId; });
                if (op.CotasRasante && !rasanteId.IsNull)
                    Agregar(BandType.ProfileData, datos, op.EstiloDatos, "elev", i => { i.Profile1Id = rasanteId; i.Profile2Id = rasanteId; });
                if (op.CorteRelleno && !terrenoId.IsNull && !rasanteId.IsNull)
                    Agregar(BandType.ProfileData, datos, op.EstiloCorteRelleno, "cut", i => { i.Profile1Id = terrenoId; i.Profile2Id = rasanteId; });
                if (op.GeometriaHorizontal)
                    Agregar(BandType.HorizontalGeometry, bs.ProfileViewHorizontalGeometryBandStyles, op.EstiloGeoHorizontal, "geom", null);
                if (op.GeometriaVertical && !rasanteId.IsNull)
                    Agregar(BandType.VerticalGeometry, bs.ProfileViewVerticalGeometryBandStyles, op.EstiloGeoVertical, "geom", i => { i.Profile1Id = rasanteId; });

                pv.Bands.SetBottomBandItems(col);
                Log.Info($"Vista '{pv.Name}': {n} bandas configuradas (terreno, rasante, corte/relleno, geometría).");
                return n;
            });
        }

        /// <summary>Nombre del estilo indicado; si está vacío, el primero que contenga la clave, o el primero de la colección.</summary>
        private static string NombreEstilo(Transaction tr, object coleccion, string elegido, string clave)
        {
            var lista = CivilContext.ListarEstilos(tr, coleccion);
            if (lista.Count == 0) return null;
            if (!string.IsNullOrWhiteSpace(elegido) && lista.Any(x => x.Nombre == elegido)) return elegido;
            return (lista.FirstOrDefault(x => x.Nombre.IndexOf(clave, StringComparison.OrdinalIgnoreCase) >= 0) ?? lista[0]).Nombre;
        }

        // ---------------------------------------------------------------------------
        //  4. Achurados
        // ---------------------------------------------------------------------------

        /// <summary>Achurado entre un perfil superior y uno inferior con un estilo de forma (Shape style).</summary>
        public static void Achurar(ObjectId vistaId, string nombre, ObjectId superiorId, ObjectId inferiorId, string estiloForma)
        {
            AchurarVarios(vistaId, nombre, new[] { new LimiteAchurado { PerfilId = superiorId, Superior = true },
                                                   new LimiteAchurado { PerfilId = inferiorId, Superior = false } }, estiloForma);
        }

        /// <summary>Corte: el terreno está arriba y la rasante abajo.</summary>
        public static void AchurarCorte(ObjectId vistaId, ObjectId terrenoId, ObjectId rasanteId, string estiloForma)
            => Achurar(vistaId, "CORTE", terrenoId, rasanteId, estiloForma ?? "Cut");

        /// <summary>Relleno: la rasante está arriba y el terreno abajo.</summary>
        public static void AchurarRelleno(ObjectId vistaId, ObjectId terrenoId, ObjectId rasanteId, string estiloForma)
            => Achurar(vistaId, "RELLENO", rasanteId, terrenoId, estiloForma ?? "Fill");

        /// <summary>
        /// Achurado personalizado con varios límites superiores e inferiores (equivale a la pestaña
        /// Hatch de Profile View Properties). Si ya existe un área con ese nombre se reemplaza.
        /// </summary>
        public static void AchurarVarios(ObjectId vistaId, string nombre, IList<LimiteAchurado> limites, string estiloForma)
        {
            var sup = limites.Where(l => l.Superior && !l.PerfilId.IsNull).ToList();
            var inf = limites.Where(l => !l.Superior && !l.PerfilId.IsNull).ToList();
            if (sup.Count == 0 || inf.Count == 0) throw new ArgumentException("Indique al menos un perfil superior y uno inferior.");
            CivilContext.Ejecutar("Achurado de perfil", tr =>
            {
                var pv = tr.Abrir<ProfileView>(vistaId, OpenMode.ForWrite);
                ObjectId forma = CivilContext.EstiloPorNombre(tr, Estilos.ShapeStyles, estiloForma);
                if (string.IsNullOrWhiteSpace(nombre)) nombre = "ACHURADO";
                foreach (ProfileHatchArea h in pv.HatchAreas.Cast<ProfileHatchArea>().ToList())
                    if (string.Equals(h.Name, nombre, StringComparison.OrdinalIgnoreCase)) pv.HatchAreas.Remove(h.Name);
                pv.HatchAreas.Add(nombre, sup[0].PerfilId, inf[0].PerfilId, forma);
                var area = pv.HatchAreas.Cast<ProfileHatchArea>().First(h => h.Name == nombre);
                foreach (var l in sup.Skip(1)) area.Criteria.Add(l.PerfilId, HatchCriteriaBoundaryType.Upper);
                foreach (var l in inf.Skip(1)) area.Criteria.Add(l.PerfilId, HatchCriteriaBoundaryType.Lower);
                Log.Info($"Achurado '{nombre}' en '{pv.Name}': {sup.Count} límite(s) superior(es), {inf.Count} inferior(es), forma '{estiloForma}'.");
            });
        }

        /// <summary>
        /// Combinación de superficies (estratos): crea (o reutiliza) el perfil de cada superficie, en el orden
        /// dado de arriba hacia abajo, y achura entre cada par consecutivo.
        /// </summary>
        public static int CombinarSuperficies(ObjectId alineamientoId, ObjectId vistaId, IList<ObjectId> superficies,
            string estiloForma, ConfiguracionEstilos estilos)
        {
            if (superficies.Count < 2) throw new ArgumentException("Marque al menos 2 superficies.");
            var perfiles = new List<(string nombre, ObjectId id)>();
            foreach (ObjectId sid in superficies)
            {
                string nombreSup = CivilContext.Ejecutar("Nombre", tr => tr.Abrir<Autodesk.Civil.DatabaseServices.Surface>(sid).Name);
                ObjectId existente = CivilContext.Ejecutar("Buscar perfil", tr =>
                    tr.Abrir<Alignment>(alineamientoId).GetProfileIds().Cast<ObjectId>()
                      .FirstOrDefault(id => tr.Abrir<Profile>(id).Name.Equals($"TN {nombreSup}", StringComparison.OrdinalIgnoreCase)));
                ObjectId pid = existente.IsNull ? modPerfilRasante.PerfilTerreno(alineamientoId, sid, $"TN {nombreSup}", estilos) : existente;
                perfiles.Add((nombreSup, pid));
            }
            int n = 0;
            for (int i = 0; i < perfiles.Count - 1; i++)
            {
                try
                {
                    Achurar(vistaId, $"ESTRATO {perfiles[i].nombre} - {perfiles[i + 1].nombre}", perfiles[i].id, perfiles[i + 1].id, estiloForma);
                    n++;
                }
                catch (Exception ex) { Log.Info($"Estrato {perfiles[i].nombre} / {perfiles[i + 1].nombre}: {ex.Message}"); }
            }
            return n;
        }

        /// <summary>Lista las áreas de achurado de la vista.</summary>
        public static List<string> Achurados(ObjectId vistaId)
            => CivilContext.Ejecutar("Listar achurados", tr =>
                tr.Abrir<ProfileView>(vistaId).HatchAreas.Cast<ProfileHatchArea>().Select(h => $"{h.Name}  [{h.ShapeStyleName}]").ToList());

        public static void QuitarAchurado(ObjectId vistaId, string nombre)
            => CivilContext.Ejecutar("Quitar achurado", tr => tr.Abrir<ProfileView>(vistaId, OpenMode.ForWrite).HatchAreas.Remove(nombre));
    }
}

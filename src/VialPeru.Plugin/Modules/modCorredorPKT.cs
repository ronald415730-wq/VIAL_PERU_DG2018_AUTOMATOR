// =====================================================================================
//  MÓDULO 4 - ENSAMBLAJES (.PKT), CORREDOR Y SUPERFICIES DE DISEÑO
//  1. Listar los .pkt (Subassembly Composer) de una carpeta, importarlos al dibujo y armar
//     el ensamblaje (lado derecho e izquierdo, encadenando cada subensamblaje al anterior).
//  2. Crear el corredor: alineamiento + rasante + ensamblaje, frecuencias (incluidos los puntos
//     de geometría horizontal, vertical y de peralte) y objetivos de superficie / ancho.
//  3. Superficies TOP y DATUM a partir de los códigos de enlace de los .pkt.
//  4. Borde "extensión del corredor" en TOP y DATUM para no triangular fuera de los taludes.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.Civil;
using Autodesk.Civil.DatabaseServices;
using VialPeru.Plugin.Core;
using CivilPoint = Autodesk.Civil.DatabaseServices.Point;

namespace VialPeru.Plugin.Modules
{
    public sealed class ParametrosCorredor
    {
        public string Nombre { get; set; } = "Corredor DG-2018";
        public ObjectId AlineamientoId { get; set; }
        public ObjectId RasanteId { get; set; }
        public ObjectId EnsamblajeId { get; set; }
        public ObjectId SuperficieTerrenoId { get; set; }
        /// <summary>Alineamientos/polilíneas para objetivos de ancho (sobreancho, bermas variables). Opcional.</summary>
        public List<ObjectId> ObjetivosAncho { get; } = new List<ObjectId>();
        public double FrecuenciaTangentes { get; set; } = 10;
        public double FrecuenciaCurvas { get; set; } = 5;
        public double FrecuenciaEspirales { get; set; } = 5;
        public double FrecuenciaCurvasVerticales { get; set; } = 5;
        public bool EnPuntosGeometriaHorizontal { get; set; } = true;
        public bool EnPuntosGeometriaVertical { get; set; } = true;
        public bool EnPuntosPeralte { get; set; } = true;
        /// <summary>Códigos de enlace para la superficie TOP (rasante / acabado).</summary>
        public List<string> CodigosTop { get; set; } = new List<string> { "Top", "Pave", "Crown", "ETW", "Daylight" };
        /// <summary>Códigos de enlace para la superficie DATUM (subrasante / movimiento de tierras).</summary>
        public List<string> CodigosDatum { get; set; } = new List<string> { "Datum", "Subbase", "Daylight" };
    }

    public static class modCorredorPKT
    {
        // ---------------------------------------------------------------------------
        //  1. Subensamblajes .pkt y ensamblaje
        // ---------------------------------------------------------------------------

        public static List<string> ListarPKT(string carpeta) => ListarPKT(carpeta, false);

        /// <summary>Lista los .pkt de una carpeta (opcionalmente con subcarpetas), ordenados por nombre.</summary>
        public static List<string> ListarPKT(string carpeta, bool subcarpetas)
        {
            if (string.IsNullOrWhiteSpace(carpeta) || !Directory.Exists(carpeta)) return new List<string>();
            try
            {
                return Directory.GetFiles(carpeta, "*.pkt", subcarpetas ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                    .OrderBy(f => Path.GetFileName(f), StringComparer.CurrentCultureIgnoreCase).ToList();
            }
            catch (UnauthorizedAccessException) { return Directory.GetFiles(carpeta, "*.pkt").ToList(); }
        }

        /// <summary>Importa los .pkt al dibujo (catálogo de subensamblajes) sin armar ensamblaje, en fila desde un punto.</summary>
        public static int ImportarAlDibujo(IList<string> pkts, Point3d inicio, double separacion = 6.0)
        {
            return CivilContext.Ejecutar("Importar .pkt al dibujo", tr =>
            {
                int n = 0;
                foreach (var pkt in pkts)
                {
                    if (!VialPeru.Normativa.Obras.PktInfo.PareceZip(pkt)) { Log.Info($"Omitido (no es .pkt válido): {pkt}"); continue; }
                    var id = ImportarPKT(tr, pkt, SubassemblySideType.Right, new Point3d(inicio.X + n * separacion, inicio.Y, 0));
                    Log.Info($"Importado: {Path.GetFileName(pkt)}");
                    n++;
                }
                return n;
            });
        }

        /// <summary>
        /// Agrega .pkt a un ensamblaje EXISTENTE: cada lado se engancha al punto más exterior de ese lado
        /// (o al eje si el lado está vacío) y se siguen encadenando.
        /// </summary>
        public static int AgregarAEnsamblaje(ObjectId asmId, IList<string> pktDerecha, IList<string> pktIzquierda)
        {
            return CivilContext.Ejecutar("Agregar a ensamblaje", tr =>
            {
                var asm = tr.Abrir<Assembly>(asmId, OpenMode.ForWrite);
                var existentes = new List<ObjectId>();
                foreach (AssemblyGroup g in asm.Groups) existentes.AddRange(g.GetSubassemblyIds().Cast<ObjectId>());
                Point3d ubic = asm.Location;
                int n = 0;
                foreach (var (lista, lado, signo, suf) in new[] { (pktDerecha, SubassemblySideType.Right, 1, "_DER"), (pktIzquierda, SubassemblySideType.Left, -1, "_IZQ") })
                {
                    if (lista == null || lista.Count == 0) continue;
                    CivilPoint gancho = null;
                    foreach (var sid in existentes)
                        foreach (CivilPoint p in tr.Abrir<Subassembly>(sid).Points)
                            if (p.Offset * signo > 0 && (gancho == null || Math.Abs(p.Offset) > Math.Abs(gancho.Offset))) gancho = p;
                    ObjectId anterior = ObjectId.Null;
                    foreach (var pkt in lista)
                    {
                        ObjectId sa = ImportarPKT(tr, pkt, lado, ubic, suf);
                        CivilPoint g = anterior.IsNull ? gancho : PuntoExterior(tr, anterior);
                        if (g != null) asm.AddSubassembly(sa, g); else asm.AddSubassembly(sa);
                        anterior = sa; n++;
                    }
                }
                Log.Info($"Se agregaron {n} subensamblajes al ensamblaje '{asm.Name}'.");
                return n;
            });
        }

        /// <summary>
        /// Importa un .pkt al dibujo como subensamblaje (si ya existe uno con ese nombre, lo reutiliza).
        /// <paramref name="lado"/> fija el lado (Izquierda/Derecha) del subensamblaje creado.
        /// </summary>
        public static ObjectId ImportarPKT(Transaction tr, string rutaPkt, SubassemblySideType lado, Point3d ubicacion, string sufijo = "")
        {
            var col = CivilContext.CivDoc.SubassemblyCollection;
            string nombre = Path.GetFileNameWithoutExtension(rutaPkt) + sufijo;
            nombre = CivilContext.NombreUnico(nombre, n => col.GetSubassemblyIdsByName(n).Count > 0);
            ObjectId id = col.ImportSACSubassembly(nombre, rutaPkt, ubicacion);
            var sa = tr.Abrir<Subassembly>(id, OpenMode.ForWrite);
            if (sa.HasSide) sa.Side = lado;
            return id;
        }

        /// <summary>
        /// Arma un ensamblaje con los .pkt indicados para cada lado, en el orden dado (del eje hacia afuera):
        /// el primero se une al eje del ensamblaje y cada siguiente al punto más exterior del anterior.
        /// </summary>
        public static ObjectId ArmarEnsamblaje(string nombre, IList<string> pktDerecha, IList<string> pktIzquierda,
            Point3d ubicacion, ConfiguracionEstilos estilos) => ArmarEnsamblaje(nombre, pktDerecha, pktIzquierda, ubicacion, estilos, AssemblyType.UndividedCrownedRoad);

        public static ObjectId ArmarEnsamblaje(string nombre, IList<string> pktDerecha, IList<string> pktIzquierda,
            Point3d ubicacion, ConfiguracionEstilos estilos, AssemblyType tipo)
        {
            return CivilContext.Ejecutar("Armar ensamblaje", tr =>
            {
                var civ = CivilContext.CivDoc;
                nombre = CivilContext.NombreUnico(nombre, n => Existe(tr, civ.AssemblyCollection, n));
                ObjectId asmId = civ.AssemblyCollection.Add(nombre, tipo, ubicacion,
                    estilos.Id(tr, CategoriaEstilo.Ensamblaje), estilos.Id(tr, CategoriaEstilo.ConjuntoCodigos));
                var asm = tr.Abrir<Assembly>(asmId, OpenMode.ForWrite);
                int n = 0;
                n += Encadenar(tr, asm, pktDerecha, SubassemblySideType.Right, ubicacion, "_DER");
                n += Encadenar(tr, asm, pktIzquierda, SubassemblySideType.Left, ubicacion, "_IZQ");
                Log.Info($"Ensamblaje '{nombre}' armado con {n} subensamblajes .pkt.");
                return asmId;
            });
        }

        private static int Encadenar(Transaction tr, Assembly asm, IList<string> pkts, SubassemblySideType lado, Point3d ubicacion, string sufijo)
        {
            ObjectId anterior = ObjectId.Null;
            int n = 0;
            foreach (string pkt in pkts ?? new List<string>())
            {
                ObjectId sa = ImportarPKT(tr, pkt, lado, ubicacion, sufijo);
                if (anterior.IsNull) asm.AddSubassembly(sa);
                else
                {
                    CivilPoint gancho = PuntoExterior(tr, anterior);
                    if (gancho != null) asm.AddSubassembly(sa, gancho); else asm.AddSubassembly(sa);
                }
                anterior = sa; n++;
            }
            return n;
        }

        /// <summary>Punto de mayor |desfase| del subensamblaje: donde se engancha el siguiente.</summary>
        private static CivilPoint PuntoExterior(Transaction tr, ObjectId subassemblyId)
        {
            var sa = tr.Abrir<Subassembly>(subassemblyId);
            CivilPoint mejor = null;
            foreach (CivilPoint p in sa.Points)
                if (mejor == null || Math.Abs(p.Offset) >= Math.Abs(mejor.Offset)) mejor = p;
            return mejor;
        }

        private static bool Existe(Transaction tr, AssemblyCollection col, string nombre)
            => CivilContext.Ids(col).Any(id => string.Equals(tr.Abrir<Assembly>(id).Name, nombre, StringComparison.OrdinalIgnoreCase));

        public static List<ItemEstilo> Ensamblajes()
        {
            return CivilContext.Ejecutar("Listar ensamblajes", tr =>
                CivilContext.Ids(CivilContext.CivDoc.AssemblyCollection)
                    .Select(id => new ItemEstilo(tr.Abrir<Assembly>(id).Name, id)).OrderBy(x => x.Nombre).ToList());
        }

        // ---------------------------------------------------------------------------
        //  2. Corredor
        // ---------------------------------------------------------------------------

        public static ObjectId CrearCorredor(ParametrosCorredor p, ConfiguracionEstilos estilos)
        {
            return CivilContext.Ejecutar("Crear corredor", tr =>
            {
                var civ = CivilContext.CivDoc;
                ObjectId corId = civ.CorridorCollection.Add(p.Nombre, "Eje", p.AlineamientoId, p.RasanteId, "Región 1", p.EnsamblajeId);
                var cor = tr.Abrir<Corridor>(corId, OpenMode.ForWrite);
                ObjectId estiloCor = estilos.Id(tr, CategoriaEstilo.Corredor);
                if (!estiloCor.IsNull) cor.StyleId = estiloCor;
                ObjectId codeSet = estilos.Id(tr, CategoriaEstilo.ConjuntoCodigos);
                if (!codeSet.IsNull) cor.CodeSetStyleId = codeSet;

                foreach (Baseline bl in cor.Baselines)
                    foreach (BaselineRegion reg in bl.BaselineRegions)
                    {
                        AppliedAssemblySetting s = reg.AppliedAssemblySetting;
                        s.FrequencyAlongTangents = p.FrecuenciaTangentes;
                        s.FrequencyAlongCurves = p.FrecuenciaCurvas;
                        s.FrequencyAlongSpirals = p.FrecuenciaEspirales;
                        s.FrequencyAlongProfileCurves = p.FrecuenciaCurvasVerticales;
                        s.AppliedAtHorizontalGeometryPoints = p.EnPuntosGeometriaHorizontal;
                        s.AppliedAtProfileGeometryPoints = p.EnPuntosGeometriaVertical;
                        s.AppliedAtProfileHighLowPoints = p.EnPuntosGeometriaVertical;
                        s.AppliedAtSuperelevationCriticalPoints = p.EnPuntosPeralte;
                        AsignarObjetivos(reg, p);
                    }
                cor.Rebuild();
                Log.Info($"Corredor '{p.Nombre}' creado y regenerado.");
                return corId;
            });
        }

        /// <summary>Objetivos: toda superficie → terreno natural; todo ancho/desfase → alineamientos indicados.</summary>
        private static void AsignarObjetivos(BaselineRegion reg, ParametrosCorredor p)
        {
            SubassemblyTargetInfoCollection objetivos = reg.GetTargets();
            int sup = 0, ancho = 0;
            foreach (SubassemblyTargetInfo t in objetivos)
            {
                if (t.TargetType == SubassemblyLogicalNameType.Surface && !p.SuperficieTerrenoId.IsNull)
                {
                    t.TargetIds = new ObjectIdCollection { p.SuperficieTerrenoId };
                    sup++;
                }
                else if (t.TargetType == SubassemblyLogicalNameType.Offset && p.ObjetivosAncho.Count > 0)
                {
                    t.TargetIds = new ObjectIdCollection(p.ObjetivosAncho.ToArray());
                    t.TargetToOption = SubassemblyTargetToOption.Nearest;
#if !C3D2024
                    t.UseSameSideTarget = true;   // propiedad nueva desde Civil 3D 2025
#endif
                    ancho++;
                }
            }
            reg.SetTargets(objetivos);
            Log.Info($"Objetivos asignados: {sup} de superficie, {ancho} de ancho.");
        }

        // ---------------------------------------------------------------------------
        //  3 y 4. Superficies TOP / DATUM con borde de extensión del corredor
        // ---------------------------------------------------------------------------

        public static (ObjectId top, ObjectId datum) CrearSuperficiesCorredor(ObjectId corredorId, ParametrosCorredor p, ConfiguracionEstilos estilos)
        {
            return CivilContext.Ejecutar("Superficies del corredor", tr =>
            {
                var cor = tr.Abrir<Corridor>(corredorId, OpenMode.ForWrite);
                string[] codigos = cor.GetLinkCodes();
                ObjectId estilo = estilos.Id(tr, CategoriaEstilo.Superficie);
                string nombre = cor.Name;

                CorridorSurface top = CrearSuperficie(cor, $"{nombre} - TOP", estilo, codigos, p.CodigosTop, OverhangCorrectionType.TopLinks);
                CorridorSurface datum = CrearSuperficie(cor, $"{nombre} - DATUM", estilo, codigos, p.CodigosDatum, OverhangCorrectionType.BottomLinks);
                cor.Rebuild();
                Log.Info($"Superficies TOP ({p.CodigosTop.Count} códigos) y DATUM creadas con borde de extensión del corredor.");
                return (top.SurfaceId, datum.SurfaceId);
            });
        }

        private static CorridorSurface CrearSuperficie(Corridor cor, string nombre, ObjectId estilo, string[] disponibles,
            List<string> deseados, OverhangCorrectionType correccion)
        {
            if (cor.CorridorSurfaces.SurfaceNames().Contains(nombre)) cor.CorridorSurfaces.Remove(nombre);
            CorridorSurface cs = estilo.IsNull ? cor.CorridorSurfaces.Add(nombre) : cor.CorridorSurfaces.Add(nombre, estilo);
            var usados = new List<string>();
            foreach (string c in deseados)
            {
                string real = disponibles.FirstOrDefault(d => string.Equals(d, c, StringComparison.OrdinalIgnoreCase));
                if (real == null) continue;
                cs.AddLinkCode(real, true);
                usados.Add(real);
            }
            if (usados.Count == 0)
                Log.Info($"'{nombre}': ninguno de los códigos [{string.Join(", ", deseados)}] existe en el corredor. Códigos disponibles: {string.Join(", ", disponibles)}.");
            cs.OverhangCorrection = correccion;
            cs.Boundaries.AddCorridorExtentsBoundary("Extensión del corredor");
            return cs;
        }

        public static List<string> CodigosEnlace(ObjectId corredorId)
            => CivilContext.Ejecutar("Códigos del corredor", tr => tr.Abrir<Corridor>(corredorId).GetLinkCodes().OrderBy(c => c).ToList());

        public static List<string> CodigosForma(ObjectId corredorId)
            => CivilContext.Ejecutar("Formas del corredor", tr => tr.Abrir<Corridor>(corredorId).GetShapeCodes().OrderBy(c => c).ToList());

        public static List<ItemEstilo> Corredores()
        {
            return CivilContext.Ejecutar("Listar corredores", tr =>
                CivilContext.Ids(CivilContext.CivDoc.CorridorCollection)
                    .Select(id => new ItemEstilo(tr.Abrir<Corridor>(id).Name, id)).OrderBy(x => x.Nombre).ToList());
        }
    }
}

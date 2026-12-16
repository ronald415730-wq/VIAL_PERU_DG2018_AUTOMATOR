// =====================================================================================
//  MÓDULO 3 - PERFIL LONGITUDINAL Y DISEÑO DE RASANTE
//  1. Perfil de terreno natural + vista de perfil con bandas (guitarra) de la plantilla.
//  2. Rasante: Método A (vértices PIV con curvas parabólicas simétricas/asimétricas) o
//     Método B (tangentes fijas + curvas verticales libres entre ellas).
//  3. Longitud de cada curva vertical con el K mínimo DG-2018 (parada o adelantamiento).
//  4. Continuar una rasante existente con tramos nuevos y verificar/etiquetar.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.Civil.DatabaseServices;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;

namespace VialPeru.Plugin.Modules
{
    /// <summary>Curva vertical que se crea en un PIV.</summary>
    public enum TipoCurvaRasante { Parabola, ParabolaAsimetrica, Circular, SinCurva }

    /// <summary>Vértice de rasante ingresado en la grilla del formulario.</summary>
    public sealed class VerticePIV
    {
        /// <summary>Parábola simétrica (por defecto), asimétrica, circular o sin curva.</summary>
        public TipoCurvaRasante Tipo { get; set; } = TipoCurvaRasante.Parabola;
        /// <summary>Radio de la curva circular (m). 0 = R equivalente a la longitud DG-2018 (R = L / A).</summary>
        public double Radio { get; set; }
        public double Progresiva { get; set; }
        public double Cota { get; set; }
        /// <summary>Longitud de curva (m). 0 = calcular con el K mínimo DG-2018.</summary>
        public double LongitudCurva { get; set; }
        /// <summary>Para curvas asimétricas: longitud de la rama de salida (m). 0 = simétrica.</summary>
        public double LongitudSalida { get; set; }
    }

    public sealed class FilaCurvaVertical
    {
        public int Nro { get; set; }
        public string Tipo { get; set; }          // Convexa / Cóncava
        public double ProgresivaPIV { get; set; }
        public double CotaPIV { get; set; }
        public double PendienteEntrada { get; set; } // %
        public double PendienteSalida { get; set; }  // %
        public double Longitud { get; set; }
        public double K { get; set; }
        public double KMinimo { get; set; }
        public double PCV => ProgresivaPIV - Longitud / 2;
        public double PTV => ProgresivaPIV + Longitud / 2;
        public bool Cumple { get; set; }
    }

    public static class modPerfilRasante
    {
        private static DG2018 Norma => modAlineamientoDG2018.Normativa;

        // ---------------------------------------------------------------------------
        //  1. Terreno natural y vista de perfil
        // ---------------------------------------------------------------------------

        public static ObjectId PerfilTerreno(ObjectId alineamientoId, ObjectId superficieId, string nombre, ConfiguracionEstilos estilos)
        {
            return CivilContext.Ejecutar("Perfil de terreno", tr =>
            {
                nombre = NombrePerfilLibre(tr, alineamientoId, nombre);
                ObjectId id = Profile.CreateFromSurface(nombre, alineamientoId, superficieId, CivilContext.Capa(tr, "C-PERF-TN", 8),
                    estilos.Id(tr, CategoriaEstilo.Perfil), estilos.Id(tr, CategoriaEstilo.ConjuntoEtiquetasPerfil));
                Log.Info($"Perfil de terreno natural '{nombre}' creado.");
                return id;
            });
        }

        /// <summary>Crea la vista de perfil en el punto que indique el usuario, con su conjunto de bandas.</summary>
        public static ObjectId VistaPerfil(ObjectId alineamientoId, string nombre, ConfiguracionEstilos estilos)
        {
            var r = CivilContext.Ed.GetPoint(new PromptPointOptions("\nPunto de inserción de la vista de perfil: "));
            if (r.Status != PromptStatus.OK) return ObjectId.Null;
            return CivilContext.Ejecutar("Vista de perfil", tr =>
            {
                ObjectId banda = estilos.Id(tr, CategoriaEstilo.ConjuntoBandasPerfil), estilo = estilos.Id(tr, CategoriaEstilo.VistaPerfil);
                // Los nombres de vista de perfil deben ser únicos en todo el dibujo: se prueba con (2), (3)...
                for (int i = 1; i <= 50; i++)
                {
                    string n = i == 1 ? nombre : $"{nombre} ({i})";
                    try
                    {
                        ObjectId id = ProfileView.Create(alineamientoId, r.Value, n, banda, estilo);
                        Log.Info($"Vista de perfil '{n}' creada con las bandas de la plantilla.");
                        return id;
                    }
                    catch (Exception ex) when (ex.Message.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0
                                            || ex.Message.IndexOf("nombre", StringComparison.OrdinalIgnoreCase) >= 0
                                            || ex.Message.IndexOf("duplic", StringComparison.OrdinalIgnoreCase) >= 0) { }
                }
                throw new InvalidOperationException("No se encontró un nombre libre para la vista de perfil.");
            });
        }

        /// <summary>
        /// En un solo paso: reconoce la superficie, crea el perfil de terreno natural y la vista de perfil
        /// (que lo dibuja). Devuelve (perfilTN, vista).
        /// </summary>
        public static (ObjectId perfil, ObjectId vista) TerrenoYVista(ObjectId alineamientoId, ObjectId superficieId,
            string nombrePerfil, ConfiguracionEstilos estilos)
        {
            ObjectId tn = PerfilTerreno(alineamientoId, superficieId, nombrePerfil, estilos);
            string nombreAlin = CivilContext.Ejecutar("Nombre", tr => tr.Abrir<Alignment>(alineamientoId).Name);
            ObjectId vista = VistaPerfil(alineamientoId, $"VP {nombreAlin}", estilos);
            return (tn, vista);
        }

        /// <summary>Nombre libre entre los perfiles del alineamiento (evita "The profile name already exists").</summary>
        public static string NombrePerfilLibre(Transaction tr, ObjectId alineamientoId, string nombre)
        {
            var usados = new HashSet<string>(tr.Abrir<Alignment>(alineamientoId).GetProfileIds().Cast<ObjectId>()
                .Select(id => tr.Abrir<Profile>(id).Name), StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(nombre)) nombre = "RASANTE";
            return CivilContext.NombreUnico(nombre.Trim(), usados.Contains);
        }

        /// <summary>Siguiente nombre de rasante libre ("RASANTE 1", "RASANTE 2", ...) para crear varias en el mismo perfil.</summary>
        public static string SiguienteNombreRasante(ObjectId alineamientoId, string baseNombre)
        {
            return CivilContext.Ejecutar("Nombre de rasante", tr =>
            {
                var usados = new HashSet<string>(tr.Abrir<Alignment>(alineamientoId).GetProfileIds().Cast<ObjectId>()
                    .Select(id => tr.Abrir<Profile>(id).Name), StringComparer.OrdinalIgnoreCase);
                if (string.IsNullOrWhiteSpace(baseNombre)) baseNombre = "RASANTE";
                baseNombre = System.Text.RegularExpressions.Regex.Replace(baseNombre.Trim(), @"\s*(\(\d+\)|\d+)$", "");
                int i = 1;
                while (usados.Contains($"{baseNombre} {i}")) i++;
                return $"{baseNombre} {i}";
            });
        }

        public static List<ItemEstilo> VistasPerfil(ObjectId alineamientoId)
        {
            return CivilContext.Ejecutar("Listar vistas de perfil", tr =>
                tr.Abrir<Alignment>(alineamientoId).GetProfileViewIds().Cast<ObjectId>()
                  .Select(id => new ItemEstilo(tr.Abrir<ProfileView>(id).Name, id)).OrderBy(x => x.Nombre).ToList());
        }

        // ---------------------------------------------------------------------------
        //  2 y 3. Rasante
        // ---------------------------------------------------------------------------

        /// <summary>Longitud DG-2018 de la curva en el vértice i (entre las pendientes de llegada y salida).</summary>
        public static double LongitudDG(IList<VerticePIV> v, int i, double velocidad, bool adelantamiento)
        {
            double g1 = Geometria.Pendiente(v[i - 1].Progresiva, v[i - 1].Cota, v[i].Progresiva, v[i].Cota);
            double g2 = Geometria.Pendiente(v[i].Progresiva, v[i].Cota, v[i + 1].Progresiva, v[i + 1].Cota);
            if (Math.Abs(g2 - g1) < 0.05) return 0;   // quiebre despreciable: sin curva
            return Norma.LongitudCurvaVertical(velocidad, g1, g2, adelantamiento).L;
        }

        /// <summary>Método A: rasante por vértices PIV con curvas parabólicas en cada vértice interior.</summary>
        public static ObjectId RasantePorPIV(ObjectId alineamientoId, string nombre, IList<VerticePIV> vertices,
            double velocidad, bool adelantamiento, ConfiguracionEstilos estilos)
        {
            Validar(vertices);
            return CivilContext.Ejecutar("Rasante por PIV", tr =>
            {
                nombre = NombrePerfilLibre(tr, alineamientoId, nombre);
                ObjectId id = Profile.CreateByLayout(nombre, alineamientoId, CivilContext.Capa(tr, "C-PERF-RAS", 1),
                    estilos.Id(tr, CategoriaEstilo.Perfil), estilos.Id(tr, CategoriaEstilo.ConjuntoEtiquetasPerfil));
                var perfil = tr.Abrir<Profile>(id, OpenMode.ForWrite);
                CargarPIVs(perfil, vertices, velocidad, adelantamiento);
                Log.Info($"Rasante '{nombre}' creada por {vertices.Count} vértices (Método A).");
                return id;
            });
        }

        /// <summary>Agrega los PIV a la rasante con el tipo de curva de cada fila (parábola, asimétrica, circular o sin curva).</summary>
        private static void CargarPIVs(Profile perfil, IList<VerticePIV> vertices, double velocidad, bool adelantamiento)
        {
            for (int i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i];
                bool interior = i > 0 && i < vertices.Count - 1;
                double l = interior && v.Tipo != TipoCurvaRasante.SinCurva
                    ? (v.LongitudCurva > 0 ? v.LongitudCurva : LongitudDG(vertices, i, velocidad, adelantamiento)) : 0;
                try
                {
                    if (!interior || l <= 0) { perfil.PVIs.AddPVI(v.Progresiva, v.Cota); continue; }
                    switch (v.Tipo)
                    {
                        case TipoCurvaRasante.Circular:
                            double radio = v.Radio > 0 ? v.Radio : RadioEquivalente(vertices, i, l);
                            perfil.PVIs.AddPVIArc(v.Progresiva, v.Cota, radio);
                            Log.Info($"PIV {v.Progresiva:F2}: curva circular R = {radio:F0} m.");
                            break;
                        case TipoCurvaRasante.ParabolaAsimetrica:
                            double l2 = v.LongitudSalida > 0 ? v.LongitudSalida : l / 2;
                            double l1 = v.LongitudSalida > 0 ? l : l / 2;
                            perfil.PVIs.AddPVIAsymParabola(v.Progresiva, v.Cota, l1, l2);
                            break;
                        default:
                            if (v.LongitudSalida > 0) perfil.PVIs.AddPVIAsymParabola(v.Progresiva, v.Cota, l, v.LongitudSalida);
                            else perfil.PVIs.AddPVISymParabola(v.Progresiva, v.Cota, l);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Log.Info($"PIV {v.Progresiva:F2}: {ex.Message}. Se agrega el PIV sin curva.");
                    try { perfil.PVIs.AddPVI(v.Progresiva, v.Cota); } catch { }
                }
            }
        }

        /// <summary>Radio de curva circular equivalente a una parábola de longitud L: R = L / |g2 - g1| (pendientes en decimal).</summary>
        private static double RadioEquivalente(IList<VerticePIV> v, int i, double l)
        {
            double g1 = Geometria.Pendiente(v[i - 1].Progresiva, v[i - 1].Cota, v[i].Progresiva, v[i].Cota) / 100.0;
            double g2 = Geometria.Pendiente(v[i].Progresiva, v[i].Cota, v[i + 1].Progresiva, v[i + 1].Cota) / 100.0;
            double a = Math.Abs(g2 - g1);
            return a > 1e-6 ? l / a : 10000;
        }

        /// <summary>Reemplaza la geometría de una rasante existente con los PIV de la grilla (mismo nombre y estilos).</summary>
        public static void ActualizarRasante(ObjectId perfilId, IList<VerticePIV> vertices, double velocidad, bool adelantamiento)
        {
            Validar(vertices);
            CivilContext.Ejecutar("Actualizar rasante", tr =>
            {
                var perfil = tr.Abrir<Profile>(perfilId, OpenMode.ForWrite);
                if (perfil.ProfileType != ProfileType.FG) throw new InvalidOperationException("Solo se puede editar una rasante de diseño (no un perfil de superficie).");
                perfil.Entities.Clear();
                CargarPIVs(perfil, vertices, velocidad, adelantamiento);
                Log.Info($"Rasante '{perfil.Name}' actualizada con {vertices.Count} PIV.");
            });
        }

        /// <summary>Agrega PIV (con su curva) a una rasante existente, sin borrar los que ya tiene.</summary>
        public static int AgregarPIV(ObjectId perfilId, IList<VerticePIV> nuevos, double velocidad, bool adelantamiento)
        {
            return CivilContext.Ejecutar("Agregar PIV", tr =>
            {
                var perfil = tr.Abrir<Profile>(perfilId, OpenMode.ForWrite);
                int n = 0;
                foreach (var v in nuevos)
                {
                    try
                    {
                        if (v.Tipo == TipoCurvaRasante.SinCurva || (v.LongitudCurva <= 0 && v.Radio <= 0)) perfil.PVIs.AddPVI(v.Progresiva, v.Cota);
                        else if (v.Tipo == TipoCurvaRasante.Circular) perfil.PVIs.AddPVIArc(v.Progresiva, v.Cota, v.Radio > 0 ? v.Radio : 2000);
                        else if (v.LongitudSalida > 0) perfil.PVIs.AddPVIAsymParabola(v.Progresiva, v.Cota, v.LongitudCurva, v.LongitudSalida);
                        else perfil.PVIs.AddPVISymParabola(v.Progresiva, v.Cota, v.LongitudCurva);
                        n++;
                    }
                    catch (Exception ex) { Log.Info($"PIV {v.Progresiva:F2}: {ex.Message}"); }
                }
                Log.Info($"{n} PIV agregados a la rasante '{perfil.Name}'. Use 'Verificar rasante' para revisar el K.");
                return n;
            });
        }

        /// <summary>Lee los PIV de una rasante existente para editarlos en la grilla.</summary>
        public static List<VerticePIV> LeerPIV(ObjectId perfilId)
        {
            return CivilContext.Ejecutar("Leer PIV", tr =>
            {
                var perfil = tr.Abrir<Profile>(perfilId);
                var lista = new List<VerticePIV>();
                foreach (ProfilePVI p in perfil.PVIs)
                {
                    var v = new VerticePIV { Progresiva = Math.Round(p.RawStation, 3), Cota = Math.Round(p.Elevation, 3), Tipo = TipoCurvaRasante.SinCurva };
                    if (p.VerticalCurve != null)
                    {
                        v.LongitudCurva = Math.Round(p.VerticalCurve.Length, 2);
                        switch (p.VerticalCurve)
                        {
                            case ProfileCircular c: v.Tipo = TipoCurvaRasante.Circular; v.Radio = Math.Round(c.Radius, 2); break;
                            case ProfileParabolaAsymmetric a: v.Tipo = TipoCurvaRasante.ParabolaAsimetrica; break;
                            default: v.Tipo = TipoCurvaRasante.Parabola; break;
                        }
                    }
                    lista.Add(v);
                }
                Log.Info($"{lista.Count} PIV leídos de '{perfil.Name}'.");
                return lista;
            });
        }

        /// <summary>
        /// El usuario elige una vista de perfil y hace clic en ella: cada punto se convierte en progresiva y cota
        /// (PIV). Enter termina. Devuelve los vértices en orden de progresiva.
        /// </summary>
        public static List<VerticePIV> PicarPIV()
        {
            var ed = CivilContext.Ed;
            var opV = new PromptEntityOptions("\nSeleccione la vista de perfil: ");
            opV.SetRejectMessage("\nDebe ser una vista de perfil.");
            opV.AddAllowedClass(typeof(ProfileView), false);
            var rv = ed.GetEntity(opV);
            if (rv.Status != PromptStatus.OK) return new List<VerticePIV>();
            var lista = new List<VerticePIV>();
            Point3d? previo = null;
            while (true)
            {
                var op = new PromptPointOptions($"\nPIV {lista.Count + 1} (clic en la vista) o Enter para terminar: ") { AllowNone = true };
                if (previo.HasValue) { op.UseBasePoint = true; op.BasePoint = previo.Value; }
                var r = ed.GetPoint(op);
                if (r.Status != PromptStatus.OK) break;
                var v = CivilContext.Ejecutar("PIV", tr =>
                {
                    var pv = tr.Abrir<ProfileView>(rv.ObjectId);
                    double sta = 0, elev = 0;
                    return pv.FindStationAndElevationAtXY(r.Value.X, r.Value.Y, ref sta, ref elev)
                        ? new VerticePIV { Progresiva = Math.Round(sta, 2), Cota = Math.Round(elev, 3) } : null;
                });
                if (v == null) { ed.WriteMessage("\nEl punto está fuera de la vista de perfil."); continue; }
                lista.Add(v);
                previo = r.Value;
                ed.WriteMessage($"\n  Prog {v.Progresiva:F2}  Cota {v.Cota:F3}");
            }
            return lista.OrderBy(x => x.Progresiva).ToList();
        }

        /// <summary>Método B: tangentes fijas entre los puntos y curvas verticales libres DG-2018 entre tangentes.</summary>
        public static ObjectId RasantePorTangentes(ObjectId alineamientoId, string nombre, IList<VerticePIV> vertices,
            double velocidad, bool adelantamiento, ConfiguracionEstilos estilos)
        {
            Validar(vertices);
            return CivilContext.Ejecutar("Rasante por tangentes", tr =>
            {
                ObjectId id = Profile.CreateByLayout(nombre, alineamientoId, CivilContext.Capa(tr, "C-PERF-RAS", 1),
                    estilos.Id(tr, CategoriaEstilo.Perfil), estilos.Id(tr, CategoriaEstilo.ConjuntoEtiquetasPerfil));
                var perfil = tr.Abrir<Profile>(id, OpenMode.ForWrite);
                var tangentes = new List<ProfileTangent>();
                for (int i = 0; i < vertices.Count - 1; i++)
                    tangentes.Add(perfil.Entities.AddFixedTangent(
                        new Point2d(vertices[i].Progresiva, vertices[i].Cota), new Point2d(vertices[i + 1].Progresiva, vertices[i + 1].Cota)));
                AgregarCurvasEntreTangentes(perfil, tangentes, vertices, 1, velocidad, adelantamiento);
                Log.Info($"Rasante '{nombre}' creada con {tangentes.Count} tangentes (Método B).");
                return id;
            });
        }

        /// <summary>
        /// Continúa una rasante existente: agrega tangentes desde el final actual hasta los nuevos
        /// vértices y las curvas verticales DG-2018 en cada quiebre (incluido el empalme).
        /// </summary>
        public static void ContinuarRasante(ObjectId perfilId, IList<VerticePIV> nuevos, double velocidad, bool adelantamiento)
        {
            CivilContext.Ejecutar("Continuar rasante", tr =>
            {
                var perfil = tr.Abrir<Profile>(perfilId, OpenMode.ForWrite);
                ProfileEntity ultima = perfil.Entities.EntityAtId(perfil.Entities.LastEntity);
                var puntos = new List<VerticePIV>
                {
                    new VerticePIV { Progresiva = ultima.StartStation, Cota = ultima.StartElevation },
                    new VerticePIV { Progresiva = ultima.EndStation, Cota = ultima.EndElevation }
                };
                puntos.AddRange(nuevos.Where(n => n.Progresiva > ultima.EndStation + 1e-6).OrderBy(n => n.Progresiva));
                if (puntos.Count < 3) { Log.Info("Los vértices nuevos deben estar después del final de la rasante."); return; }

                var tangentes = new List<ProfileTangent>();
                ProfileTangent previa = ultima as ProfileTangent;
                uint idPrevio = ultima.EntityId;
                for (int i = 1; i < puntos.Count - 1; i++)
                {
                    var t = perfil.Entities.AddFixedTangentWithPreviousEntity(idPrevio,
                        new Point2d(puntos[i].Progresiva, puntos[i].Cota), new Point2d(puntos[i + 1].Progresiva, puntos[i + 1].Cota));
                    tangentes.Add(t);
                    idPrevio = t.EntityId;
                }
                if (previa != null) tangentes.Insert(0, previa);
                AgregarCurvasEntreTangentes(perfil, tangentes, puntos, previa != null ? 1 : 2, velocidad, adelantamiento);
                Log.Info($"Rasante extendida con {nuevos.Count} vértices nuevos.");
            });
        }

        private static void AgregarCurvasEntreTangentes(Profile perfil, List<ProfileTangent> tangentes, IList<VerticePIV> v,
            int indicePrimerVertice, double velocidad, bool adelantamiento)
        {
            for (int k = 0; k < tangentes.Count - 1; k++)
            {
                int i = indicePrimerVertice + k;   // vértice compartido por las tangentes k y k+1
                double l = v[i].LongitudCurva > 0 ? v[i].LongitudCurva : LongitudDG(v, i, velocidad, adelantamiento);
                if (l <= 0) continue;
                var tipo = tangentes[k + 1].Grade < tangentes[k].Grade ? VerticalCurveType.Crest : VerticalCurveType.Sag;
                try { perfil.Entities.AddFreeSymmetricParabolaByLength(tangentes[k].EntityId, tangentes[k + 1].EntityId, tipo, l, false); }
                catch (Exception ex) { Log.Info($"Curva vertical en {v[i].Progresiva:F2}: {ex.Message} (¿tangentes demasiado cortas para L = {l:F0} m?)."); }
            }
        }

        private static void Validar(IList<VerticePIV> v)
        {
            if (v == null || v.Count < 2) throw new ArgumentException("Ingrese al menos 2 vértices de rasante.");
            for (int i = 1; i < v.Count; i++)
                if (v[i].Progresiva <= v[i - 1].Progresiva) throw new ArgumentException("Las progresivas deben estar en orden creciente.");
        }

        // ---------------------------------------------------------------------------
        //  4. Verificación y etiquetado
        // ---------------------------------------------------------------------------

        /// <summary>Recorre las curvas verticales de la rasante y verifica el K mínimo DG-2018.</summary>
        public static List<FilaCurvaVertical> VerificarRasante(ObjectId perfilId, double velocidad, bool adelantamiento)
        {
            return CivilContext.Ejecutar("Verificar rasante", tr =>
            {
                var perfil = tr.Abrir<Profile>(perfilId);
                var filas = new List<FilaCurvaVertical>();
                int n = 0;
                foreach (ProfilePVI pvi in perfil.PVIs)
                {
                    if (pvi.VerticalCurve == null) continue;
                    double g1 = pvi.GradeIn * 100.0, g2 = pvi.GradeOut * 100.0;
                    double l = pvi.VerticalCurve.Length;
                    double a = Math.Abs(g2 - g1);
                    bool convexa = g2 < g1;
                    double kmin = convexa ? Norma.KConvexo(velocidad, adelantamiento) : Norma.KConcavo(velocidad);
                    double k = a > 1e-9 ? l / a : double.PositiveInfinity;
                    filas.Add(new FilaCurvaVertical
                    {
                        Nro = ++n, Tipo = convexa ? "Convexa" : "Cóncava", ProgresivaPIV = pvi.RawStation, CotaPIV = pvi.Elevation,
                        PendienteEntrada = g1, PendienteSalida = g2, Longitud = l, K = k, KMinimo = kmin,
                        Cumple = k + 1e-6 >= kmin && l + 1e-6 >= 0.6 * velocidad
                    });
                }
                Log.Info($"Rasante: {filas.Count(f => f.Cumple)} de {filas.Count} curvas verticales cumplen el K mínimo DG-2018.");
                return filas;
            });
        }

        public static List<ItemEstilo> Perfiles(ObjectId alineamientoId)
        {
            return CivilContext.Ejecutar("Listar perfiles", tr =>
            {
                var al = tr.Abrir<Alignment>(alineamientoId);
                return al.GetProfileIds().Cast<ObjectId>()
                    .Select(id => new ItemEstilo(tr.Abrir<Profile>(id).Name, id)).OrderBy(x => x.Nombre).ToList();
            });
        }
    }
}

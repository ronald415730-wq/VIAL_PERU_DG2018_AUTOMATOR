// =====================================================================================
//  VIAL_PERU_DG2018_AUTOMATOR - Motor normativo DG-2018 (MTC - Perú)
//  Cálculos puros (sin AutoCAD): radios mínimos, peralte, espirales, sobreancho,
//  visibilidad, parámetro K de curvas verticales y estaciones de transición del peralte.
//  Las tablas se leen de DG2018.json (incrustado o junto a la DLL).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace VialPeru.Normativa
{
    public enum ClasificacionVia
    {
        AutopistaPrimeraClase, AutopistaSegundaClase,
        CarreteraPrimeraClase, CarreteraSegundaClase, CarreteraTerceraClase
    }

    public enum Orografia { Plano, Ondulado, Accidentado, Escarpado }

    public enum ZonaPeralte
    {
        ZonaUrbana, RuralPlanoOnduladoAccidentado, RuralAccidentadoEscarpado, RuralConPeligroHielo
    }

    public enum TipoCurvaVertical { Convexa, Concava }

    /// <summary>Resultado de la verificación de una curva horizontal.</summary>
    public sealed class ResultadoCurvaHorizontal
    {
        public double Radio { get; set; }
        public double RadioMinimo { get; set; }
        public double Peralte { get; set; }               // % de diseño para el radio
        public double LongitudEspiralMinima { get; set; } // m (0 si no se usa espiral)
        public double ParametroAMinimo { get; set; }
        public double Sobreancho { get; set; }            // m
        public bool CumpleRadio => Radio >= RadioMinimo - 1e-6;
        public List<string> Observaciones { get; } = new List<string>();
    }

    /// <summary>Estación crítica de transición de peralte, lista para Civil 3D.</summary>
    public sealed class EstacionPeralte
    {
        public double Progresiva { get; set; }
        public string Tipo { get; set; }        // BeginNormalCrown, LevelCrown, ReverseCrown, BeginFullSuper, ...
        public double PendienteIzquierda { get; set; } // % (negativo = cae hacia el borde)
        public double PendienteDerecha { get; set; }   // %
        public override string ToString() => $"{Progresiva,10:F3}  {Tipo,-16} Izq {PendienteIzquierda,6:F2}%  Der {PendienteDerecha,6:F2}%";
    }

    public sealed class DG2018
    {
        private readonly JsonElement _root;

        private DG2018(JsonElement root) { _root = root; }

        // -------------------------------------------------------------------------
        //  Carga de la tabla normativa
        // -------------------------------------------------------------------------

        /// <summary>
        /// Carga DG2018.json desde <paramref name="carpeta"/> si existe (permite al ingeniero
        /// corregir tablas sin recompilar); si no, usa la copia incrustada en la DLL.
        /// </summary>
        public static DG2018 Cargar(string carpeta = null)
        {
            carpeta ??= Path.GetDirectoryName(typeof(DG2018).Assembly.Location);
            string externo = string.IsNullOrEmpty(carpeta) ? null : Path.Combine(carpeta, "DG2018.json");
            string json;
            if (externo != null && File.Exists(externo))
                json = File.ReadAllText(externo);
            else
            {
                using Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("VialPeru.Normativa.DG2018.json")
                    ?? throw new InvalidOperationException("No se encontró la tabla DG2018.json incrustada.");
                using var r = new StreamReader(s);
                json = r.ReadToEnd();
            }
            var opts = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            return new DG2018(JsonDocument.Parse(json, opts).RootElement.Clone());
        }

        private JsonElement Sec(string nombre) => _root.GetProperty(nombre);
        private double Num(string sec, string clave) => Sec(sec).GetProperty(clave).GetDouble();

        /// <summary>Interpola linealmente una tabla {velocidad: valor}.</summary>
        private static double InterpolarPorVelocidad(JsonElement tabla, double v)
        {
            var pts = tabla.EnumerateObject()
                .Where(p => !p.Name.StartsWith("_") && double.TryParse(p.Name, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _))
                .Select(p => (x: double.Parse(p.Name, System.Globalization.CultureInfo.InvariantCulture), y: p.Value.GetDouble()))
                .OrderBy(p => p.x).ToList();
            if (pts.Count == 0) throw new InvalidOperationException("Tabla vacía.");
            if (v <= pts[0].x) return pts[0].y;
            if (v >= pts[^1].x) return pts[^1].y;
            for (int i = 1; i < pts.Count; i++)
                if (v <= pts[i].x)
                {
                    var (x0, y0) = pts[i - 1]; var (x1, y1) = pts[i];
                    return y0 + (y1 - y0) * (v - x0) / (x1 - x0);
                }
            return pts[^1].y;
        }

        private static double RedondearArriba(double valor, double paso) => Math.Ceiling(valor / paso - 1e-9) * paso;

        // -------------------------------------------------------------------------
        //  Velocidad de diseño y peralte máximo
        // -------------------------------------------------------------------------

        /// <summary>Rango (mín, máx) de velocidad de diseño para la clasificación y orografía.</summary>
        public (double Min, double Max) RangoVelocidad(ClasificacionVia clase, Orografia oro)
        {
            var arr = Sec("velocidadesDiseno").GetProperty(clase.ToString()).GetProperty(oro.ToString());
            return (arr[0].GetDouble(), arr[1].GetDouble());
        }

        public double PeralteMaximo(ZonaPeralte zona) => Num("peraltesMaximos", zona.ToString());

        /// <summary>Zona de peralte sugerida a partir de la orografía (se puede sobrescribir en la UI).</summary>
        public static ZonaPeralte ZonaSugerida(Orografia oro, bool urbana = false, bool hielo = false)
        {
            if (urbana) return ZonaPeralte.ZonaUrbana;
            if (hielo) return ZonaPeralte.RuralConPeligroHielo;
            return oro == Orografia.Escarpado
                ? ZonaPeralte.RuralAccidentadoEscarpado
                : ZonaPeralte.RuralPlanoOnduladoAccidentado;
        }

        public double FriccionMaxima(double v) => InterpolarPorVelocidad(Sec("friccionTransversalMaxima"), v);

        // -------------------------------------------------------------------------
        //  Curvas horizontales
        // -------------------------------------------------------------------------

        /// <summary>Radio mínimo: Rmin = V²/(127(0.01·emax + fmax)), redondeado a los 5 m más cercanos (como la Tabla 302.02).</summary>
        public double RadioMinimo(double v, double peralteMaxPct)
        {
            double r = v * v / (127.0 * (0.01 * peralteMaxPct + FriccionMaxima(v)));
            return Math.Round(r / 5.0, MidpointRounding.AwayFromZero) * 5.0;
        }

        /// <summary>
        /// Peralte de diseño (%) para el radio R: distribución parabólica entre Rmin (emax) y el
        /// radio a partir del cual basta el bombeo. Nunca menor que el bombeo normal.
        /// </summary>
        public double PeralteDiseno(double v, double radio, double peralteMaxPct)
        {
            double rmin = v * v / (127.0 * (0.01 * peralteMaxPct + FriccionMaxima(v)));
            if (radio <= rmin) return peralteMaxPct;
            double k = rmin / radio;
            double e = peralteMaxPct * (2.0 * k - k * k);
            double bombeo = BombeoNormal;
            return Math.Round(Math.Max(e, bombeo), 1);
        }

        public double BombeoNormal => Num("peralte", "bombeoNormal");
        public double FraccionTransicionEnTangente => Num("peralte", "fraccionTransicionEnTangente");

        /// <summary>Inclinación relativa máxima de la rampa de peralte (%).</summary>
        public double RampaMaxima(double v) => InterpolarPorVelocidad(Sec("peralte").GetProperty("rampaMaxima"), v);

        /// <summary>Variación de aceleración centrífuga J (m/s³).</summary>
        public double VariacionJ(double v)
        {
            foreach (var t in Sec("espirales").GetProperty("variacionAceleracionJ").EnumerateArray())
                if (v <= t.GetProperty("hastaVelocidad").GetDouble()) return t.GetProperty("J").GetDouble();
            return 0.4;
        }

        /// <summary>
        /// Longitud de transición del peralte (m) por rampa: L = (p · B) / ip,
        /// donde B es el ancho que gira (eje a borde) y p el peralte (%).
        /// </summary>
        public double LongitudTransicionPeralte(double v, double peraltePct, double anchoQueGira)
            => peraltePct * anchoQueGira / RampaMaxima(v);

        /// <summary>
        /// Longitud mínima de espiral (clotoide): máximo entre el criterio dinámico (J),
        /// el de rampa de peralte, el estético (A ≥ R/3) y la longitud mínima absoluta.
        /// </summary>
        public (double L, double A) EspiralMinima(double v, double radio, double peraltePct, double anchoQueGira)
        {
            double j = VariacionJ(v);
            double a2Dinamico = (v * radio / (46.656 * j)) * (v * v / radio - 1.27 * peraltePct);
            double lDinamico = Math.Max(0, a2Dinamico) / radio;
            double lRampa = LongitudTransicionPeralte(v, peraltePct, anchoQueGira);
            double lEstetico = Math.Pow(radio / 3.0, 2) / radio;           // A = R/3
            double lAbs = Num("espirales", "longitudMinimaAbsoluta_m");
            double l = RedondearArriba(new[] { lDinamico, lRampa, lEstetico, lAbs }.Max(), 5.0);
            return (l, Math.Sqrt(l * radio));
        }

        /// <summary>Sobreancho Sa = n(R − √(R² − L²)) + V/(10√R); 0 si resulta menor al mínimo aplicable.</summary>
        public double Sobreancho(double v, double radio, int carriles)
        {
            double l = Num("sobreancho", "distanciaEjeDelanteroEjeTrasero_m");
            double sa = carriles * (radio - Math.Sqrt(radio * radio - l * l)) + v / (10.0 * Math.Sqrt(radio));
            double min = Num("sobreancho", "minimoAplicable_m");
            return sa < min ? 0.0 : Math.Round(RedondearArriba(sa, 0.05), 2);
        }

        /// <summary>Verificación completa de una curva horizontal según DG-2018.</summary>
        public ResultadoCurvaHorizontal VerificarCurva(double v, double radio, double peralteMaxPct,
            double anchoCarril, int carrilesQueGiran, int carrilesTotales, bool usarEspiral)
        {
            var res = new ResultadoCurvaHorizontal
            {
                Radio = radio,
                RadioMinimo = RadioMinimo(v, peralteMaxPct),
                Peralte = PeralteDiseno(v, radio, peralteMaxPct),
                Sobreancho = Sobreancho(v, radio, carrilesTotales)
            };
            double b = anchoCarril * carrilesQueGiran;
            if (usarEspiral)
            {
                var (l, a) = EspiralMinima(v, radio, res.Peralte, b);
                res.LongitudEspiralMinima = l;
                res.ParametroAMinimo = a;
                if (a > radio) res.Observaciones.Add($"A mínimo ({a:F1}) mayor que R ({radio:F1}): considerar aumentar el radio.");
            }
            if (!res.CumpleRadio)
                res.Observaciones.Add($"R = {radio:F2} m < Rmin = {res.RadioMinimo:F0} m para V = {v} km/h y emax = {peralteMaxPct}%.");
            if (res.Sobreancho > 0)
                res.Observaciones.Add($"Requiere sobreancho de {res.Sobreancho:F2} m.");
            return res;
        }

        // -------------------------------------------------------------------------
        //  Visibilidad y curvas verticales
        // -------------------------------------------------------------------------

        /// <summary>Distancia de visibilidad de parada (m), con pendiente i en % (+ sube, − baja). Redondeada a 5 m.</summary>
        public double DistanciaParada(double v, double pendientePct = 0)
        {
            double tp = Num("visibilidad", "tiempoPercepcionReaccion_s");
            double a = Num("visibilidad", "desaceleracion_m_s2");
            double d = 0.278 * v * tp + v * v / (254.0 * (a / 9.81 + pendientePct / 100.0));
            return RedondearArriba(d, 5.0);
        }

        public double DistanciaAdelantamiento(double v)
            => InterpolarPorVelocidad(Sec("visibilidad").GetProperty("distanciaAdelantamiento"), v);

        /// <summary>K mínimo de curva convexa: K = D²/(200(√h1+√h2)²).</summary>
        public double KConvexo(double v, bool adelantamiento = false)
        {
            double h1 = Num("visibilidad", "alturaOjo_m");
            double h2 = Num("visibilidad", adelantamiento ? "alturaObjetoAdelantamiento_m" : "alturaObjetoParada_m");
            double d = adelantamiento ? DistanciaAdelantamiento(v) : DistanciaParada(v);
            return Math.Ceiling(d * d / (200.0 * Math.Pow(Math.Sqrt(h1) + Math.Sqrt(h2), 2)));
        }

        /// <summary>K mínimo de curva cóncava (faros): K = D²/(200(h + D·tanβ)) = D²/(120 + 3.5D).</summary>
        public double KConcavo(double v)
        {
            double h = Num("visibilidad", "alturaFaros_m");
            double beta = Num("visibilidad", "anguloHazFaros_grados") * Math.PI / 180.0;
            double d = DistanciaParada(v);
            return Math.Ceiling(d * d / (200.0 * (h + d * Math.Tan(beta))));
        }

        /// <summary>
        /// Longitud de curva vertical (m) que cumple K mínimo y la longitud mínima 0.6·V,
        /// redondeada a múltiplos de 10 m. A = |g2 − g1| en %.
        /// </summary>
        public (double L, double K, TipoCurvaVertical Tipo) LongitudCurvaVertical(double v, double g1Pct, double g2Pct, bool adelantamiento = false)
        {
            var tipo = g2Pct < g1Pct ? TipoCurvaVertical.Convexa : TipoCurvaVertical.Concava;
            double k = tipo == TipoCurvaVertical.Convexa ? KConvexo(v, adelantamiento) : KConcavo(v);
            double a = Math.Abs(g2Pct - g1Pct);
            double lMin = Num("curvasVerticales", "longitudMinimaFactorVelocidad") * v;
            double l = RedondearArriba(Math.Max(k * a, lMin), 10.0);
            return (l, k, tipo);
        }

        // -------------------------------------------------------------------------
        //  Desarrollo del peralte (estaciones críticas)
        // -------------------------------------------------------------------------

        /// <summary>
        /// Calcula las estaciones críticas de transición de peralte de una curva.
        /// Convención de pendientes de Civil 3D: negativo = el carril cae desde el eje hacia el borde.
        /// </summary>
        /// <param name="inicioCurva">Progresiva TS (con espiral) o PC (circular).</param>
        /// <param name="inicioCircular">Progresiva SC (con espiral) o PC (circular).</param>
        /// <param name="finCircular">Progresiva CS (con espiral) o PT (circular).</param>
        /// <param name="finCurva">Progresiva ST (con espiral) o PT (circular).</param>
        /// <param name="giroDerecha">true si la curva gira a la derecha.</param>
        public List<EstacionPeralte> EstacionesPeralte(double v, double peraltePct, double anchoQueGira,
            double inicioCurva, double inicioCircular, double finCircular, double finCurva, bool giroDerecha)
        {
            double b = BombeoNormal;
            double p = Math.Max(peraltePct, b);
            double ip = RampaMaxima(v);
            double lRunout = b * anchoQueGira / ip;              // de bombeo normal a 0% del carril exterior
            bool conEspiral = inicioCircular - inicioCurva > 1e-3;
            double lRunoff = conEspiral ? inicioCircular - inicioCurva : LongitudTransicionPeralte(v, p, anchoQueGira);

            // Puntos donde el carril exterior está a 0% (LevelCrown) y donde todo alcanza el peralte total.
            double nivelIni, superIni, superFin, nivelFin;
            if (conEspiral)
            {
                nivelIni = inicioCurva; superIni = inicioCircular;
                superFin = finCircular; nivelFin = finCurva;
            }
            else
            {
                double fTan = FraccionTransicionEnTangente;
                nivelIni = inicioCurva - fTan * lRunoff;
                superIni = nivelIni + lRunoff;
                nivelFin = finCurva + fTan * lRunoff;
                superFin = nivelFin - lRunoff;
                if (superIni > superFin)   // curva circular muy corta: peralte total en el centro
                {
                    double medio = (inicioCurva + finCurva) / 2.0;
                    superIni = superFin = medio;
                }
            }
            double reversoIni = nivelIni + lRunoff * (b / p);  // carril exterior iguala al bombeo invertido
            double reversoFin = nivelFin - lRunoff * (b / p);

            // Pendientes por carril (exterior / interior). Interior: siempre −b … −p.
            EstacionPeralte E(double est, string tipo, double exterior, double interior)
            {
                return giroDerecha
                    ? new EstacionPeralte { Progresiva = est, Tipo = tipo, PendienteIzquierda = exterior, PendienteDerecha = interior }
                    : new EstacionPeralte { Progresiva = est, Tipo = tipo, PendienteIzquierda = interior, PendienteDerecha = exterior };
            }

            var lista = new List<EstacionPeralte>
            {
                E(nivelIni - lRunout, "BeginNormalCrown", -b, -b),
                E(nivelIni,           "LevelCrown",        0, -b),
                E(reversoIni,         "ReverseCrown",     +b, -b),
                E(superIni,           "BeginFullSuper",   +p, -p),
                E(superFin,           "EndFullSuper",     +p, -p),
                E(reversoFin,         "ReverseCrown",     +b, -b),
                E(nivelFin,           "LevelCrown",        0, -b),
                E(nivelFin + lRunout, "EndNormalCrown",   -b, -b),
            };
            // Si p == b, ReverseCrown coincide con BeginFullSuper: se elimina el duplicado.
            return lista.GroupBy(x => Math.Round(x.Progresiva, 3)).Select(g => g.OrderByDescending(x => x.Tipo.Contains("FullSuper")).First()).OrderBy(x => x.Progresiva).ToList();
        }
    }
}

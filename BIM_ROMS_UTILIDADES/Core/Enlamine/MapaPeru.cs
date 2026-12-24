// =====================================================================================
//  Límites del Perú (departamentos, provincias y distritos) embebidos en la DLL.
//  Fuente: GeoJSON públicos juaneladio/peru-geojson (polígonos INEI), simplificados (4 decimales).
//  Permite ubicar automáticamente el distrito de un lote a partir de su centroide UTM.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace BimRomsSanea.Enlamine.Core
{
    public class Ambito
    {
        public char Nivel;              // D = departamento, P = provincia, T = distrito
        public string Codigo, Nombre, Padre;
        public List<List<P2>> Anillos = new List<List<P2>>();   // lon/lat (grados)
        public (double x0, double y0, double x1, double y1) Caja;
        public bool Contiene(P2 lonLat) =>
            lonLat.X >= Caja.x0 && lonLat.X <= Caja.x1 && lonLat.Y >= Caja.y0 && lonLat.Y <= Caja.y1 &&
            Anillos.Any(a => Geometria.Contiene(a, lonLat));
        public P2 Centro
        {
            get
            {
                var mayor = Anillos.OrderByDescending(a => Math.Abs(Geometria.AreaConSigno(a))).FirstOrDefault();
                return mayor == null ? new P2() : Geometria.Centroide(mayor);
            }
        }
        public override string ToString() => Nombre;
    }

    public static class MapaPeru
    {
        public const string Recurso = "BimRomsSanea.Enlamine.peru_limites.txt.gz";
        static List<Ambito> _todos;

        public static List<Ambito> Todos
        {
            get
            {
                if (_todos != null) return _todos;
                var asm = typeof(MapaPeru).Assembly;
                using (var s = asm.GetManifestResourceStream(Recurso))
                    _todos = s == null ? new List<Ambito>() : Leer(s);
                return _todos;
            }
        }

        /// <summary>Lee el formato compacto (gzip): F|nivel|codigo|nombre|padre y P|lon lat ...</summary>
        public static List<Ambito> Leer(Stream gz)
        {
            var r = new List<Ambito>(); Ambito act = null;
            using (var z = new GZipStream(gz, CompressionMode.Decompress))
            using (var sr = new StreamReader(z, Encoding.UTF8))
            {
                string l;
                while ((l = sr.ReadLine()) != null)
                {
                    if (l.StartsWith("F|"))
                    {
                        var p = l.Split('|');
                        act = new Ambito { Nivel = p[1][0], Codigo = p[2], Nombre = p[3], Padre = p.Length > 4 ? p[4] : "" };
                        r.Add(act);
                    }
                    else if (l.StartsWith("P|") && act != null)
                    {
                        var v = l.Substring(2).Split(' ');
                        var anillo = new List<P2>(v.Length / 2);
                        for (int i = 0; i + 1 < v.Length; i += 2)
                            anillo.Add(new P2(double.Parse(v[i], Fmt.Ci), double.Parse(v[i + 1], Fmt.Ci)));
                        act.Anillos.Add(anillo);
                    }
                }
            }
            foreach (var a in r)
            {
                var pts = a.Anillos.SelectMany(x => x).ToList();
                if (pts.Count > 0) a.Caja = (pts.Min(p => p.X), pts.Min(p => p.Y), pts.Max(p => p.X), pts.Max(p => p.Y));
            }
            return r;
        }

        public static IEnumerable<Ambito> Departamentos => Todos.Where(a => a.Nivel == 'D');
        public static IEnumerable<Ambito> ProvinciasDe(string codDep) => Todos.Where(a => a.Nivel == 'P' && a.Padre == codDep);
        public static IEnumerable<Ambito> DistritosDe(string codProv) => Todos.Where(a => a.Nivel == 'T' && a.Padre == codProv);

        /// <summary>Busca departamento, provincia y distrito que contienen el punto (lon/lat grados).</summary>
        public static (Ambito dep, Ambito prov, Ambito dist) Localizar(double lon, double lat)
        {
            var p = new P2(lon, lat);
            var dist = Todos.FirstOrDefault(a => a.Nivel == 'T' && a.Contiene(p));
            Ambito prov = null, dep = null;
            if (dist != null)
            {
                prov = Todos.FirstOrDefault(a => a.Nivel == 'P' && a.Codigo == dist.Padre);
                dep = Todos.FirstOrDefault(a => a.Nivel == 'D' && a.Codigo == dist.Padre.Substring(0, 2));
            }
            prov ??= Todos.FirstOrDefault(a => a.Nivel == 'P' && a.Contiene(p));
            dep ??= Todos.FirstOrDefault(a => a.Nivel == 'D' && a.Contiene(p));
            return (dep, prov, dist);
        }

        /// <summary>Busca por nombre (sin distinguir mayúsculas ni tildes).</summary>
        public static Ambito Buscar(char nivel, string nombre, string padre = null)
        {
            string n = SinTildes(nombre);
            return Todos.FirstOrDefault(a => a.Nivel == nivel && SinTildes(a.Nombre) == n && (padre == null || a.Padre == padre));
        }

        public static string SinTildes(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var f = s.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in f) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }

    /// <summary>Colocación de etiquetas sin traslape (voraz: prueba 8 posiciones alrededor del ancla).</summary>
    public static class EtiquetasSinTraslape
    {
        public class Etiqueta { public string Texto; public P2 Ancla; public double Ancho, Alto; public P2 Pos; public bool Colocada; }

        public static void Colocar(IList<Etiqueta> etiquetas, (double x0, double y0, double x1, double y1) limite)
        {
            var ocupadas = new List<(double x0, double y0, double x1, double y1)>();
            foreach (var e in etiquetas.OrderByDescending(x => x.Ancho * x.Alto))
            {
                double d = e.Alto * 0.6;
                var candidatos = new[]
                {
                    new P2(0, 0), new P2(d, d), new P2(-e.Ancho - d, d), new P2(d, -e.Alto - d), new P2(-e.Ancho - d, -e.Alto - d),
                    new P2(-e.Ancho / 2, d * 1.5), new P2(-e.Ancho / 2, -e.Alto - d * 1.5), new P2(d * 1.5, -e.Alto / 2)
                };
                foreach (var c in candidatos)
                {
                    var p = c.X == 0 && c.Y == 0 ? new P2(e.Ancla.X - e.Ancho / 2, e.Ancla.Y - e.Alto / 2) : e.Ancla + c;
                    var caja = (p.X, p.Y, p.X + e.Ancho, p.Y + e.Alto);
                    if (caja.Item1 < limite.x0 || caja.Item2 < limite.y0 || caja.Item3 > limite.x1 || caja.Item4 > limite.y1) continue;
                    if (ocupadas.Any(o => !(caja.Item3 < o.x0 || caja.Item1 > o.x1 || caja.Item4 < o.y0 || caja.Item2 > o.y1))) continue;
                    e.Pos = p; e.Colocada = true; ocupadas.Add(caja); break;
                }
            }
        }
    }
}

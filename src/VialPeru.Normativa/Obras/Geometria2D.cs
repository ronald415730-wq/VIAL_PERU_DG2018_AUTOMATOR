// =====================================================================================
//  OBRAS HIDRÁULICAS Y DE CONTENCIÓN · geometría 2D común (sin AutoCAD)
//  BIM_ROMS · Ing. Ronald Octavio Muro Sandoval · CIP 292149
//  Coordenadas locales en metros: X horizontal, Y vertical (cota relativa al punto de inserción).
//  Las mismas figuras sirven para la vista previa de la ventana y para dibujar en Civil 3D.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VialPeru.Normativa.Obras
{
    public struct P2
    {
        public double X, Y;
        public P2(double x, double y) { X = x; Y = y; }
        public static P2 operator +(P2 a, P2 b) => new P2(a.X + b.X, a.Y + b.Y);
        public static P2 operator -(P2 a, P2 b) => new P2(a.X - b.X, a.Y - b.Y);
        public static P2 operator *(P2 a, double k) => new P2(a.X * k, a.Y * k);
        public double Largo => Math.Sqrt(X * X + Y * Y);
        public P2 Unitario { get { double l = Largo; return l < 1e-12 ? new P2(0, 0) : new P2(X / l, Y / l); } }
        /// <summary>Normal a la izquierda del sentido del vector.</summary>
        public P2 NormalIzq => new P2(-Y, X);
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###})", X, Y);
    }

    /// <summary>Material de una zona: define capa, color, achurado y descripción en el dibujo.</summary>
    public enum Material
    {
        Ninguno, ConcretoArmado, ConcretoCiclopeo, ConcretoSimple, Solado, Mamposteria, Enrocado, EnrocadoUna, Grava, Arena,
        Gavion, ColchonReno, RellenoCompactado, RellenoFiltrante, Terreno, Agua, Geotextil, Geomembrana, Acero, Tuberia, Excavacion
    }

    /// <summary>Elemento dibujable: polígono cerrado (zona con achurado) o polilínea abierta (geotextil, terreno, acero…).</summary>
    public sealed class Elemento
    {
        public string Nombre = "";
        public Material Material;
        public List<P2> Puntos = new List<P2>();
        public bool Cerrado = true;
        public string Descripcion = "";
        /// <summary>Elementos que forman el contorno del subensamblaje (se juntan en la polilínea para CreateSubFromPline).</summary>
        public bool EsContorno;
        /// <summary>Línea discontinua (contrafuerte oculto, nivel de agua, etc.).</summary>
        public bool Discontinua;
        public double Area => Cerrado ? Math.Abs(Geo2.AreaFirmada(Puntos)) : 0;
        public double Longitud => Geo2.Longitud(Puntos, Cerrado);
        public Elemento() { }
        public Elemento(string nombre, Material m, IEnumerable<P2> pts, bool cerrado = true, string desc = "")
        { Nombre = nombre; Material = m; Puntos = pts.ToList(); Cerrado = cerrado; Descripcion = desc; }
    }

    public sealed class Etiqueta
    {
        public P2 Punto, Texto; public string Contenido = "";
        public Etiqueta(P2 punto, P2 texto, string contenido) { Punto = punto; Texto = texto; Contenido = contenido; }
    }

    public sealed class Cota
    {
        public P2 A, B; public double Desfase; public string Texto;
        public Cota(P2 a, P2 b, double desfase, string texto = null) { A = a; B = b; Desfase = desfase; Texto = texto; }
        public double Valor => (B - A).Largo;
    }

    /// <summary>Marcador de nivel (triángulo + texto de cota absoluta).</summary>
    public sealed class Nivel
    {
        public P2 Punto; public string Texto; public bool Agua;
        public Nivel(P2 p, string texto, bool agua = false) { Punto = p; Texto = texto; Agua = agua; }
    }

    public sealed class FilaMetrado
    {
        public string Elemento, Unidad; public double Cantidad; public string Nota = "";
        public FilaMetrado(string e, double c, string u, string nota = "") { Elemento = e; Cantidad = c; Unidad = u; Nota = nota; }
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "{0,-38} {1,10:0.000} {2}", Elemento, Cantidad, Unidad);
    }

    public enum Estado { Ok, Advertencia, Falla }

    public sealed class Verificacion
    {
        public string Nombre; public double Valor, Limite; public Estado Estado; public string Texto;
        public Verificacion(string nombre, double valor, double limite, bool cumple, string texto, bool soloAviso = false)
        { Nombre = nombre; Valor = valor; Limite = limite; Estado = cumple ? Estado.Ok : soloAviso ? Estado.Advertencia : Estado.Falla; Texto = texto; }
        public override string ToString() => (Estado == Estado.Ok ? "✔ " : Estado == Estado.Advertencia ? "⚠ " : "✖ ") + Texto;
    }

    /// <summary>Resultado completo de una obra: figuras, textos, cálculos y metrados por metro lineal.</summary>
    public sealed class DibujoObra
    {
        public string Tipo = "", Titulo = "";
        public List<Elemento> Elementos = new List<Elemento>();
        public List<Etiqueta> Etiquetas = new List<Etiqueta>();
        public List<Cota> Cotas = new List<Cota>();
        public List<Nivel> Niveles = new List<Nivel>();
        public List<string> Calculo = new List<string>();
        public List<Verificacion> Verificaciones = new List<Verificacion>();
        public List<FilaMetrado> Metrados = new List<FilaMetrado>();

        public void Agregar(Elemento e) { if (e != null && e.Puntos.Count >= 2) Elementos.Add(e); }

        public (double xmin, double ymin, double xmax, double ymax) Limites()
        {
            var pts = Elementos.SelectMany(e => e.Puntos).Concat(Etiquetas.Select(t => t.Texto)).Concat(Niveles.Select(n => n.Punto)).ToList();
            if (pts.Count == 0) return (0, 0, 1, 1);
            return (pts.Min(p => p.X), pts.Min(p => p.Y), pts.Max(p => p.X), pts.Max(p => p.Y));
        }

        /// <summary>Espeja la obra respecto de X = 0 (cambia el lado: río a la derecha, cara del muro a la izquierda…).</summary>
        public void Espejar()
        {
            P2 M(P2 p) => new P2(-p.X, p.Y);
            foreach (var e in Elementos) e.Puntos = e.Puntos.Select(M).ToList();
            foreach (var t in Etiquetas) { t.Punto = M(t.Punto); t.Texto = M(t.Texto); }
            foreach (var c in Cotas) { var a = M(c.B); c.B = M(c.A); c.A = a; }
            foreach (var n in Niveles) n.Punto = M(n.Punto);
        }

        /// <summary>Texto de cálculo + verificaciones + metrados, para el panel de resultados y la memoria.</summary>
        public string Informe()
        {
            var s = new System.Text.StringBuilder();
            s.AppendLine(Titulo);
            s.AppendLine(new string('─', 60));
            foreach (var c in Calculo) s.AppendLine(c);
            if (Verificaciones.Count > 0) { s.AppendLine(); s.AppendLine("VERIFICACIONES"); foreach (var v in Verificaciones) s.AppendLine("  " + v); }
            if (Metrados.Count > 0) { s.AppendLine(); s.AppendLine("METRADOS POR METRO LINEAL"); foreach (var m in Metrados) s.AppendLine("  " + m); }
            return s.ToString();
        }
    }

    /// <summary>Operaciones geométricas 2D usadas por las obras.</summary>
    public static class Geo2
    {
        public static double AreaFirmada(IList<P2> p)
        {
            double a = 0;
            for (int i = 0; i < p.Count; i++) { var q = p[i]; var r = p[(i + 1) % p.Count]; a += q.X * r.Y - r.X * q.Y; }
            return a / 2;
        }

        public static double Longitud(IList<P2> p, bool cerrado)
        {
            double l = 0;
            for (int i = 1; i < p.Count; i++) l += (p[i] - p[i - 1]).Largo;
            if (cerrado && p.Count > 2) l += (p[0] - p[p.Count - 1]).Largo;
            return l;
        }

        public static P2 Centroide(IList<P2> p)
        {
            double a = AreaFirmada(p);
            if (Math.Abs(a) < 1e-12) return new P2(p.Average(q => q.X), p.Average(q => q.Y));
            double cx = 0, cy = 0;
            for (int i = 0; i < p.Count; i++)
            {
                var q = p[i]; var r = p[(i + 1) % p.Count]; double f = q.X * r.Y - r.X * q.Y;
                cx += (q.X + r.X) * f; cy += (q.Y + r.Y) * f;
            }
            return new P2(cx / (6 * a), cy / (6 * a));
        }

        /// <summary>Intersección de las rectas (a1,a2) y (b1,b2). Null si son paralelas.</summary>
        public static P2? Interseccion(P2 a1, P2 a2, P2 b1, P2 b2)
        {
            var r = a2 - a1; var s = b2 - b1;
            double d = r.X * s.Y - r.Y * s.X;
            if (Math.Abs(d) < 1e-12) return null;
            double t = ((b1.X - a1.X) * s.Y - (b1.Y - a1.Y) * s.X) / d;
            return a1 + r * t;
        }

        /// <summary>Punto de la recta (a,b) a la altura y (extrapolando si hace falta).</summary>
        public static P2 EnY(P2 a, P2 b, double y)
        {
            if (Math.Abs(b.Y - a.Y) < 1e-12) return new P2(a.X, y);
            double t = (y - a.Y) / (b.Y - a.Y);
            return new P2(a.X + t * (b.X - a.X), y);
        }

        /// <summary>
        /// Desfase de una polilínea abierta a distancia d hacia su IZQUIERDA (d negativo = derecha),
        /// con esquinas en inglete (intersección de los tramos desplazados).
        /// </summary>
        public static List<P2> Desfase(IList<P2> p, double d)
        {
            var r = new List<P2>();
            if (p.Count < 2) return r;
            var seg = new List<(P2 a, P2 b)>();
            for (int i = 0; i + 1 < p.Count; i++)
            {
                var n = (p[i + 1] - p[i]).Unitario.NormalIzq * d;
                seg.Add((p[i] + n, p[i + 1] + n));
            }
            r.Add(seg[0].a);
            for (int i = 0; i + 1 < seg.Count; i++)
                r.Add(Interseccion(seg[i].a, seg[i].b, seg[i + 1].a, seg[i + 1].b) ?? seg[i].b);
            r.Add(seg[seg.Count - 1].b);
            return r;
        }

        /// <summary>Franja (polígono) entre una polilínea y su desfase d a la izquierda.</summary>
        public static List<P2> Franja(IList<P2> p, double d)
        {
            var o = Desfase(p, d);
            var r = new List<P2>(p);
            for (int i = o.Count - 1; i >= 0; i--) r.Add(o[i]);
            return r;
        }

        /// <summary>Recorta un polígono con el semiplano Y ≤ y (abajo = true) o Y ≥ y (Sutherland–Hodgman).</summary>
        public static List<P2> RecortarY(IList<P2> poli, double y, bool abajo)
        {
            var r = new List<P2>();
            bool Dentro(P2 q) => abajo ? q.Y <= y + 1e-9 : q.Y >= y - 1e-9;
            for (int i = 0; i < poli.Count; i++)
            {
                P2 a = poli[i], b = poli[(i + 1) % poli.Count];
                bool da = Dentro(a), db = Dentro(b);
                if (da) r.Add(a);
                if (da != db) r.Add(EnY(a, b, y));
            }
            return Limpiar(r);
        }

        /// <summary>Quita vértices repetidos consecutivos.</summary>
        public static List<P2> Limpiar(IList<P2> p)
        {
            var r = new List<P2>();
            foreach (var q in p) if (r.Count == 0 || (q - r[r.Count - 1]).Largo > 1e-7) r.Add(q);
            if (r.Count > 2 && (r[0] - r[r.Count - 1]).Largo < 1e-7) r.RemoveAt(r.Count - 1);
            return r;
        }

        public static List<P2> Rectangulo(double x0, double y0, double ancho, double alto)
            => new List<P2> { new P2(x0, y0), new P2(x0 + ancho, y0), new P2(x0 + ancho, y0 + alto), new P2(x0, y0 + alto) };

        public static List<P2> Circulo(P2 c, double r, int n = 48)
            => Enumerable.Range(0, n).Select(i => new P2(c.X + r * Math.Cos(2 * Math.PI * i / n), c.Y + r * Math.Sin(2 * Math.PI * i / n))).ToList();

        /// <summary>Gira puntos un ángulo (grados, antihorario) alrededor de un pivote.</summary>
        public static List<P2> Girar(IEnumerable<P2> pts, P2 pivote, double grados)
        {
            double a = grados * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            return pts.Select(q => { var d = q - pivote; return new P2(pivote.X + d.X * c - d.Y * s, pivote.Y + d.X * s + d.Y * c); }).ToList();
        }
    }

    public static class Fmt
    {
        public static readonly CultureInfo Ci = CultureInfo.InvariantCulture;
        public static string N(double v, int dec = 2) => v.ToString("F" + dec, Ci);
        public static string Cota(double v) => "+" + v.ToString("0.00", Ci);
    }
}

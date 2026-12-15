using System;
using System.Collections.Generic;
using System.Linq;

namespace VialPeru.Normativa
{
    /// <summary>Fila del resumen de movimiento de tierras por progresiva.</summary>
    public sealed class FilaMovimientoTierras
    {
        public double Progresiva { get; set; }
        public double AreaCorte { get; set; }
        public double AreaRelleno { get; set; }
        public double VolumenCorte { get; set; }      // del tramo anterior a esta progresiva
        public double VolumenRelleno { get; set; }
        public double CorteAcumulado { get; set; }
        public double RellenoAcumulado { get; set; }
        public double VolumenNeto => VolumenCorte - VolumenRelleno;
        public double NetoAcumulado => CorteAcumulado - RellenoAcumulado;
    }

    /// <summary>Cálculos de metrados (sin AutoCAD), probados con pruebas unitarias.</summary>
    public static class Metrados
    {
        /// <summary>Área de un polígono (fórmula del área de Gauss); sirve para formas de material en sección (desfase, cota).</summary>
        public static double AreaPoligono(IList<(double X, double Y)> p)
        {
            if (p == null || p.Count < 3) return 0;
            double a = 0;
            for (int i = 0; i < p.Count; i++)
            {
                var u = p[i]; var w = p[(i + 1) % p.Count];
                a += u.X * w.Y - w.X * u.Y;
            }
            return Math.Abs(a) / 2.0;
        }

        /// <summary>Volúmenes por áreas medias: V = (A1 + A2)/2 · d, con acumulados.</summary>
        public static List<FilaMovimientoTierras> AreasMedias(IList<(double Progresiva, double Corte, double Relleno)> secciones)
        {
            var filas = new List<FilaMovimientoTierras>();
            double accC = 0, accR = 0;
            var orden = secciones.OrderBy(s => s.Progresiva).ToList();
            for (int i = 0; i < orden.Count; i++)
            {
                double vc = 0, vr = 0;
                if (i > 0)
                {
                    double d = orden[i].Progresiva - orden[i - 1].Progresiva;
                    vc = (orden[i].Corte + orden[i - 1].Corte) / 2.0 * d;
                    vr = (orden[i].Relleno + orden[i - 1].Relleno) / 2.0 * d;
                }
                accC += vc; accR += vr;
                filas.Add(new FilaMovimientoTierras
                {
                    Progresiva = orden[i].Progresiva, AreaCorte = orden[i].Corte, AreaRelleno = orden[i].Relleno,
                    VolumenCorte = vc, VolumenRelleno = vr, CorteAcumulado = accC, RellenoAcumulado = accR
                });
            }
            return filas;
        }

        /// <summary>Longitudes horizontal e inclinada de una polilínea 3D (x, y, z).</summary>
        public static (double Horizontal, double Inclinada) Longitudes(IList<(double X, double Y, double Z)> p)
        {
            double h = 0, l = 0;
            for (int i = 1; i < (p?.Count ?? 0); i++)
            {
                double dx = p[i].X - p[i - 1].X, dy = p[i].Y - p[i - 1].Y, dz = p[i].Z - p[i - 1].Z;
                double dh = Math.Sqrt(dx * dx + dy * dy);
                h += dh; l += Math.Sqrt(dh * dh + dz * dz);
            }
            return (h, l);
        }
    }
}

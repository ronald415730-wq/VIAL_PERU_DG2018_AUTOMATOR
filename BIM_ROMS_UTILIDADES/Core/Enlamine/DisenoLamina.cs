// =====================================================================================
//  Diseño de la lámina: zonas de la columna derecha (horizontal) o franja inferior (vertical).
//  Orden de arriba a abajo: plano de ubicación, escala gráfica, cuadro resumen, leyenda, membrete.
// =====================================================================================
using System.Collections.Generic;

namespace BimRomsSanea.Enlamine.Core
{
    public struct Caja
    {
        public double X0, Y0, X1, Y1;
        public Caja(double x0, double y0, double x1, double y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
        public double Ancho => X1 - X0; public double Alto => Y1 - Y0;
        public P2 Centro => new P2((X0 + X1) / 2, (Y0 + Y1) / 2);
        public Caja Reducir(double d) => new Caja(X0 + d, Y0 + d, X1 - d, Y1 - d);
    }

    public static class DisenoLamina
    {
        public const string Ubicacion = "UBICACION", Escala = "ESCALA", Cuadro = "CUADRO", Leyenda = "LEYENDA", Rotulo = "ROTULO", Dibujo = "DIBUJO";

        /// <summary>Altura de texto base (mm) por formato.</summary>
        public static double AlturaBase(FormatoIso f) => f.Nombre switch { "A0" => 3.5, "A1" => 3.0, "A2" => 2.5, "A3" => 2.0, _ => 1.8 };

        public static Dictionary<string, Caja> Zonas(FormatoIso f)
        {
            var z = new Dictionary<string, Caja>();
            var d = f.ZonaDibujo; z[Dibujo] = new Caja(d.x0, d.y0, d.x1, d.y1);
            var i = f.ZonaInfo;
            if (f.UsaColumna)
            {
                double h = i.y1 - i.y0, y = i.y1;
                double[] fr = { 0.30, 0.07, 0.20, 0.13, 0.30 };
                string[] n = { Ubicacion, Escala, Cuadro, Leyenda, Rotulo };
                for (int k = 0; k < n.Length; k++) { double hh = h * fr[k]; z[n[k]] = new Caja(i.x0, y - hh, i.x1, y); y -= hh; }
            }
            else
            {
                double w = i.x1 - i.x0, x = i.x0, hm = (i.y1 - i.y0) / 2;
                z[Ubicacion] = new Caja(x, i.y0, x + w * 0.24, i.y1); x += w * 0.24;
                z[Escala] = new Caja(x, i.y0 + hm, x + w * 0.18, i.y1);
                z[Leyenda] = new Caja(x, i.y0, x + w * 0.18, i.y0 + hm); x += w * 0.18;
                z[Cuadro] = new Caja(x, i.y0, x + w * 0.22, i.y1); x += w * 0.22;
                z[Rotulo] = new Caja(x, i.y0, i.x1, i.y1);
            }
            return z;
        }

        /// <summary>Campos (TAG) del membrete en orden, con el texto de su etiqueta.</summary>
        public static readonly (string tag, string etiqueta)[] CamposRotulo =
        {
            ("PROYECTO", "PROYECTO"), ("PROPIETARIO", "PROPIETARIO"), ("UBICACION", "UBICACIÓN"), ("PLANO", "PLANO"),
            ("ESCALA", "ESCALA"), ("FECHA", "FECHA"), ("LAMINA", "LÁMINA"), ("LAMINA_XY", "LÁMINA X DE Y"),
            ("PROFESIONAL", "PROFESIONAL RESPONSABLE"), ("CIP", "REG. CIP"), ("DIBUJO", "DIBUJO"), ("REVISION", "REV."),
        };

        /// <summary>Campos (TAG) del cuadro resumen de la poligonal.</summary>
        public static readonly (string tag, string etiqueta)[] CamposCuadro =
        {
            ("AREA_M2", "ÁREA (m²)"), ("AREA_HA", "ÁREA (ha)"), ("PERIMETRO", "PERÍMETRO (m)"), ("VERTICES", "N° VÉRTICES"),
            ("CENTROIDE_E", "CENTROIDE ESTE (m)"), ("CENTROIDE_N", "CENTROIDE NORTE (m)"), ("DATUM_ZONA", "DATUM / ZONA"), ("FACTOR_K", "FACTOR DE ESCALA k"),
        };
    }
}

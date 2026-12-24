using System;
using System.Linq;
using BimRomsSanea.Enlamine.Core;
using Xunit;

public class PruebasNucleo
{
    static P2[] Rect(double x, double y, double w, double h, double ang = 0)
    {
        var c = new P2(x, y);
        return new[] { new P2(-w / 2, -h / 2), new P2(w / 2, -h / 2), new P2(w / 2, h / 2), new P2(-w / 2, h / 2) }.Select(p => p.Rotar(ang) + c).ToArray();
    }

    [Fact]
    public void Metricas_de_un_rectangulo_en_UTM()
    {
        var pts = Rect(627000, 9251000, 40, 20).ToList();
        pts.Add(pts[0]);                                  // cierre repetido
        pts.Insert(2, new P2(pts[1].X + 0.0004, pts[1].Y)); // vértice casi repetido (< 0.001)
        var m = Geometria.Analizar(pts);
        Assert.Equal(4, m.NumVertices);
        Assert.Equal(800.000, Math.Round(m.Area, 3), 3);
        Assert.Equal(120.000, Math.Round(m.Perimetro, 3), 3);
        Assert.Equal(627000.000, Math.Round(m.Centroide.X, 3), 3);
        Assert.Equal(9251000.000, Math.Round(m.Centroide.Y, 3), 3);
        Assert.Equal(0.08, m.AreaHa, 6);
    }

    [Fact]
    public void Rectangulo_minimo_recupera_giro_y_dimensiones()
    {
        double ang = 33 * Math.PI / 180;
        var r = Geometria.RectanguloMinimo(Rect(500, 800, 120, 45, ang));
        Assert.Equal(120, r.Ancho, 6); Assert.Equal(45, r.Alto, 6);
        Assert.Equal(ang, r.Angulo, 6);
        Assert.Equal(500, r.Centro.X, 6); Assert.Equal(800, r.Centro.Y, 6);
    }

    [Fact]
    public void Escala_automatica_con_margen()
    {
        var r = Geometria.RectanguloMinimo(Rect(0, 0, 120, 45, 0.5));
        // ventana 500 x 300 mm, margen 12 %: 120*1.24 = 148.8 m → 1/300 da 496 mm
        var a = Escalas.Elegir(r, 500, 300, 0.12);
        Assert.True(a.Cabe); Assert.Equal(300, a.Escala);
        Assert.Equal(Escalas.NormalizarAngulo(-0.5), a.Twist, 9);
        var v = Escalas.Elegir(r, 300, 500, 0.12);      // ventana vertical: lado largo en vertical
        Assert.Equal(Escalas.NormalizarAngulo(Math.PI / 2 - 0.5), v.Twist, 9);
    }

    [Fact]
    public void Formato_optimo_prefiere_el_menor_papel()
    {
        var r = Geometria.RectanguloMinimo(Rect(0, 0, 30, 20));
        var (f, a) = Escalas.FormatoOptimo(r, 0.12, 500);
        Assert.Equal("A4", f.Nombre); Assert.True(a.Cabe);
    }

    [Fact]
    public void Utm_ida_y_vuelta_y_factor_en_meridiano_central()
    {
        var (e, n) = ProyeccionUtm.AUtm(0, -81, 17);
        Assert.Equal(500000, e, 3); Assert.Equal(10000000, n, 3);
        Assert.Equal(0.9996, ProyeccionUtm.FactorEscala(500000, 9000000, 17), 7);
        var (e2, n2) = ProyeccionUtm.AUtm(-6.7714, -79.8409, 17);
        var (lat, lon) = ProyeccionUtm.AGeograficas(e2, n2, 17);
        Assert.Equal(-6.7714, lat, 8); Assert.Equal(-79.8409, lon, 8);
        Assert.InRange(e2, 627000, 630000); Assert.InRange(n2, 9250000, 9253000);
        Assert.InRange(ProyeccionUtm.Convergencia(e2, n2, 17), -0.2, 0);
    }

    [Fact]
    public void Localiza_Chiclayo_en_Lambayeque()
    {
        Assert.Equal(25, MapaPeru.Departamentos.Count());
        var (dep, prov, dist) = MapaPeru.Localizar(-79.8409, -6.7714);
        Assert.Equal("LAMBAYEQUE", dep.Nombre);
        Assert.Equal("CHICLAYO", prov.Nombre);
        Assert.NotNull(dist);
    }

    [Fact]
    public void Grilla_y_barra_de_escala_redondas()
    {
        Assert.Equal(50, Escalas.EspaciamientoGrilla(320));
        Assert.Equal(20, Escalas.EspaciamientoGrilla(130));
        var (tot, div) = Escalas.BarraEscala(500);
        Assert.Equal(25, tot); Assert.Equal(5, div);
    }

    [Fact]
    public void Angulo_legible_nunca_de_cabeza()
    {
        Assert.Equal(0, Geometria.AnguloLegible(Math.PI), 9);
        Assert.Equal(-Math.PI / 4, Geometria.AnguloLegible(3 * Math.PI / 4), 9);
        Assert.Equal(Math.PI / 4, Geometria.AnguloLegible(Math.PI / 4), 9);
    }

    [Fact]
    public void Catalogos_tienen_12_de_cada_uno()
    {
        Assert.Equal(12, Catalogos.Membretes.Count); Assert.Equal(12, Catalogos.Nortes.Count);
        Assert.Equal(12, Catalogos.Ubicaciones.Count); Assert.Equal(12, Catalogos.Textos.Count);
        Assert.Equal(12, Catalogos.DisenosEtiqueta.Count);
        var o = new OpcionesEnlamine(); Catalogos.Diseno(9).Aplicar(o); Assert.Equal(1, o.AciNumeros); Assert.Equal(80, o.TransparenciaRelleno);
    }
}

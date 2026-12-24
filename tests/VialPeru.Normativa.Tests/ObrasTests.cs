using System;
using System.Linq;
using VialPeru.Normativa.Obras;
using Xunit;

public class ObrasTests
{
    // ------------------------------------------------------------------ geometría
    [Fact] public void DesfaseYFranja()
    {
        var l = new[] { new P2(0, 0), new P2(10, 0) };
        var o = Geo2.Desfase(l, 1);
        Assert.Equal(1, o[0].Y, 6); Assert.Equal(1, o[1].Y, 6);
        Assert.Equal(10, Math.Abs(Geo2.AreaFirmada(Geo2.Franja(l, 1))), 6);
        var cuadrado = Geo2.Rectangulo(0, -1, 2, 2);
        Assert.Equal(2, Math.Abs(Geo2.AreaFirmada(Geo2.RecortarY(cuadrado, 0, abajo: true))), 6);
    }

    // ------------------------------------------------------------------ canales
    [Fact] public void ManningYTiranteNormal()
    {
        var c = new ParametrosCanal { Forma = FormaCanal.Rectangular, Base = 1, Pendiente = 0.001, Manning = 0.014 };
        double q = c.QManning(0.5);
        Assert.Equal(0.4482, q, 3);
        Assert.Equal(0.5, c.TiranteNormal(q), 4);
    }

    [Fact] public void TiranteCriticoRectangular()
    {
        var c = new ParametrosCanal { Forma = FormaCanal.Rectangular, Base = 1 };
        Assert.Equal(Math.Pow(1.0 / 9.81, 1.0 / 3), c.TiranteCritico(1.0), 3);
    }

    [Fact] public void CircularMedioLleno()
    {
        var c = new ParametrosCanal { Forma = FormaCanal.Circular, Diametro = 1 };
        Assert.Equal(Math.PI / 8, c.Geom(0.5).A, 4);
        Assert.Equal(Math.PI / 2, c.Geom(0.5).P, 4);
    }

    [Fact] public void MaximaEficienciaYBordeLibre()
    {
        var c = new ParametrosCanal { Forma = FormaCanal.Trapezoidal, Talud = 1 };
        Assert.Equal(2 * (Math.Sqrt(2) - 1), c.BaseOptima(1), 4);
        Assert.True(ParametrosCanal.BordeLibreUsbr(1.2, 0.6) >= 0.20);
        var d = c.Generar();
        Assert.Contains(d.Elementos, e => e.Nombre == "Revestimiento" && e.Area > 0);
        Assert.Contains(d.Elementos, e => e.Material == Material.Agua);
        Assert.NotEmpty(d.Metrados);
    }

    // ------------------------------------------------------------------ gaviones
    [Fact] public void GavionesHilerasPorCotas()
    {
        var g = new ParametrosGavion { CotaBase = 100, CotaCorona = 103, Caja = "Caja 2.0×1.0×1.0", CajasBase = 3, ReduccionPorHilera = 0.5 };
        Assert.Equal(3, g.NumeroHileras);
        Assert.Equal(new[] { 3.0, 2.5, 2.0 }, g.AnchosHileras());
        g.CotaCorona = 102.4; Assert.Equal(3, g.NumeroHileras);
        g.Caja = "Caja 2.0×1.0×0.5"; Assert.Equal(5, g.NumeroHileras);
        g.Caja = "Caja 2.0×1.0×1.0"; g.CotaCorona = 103;
        var d = g.Generar();
        Assert.Equal(7.5, d.Metrados.First(m => m.Elemento.StartsWith("Gaviones")).Cantidad, 6);
        Assert.Contains(d.Elementos, e => e.Material == Material.ColchonReno);
        Assert.Contains(d.Verificaciones, v => v.Nombre == "FSv");
    }

    [Fact] public void GavionesEnPlanta()
    {
        var r = ParametrosGavion.DistribuirEnPlanta(new[] { new P2(0, 0), new P2(5, 0) }, 2, 1, true);
        Assert.Equal(3, r.Count);                       // 2 + 2 + 1 m
        Assert.Equal(1, r[2][1].X - r[2][0].X, 6);
        Assert.True(r[0][2].Y > 0);                     // hacia la izquierda
    }

    // ------------------------------------------------------------------ diques
    [Fact] public void DiqueCuerpoYUnaAutomatica()
    {
        var p = new ParametrosDique { CotaFondo = 100, CotaCorona = 104.5, AnchoCorona = 4, TaludRio = 2, TaludTierra = 2, ConEnrocado = false, ConUna = false, ConGrava = false, Afirmado = 0 };
        var d = p.Generar();
        Assert.Equal(58.5, d.Elementos.First(e => e.Nombre == "Cuerpo del dique").Area, 6);

        var q = new ParametrosDique { Socavacion = 1.5, MargenUna = 0.3 };
        Assert.Equal(1.8, q.Du, 6);
        Assert.Equal(2.75, q.Bu, 6);
        q.Socavacion = 2.0;                              // se actualiza sola
        Assert.Equal(2.3, q.Du, 6);
        var d2 = q.Generar();
        Assert.True(d2.Elementos.First(e => e.Nombre == "Uña de enrocado").Puntos.Min(pt => pt.Y) <= -2.3 + 0.21);
        Assert.Contains(d2.Elementos, e => e.Nombre == "Enrocado en talud" && e.Area > 0);
        Assert.Contains(d2.Elementos, e => e.Material == Material.Geotextil && !e.Cerrado);
        Assert.True(d2.Etiquetas.Count >= 5);
    }

    [Fact] public void Isbash()
    {
        var p = new ParametrosDique { Velocidad = 3, GammaRoca = 2.65 };
        Assert.Equal(9 / (2 * 9.81 * 0.86 * 0.86 * 1.65), p.D50, 6);
        p.EspesorAuto = true;
        Assert.True(p.E >= 2 * p.D50);
    }

    [Fact] public void GeotextilManual()
    {
        Geotextiles.Agregar("Mi geotextil 350", "no tejido", 350, 19, "prueba");
        Assert.Equal(350, Geotextiles.Buscar("mi geotextil 350").Gramaje);
    }

    // ------------------------------------------------------------------ muros
    [Theory]
    [InlineData(TipoMuro.GravedadCiclopeo)] [InlineData(TipoMuro.SemigravedadCiclopeo)]
    [InlineData(TipoMuro.VoladizoT)] [InlineData(TipoMuro.VoladizoL)] [InlineData(TipoMuro.Contrafuertes)]
    public void MurosPredimensionadosSonEstables(TipoMuro tipo)
    {
        var m = new ParametrosMuro { Tipo = tipo, Altura = 4 };
        m.Predimensionar();
        var d = m.Generar();
        Assert.Contains(d.Elementos, e => e.Nombre == "Zapata");
        Assert.Contains(d.Elementos, e => e.Nombre == "Pantalla");
        Assert.True(d.Verificaciones.All(v => v.Estado != Estado.Falla), d.Informe());
        Assert.Equal(m.EsArmado, d.Elementos.Any(e => e.Material == Material.Acero));
    }

    [Fact] public void AceroFlexion()
    {
        var m = new ParametrosMuro { Fc = 210, Fy = 4200 };
        Assert.Equal(7.2, m.AsFlexion(50, 0.35, 0.40), 2);      // gobierna Asmín
        Assert.Equal(12.05, m.AsFlexion(150, 0.35, 0.40), 0);
    }

    [Fact] public void SerializarYEspejar()
    {
        var m = new ParametrosMuro { Tipo = TipoMuro.Contrafuertes, Altura = 5.25, Geotextil = "NT 3000", Sentido = Lado.Izquierda };
        var c = (ParametrosMuro)ParametrosObra.Deserializar(m.Serializar());
        Assert.Equal(TipoMuro.Contrafuertes, c.Tipo); Assert.Equal(5.25, c.Altura); Assert.Equal("NT 3000", c.Geotextil);
        var d = c.Generar();
        Assert.True(d.Elementos.First(e => e.Nombre == "Zapata").Puntos.Max(p => p.X) <= 1e-9);   // espejado
    }
}

public class PktInfoTests
{
    [Fact] public void LeePaqueteZipConXml()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pkt_" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        try
        {
            var ruta = System.IO.Path.Combine(dir, "CunetaTriangular.pkt");
            using (var z = System.IO.Compression.ZipFile.Open(ruta, System.IO.Compression.ZipArchiveMode.Create))
            using (var w = new System.IO.StreamWriter(z.CreateEntry("CunetaTriangular.xml").Open()))
                w.Write("<Subassembly><Description>Cuneta</Description><InputParameters><InputParameter Name=\"Ancho\" Type=\"Double\" DefaultValue=\"0.6\"/></InputParameters><Targets><Target Name=\"Superficie\" Type=\"Surface\"/></Targets></Subassembly>");
            var i = PktInfo.Leer(ruta);
            Assert.True(i.Valido, i.Error);
            Assert.Contains(i.Parametros, p => p.StartsWith("Ancho") && p.Contains("0.6"));
            Assert.Contains(i.Objetivos, o => o.StartsWith("Superficie"));
            Assert.Equal("Cuneta", i.Descripcion);
            var falso = System.IO.Path.Combine(dir, "falso.pkt"); System.IO.File.WriteAllText(falso, "hola");
            Assert.False(PktInfo.Leer(falso).Valido);
        }
        finally { System.IO.Directory.Delete(dir, true); }
    }
}

public class MemoriaCalculoTests
{
    [Fact] public void RectanguloEnLima()
    {
        // rectángulo de 100 × 50 m cerca de Lima (zona 18 S)
        var p = new System.Collections.Generic.List<(double X, double Y)> { (280000, 8660000), (280100, 8660000), (280100, 8660050), (280000, 8660050) };
        var m = VialPeru.Normativa.Poligonal.MemoriaCalculo.Calcular(p, new[] { "P1", "P2", "P3", "P4" }, 18, true, 150);
        Assert.Equal(5000, m.AreaUtm, 6);
        Assert.Equal(300, m.PerimetroUtm, 6);
        Assert.Equal(360, m.SumaAngulos, 6);
        Assert.Equal(0, m.ErrorAngular, 6);
        Assert.Equal(0, m.SumaDeltaE, 6);
        Assert.Equal(0, m.SumaXiYj - m.SumaXjYi - 2 * m.AreaUtm, 0);
        Assert.InRange(m.CentroLat, -12.2, -11.9);
        Assert.InRange(m.FactorEscalaMedio, 1.0000, 1.0005);   // a ~220 km del meridiano central k > 1
        Assert.True(m.FactorElevacion < 1);
        Assert.Equal(m.PerimetroUtm / m.FactorCombinado, m.PerimetroTopo, 3);
        Assert.Equal(90, m.Filas[0].Azimut, 6);
        Assert.Equal("P1 - P2", m.Filas[0].Lado);
    }

    [Fact] public void FactorEscalaEnMeridianoCentral() =>
        Assert.Equal(0.9996, VialPeru.Normativa.Poligonal.MemoriaCalculo.FactorEscalaUtm(500000, -12), 9);
}

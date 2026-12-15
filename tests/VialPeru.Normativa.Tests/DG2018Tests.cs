using System.Linq;
using VialPeru.Normativa;
using Xunit;

public class DG2018Tests
{
    private readonly DG2018 _n = DG2018.Cargar(System.AppContext.BaseDirectory);

    [Theory]   // Rmin = V²/(127(e+f)) redondeado a 5 m (valores de referencia de la tabla DG-2018 con emax 8%)
    [InlineData(30, 8.0, 30)]
    [InlineData(40, 8.0, 50)]
    [InlineData(60, 8.0, 125)]
    [InlineData(80, 8.0, 230)]
    public void RadioMinimo(double v, double e, double esperado) => Assert.Equal(esperado, _n.RadioMinimo(v, e));

    [Theory]   // Distancia de parada en llano, valores de diseño de la Tabla 205.01
    [InlineData(30, 35)]
    [InlineData(50, 65)]
    [InlineData(60, 85)]
    [InlineData(80, 130)]
    [InlineData(100, 185)]
    public void DistanciaParada(double v, double esperado) => Assert.Equal(esperado, _n.DistanciaParada(v));

    [Fact]
    public void DistanciaParadaCreceEnBajada() => Assert.True(_n.DistanciaParada(60, -6) > _n.DistanciaParada(60, +6));

    [Theory]   // K convexo de parada y cóncavo (fórmulas AASHTO usadas por el DG-2018)
    [InlineData(60, 11, 18)]
    [InlineData(80, 26, 30)]
    public void ParametroK(double v, double kConvexo, double kConcavo)
    {
        Assert.Equal(kConvexo, _n.KConvexo(v));
        Assert.Equal(kConcavo, _n.KConcavo(v));
    }

    [Fact]
    public void CurvaVerticalUsaLongitudMinimaYTipo()
    {
        var (l, k, tipo) = _n.LongitudCurvaVertical(60, +3, -2);
        Assert.Equal(TipoCurvaVertical.Convexa, tipo);
        Assert.Equal(11, k);
        Assert.Equal(60, l);            // K·A = 55 → 60 m (≥ 0.6·V = 36 m)
        Assert.Equal(TipoCurvaVertical.Concava, _n.LongitudCurvaVertical(60, -4, 1).Tipo);
    }

    [Fact]
    public void PeralteEntreBombeoYMaximo()
    {
        Assert.Equal(8.0, _n.PeralteDiseno(60, 100, 8));
        double p = _n.PeralteDiseno(60, 400, 8);
        Assert.InRange(p, 2.0, 8.0);
        Assert.Equal(2.0, _n.PeralteDiseno(60, 50000, 8));
        Assert.True(_n.PeralteDiseno(60, 200, 8) > _n.PeralteDiseno(60, 400, 8));
    }

    [Fact]
    public void EspiralCumpleCriterios()
    {
        var (l, a) = _n.EspiralMinima(60, 150, 7.0, 3.6);
        Assert.True(l >= 30);
        Assert.True(a >= 150 / 3.0 - 1e-6);
        Assert.Equal(0, l % 5, 6);
    }

    [Fact]
    public void SobreanchoSoloEnRadiosPequenos()
    {
        Assert.True(_n.Sobreancho(40, 50, 2) > 0.4);
        Assert.Equal(0, _n.Sobreancho(80, 1000, 2));
    }

    [Fact]
    public void VerificaRadioInsuficiente()
    {
        var r = _n.VerificarCurva(60, 100, 8, 3.6, 1, 2, true);
        Assert.False(r.CumpleRadio);
        Assert.Contains(r.Observaciones, o => o.Contains("Rmin"));
    }

    [Fact]
    public void EstacionesPeralteCurvaEspiralDerecha()
    {
        // TS=1000, SC=1050, CS=1150, ST=1200, giro a la derecha, p = 6%
        var est = _n.EstacionesPeralte(60, 6, 3.6, 1000, 1050, 1150, 1200, giroDerecha: true);
        Assert.Equal(8, est.Count);
        Assert.Equal(new[] { "BeginNormalCrown", "LevelCrown", "ReverseCrown", "BeginFullSuper", "EndFullSuper", "ReverseCrown", "LevelCrown", "EndNormalCrown" }, est.Select(e => e.Tipo));
        var full = est.Single(e => e.Tipo == "BeginFullSuper");
        Assert.Equal(1050, full.Progresiva, 6);
        Assert.Equal(-6, full.PendienteDerecha);   // interior (derecha) cae
        Assert.Equal(+6, full.PendienteIzquierda); // exterior sube hacia el borde
        Assert.Equal(1000, est.Single(e => e.Tipo == "BeginNormalCrown").Progresiva + 2 * 3.6 / _n.RampaMaxima(60), 6);
        Assert.True(est.Zip(est.Skip(1)).All(p => p.Second.Progresiva >= p.First.Progresiva));
    }

    [Fact]
    public void EstacionesPeralteCurvaCircularIzquierda()
    {
        var est = _n.EstacionesPeralte(60, 2, 3.6, 500, 500, 560, 560, giroDerecha: false);
        Assert.Contains(est, e => e.Tipo == "BeginFullSuper");
        Assert.Contains(est, e => e.Tipo == "EndFullSuper");
        Assert.DoesNotContain(est, e => e.Tipo == "ReverseCrown");    // p = bombeo: coincide con FullSuper
        var full = est.Single(e => e.Tipo == "BeginFullSuper");
        Assert.Equal(-2, full.PendienteIzquierda);   // interior a la izquierda
        Assert.True(full.Progresiva < 560);
    }

    [Fact]
    public void RangosDeVelocidad()
    {
        var (min, max) = _n.RangoVelocidad(ClasificacionVia.CarreteraSegundaClase, Orografia.Ondulado);
        Assert.True(min < max);
        Assert.Equal(12.0, _n.PeralteMaximo(ZonaPeralte.RuralAccidentadoEscarpado));
        Assert.Equal(ZonaPeralte.RuralAccidentadoEscarpado, DG2018.ZonaSugerida(Orografia.Escarpado));
    }
}

public class GeometriaTests
{
    [Fact]
    public void EspaciamientoDeMallaRegular()
    {
        var pts = new System.Collections.Generic.List<(double, double)>();
        for (int i = 0; i < 30; i++) for (int j = 0; j < 20; j++) pts.Add((i * 5.0, j * 5.0));
        Assert.Equal(5.0, VialPeru.Normativa.Geometria.DistanciaMediaVecino(pts), 6);
    }
}

public class MuestreoTests
{
    [Fact]
    public void ProgresivasConIncrementoEnTangenteYCurva()
    {
        var est = VialPeru.Normativa.Muestreo.GenerarProgresivas(0, 200, 20, 10,
            new[] { (95.0, 145.0) }, new[] { 95.0, 145.0, 120.5 });
        Assert.Equal(0, est[0]);
        Assert.Equal(200, est[^1]);
        Assert.Contains(95.0, est);      // TS obligatorio
        Assert.Contains(120.5, est);     // peralte obligatorio
        Assert.Contains(100.0, est);     // múltiplo de 10 dentro de la curva
        Assert.Contains(110.0, est);
        Assert.DoesNotContain(30.0, est);  // en tangente va cada 20
        Assert.Contains(40.0, est);
        Assert.True(est.Zip(est.Skip(1)).All(p => p.Second > p.First));
    }

    [Theory]
    [InlineData(0, "0+000.00")]
    [InlineData(1234.5, "1+234.50")]
    [InlineData(999.999, "1+000.00")]
    public void FormatoProgresiva(double est, string esperado) => Assert.Equal(esperado, VialPeru.Normativa.Muestreo.FormatoProgresiva(est));
}

public class MetradosTests
{
    [Fact]
    public void AreasMediasConAcumulados()
    {
        var filas = VialPeru.Normativa.Metrados.AreasMedias(new[] { (20.0, 4.0, 0.0), (0.0, 2.0, 1.0), (40.0, 0.0, 3.0) });
        Assert.Equal(0, filas[0].Progresiva);
        Assert.Equal(60, filas[1].VolumenCorte, 6);     // (2+4)/2·20
        Assert.Equal(10, filas[1].VolumenRelleno, 6);   // (1+0)/2·20
        Assert.Equal(100, filas[2].CorteAcumulado, 6);  // 60 + (4+0)/2·20
        Assert.Equal(40, filas[2].RellenoAcumulado, 6); // 10 + 30
        Assert.Equal(60, filas[2].NetoAcumulado, 6);
    }

    [Fact]
    public void AreaDeFormaRectangular()
        => Assert.Equal(1.2, VialPeru.Normativa.Metrados.AreaPoligono(new[] { (0.0, 0.0), (6.0, 0.0), (6.0, 0.2), (0.0, 0.2) }), 9);

    [Fact]
    public void LongitudInclinadaDeTalud()
    {
        var (h, l) = VialPeru.Normativa.Metrados.Longitudes(new[] { (0.0, 0.0, 0.0), (3.0, 0.0, 4.0) });
        Assert.Equal(3, h, 9);
        Assert.Equal(5, l, 9);
    }
}

using System;
using System.Linq;
using VialPeru.Normativa;
using Xunit;

public class TopografiaTests
{
    [Theory]
    [InlineData(1, 1, 45)]
    [InlineData(1, -1, 135)]
    [InlineData(-1, -1, 225)]
    [InlineData(-1, 1, 315)]
    [InlineData(0, 1, 0)]
    public void Azimut(double dx, double dy, double esperado) => Assert.Equal(esperado, Topografia.Azimut(dx, dy), 9);

    [Theory]
    [InlineData(45.50416666667, "N 45°30'15\" E")]
    [InlineData(134.49583333333, "S 45°30'15\" E")]
    [InlineData(225.50416666667, "S 45°30'15\" W")]
    [InlineData(314.49583333333, "N 45°30'15\" W")]
    public void Rumbo(double az, string esperado) => Assert.Equal(esperado, Topografia.Rumbo(az));

    [Fact]
    public void GmsConAcarreo() => Assert.Equal("46°00'00\"", Topografia.GMS(45.99999));

    [Theory]
    [InlineData("45°30'15\"", 45.504166667)]
    [InlineData("45d30'15\"", 45.504166667)]
    [InlineData("45 30 15", 45.504166667)]
    [InlineData("45-30-15", 45.504166667)]
    [InlineData("45.5", 45.5)]
    [InlineData("N 45°30'15\" E", 45.504166667)]
    [InlineData("S45d30'15\"E", 134.495833333)]
    [InlineData("S 45 30 15 W", 225.504166667)]
    [InlineData("N45°30'15\"O", 314.495833333)]
    public void LeerAngulo(string t, double esperado) => Assert.Equal(esperado, Topografia.LeerAngulo(t), 6);

    [Fact]
    public void LeerAnguloRechazaMinutosInvalidos() => Assert.Throws<FormatException>(() => Topografia.LeerAngulo("45 75 10"));

    [Fact]
    public void AreaPerimetroYAngulosDeUnCuadrado()
    {
        var p = new[] { (0.0, 0.0), (0.0, 100.0), (100.0, 100.0), (100.0, 0.0) };   // horario
        Assert.Equal(10000, Topografia.Area(p), 9);
        Assert.Equal(400, Topografia.Perimetro(p, true), 9);
        Assert.All(Topografia.AngulosInternos(p), a => Assert.Equal(90, a, 9));
        Assert.Equal((50.0, 50.0), Topografia.Centroide(p));
    }

    [Fact]
    public void AngulosInternosSuman180PorNMenos2EnPoligonoConcavo()
    {
        var p = new[] { (0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (5.0, 4.0), (0.0, 10.0) };
        var a = Topografia.AngulosInternos(p);
        Assert.Equal(540, a.Sum(), 9);
        Assert.True(a[3] > 180);   // vértice entrante
    }

    [Fact]
    public void BowditchCierraLaPoligonal()
    {
        var medidos = new[] { (0.0, 0.0), (100.0, 0.05), (100.1, 100.0), (0.06, 100.02), (0.08, -0.04) };
        var r = Topografia.Bowditch(medidos, (0.0, 0.0));
        Assert.Equal(0, r.Compensados[^1].X, 9);
        Assert.Equal(0, r.Compensados[^1].Y, 9);
        Assert.Equal(0, r.Correcciones[0].dX, 9);
        Assert.Equal(Math.Sqrt(0.08 * 0.08 + 0.04 * 0.04), r.ErrorLineal, 9);
        Assert.True(r.Precision > 4000);
    }

    [Theory]   // valores de referencia calculados con PROJ (EPSG:4326 → EPSG:32718)
    [InlineData(-12.0464, -77.0300, 279011.420, 8667498.241)]
    [InlineData(-13.5, -72.5, 770627.461, 8506191.142)]
    public void GeoAUtmZona18S(double lat, double lon, double e, double n)
    {
        var (x, y) = Topografia.GeoAUtm(lat, lon, 18, true);
        Assert.Equal(e, x, 2);
        Assert.Equal(n, y, 2);
        var (la, lo) = Topografia.UtmAGeo(x, y, 18, true);
        Assert.Equal(lat, la, 7);
        Assert.Equal(lon, lo, 7);
    }

    [Theory]
    [InlineData(0, "NORTE")]
    [InlineData(100, "ESTE")]
    [InlineData(200, "SUR")]
    [InlineData(300, "OESTE")]
    public void Orientacion(double az, string esperado) => Assert.Equal(esperado, Topografia.Orientacion(az));
}

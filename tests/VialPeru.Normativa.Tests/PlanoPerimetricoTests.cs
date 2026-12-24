using System.Collections.Generic;
using System.Linq;
using VialPeru.Normativa;
using VialPeru.Normativa.Poligonal;
using Xunit;

namespace VialPeru.Normativa.Tests
{
    public class PlanoPerimetricoTests
    {
        [Theory]
        [InlineData(150, 270, 10)]     // A3, viewport de 270 mm a 1/150 → 40 m → cada 10 m
        [InlineData(1500, 100, 50)]
        [InlineData(500, 270, 50)]
        public void IntervaloAutoRedondo(int escala, double ancho, double esperado)
            => Assert.Equal(esperado, PlanoPerimetrico.IntervaloAuto(escala, ancho, 4));

        [Fact]
        public void EscalaAjustadaEntraEnVentana()
        {
            int e = PlanoPerimetrico.EscalaAjustada(20, 8, 270, 250);
            Assert.Contains(e, PlanoPerimetrico.Escalas);
            Assert.True(20 * 1000.0 / e <= 270 * 0.8 + 1e-9);
            Assert.Equal(100, e);
        }

        [Fact]
        public void PapelYModeloSonInversos()
        {
            var cv = (280000.0, 8660000.0); var cp = (150.0, 140.0);
            var p = PlanoPerimetrico.APapel((280012.3, 8659990.1), cv, cp, 200, 33);
            var m = PlanoPerimetrico.AModelo(p, cv, cp, 200, 33);
            Assert.Equal(280012.3, m.X, 6); Assert.Equal(8659990.1, m.Y, 6);
        }

        [Fact]
        public void GrillaSinGiroLineasVerticalesYHorizontales()
        {
            var l = PlanoPerimetrico.Grilla((280000, 8660000), (100, 100), 200, 100, 100, 0, 5, 5);
            // 200 mm a 1/100 = 20 m → E de 279990 a 280010 cada 5 m (5 líneas); N de 8659995 a 8660005 (3)
            Assert.Equal(5, l.Count(x => x.EsEste));
            Assert.Equal(3, l.Count(x => !x.EsEste));
            Assert.All(l.Where(x => x.EsEste), x => Assert.Equal(x.X1, x.X2, 6));
            Assert.All(l, x => Assert.InRange(x.X1, 0 - 1e-6, 200 + 1e-6));
        }

        [Fact]
        public void GrillaGiradaQuedaDentroDeLaVentana()
        {
            var l = PlanoPerimetrico.Grilla((280000, 8660000), (100, 100), 200, 100, 150, 45, 10, 10);
            Assert.NotEmpty(l);
            Assert.All(l, x => { Assert.InRange(x.X1, -1e-6, 200 + 1e-6); Assert.InRange(x.Y2, 50 - 1e-6, 150 + 1e-6); });
            Assert.All(l.Where(x => x.EsEste), x => Assert.Equal(135, System.Math.Abs(x.Angulo * 180 / System.Math.PI), 6));
        }

        [Fact]
        public void CuadroConTotales()
        {
            var p = new List<(double X, double Y)> { (0, 0), (20, 0), (20, 8), (0, 8) };
            var a = Topografia.AngulosInternos(p);
            var n = PlanoPerimetrico.NombresVertices(4, true);
            var f = PlanoPerimetrico.FilasCuadro(p, n, a);
            Assert.Equal(new[] { "A", "A-B", "20.00" }, f[0].Take(3).ToArray());
            Assert.Equal("D-A", f[3][1]);
            var t = PlanoPerimetrico.FilaTotales(p, a);
            Assert.Equal("56.00", t[2]);
            Assert.StartsWith("360°", t[3]);
        }

        [Fact]
        public void NombresYRotulos()
        {
            Assert.Equal("AA", PlanoPerimetrico.NombresVertices(27, true)[26]);
            Assert.Equal("P3", PlanoPerimetrico.NombresVertices(3, false, "P")[2]);
            Assert.Equal("NORTE: 8790050", PlanoPerimetrico.Rotulo(false, 8790050, 0));
            Assert.Equal("E: 210400", PlanoPerimetrico.Rotulo(true, 210400, 1));
        }
    }
}

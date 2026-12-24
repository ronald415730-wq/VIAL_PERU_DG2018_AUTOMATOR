using System;
using System.Collections.Generic;
using System.Linq;
using VialPeru.Normativa.Poligonal;
using Xunit;

namespace VialPeru.Normativa.Tests
{
    public class LaminaVialTests
    {
        private static EjeVial Recta(double largo, double grados, double pk = 0)
        {
            double a = grados * Math.PI / 180;
            return new EjeVial(new[] { (300000.0, 8600000.0), (300000 + largo * Math.Cos(a), 8600000 + largo * Math.Sin(a)) }, pk);
        }

        /// <summary>Recta 300 m + curva circular R = 150 m de 120° + recta 400 m.</summary>
        private static EjeVial ConCurva()
        {
            var p = new List<(double X, double Y)> { (0, 0), (300, 0) };
            double R = 150, cx = 300, cy = R;
            for (int i = 1; i <= 60; i++) { double t = -Math.PI / 2 + i * (2 * Math.PI / 3) / 60; p.Add((cx + R * Math.Cos(t), cy + R * Math.Sin(t))); }
            var u = p[p.Count - 1]; double d = 2 * Math.PI / 3;
            p.Add((u.X + 400 * Math.Cos(d), u.Y + 400 * Math.Sin(d)));
            return new EjeVial(p, 1250);
        }

        [Fact]
        public void TramosCubrenTodoElEjeSinHuecos()
        {
            var eje = ConCurva();
            var (vw, vh) = LaminaVial.Ventana("A3");
            var t = LaminaVial.Tramos(eje, vw, vh, 1000);
            Assert.True(t.Count >= 2);
            Assert.Equal(0, t[0].S0, 9);
            Assert.Equal(eje.Longitud, t[t.Count - 1].S1, 6);
            for (int i = 1; i < t.Count; i++) Assert.Equal(t[i - 1].S1, t[i].S0, 9);
            Assert.Equal(Enumerable.Range(1, t.Count), t.Select(x => x.Numero));
        }

        [Theory]
        [InlineData(500)]
        [InlineData(1000)]
        [InlineData(2000)]
        public void CadaTramoEntraEnLaVentana(int escala)
        {
            var eje = ConCurva();
            var (vw, vh) = LaminaVial.Ventana("A3");
            foreach (var t in LaminaVial.Tramos(eje, vw, vh, escala))
                foreach (var q in eje.Entre(t.S0, t.S1))
                {
                    var p = PlanoPerimetrico.APapel(q, (t.Cx, t.Cy), (0, 0), escala, t.Giro);
                    Assert.InRange(p.X, -vw / 2 - 1e-6, vw / 2 + 1e-6);
                    Assert.InRange(p.Y, -vh / 2 - 1e-6, vh / 2 + 1e-6);
                }
        }

        [Fact]
        public void RectaGiradaSeVeHorizontalYAvanzaDeIzquierdaADerecha()
        {
            var eje = Recta(1500, 120);
            var (vw, vh) = LaminaVial.Ventana("A3");
            var t = LaminaVial.Tramos(eje, vw, vh, 1000);
            Assert.Equal(5, t.Count);                       // 300 m por lámina (repartidas)
            foreach (var x in t)
            {
                Assert.Equal(-120, x.Giro, 6);
                var a = PlanoPerimetrico.APapel(eje.Punto(x.S0), (x.Cx, x.Cy), (0, 0), 1000, x.Giro);
                var b = PlanoPerimetrico.APapel(eje.Punto(x.S1), (x.Cx, x.Cy), (0, 0), 1000, x.Giro);
                Assert.True(b.X > a.X);
                Assert.Equal(a.Y, b.Y, 6);
            }
        }

        [Fact]
        public void LaUltimaLaminaNoQuedaCasiVacia()
        {
            var eje = Recta(1500, 120);
            var (vw, vh) = LaminaVial.Ventana("A3");
            var t = LaminaVial.Tramos(eje, vw, vh, 1000);
            Assert.Equal(5, t.Count);
            var largos = t.Select(x => x.S1 - x.S0).ToList();
            Assert.True(largos.Min() >= 0.9 * largos.Max());
        }

        [Theory]
        [InlineData(90, 0, false)]     // texto vertical hacia arriba: se lee
        [InlineData(180, 0, true)]     // de cabeza: se gira
        [InlineData(30, 120, true)]
        [InlineData(-85, 0, true)]     // casi vertical de arriba hacia abajo: se lee de abajo hacia arriba
        [InlineData(114, 0, true)]     // sube hacia la izquierda: se gira (-66°)
        [InlineData(-30, 0, false)]
        public void TextoLegible(double rotGrados, double giro, bool invertir)
        {
            double r = LaminaVial.Legible(rotGrados * Math.PI / 180, giro, out bool inv);
            double g = ((r * 180 / Math.PI + giro) % 360 + 360) % 360; if (g > 180) g -= 360;
            Assert.InRange(g, -80 + 1e-6, 100 + 1e-6);
            Assert.Equal(invertir, inv);
        }

        [Theory]
        [InlineData(0, 0, "0+000")]
        [InlineData(1250.4, 0, "1+250")]
        [InlineData(1250.456, 2, "1+250.46")]
        [InlineData(999.6, 0, "1+000")]
        [InlineData(12020, 0, "12+020")]
        public void Progresiva(double pk, int dec, string esperado) => Assert.Equal(esperado, LaminaVial.Progresiva(pk, dec));

        [Fact]
        public void MarcasRespetanElPkInicial()
        {
            var eje = Recta(260, 0, 1250);
            var m = LaminaVial.Marcas(eje, 100);
            Assert.Equal(new[] { 50.0, 150.0, 250.0 }, m.Select(x => Math.Round(x, 6)));
            Assert.Equal("1+300", LaminaVial.Progresiva(eje.PkInicial + m[0]));
        }

        [Fact]
        public void PuntoYDireccion()
        {
            var eje = ConCurva();
            Assert.Equal((150.0, 0.0), eje.Punto(150));
            Assert.Equal(0, eje.Direccion(10), 9);
            Assert.Equal(2 * Math.PI / 3, eje.Direccion(eje.Longitud - 1), 6);
        }
    }
}

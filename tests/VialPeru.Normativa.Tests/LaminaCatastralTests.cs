using System;
using System.Collections.Generic;
using System.Linq;
using VialPeru.Normativa;
using VialPeru.Normativa.Poligonal;
using Xunit;

namespace VialPeru.Normativa.Tests
{
    public class LaminaCatastralTests
    {
        private static List<(double X, double Y)> Rectangulo(double l, double c, double grados, double x0 = 500000, double y0 = 8600000)
        {
            double a = grados * Math.PI / 180, co = Math.Cos(a), si = Math.Sin(a);
            return new[] { (0.0, 0.0), (l, 0.0), (l, c), (0.0, c) }
                .Select(p => (x0 + p.Item1 * co - p.Item2 * si, y0 + p.Item1 * si + p.Item2 * co)).ToList();
        }

        [Theory]
        [InlineData(30, -30)]
        [InlineData(-20, 20)]
        [InlineData(100, 80)]
        [InlineData(0.2, 0)]
        public void GiroOptimoAlineaElLadoLargo(double rot, double esperado)
        {
            Assert.Equal(esperado, LaminaCatastral.GiroOptimo(Rectangulo(40, 15, rot)), 3);
        }

        [Theory]
        [InlineData(12, 25, 0, 259, 261, 0)]      // ventana casi cuadrada: no se gira 90° sin beneficio
        [InlineData(40, 20, 30, 259, 261, -30)]   // empate: el giro más pequeño
        [InlineData(12, 25, 0, 400, 200, 90)]     // ventana apaisada: sí conviene girar
        [InlineData(40, 15, 100, 259, 261, -10)]
        public void GiroOptimoSegunLaVentana(double l, double c, double rot, double vw, double vh, double esperado)
        {
            Assert.Equal(esperado, LaminaCatastral.GiroOptimo(Rectangulo(l, c, rot), vw, vh), 3);
        }

        [Fact]
        public void RectanguloMinimoDeUnRectanguloGirado()
        {
            var r = LaminaCatastral.RectanguloMinimo(Rectangulo(40, 15, 30));
            Assert.Equal(40, r.Largo, 6);
            Assert.Equal(15, r.Corto, 6);
            Assert.Equal(30, r.Angulo, 6);
        }

        [Fact]
        public void FormatoAutoEligeLaHojaMasPequena()
        {
            Assert.Equal(("A3", 125), LaminaCatastral.FormatoAuto(Rectangulo(20, 8, 0), 0));
            Assert.Equal("A1", LaminaCatastral.FormatoAuto(Rectangulo(500, 300, 0), 0, 1000).Formato);
            var (vw, vh) = LaminaCatastral.VentanaPerimetrica("A3");
            Assert.Equal(259, vw, 6); Assert.Equal(261, vh, 6);
        }

        [Theory]
        [InlineData(200, 10, 5)]
        [InlineData(1500, 50, 5)]
        [InlineData(150, 5, 5)]
        public void BarraEscala(int escala, double total, int div)
        {
            var (t, d) = LaminaCatastral.BarraEscala(escala, 60);
            Assert.Equal(total, t, 6); Assert.Equal(div, d);
        }

        [Fact]
        public void MapaPeruLocalizaLima()
        {
            Assert.True(MapaPeru.Todos.Count > 2000);
            var (lat, lon) = Topografia.UtmAGeo(279500, 8667800, 18, true);   // Cercado de Lima
            var (dep, prov, dist) = MapaPeru.Localizar(lon, lat);
            Assert.Equal("LIMA", dep?.Nombre);
            Assert.Equal("LIMA", prov?.Nombre);
            Assert.NotNull(dist);
            Assert.StartsWith("1501", dist.Codigo);
            Assert.Equal(6, dist.Codigo.Length);
        }

        [Fact]
        public void LosCuatroNortesTienenGeometria()
        {
            for (int i = 0; i < Nortes.Nombres.Length; i++)
            {
                var f = Nortes.Forma(i);
                Assert.True(f.Rellenos.Count + f.Lineas.Count > 0);
                Assert.All(f.Rellenos.Concat(f.Lineas).SelectMany(x => x), p => Assert.True(Math.Abs(p.X) <= 0.6 && Math.Abs(p.Y) <= 0.6));
            }
        }
    }
}

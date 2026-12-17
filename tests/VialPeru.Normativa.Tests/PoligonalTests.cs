using System;
using System.IO;
using System.Linq;
using VialPeru.Normativa;
using Xunit;

public class CompensacionTests
{
    /// <summary>Libreta de campo con errores: pentágono de muestra con +12" en total y distancias alteradas.</summary>
    private static ObservacionesPoligonal LibretaConErrores()
    {
        var o = ObservacionesPoligonal.DesdeCoordenadas(DisenoAnotacion.Muestra());
        double[] dSeg = { 8, -3, 5, 4, -2 };              // suma +12"
        double[] dDist = { 0.012, -0.008, 0.015, 0.004, -0.010 };
        for (int i = 0; i < o.N; i++) { o.Angulos[i] += dSeg[i] / 3600.0; o.Distancias[i] += dDist[i]; }
        return o;
    }

    public static TheoryData<MetodoCompensacion> Metodos => new TheoryData<MetodoCompensacion>
    { MetodoCompensacion.Bowditch, MetodoCompensacion.Transito, MetodoCompensacion.Crandall, MetodoCompensacion.MinimosCuadrados };

    [Theory, MemberData(nameof(Metodos))]
    public void TodosLosMetodosCierranExactamente(MetodoCompensacion m)
    {
        var r = Compensacion.Calcular(LibretaConErrores(), m);
        var (dE, dN) = Compensacion.CierreResidual(r);
        Assert.True(Math.Abs(dE) < 1e-8 && Math.Abs(dN) < 1e-8, $"{m}: residuo {dE} {dN}");
        Assert.Equal(12.0, r.ErrorAngularSeg, 6);
        Assert.True(r.ErrorLineal > 0.001 && r.Precision > 1000);
    }

    [Theory, MemberData(nameof(Metodos))]
    public void PoligonoPerfectoNoCambia(MetodoCompensacion m)
    {
        var p = DisenoAnotacion.Muestra();
        var r = Compensacion.Calcular(ObservacionesPoligonal.DesdeCoordenadas(p), m);
        Assert.True(double.IsInfinity(r.Precision));
        for (int i = 0; i < p.Count; i++) { Assert.Equal(p[i].X, r.Este[i], 6); Assert.Equal(p[i].Y, r.Norte[i], 6); }
        Assert.Equal(Topografia.Area(p), r.Area, 6);
    }

    [Fact]
    public void PoligonoHorarioTambienCierra()
    {
        var p = DisenoAnotacion.Muestra(); p.Reverse();
        var o = ObservacionesPoligonal.DesdeCoordenadas(p);
        Assert.Equal(-1, o.Sentido);
        Assert.Equal(o.SumaTeorica, o.Angulos.Sum(), 8);
        o.Distancias[0] += 0.02;
        var r = Compensacion.Calcular(o, MetodoCompensacion.Bowditch);
        var (dE, dN) = Compensacion.CierreResidual(r);
        Assert.True(Math.Abs(dE) < 1e-9 && Math.Abs(dN) < 1e-9);
    }

    [Fact]
    public void BowditchCorrigeProporcionalALaLongitud()
    {
        var r = Compensacion.Calcular(LibretaConErrores(), MetodoCompensacion.Bowditch);
        double k = r.CorreccionE[0] / r.Distancias[0];
        for (int i = 1; i < r.N; i++) Assert.Equal(k, r.CorreccionE[i] / r.Distancias[i], 10);
        Assert.Equal(-r.ErrorE, r.CorreccionE.Sum(), 10);
        Assert.Equal(-r.ErrorN, r.CorreccionN.Sum(), 10);
    }

    [Fact]
    public void TransitoReparteSegunProyecciones()
    {
        var r = Compensacion.Calcular(LibretaConErrores(), MetodoCompensacion.Transito);
        Assert.Equal(-r.ErrorE, r.CorreccionE.Sum(), 10);
        double k = r.CorreccionN[0] / Math.Abs(r.ProyeccionN[0]);
        for (int i = 1; i < r.N; i++) Assert.Equal(k, r.CorreccionN[i] / Math.Abs(r.ProyeccionN[i]), 9);
    }

    [Fact]
    public void MinimosCuadradosCumpleLasTresCondiciones()
    {
        var o = LibretaConErrores();
        var r = Compensacion.Calcular(o, MetodoCompensacion.MinimosCuadrados);
        Assert.Equal(r.SumaTeorica, r.AngulosCompensados.Sum(), 9);
        // Con los ángulos y distancias AJUSTADOS la poligonal cierra sin correcciones adicionales
        double e = 0, n = 0, az = o.AzimutInicial;
        for (int i = 0; i < r.N; i++)
        {
            if (i > 0) az = Topografia.Normalizar360(az + 180 + o.Sentido * r.AngulosCompensados[i]);
            e += r.DistanciasCompensadas[i] * Math.Sin(az * Math.PI / 180);
            n += r.DistanciasCompensadas[i] * Math.Cos(az * Math.PI / 180);
        }
        Assert.True(Math.Abs(e) < 1e-8 && Math.Abs(n) < 1e-8, $"cierre {e} {n}");
        Assert.True(r.SigmaCero > 0 && r.Iteraciones >= 1 && r.Iteraciones <= 25);
        // Las correcciones son pequeñas y del orden de los errores introducidos
        Assert.All(r.CorreccionAngularSeg, v => Assert.True(Math.Abs(v) < 15));
        Assert.All(r.DistanciasCompensadas.Zip(r.Distancias, (a, b) => a - b), v => Assert.True(Math.Abs(v) < 0.05));
    }

    [Fact]
    public void DesdeMedicionConservaElErrorLineal()
    {
        var p = DisenoAnotacion.Muestra();
        var abierta = p.ToList(); abierta.Add((p[0].X + 0.03, p[0].Y - 0.04));   // llegada con 5 cm de error
        var o = ObservacionesPoligonal.DesdeMedicion(abierta);
        Assert.Equal(1, o.Sentido);
        Assert.Equal(o.SumaTeorica, o.Angulos.Sum(), 8);
        var r = Compensacion.Calcular(o, MetodoCompensacion.Bowditch);
        Assert.Equal(0.05, r.ErrorLineal, 9);
    }

    [Fact]
    public void ValidaLaLibreta()
    {
        var o = LibretaConErrores();
        o.Distancias[2] = 0;
        Assert.Throws<ArgumentException>(() => Compensacion.Calcular(o, MetodoCompensacion.Bowditch));
    }

    [Fact]
    public void InversaTresPorTres()
    {
        var m = new double[,] { { 4, 7, 2 }, { 3, 6, 1 }, { 2, 5, 3 } };
        var inv = Compensacion.Invertir3x3(m);
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                double s = 0;
                for (int k = 0; k < 3; k++) s += m[i, k] * inv[k, j];
                Assert.Equal(i == j ? 1 : 0, s, 10);
            }
        Assert.Null(Compensacion.Invertir3x3(new double[,] { { 1, 2, 3 }, { 2, 4, 6 }, { 1, 1, 1 } }));
    }
}

public class EstiloPoligonalTests
{
    [Fact]
    public void SeisEstilosDeFabricaDistintos()
    {
        var b = BibliotecaEstilos.Nueva();
        Assert.Equal(new[] { "A", "B", "C", "D", "E", "F" }, b.Estilos.Select(e => e.Codigo));
        Assert.All(b.Estilos, e => Assert.True(e.DeFabrica));
        Assert.Equal(6, b.Estilos.Select(e => string.Join("|", e.Valores().Where(v => v.Ruta != "Nombre" && v.Ruta != "Codigo" && v.Ruta != "Descripcion"))).Distinct().Count());
    }

    [Fact]
    public void GuardarRenombrarEliminarYRestablecer()
    {
        var b = BibliotecaEstilos.Nueva();
        var p = b.GuardarComo(b.Buscar("C"), "Mi estilo");
        Assert.Equal("P1", p.Codigo);
        Assert.False(p.DeFabrica);
        Assert.Equal("P1", b.Activo);
        Assert.True(b.Renombrar("P1", "Mi estilo 2"));
        Assert.Equal("Mi estilo 2", b.Buscar("P1").Nombre);
        Assert.False(b.Eliminar("A"));
        b.Buscar("A").Vertice.Radio = 9;
        Assert.True(b.Restablecer("A"));
        Assert.Equal(0.30, b.Buscar("A").Vertice.Radio);
        Assert.True(b.Eliminar("P1"));
        Assert.Equal("A", b.Activo);
        Assert.Equal("P1", b.SiguienteCodigoPersonal());
    }

    [Fact]
    public void ClonarEsCopiaProfunda()
    {
        var a = BibliotecaEstilos.Fabrica("A");
        var c = a.Clonar();
        c.Angulo.Radio = 7;
        Assert.Equal(3.0, a.Angulo.Radio);
    }

    [Fact]
    public void GuardaYLeeElArchivo()
    {
        string f = Path.Combine(Path.GetTempPath(), "br_estilos_" + Guid.NewGuid().ToString("N") + ".xml");
        try
        {
            var b = BibliotecaEstilos.Nueva();
            var p = b.GuardarComo(b.Buscar("E"), "Vial ñandú");
            p.Tramo.Posicion = PosicionTexto.Exterior;
            p.Angulo.Prefijo = "α=";
            b.Guardar(f);
            var l = BibliotecaEstilos.Cargar(f);
            Assert.Equal(7, l.Estilos.Count);
            Assert.Equal("P1", l.Activo);
            Assert.Equal("Vial ñandú", l.Buscar("P1").Nombre);
            Assert.Equal(PosicionTexto.Exterior, l.Buscar("P1").Tramo.Posicion);
            Assert.Equal("α=", l.Buscar("P1").Angulo.Prefijo);
            File.WriteAllText(f, "<roto");
            Assert.Equal(6, BibliotecaEstilos.Cargar(f).Estilos.Count);
        }
        finally { File.Delete(f); }
    }

    [Fact]
    public void EstablecerPorRuta()
    {
        var e = BibliotecaEstilos.Fabrica("A");
        Assert.True(e.Establecer("Angulo.Radio", "4.5"));
        Assert.True(e.Establecer("Tramo.Posicion", "exterior"));
        Assert.True(e.Establecer("Vertice.VerNombre", "False"));
        Assert.False(e.Establecer("Angulo.NoExiste", "1"));
        Assert.False(e.Establecer("Angulo.Radio", "abc"));
        Assert.Equal(4.5, e.Angulo.Radio);
        Assert.Equal(PosicionTexto.Exterior, e.Tramo.Posicion);
        Assert.False(e.Vertice.VerNombre);
    }

    [Fact]
    public void TextosConPrefijoYSufijo()
    {
        var e = BibliotecaEstilos.Fabrica("A");
        e.Vertice.Prefijo = "P"; e.Vertice.NumeroInicial = 10; e.Vertice.Sufijo = "'";
        e.Angulo.Prefijo = "α="; e.Tramo.Prefijo = "L="; e.Tramo.Unidad = " m"; e.Tramo.Decimales = 3;
        Assert.Equal("P12'", e.NombreVertice(2));
        Assert.Equal("α=90°00'00\"", e.TextoAngulo(90));
        Assert.Equal("L=12.346 m", e.TextoDistancia(12.3456));
    }

    [Theory]
    [InlineData("1", false, 1)]
    [InlineData("30 naranja", false, 30)]
    [InlineData("", false, 256)]
    [InlineData("xyz", false, 256)]
    public void ColorAci(string t, bool rgb, short aci)
    {
        var c = ColorBR.Leer(t);
        Assert.Equal(rgb, c.EsRgb);
        Assert.Equal(aci, c.Aci);
    }

    [Fact]
    public void ColorRgbYPaleta()
    {
        var c = ColorBR.Leer("RGB:0,112,192");
        Assert.True(c.EsRgb);
        Assert.Equal("0,112,192", c.ToString());
        Assert.Equal(((byte)255, (byte)0, (byte)0), ColorBR.AciARgb(1));
        Assert.Equal(((byte)255, (byte)0, (byte)0), ColorBR.AciARgb(10));
        var naranja = ColorBR.AciARgb(30);
        Assert.Equal(255, naranja.R); Assert.InRange(naranja.G, 125, 130); Assert.Equal(0, naranja.B);
    }

    [Fact]
    public void EstiloDeTextoPorFuente()
    {
        Assert.Equal("BR_ARIAL_BLACK", CatalogoEstilo.EstiloTexto("Arial Black"));
        Assert.Equal("BR_ROMANS", CatalogoEstilo.EstiloTexto("romans.shx"));
        Assert.True(CatalogoEstilo.EsShx("ISOCP"));
        Assert.Equal(10, CatalogoEstilo.Fuentes.Length);
    }
}

public class DisenoAnotacionTests
{
    [Fact]
    public void CuadradoAntihorario()
    {
        var d = new DisenoAnotacion(new[] { (0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (0.0, 10.0) }, true);
        Assert.True(d.Antihorario);
        Assert.Equal(100, d.Area, 9);
        Assert.All(d.Vertices, v => Assert.Equal(90, v.Angulo, 9));
        Assert.Equal(Math.PI / 4, d.Vertices[0].Bisectriz, 9);              // hacia el interior
        Assert.Equal(Math.PI / 2, d.Vertices[0].SectorBarrido, 9);
        Assert.Equal(3 * Math.PI / 2, d.Lados[0].NormalExterior, 9);       // lado inferior: exterior hacia el sur
        var p = d.Lados[0].Desplazado(1);
        Assert.Equal(5, p.X, 9); Assert.Equal(-1, p.Y, 9);
    }

    [Fact]
    public void CuadradoHorarioMismoResultadoGeometrico()
    {
        var d = new DisenoAnotacion(new[] { (0.0, 0.0), (0.0, 10.0), (10.0, 10.0), (10.0, 0.0) }, true);
        Assert.False(d.Antihorario);
        Assert.All(d.Vertices, v => Assert.Equal(90, v.Angulo, 9));
        Assert.Equal(Math.PI / 4, d.Vertices[0].Bisectriz, 9);
        Assert.Equal(Math.PI, d.Lados[0].NormalExterior, 9);               // lado izquierdo: exterior hacia el oeste
    }

    [Fact]
    public void PoligonalAbiertaSinAnguloEnExtremos()
    {
        var d = new DisenoAnotacion(new[] { (0.0, 0.0), (10.0, 0.0), (10.0, 10.0) }, false);
        Assert.False(d.Vertices[0].TieneAngulo);
        Assert.False(d.Vertices[2].TieneAngulo);
        Assert.Equal(90, d.Vertices[1].Angulo, 9);
        Assert.Equal(2, d.Lados.Length);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(Math.PI, 0)]
    [InlineData(Math.PI / 2, Math.PI / 2)]
    [InlineData(3 * Math.PI / 2, Math.PI / 2)]
    [InlineData(-Math.PI / 4, -Math.PI / 4)]
    public void RotacionLegible(double dir, double esperado) => Assert.Equal(esperado, DisenoAnotacion.Legible(dir), 9);
}

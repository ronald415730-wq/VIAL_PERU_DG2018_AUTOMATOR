using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Serialization;

namespace VialPeru.Normativa
{
    // =========================================================================================
    //  Catálogos que usan los estilos (listas desplegables de la grilla de propiedades)
    // =========================================================================================
    public static class CatalogoEstilo
    {
        /// <summary>Las 10 fuentes de la suite (las SHX se dibujan como texto técnico; en la vista previa se aproximan).</summary>
        public static readonly string[] Fuentes =
            { "Arial", "Arial Black", "ROMANS", "ISOCP", "SIMPLEX", "Calibri", "Times New Roman", "Tahoma", "Segoe UI", "Consolas" };
        public static readonly string[] TiposLinea =
            { "Continuous", "DASHED", "HIDDEN", "CENTER", "PHANTOM", "DOT", "DASHDOT", "BORDER", "DIVIDE", "ACAD_ISO02W100" };
        /// <summary>Grosores en centésimas de mm; −1 = PorCapa.</summary>
        public static readonly int[] Grosores = { -1, 0, 13, 18, 25, 35, 50, 70, 100 };
        public static readonly string[] Patrones =
            { "SOLID", "ANSI31", "ANSI32", "ANSI37", "NET", "DOTS", "AR-SAND", "GRAVEL", "HONEY", "EARTH", "CROSS", "SQUARE" };
        public static readonly string[] Colores =
            { "1 rojo", "2 amarillo", "3 verde", "4 cian", "5 azul", "6 magenta", "7 blanco/negro", "8 gris", "9 gris claro", "30 naranja",
              "40 dorado", "94 verde oscuro", "140 celeste", "150 azul cielo", "172 azul acero", "210 rosa", "250 gris oscuro", "256 PorCapa",
              "0,112,192 azul corporativo", "192,0,0 rojo oscuro", "0,176,80 verde vivo", "255,192,0 ámbar" };

        public static bool EsShx(string fuente)
        {
            string f = (fuente ?? "").Trim().ToUpperInvariant().Replace(".SHX", "");
            return f == "ROMANS" || f == "ISOCP" || f == "SIMPLEX";
        }

        /// <summary>Datos de la fuente: archivo SHX (o vacío), familia TrueType (o vacío) y factor de ancho.</summary>
        public static (string Shx, string Ttf, double Ancho) DatosFuente(string fuente)
        {
            switch ((fuente ?? "").Trim().ToUpperInvariant().Replace(".SHX", ""))
            {
                case "ROMANS": return ("romans.shx", "", 0.85);
                case "ISOCP": return ("isocp.shx", "", 0.9);
                case "SIMPLEX": return ("simplex.shx", "", 0.85);
                case "ARIAL BLACK": return ("", "Arial Black", 1);
                case "CALIBRI": return ("", "Calibri", 1);
                case "TIMES NEW ROMAN": return ("", "Times New Roman", 1);
                case "TAHOMA": return ("", "Tahoma", 1);
                case "SEGOE UI": return ("", "Segoe UI", 1);
                case "CONSOLAS": return ("", "Consolas", 1);
                default: return ("", "Arial", 1);
            }
        }

        /// <summary>Nombre del estilo de texto de AutoCAD para la fuente: BR_ARIAL_BLACK, BR_ROMANS...</summary>
        public static string EstiloTexto(string fuente)
            => "BR_" + new string((fuente ?? "Arial").Trim().ToUpperInvariant().Replace(".SHX", "").Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
    }

    public abstract class ListaEstiloConverter : StringConverter
    {
        protected abstract IEnumerable<string> Valores { get; }
        protected virtual bool Exclusiva => true;
        public override bool GetStandardValuesSupported(ITypeDescriptorContext c) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext c) => Exclusiva;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext c) => new StandardValuesCollection(Valores.ToArray());
    }
    public sealed class FuentesConverter : ListaEstiloConverter { protected override IEnumerable<string> Valores => CatalogoEstilo.Fuentes; }
    public sealed class TiposLineaConverter : ListaEstiloConverter { protected override IEnumerable<string> Valores => CatalogoEstilo.TiposLinea; protected override bool Exclusiva => false; }
    public sealed class PatronesEstiloConverter : ListaEstiloConverter { protected override IEnumerable<string> Valores => CatalogoEstilo.Patrones; protected override bool Exclusiva => false; }
    public sealed class ColoresConverter : ListaEstiloConverter
    {
        protected override IEnumerable<string> Valores => CatalogoEstilo.Colores.Select(c => c.Split(' ')[0]);
        protected override bool Exclusiva => false;
    }
    public sealed class GrosoresConverter : Int32Converter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext c) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext c) => true;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext c) => new StandardValuesCollection(CatalogoEstilo.Grosores);
    }

    // =========================================================================================
    //  Color AutoCAD: índice ACI ("1", "30", "256" = PorCapa, "0" = PorBloque) o RGB ("0,112,192")
    // =========================================================================================
    public readonly struct ColorBR
    {
        public bool EsRgb { get; }
        public short Aci { get; }
        public byte R { get; }
        public byte G { get; }
        public byte B { get; }
        private ColorBR(bool rgb, short aci, byte r, byte g, byte b) { EsRgb = rgb; Aci = aci; R = r; G = g; B = b; }
        public static ColorBR DeAci(short aci) => new ColorBR(false, aci, 0, 0, 0);
        public static ColorBR DeRgb(byte r, byte g, byte b) => new ColorBR(true, 0, r, g, b);
        public bool PorCapa => !EsRgb && Aci == 256;

        /// <summary>Lee "1", "30 naranja", "256", "0,112,192" o "RGB:0,112,192". Texto vacío o no válido → PorCapa.</summary>
        public static ColorBR Leer(string texto)
        {
            string t = (texto ?? "").Trim();
            if (t.StartsWith("RGB:", StringComparison.OrdinalIgnoreCase)) t = t.Substring(4);
            string primero = t.Split(' ')[0];
            var p = primero.Split(',');
            if (p.Length == 3 && p.All(x => byte.TryParse(x.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _)))
                return DeRgb(byte.Parse(p[0].Trim(), CultureInfo.InvariantCulture), byte.Parse(p[1].Trim(), CultureInfo.InvariantCulture), byte.Parse(p[2].Trim(), CultureInfo.InvariantCulture));
            if (short.TryParse(primero, NumberStyles.Integer, CultureInfo.InvariantCulture, out short a) && a >= 0 && a <= 256) return DeAci(a);
            return DeAci(256);
        }

        public override string ToString() => EsRgb ? $"{R},{G},{B}" : Aci.ToString(CultureInfo.InvariantCulture);

        /// <summary>Color de pantalla aproximado (para la vista previa). PorCapa/7 se muestran en el color "tinta".</summary>
        public (byte R, byte G, byte B) Rgb((byte, byte, byte)? tinta = null)
        {
            if (EsRgb) return (R, G, B);
            if (Aci == 0 || Aci == 7 || Aci == 256) return tinta ?? ((byte)30, (byte)41, (byte)59);
            return AciARgb(Aci);
        }

        /// <summary>Paleta ACI estándar de AutoCAD (fórmula de la tabla de 256 colores).</summary>
        public static (byte R, byte G, byte B) AciARgb(int i)
        {
            switch (i)
            {
                case 1: return (255, 0, 0);
                case 2: return (255, 255, 0);
                case 3: return (0, 255, 0);
                case 4: return (0, 255, 255);
                case 5: return (0, 0, 255);
                case 6: return (255, 0, 255);
                case 7: return (255, 255, 255);
                case 8: return (128, 128, 128);
                case 9: return (192, 192, 192);
            }
            if (i >= 250 && i <= 255)
            {
                byte g = (byte)new[] { 51, 91, 132, 173, 214, 255 }[i - 250];
                return (g, g, g);
            }
            if (i < 10 || i > 249) return (0, 0, 0);
            double hue = (i - 10) / 10 * 15.0;              // 24 tonos de 15°
            int v = i % 10;                                  // pares: saturado; impares: pastel
            double brillo = new[] { 1.0, 1.0, 0.8, 0.8, 0.6, 0.6, 0.5, 0.5, 0.3, 0.3 }[v];
            double sat = v % 2 == 0 ? 1.0 : 0.5;
            return Hsv(hue, sat, brillo);
        }

        private static (byte, byte, byte) Hsv(double h, double s, double v)
        {
            double c = v * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - c;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; } else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            return ((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
        }
    }

    public enum PosicionTexto { Interior, Exterior }

    // =========================================================================================
    //  Partes del estilo (cada una se despliega en la grilla con sus ON/OFF y valores)
    // =========================================================================================
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public abstract class ParteEstilo
    {
        public override string ToString() => "(" + TypeDescriptor.GetProperties(this).Count + " opciones)";
    }

    public sealed class EstiloLineaPoligonal : ParteEstilo
    {
        [DisplayName("Mover a su capa"), Description("Pasa la polilínea a la capa BR-TOPO-POLIGONAL.")]
        public bool MoverACapa { get; set; } = true;
        [DisplayName("Aplicar color/tipo/grosor"), Description("Cambia el color, tipo y grosor de la polilínea. Falso: la polilínea no se modifica.")]
        public bool AplicarFormato { get; set; } = false;
        [DisplayName("Color"), Description("ACI (1-255, 256 PorCapa) o RGB (0,112,192)."), TypeConverter(typeof(ColoresConverter))]
        public string Color { get; set; } = "256";
        [DisplayName("Tipo de línea"), TypeConverter(typeof(TiposLineaConverter))]
        public string TipoLinea { get; set; } = "Continuous";
        [DisplayName("Grosor (1/100 mm)"), Description("−1 = PorCapa."), TypeConverter(typeof(GrosoresConverter))]
        public int Grosor { get; set; } = 35;
    }

    public sealed class EstiloAchurado : ParteEstilo
    {
        [DisplayName("Ver achurado"), Description("Achurado dentro de cada poligonal cerrada.")]
        public bool Ver { get; set; } = true;
        [DisplayName("Patrón"), TypeConverter(typeof(PatronesEstiloConverter))]
        public string Patron { get; set; } = "SOLID";
        [DisplayName("Escala del patrón")]
        public double Escala { get; set; } = 1.0;
        [DisplayName("Ángulo del patrón (°)")]
        public double Angulo { get; set; } = 0;
        [DisplayName("Color"), TypeConverter(typeof(ColoresConverter))]
        public string Color { get; set; } = "30";
        [DisplayName("Transparencia %"), Description("0 opaco … 90 casi invisible.")]
        public int Transparencia { get; set; } = 70;
    }

    public sealed class EstiloVerticeP : ParteEstilo
    {
        [DisplayName("Ver círculo")]
        public bool VerCirculo { get; set; } = true;
        [DisplayName("Radio del círculo")]
        public double Radio { get; set; } = 0.30;
        [DisplayName("Rellenar círculo")]
        public bool Relleno { get; set; } = true;
        [DisplayName("Color del círculo"), TypeConverter(typeof(ColoresConverter))]
        public string ColorCirculo { get; set; } = "1";
        [DisplayName("Ver nombre"), Description("Nombre del vértice por fuera del polígono.")]
        public bool VerNombre { get; set; } = true;
        [DisplayName("Prefijo"), Description("V → V1, V2…; P → P1…; vacío → 1, 2…")]
        public string Prefijo { get; set; } = "V";
        [DisplayName("Número inicial")]
        public int NumeroInicial { get; set; } = 1;
        [DisplayName("Sufijo")]
        public string Sufijo { get; set; } = "";
        [DisplayName("Fuente"), TypeConverter(typeof(FuentesConverter))]
        public string Fuente { get; set; } = "Arial Black";
        [DisplayName("Altura del nombre")]
        public double Altura { get; set; } = 1.0;
        [DisplayName("Color del nombre"), TypeConverter(typeof(ColoresConverter))]
        public string ColorTexto { get; set; } = "256";
        [DisplayName("Ver coordenadas"), Description("Escribe E/N debajo del nombre.")]
        public bool VerCoordenadas { get; set; } = false;
        [DisplayName("Decimales de coordenadas")]
        public int DecimalesCoord { get; set; } = 3;
    }

    public sealed class EstiloAnguloP : ParteEstilo
    {
        [DisplayName("Ver ángulo"), Description("Interruptor general del ángulo interno.")]
        public bool Ver { get; set; } = true;
        [DisplayName("Ver arco")]
        public bool VerArco { get; set; } = true;
        [DisplayName("Ver texto G-M-S")]
        public bool VerTexto { get; set; } = true;
        [DisplayName("Ver sector sombreado")]
        public bool VerSector { get; set; } = false;
        [DisplayName("Radio del arco")]
        public double Radio { get; set; } = 3.0;
        [DisplayName("Color del arco"), TypeConverter(typeof(ColoresConverter))]
        public string ColorArco { get; set; } = "256";
        [DisplayName("Tipo de línea del arco"), TypeConverter(typeof(TiposLineaConverter))]
        public string TipoLineaArco { get; set; } = "Continuous";
        [DisplayName("Grosor del arco"), TypeConverter(typeof(GrosoresConverter))]
        public int GrosorArco { get; set; } = -1;
        [DisplayName("Patrón del sector"), TypeConverter(typeof(PatronesEstiloConverter))]
        public string PatronSector { get; set; } = "SOLID";
        [DisplayName("Color del sector"), TypeConverter(typeof(ColoresConverter))]
        public string ColorSector { get; set; } = "2";
        [DisplayName("Transparencia del sector %")]
        public int TransparenciaSector { get; set; } = 60;
        [DisplayName("Fuente"), TypeConverter(typeof(FuentesConverter))]
        public string Fuente { get; set; } = "Arial";
        [DisplayName("Altura del texto")]
        public double Altura { get; set; } = 0.6;
        [DisplayName("Color del texto"), TypeConverter(typeof(ColoresConverter))]
        public string ColorTexto { get; set; } = "256";
        [DisplayName("Decimales de segundos")]
        public int DecimalesSeg { get; set; } = 0;
        [DisplayName("Prefijo"), Description("Ej. \"α=\" o \"Ang. \".")]
        public string Prefijo { get; set; } = "";
        [DisplayName("Sufijo")]
        public string Sufijo { get; set; } = "";
    }

    public sealed class EstiloTramoP : ParteEstilo
    {
        [DisplayName("Ver distancia")]
        public bool VerDistancia { get; set; } = true;
        [DisplayName("Ver rumbo"), Description("Segunda línea del tramo con el rumbo (N 45°30'15\" E).")]
        public bool VerRumbo { get; set; } = false;
        [DisplayName("Ver azimut")]
        public bool VerAzimut { get; set; } = false;
        [DisplayName("Posición"), Description("Interior o exterior del polígono.")]
        public PosicionTexto Posicion { get; set; } = PosicionTexto.Interior;
        [DisplayName("Separación (× altura)")]
        public double Separacion { get; set; } = 0.9;
        [DisplayName("Decimales de distancia")]
        public int Decimales { get; set; } = 2;
        [DisplayName("Unidad"), Description("Texto después del número: \" m\", \"m\" o vacío.")]
        public string Unidad { get; set; } = "";
        [DisplayName("Prefijo"), Description("Ej. \"L=\" o \"D=\".")]
        public string Prefijo { get; set; } = "";
        [DisplayName("Sufijo")]
        public string Sufijo { get; set; } = "";
        [DisplayName("Fuente"), TypeConverter(typeof(FuentesConverter))]
        public string Fuente { get; set; } = "Arial";
        [DisplayName("Altura del texto")]
        public double Altura { get; set; } = 0.6;
        [DisplayName("Color del texto"), TypeConverter(typeof(ColoresConverter))]
        public string ColorTexto { get; set; } = "256";
        [DisplayName("Letra del Oeste"), Description("W u O.")]
        public string LetraOeste { get; set; } = "W";
    }

    public sealed class EstiloResumenP : ParteEstilo
    {
        [DisplayName("Ver resumen"), Description("Resumen en el centroide.")]
        public bool Ver { get; set; } = true;
        [DisplayName("Ver nombre")]
        public bool VerNombre { get; set; } = true;
        [DisplayName("Ver área m²")]
        public bool VerArea { get; set; } = true;
        [DisplayName("Ver área ha")]
        public bool VerHectareas { get; set; } = true;
        [DisplayName("Ver perímetro")]
        public bool VerPerimetro { get; set; } = true;
        [DisplayName("Decimales de área")]
        public int DecimalesArea { get; set; } = 2;
        [DisplayName("Fuente"), TypeConverter(typeof(FuentesConverter))]
        public string Fuente { get; set; } = "Arial";
        [DisplayName("Altura")]
        public double Altura { get; set; } = 1.2;
        [DisplayName("Color"), TypeConverter(typeof(ColoresConverter))]
        public string Color { get; set; } = "256";
        [DisplayName("Fondo opaco"), Description("Máscara de fondo del MText.")]
        public bool Fondo { get; set; } = true;
        [DisplayName("Marco"), Description("Rectángulo alrededor del resumen.")]
        public bool Marco { get; set; } = false;
        [DisplayName("Color del marco"), TypeConverter(typeof(ColoresConverter))]
        public string ColorMarco { get; set; } = "256";
    }

    public sealed class EstiloCuadroP : ParteEstilo
    {
        [DisplayName("Columna tramo")] public bool ColTramo { get; set; } = true;
        [DisplayName("Columna distancia")] public bool ColDistancia { get; set; } = true;
        [DisplayName("Columna rumbo")] public bool ColRumbo { get; set; } = true;
        [DisplayName("Columna azimut")] public bool ColAzimut { get; set; } = true;
        [DisplayName("Columna ángulo")] public bool ColAngulo { get; set; } = true;
        [DisplayName("Columna este")] public bool ColEste { get; set; } = true;
        [DisplayName("Columna norte")] public bool ColNorte { get; set; } = true;
        [DisplayName("Fondo del título"), Description("Color de fondo de la fila del título (texto blanco)."), TypeConverter(typeof(ColoresConverter))]
        public string ColorTitulo { get; set; } = "250";
        [DisplayName("Fondo de la cabecera"), Description("Color de fondo de la fila de cabecera (texto blanco)."), TypeConverter(typeof(ColoresConverter))]
        public string ColorCabecera { get; set; } = "5";
        [DisplayName("Fuente"), TypeConverter(typeof(FuentesConverter))]
        public string Fuente { get; set; } = "Arial";
        [DisplayName("Altura del texto")]
        public double Altura { get; set; } = 1.0;
    }

    // =========================================================================================
    //  Estilo completo de la poligonal
    // =========================================================================================
    public sealed class EstiloPoligonal
    {
        [Category("0. Identificación"), DisplayName("Nombre")]
        public string Nombre { get; set; } = "Nuevo estilo";
        [Category("0. Identificación"), DisplayName("Código"), Description("A-F: estilos de fábrica; P1, P2…: personales."), ReadOnly(true)]
        public string Codigo { get; set; } = "P1";
        [Category("0. Identificación"), DisplayName("Descripción")]
        public string Descripcion { get; set; } = "";
        [Browsable(false)]
        public bool DeFabrica { get; set; }

        [Category("1. Polilínea"), DisplayName("Polilínea")] public EstiloLineaPoligonal Linea { get; set; } = new EstiloLineaPoligonal();
        [Category("2. Achurado"), DisplayName("Achurado")] public EstiloAchurado Achurado { get; set; } = new EstiloAchurado();
        [Category("3. Vértices"), DisplayName("Vértices")] public EstiloVerticeP Vertice { get; set; } = new EstiloVerticeP();
        [Category("4. Ángulos"), DisplayName("Ángulos")] public EstiloAnguloP Angulo { get; set; } = new EstiloAnguloP();
        [Category("5. Tramos"), DisplayName("Tramos")] public EstiloTramoP Tramo { get; set; } = new EstiloTramoP();
        [Category("6. Resumen"), DisplayName("Resumen")] public EstiloResumenP Resumen { get; set; } = new EstiloResumenP();
        [Category("7. Cuadro"), DisplayName("Cuadro")] public EstiloCuadroP Cuadro { get; set; } = new EstiloCuadroP();

        public override string ToString() => $"{Codigo} · {Nombre}";

        public string NombreVertice(int i) => (Vertice.Prefijo ?? "") + (Vertice.NumeroInicial + i).ToString(CultureInfo.InvariantCulture) + (Vertice.Sufijo ?? "");

        public string TextoAngulo(double grados) => (Angulo.Prefijo ?? "") + Topografia.GMS(grados, Math.Max(0, Math.Min(4, Angulo.DecimalesSeg))) + (Angulo.Sufijo ?? "");

        public string TextoDistancia(double d)
            => (Tramo.Prefijo ?? "") + d.ToString("F" + Math.Max(0, Math.Min(8, Tramo.Decimales)), CultureInfo.InvariantCulture) + (Tramo.Unidad ?? "") + (Tramo.Sufijo ?? "");

        /// <summary>Copia profunda (por serialización), para editar sin tocar el original.</summary>
        public EstiloPoligonal Clonar() => BibliotecaEstilos.DesdeXml<EstiloPoligonal>(BibliotecaEstilos.AXml(this));

        /// <summary>Lista "Ruta = valor" de todas las opciones (para comparar y para el informe).</summary>
        public IEnumerable<(string Ruta, string Valor)> Valores()
        {
            foreach (PropertyDescriptor p in TypeDescriptor.GetProperties(this))
            {
                var v = p.GetValue(this);
                if (v is ParteEstilo parte)
                    foreach (PropertyDescriptor q in TypeDescriptor.GetProperties(parte))
                        yield return (p.Name + "." + q.Name, Convert.ToString(q.GetValue(parte), CultureInfo.InvariantCulture));
                else if (p.IsBrowsable) yield return (p.Name, Convert.ToString(v, CultureInfo.InvariantCulture));
            }
        }

        /// <summary>Cambia una opción por su ruta ("Angulo.Radio", "Vertice.ColorCirculo"). Devuelve falso si no existe o el valor no es válido.</summary>
        public bool Establecer(string ruta, string valor)
        {
            var partes = (ruta ?? "").Split('.');
            object obj = this;
            for (int i = 0; i < partes.Length; i++)
            {
                var p = TypeDescriptor.GetProperties(obj)[partes[i]];
                if (p == null) return false;
                if (i < partes.Length - 1) { obj = p.GetValue(obj); continue; }
                try
                {
                    object v = p.PropertyType.IsEnum ? Enum.Parse(p.PropertyType, valor, true)
                             : Convert.ChangeType(valor, p.PropertyType, CultureInfo.InvariantCulture);
                    p.SetValue(obj, v);
                    return true;
                }
                catch { return false; }
            }
            return false;
        }
    }

    // =========================================================================================
    //  Biblioteca: 6 estilos de fábrica (A-F) + estilos personales, guardada en XML
    // =========================================================================================
    public sealed class BibliotecaEstilos
    {
        public List<EstiloPoligonal> Estilos { get; set; } = new List<EstiloPoligonal>();
        public string Activo { get; set; } = "A";

        public static readonly string[] CodigosFabrica = { "A", "B", "C", "D", "E", "F" };

        public EstiloPoligonal Buscar(string codigo) => Estilos.FirstOrDefault(e => string.Equals(e.Codigo, codigo, StringComparison.OrdinalIgnoreCase));
        public EstiloPoligonal EstiloActivo => Buscar(Activo) ?? Estilos.FirstOrDefault() ?? Fabrica("A");

        public static BibliotecaEstilos Nueva()
        {
            var b = new BibliotecaEstilos();
            foreach (var c in CodigosFabrica) b.Estilos.Add(Fabrica(c));
            return b;
        }

        /// <summary>Completa los estilos de fábrica que falten (archivos antiguos o borrados por error).</summary>
        public void Completar()
        {
            foreach (var c in CodigosFabrica)
                if (Buscar(c) == null) Estilos.Insert(Math.Min(Estilos.Count, Array.IndexOf(CodigosFabrica, c)), Fabrica(c));
            foreach (var e in Estilos)
            {
                e.Linea = e.Linea ?? new EstiloLineaPoligonal(); e.Achurado = e.Achurado ?? new EstiloAchurado();
                e.Vertice = e.Vertice ?? new EstiloVerticeP(); e.Angulo = e.Angulo ?? new EstiloAnguloP();
                e.Tramo = e.Tramo ?? new EstiloTramoP(); e.Resumen = e.Resumen ?? new EstiloResumenP(); e.Cuadro = e.Cuadro ?? new EstiloCuadroP();
            }
            if (Buscar(Activo) == null) Activo = "A";
        }

        public string SiguienteCodigoPersonal()
        {
            int k = 1;
            while (Buscar("P" + k) != null) k++;
            return "P" + k;
        }

        /// <summary>"Guardar estilo": guarda una copia como estilo personal nuevo y lo deja activo.</summary>
        public EstiloPoligonal GuardarComo(EstiloPoligonal origen, string nombre)
        {
            var e = origen.Clonar();
            e.Codigo = SiguienteCodigoPersonal();
            e.Nombre = string.IsNullOrWhiteSpace(nombre) ? origen.Nombre + " (copia)" : nombre.Trim();
            e.DeFabrica = false;
            Estilos.Add(e);
            Activo = e.Codigo;
            return e;
        }

        public bool Renombrar(string codigo, string nombre)
        {
            var e = Buscar(codigo);
            if (e == null || string.IsNullOrWhiteSpace(nombre)) return false;
            e.Nombre = nombre.Trim();
            return true;
        }

        /// <summary>Elimina un estilo personal (los de fábrica no se eliminan: se restablecen).</summary>
        public bool Eliminar(string codigo)
        {
            var e = Buscar(codigo);
            if (e == null || e.DeFabrica) return false;
            Estilos.Remove(e);
            if (string.Equals(Activo, codigo, StringComparison.OrdinalIgnoreCase)) Activo = "A";
            return true;
        }

        /// <summary>Restablece un estilo de fábrica a sus valores originales.</summary>
        public bool Restablecer(string codigo)
        {
            int i = Estilos.FindIndex(e => string.Equals(e.Codigo, codigo, StringComparison.OrdinalIgnoreCase));
            if (i < 0 || !Estilos[i].DeFabrica) return false;
            Estilos[i] = Fabrica(Estilos[i].Codigo);
            return true;
        }

        // ------------------------------- Estilos de fábrica -------------------------------
        public static EstiloPoligonal Fabrica(string codigo)
        {
            var e = new EstiloPoligonal { Codigo = codigo.ToUpperInvariant(), DeFabrica = true };
            switch (e.Codigo)
            {
                case "B":   // Catastral SUNARP: sobrio, rumbos y coordenadas, sin achurado
                    e.Nombre = "Catastral SUNARP"; e.Descripcion = "Blanco y negro, vértices P, rumbos y coordenadas; listo para registros públicos.";
                    e.Achurado.Ver = false;
                    e.Vertice.Prefijo = "P"; e.Vertice.ColorCirculo = "7"; e.Vertice.Relleno = false; e.Vertice.Fuente = "ROMANS"; e.Vertice.VerCoordenadas = true;
                    e.Angulo.Fuente = "ROMANS"; e.Angulo.VerArco = false;
                    e.Tramo.Fuente = "ROMANS"; e.Tramo.VerRumbo = true; e.Tramo.Unidad = " m";
                    e.Resumen.Fuente = "ROMANS"; e.Resumen.Marco = true; e.Resumen.VerHectareas = false;
                    e.Cuadro.Fuente = "ROMANS"; e.Cuadro.ColorTitulo = "250"; e.Cuadro.ColorCabecera = "8";
                    break;
                case "C":   // Moderno a colores con sectores
                    e.Nombre = "Moderno a colores"; e.Descripcion = "Sectores de ángulo sombreados, colores RGB corporativos y Segoe UI.";
                    e.Linea.AplicarFormato = true; e.Linea.Color = "0,112,192"; e.Linea.Grosor = 50;
                    e.Achurado.Color = "0,112,192"; e.Achurado.Transparencia = 80;
                    e.Vertice.ColorCirculo = "255,192,0"; e.Vertice.Fuente = "Segoe UI"; e.Vertice.ColorTexto = "0,112,192";
                    e.Angulo.VerSector = true; e.Angulo.ColorSector = "255,192,0"; e.Angulo.Fuente = "Segoe UI"; e.Angulo.ColorTexto = "192,0,0"; e.Angulo.Radio = 2.5;
                    e.Tramo.Fuente = "Segoe UI"; e.Tramo.ColorTexto = "0,176,80"; e.Tramo.Prefijo = "L=";
                    e.Resumen.Fuente = "Segoe UI"; e.Resumen.Color = "0,112,192"; e.Resumen.Marco = true; e.Resumen.ColorMarco = "0,112,192";
                    e.Cuadro.Fuente = "Segoe UI"; e.Cuadro.ColorTitulo = "0,112,192"; e.Cuadro.ColorCabecera = "0,176,80";
                    break;
                case "D":   // Minimalista
                    e.Nombre = "Minimalista"; e.Descripcion = "Solo nombres y distancias, sin arcos ni achurado: planos limpios.";
                    e.Achurado.Ver = false;
                    e.Vertice.Radio = 0.2; e.Vertice.ColorCirculo = "8"; e.Vertice.Fuente = "Calibri";
                    e.Angulo.Ver = false;
                    e.Tramo.Fuente = "Calibri"; e.Tramo.Posicion = PosicionTexto.Exterior;
                    e.Resumen.VerPerimetro = false; e.Resumen.VerHectareas = false; e.Resumen.Fuente = "Calibri";
                    e.Cuadro.ColRumbo = false; e.Cuadro.ColAzimut = false; e.Cuadro.Fuente = "Calibri"; e.Cuadro.ColorTitulo = "250"; e.Cuadro.ColorCabecera = "8";
                    break;
                case "E":   // Ingeniería vial
                    e.Nombre = "Ingeniería vial"; e.Descripcion = "ISOCP, azimuts y rumbos, achurado ANSI31 y vértices E1, E2…";
                    e.Achurado.Patron = "ANSI31"; e.Achurado.Escala = 2; e.Achurado.Color = "8"; e.Achurado.Transparencia = 0;
                    e.Vertice.Prefijo = "E"; e.Vertice.Fuente = "ISOCP"; e.Vertice.ColorCirculo = "3";
                    e.Angulo.Fuente = "ISOCP"; e.Angulo.ColorArco = "3"; e.Angulo.DecimalesSeg = 1;
                    e.Tramo.Fuente = "ISOCP"; e.Tramo.VerAzimut = true; e.Tramo.Decimales = 3;
                    e.Resumen.Fuente = "ISOCP";
                    e.Cuadro.Fuente = "ISOCP"; e.Cuadro.ColorTitulo = "3"; e.Cuadro.ColorCabecera = "3";
                    break;
                case "F":   // Presentación ejecutiva
                    e.Nombre = "Presentación ejecutiva"; e.Descripcion = "Textos grandes, resumen con marco, sectores suaves y colores de presentación.";
                    e.Linea.AplicarFormato = true; e.Linea.Color = "172"; e.Linea.Grosor = 70;
                    e.Achurado.Color = "140"; e.Achurado.Transparencia = 75;
                    e.Vertice.Radio = 0.45; e.Vertice.ColorCirculo = "172"; e.Vertice.Altura = 1.4; e.Vertice.Fuente = "Tahoma";
                    e.Angulo.VerSector = true; e.Angulo.ColorSector = "150"; e.Angulo.VerArco = false; e.Angulo.Altura = 0.8; e.Angulo.Fuente = "Tahoma";
                    e.Tramo.Altura = 0.8; e.Tramo.Fuente = "Tahoma"; e.Tramo.Unidad = " m";
                    e.Resumen.Altura = 1.8; e.Resumen.Marco = true; e.Resumen.Fuente = "Tahoma"; e.Resumen.ColorMarco = "172";
                    e.Cuadro.Fuente = "Tahoma"; e.Cuadro.ColorTitulo = "172"; e.Cuadro.ColorCabecera = "140";
                    break;
                default:    // A: clásico BIM_ROMS (igual que TOPOPOLIG original)
                    e.Codigo = "A"; e.Nombre = "Clásico BIM_ROMS"; e.Descripcion = "Círculos rojos rellenos, Arial Black, cotas G-M-S y achurado naranja (TOPOPOLIG original).";
                    break;
            }
            return e;
        }

        // ------------------------------- Persistencia XML -------------------------------
        public static string AXml<T>(T obj)
        {
            var xs = new XmlSerializer(typeof(T));
            using (var sw = new StringWriterUtf8()) { xs.Serialize(sw, obj); return sw.ToString(); }
        }

        public static T DesdeXml<T>(string xml)
        {
            var xs = new XmlSerializer(typeof(T));
            using (var sr = new StringReader(xml)) return (T)xs.Deserialize(sr);
        }

        public void Guardar(string archivo)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(archivo)));
            File.WriteAllText(archivo, AXml(this), Encoding.UTF8);
        }

        /// <summary>Lee la biblioteca; si no existe o está dañada devuelve una nueva con los 6 estilos de fábrica.</summary>
        public static BibliotecaEstilos Cargar(string archivo)
        {
            try
            {
                if (File.Exists(archivo))
                {
                    var b = DesdeXml<BibliotecaEstilos>(File.ReadAllText(archivo, Encoding.UTF8));
                    b.Completar();
                    return b;
                }
            }
            catch { /* archivo dañado: se usa la biblioteca de fábrica */ }
            return Nueva();
        }

        /// <summary>Exporta un estilo a un archivo .xml independiente (para compartirlo con otro equipo).</summary>
        public static void ExportarEstilo(EstiloPoligonal e, string archivo) => File.WriteAllText(archivo, AXml(e), Encoding.UTF8);

        /// <summary>Importa un estilo como personal nuevo (con código P# propio).</summary>
        public EstiloPoligonal ImportarEstilo(string archivo)
        {
            var e = DesdeXml<EstiloPoligonal>(File.ReadAllText(archivo, Encoding.UTF8));
            return GuardarComo(e, e.Nombre);
        }

        private sealed class StringWriterUtf8 : StringWriter
        {
            public StringWriterUtf8() : base(CultureInfo.InvariantCulture) { }
            public override Encoding Encoding => Encoding.UTF8;
        }
    }
}

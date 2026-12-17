// =====================================================================================
//  Opciones de BIM_ROMS Topografía (se guardan en %APPDATA%\BIM_ROMS\topografia.xml).
//  Las usan los comandos (TOPOPOLIG, POLIG, ...) y la ventana BIM_ROMS Topografía,
//  que las muestra agrupadas por módulo ([Grupo]) y categoría en una grilla de propiedades.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Xml.Serialization;
using VialPeru.Plugin.Core;

namespace VialPeru.Plugin.Topo
{
    /// <summary>Módulo de la ventana donde se edita la opción (1 poligonales, 2 cartografía, 3 GNSS, 4 estilos).</summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
    public sealed class GrupoAttribute : Attribute
    {
        public int Numero { get; }
        public GrupoAttribute(int numero) { Numero = numero; }
        public override bool Equals(object obj) => obj is GrupoAttribute g && g.Numero == Numero;
        public override int GetHashCode() => Numero;
        public override object TypeId => this;   // permite varios [Grupo] en una propiedad
    }

    /// <summary>Lista desplegable de valores sugeridos en la grilla de propiedades.</summary>
    public abstract class ListaConverter : StringConverter
    {
        protected abstract string[] Valores { get; }
        protected virtual bool Exclusiva => true;
        public override bool GetStandardValuesSupported(ITypeDescriptorContext c) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext c) => Exclusiva;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext c) => new StandardValuesCollection(Valores);
    }
    public sealed class HojasConverter : ListaConverter { protected override string[] Valores => modCartografia.Formatos; }
    public sealed class PuntosConverter : ListaConverter { protected override string[] Valores => modGnss.FormatosPuntos; }
    public sealed class ExportarConverter : ListaConverter { protected override string[] Valores => modGnss.FormatosExportar; }
    public sealed class PatronesConverter : ListaConverter
    {
        protected override string[] Valores => new[] { "SOLID", "ANSI31", "ANSI37", "AR-SAND", "AR-CONC", "GRASS", "DOTS", "NET", "CROSS", "EARTH" };
        protected override bool Exclusiva => false;
    }

    public sealed class CapaColor
    {
        public string Capa { get; set; }
        public short Color { get; set; }
    }

    public sealed class ConfigTopo
    {
        private const string cV = "1. Vértices", cC = "2. Cotas y ángulos", cA = "3. Achurado y resumen", cT = "4. Cuadros y Excel",
                             cU = "5. Sistema UTM", cR = "6. Replanteo y Bowditch", cG = "7. Grilla, norte y escala", cM = "8. Membrete y layout",
                             cP = "9. Puntos GNSS y archivos";

        // ----------------------------- Vértices ------------------------------
        [Grupo(1), Grupo(4), Category(cV), DisplayName("Radio del círculo"), Description("Radio del círculo de cada vértice (unidades del dibujo). Recomendado 0.30 o más.")]
        public double RadioVertice { get; set; } = 0.30;
        [Browsable(false), Grupo(1), Grupo(4), Category(cV), DisplayName("Dibujar círculo"), Description("Dibuja un círculo en cada vértice.")]
        public bool CirculoVertice { get; set; } = true;
        [Browsable(false), Grupo(1), Grupo(4), Category(cV), DisplayName("Achurar círculo"), Description("Rellena el círculo del vértice con el color elegido.")]
        public bool AchurarCirculo { get; set; } = true;
        [Grupo(1), Grupo(4), Category(cV), DisplayName("Color del círculo (ACI)"), Description("Color AutoCAD del círculo y su achurado: 1 rojo, 2 amarillo, 3 verde, 4 cian, 5 azul, 6 magenta, 7 blanco, 30 naranja.")]
        public short ColorCirculo { get; set; } = 1;
        [Browsable(false), Grupo(1), Grupo(4), Category(cV), DisplayName("Rotular vértices"), Description("Escribe el nombre de cada vértice en Arial Black, por fuera del polígono.")]
        public bool EtiquetaVertice { get; set; } = true;
        [Grupo(1), Category(cV), DisplayName("Prefijo"), Description("Prefijo del nombre del vértice (V → V1, V2...; P → P1...).")]
        public string PrefijoVertice { get; set; } = "V";
        [Grupo(1), Category(cV), DisplayName("Número inicial")]
        public int NumeroInicial { get; set; } = 1;
        [Grupo(1), Grupo(4), Category(cV), DisplayName("Altura de texto de vértices")]
        public double AlturaTexto { get; set; } = 1.0;

        // -------------------------- Cotas y ángulos --------------------------
        [Grupo(1), Grupo(4), Category(cC), DisplayName("Altura de cotas"), Description("Altura del texto de distancias y ángulos.")]
        public double AlturaCota { get; set; } = 0.6;
        [Browsable(false), Grupo(1), Category(cC), DisplayName("Acotar distancias"), Description("Cota alineada de AutoCAD en cada tramo, solo con el texto, por dentro del polígono.")]
        public bool AcotarDistancias { get; set; } = true;
        [Grupo(1), Category(cC), DisplayName("Decimales de distancia")]
        public int DecimalesDistancia { get; set; } = 2;
        [Browsable(false), Grupo(1), Category(cC), DisplayName("Acotar ángulos"), Description("Cota angular de AutoCAD (arco y flechas) dentro del polígono, en grados-minutos-segundos.")]
        public bool AcotarAngulos { get; set; } = true;
        [Browsable(false), Grupo(1), Category(cC), DisplayName("Radio del arco del ángulo")]
        public double RadioArcoAngulo { get; set; } = 3.0;
        [Grupo(1), Category(cC), DisplayName("Decimales de segundos")]
        public int DecimalesSegundos { get; set; } = 0;
        [Grupo(1), Category(cC), DisplayName("Letra del Oeste en rumbos"), Description("W u O (N 45°30'15\" W).")]
        public string LetraOeste { get; set; } = "W";
        [Grupo(1), Category(cC), DisplayName("Recorrido horario"), Description("Ordena los vértices en sentido horario (falso = antihorario). Se mantiene el primer vértice.")]
        public bool SentidoHorario { get; set; } = true;

        // ------------------------ Achurado y resumen -------------------------
        [Browsable(false), Grupo(1), Grupo(4), Category(cA), DisplayName("Achurar polígono"), Description("Achurado dentro de cada poligonal cerrada (suite TOPOPOLIG).")]
        public bool AchurarPoligono { get; set; } = true;
        [Browsable(false), Grupo(1), Grupo(4), Category(cA), DisplayName("Patrón"), TypeConverter(typeof(PatronesConverter))]
        public string PatronAchurado { get; set; } = "SOLID";
        [Browsable(false), Grupo(1), Grupo(4), Category(cA), DisplayName("Escala del patrón")]
        public double EscalaPatron { get; set; } = 1.0;
        [Browsable(false), Grupo(1), Grupo(4), Category(cA), DisplayName("Color del achurado (ACI)")]
        public short ColorAchurado { get; set; } = 30;
        [Browsable(false), Grupo(1), Grupo(4), Category(cA), DisplayName("Transparencia %")]
        public int TransparenciaAchurado { get; set; } = 70;
        [Browsable(false), Grupo(1), Category(cA), DisplayName("Resumen en el centro"), Description("Área (m²), hectáreas y perímetro en el centro de cada poligonal.")]
        public bool ResumenArea { get; set; } = true;
        [Browsable(false), Grupo(1), Grupo(4), Category(cA), DisplayName("Altura del resumen")]
        public double AlturaResumen { get; set; } = 1.2;
        [Grupo(1), Category(cA), DisplayName("Decimales de área")]
        public int DecimalesArea { get; set; } = 2;
        [Grupo(1), Category(cA), DisplayName("Nombre de las poligonales"), Description("Se numeran: POLÍGONO 1, POLÍGONO 2...")]
        public string NombrePoligono { get; set; } = "POLÍGONO";
        [Grupo(1), Category(cA), DisplayName("Reemplazar anotaciones anteriores"), Description("Al volver a ejecutar, borra las cotas, textos y achurados creados antes para la misma polilínea.")]
        public bool ReemplazarAnteriores { get; set; } = true;
        [Browsable(false), Grupo(1), Category(cA), DisplayName("Mover polilínea a su capa"), Description("Pasa la polilínea a la capa BR-TOPO-POLIGONAL.")]
        public bool MoverPolilineaACapa { get; set; } = true;

        // ------------------------------- Cuadros -----------------------------
        [Grupo(1), Category(cT), DisplayName("Dibujar cuadros"), Description("Cuadro de datos técnicos por poligonal: vértice, tramo, distancia, rumbo, azimut, ángulo, UTM.")]
        public bool CrearCuadros { get; set; } = true;
        [Grupo(1), Category(cT), DisplayName("Lista horizontal"), Description("Verdadero: cuadros uno al lado del otro. Falso: uno debajo del otro.")]
        public bool CuadrosHorizontal { get; set; } = true;
        [Grupo(1), Category(cT), DisplayName("Cuadro resumen"), Description("Cuadro resumen cuando se eligen varias poligonales.")]
        public bool CuadroResumen { get; set; } = true;
        [Browsable(false), Grupo(1), Category(cT), DisplayName("Columna de ángulo")]
        public bool ColumnaAngulo { get; set; } = true;
        [Grupo(1), Grupo(4), Category(cT), DisplayName("Altura de texto de cuadros")]
        public double AlturaTextoTabla { get; set; } = 1.0;
        [Grupo(1), Category(cT), DisplayName("Exportar a Excel")]
        public bool ExportarExcel { get; set; } = true;
        [Grupo(1), Category(cT), DisplayName("Abrir Excel al terminar")]
        public bool AbrirExcel { get; set; } = true;
        [Grupo(1), Grupo(3), Category(cT), DisplayName("Carpeta de salida"), Description("Vacío: carpeta del dibujo (o Documentos\\BIM_ROMS si no está guardado).")]
        public string CarpetaSalida { get; set; } = "";

        // -------------------------- Sistema de coordenadas -------------------
        [Grupo(1), Grupo(2), Grupo(3), Category(cU), DisplayName("Zona UTM"), Description("Perú: 17, 18 o 19.")]
        public int ZonaUTM { get; set; } = 18;
        [Grupo(1), Grupo(2), Grupo(3), Category(cU), DisplayName("Hemisferio Sur")]
        public bool HemisferioSur { get; set; } = true;

        // ---------------------------- Replanteo ------------------------------
        [Grupo(1), Category(cR), DisplayName("Dibujar radiales"), Description("Líneas de la estación a cada punto replanteado.")]
        public bool RadialesReplanteo { get; set; } = true;
        [Grupo(1), Category(cR), DisplayName("Precisión mínima 1/N"), Description("Tolerancia de cierre de la poligonal para Bowditch (ej. 5000 → 1/5000).")]
        public double ToleranciaCierre { get; set; } = 5000;

        // ---------------------------- Cartografía ----------------------------
        [Grupo(2), Category(cG), DisplayName("Intervalo de grilla (m)")]
        public double IntervaloGrilla { get; set; } = 100;
        [Grupo(2), Category(cG), DisplayName("Grilla con cruces"), Description("Verdadero: cruces en las intersecciones. Falso: líneas completas.")]
        public bool GrillaCruces { get; set; }
        [Grupo(2), Grupo(4), Category(cG), DisplayName("Altura de texto de la grilla")]
        public double AlturaTextoGrilla { get; set; } = 2.0;
        [Grupo(2), Category(cG), DisplayName("Escala 1:"), Description("Escala del plano (dibujo en metros): marco, escala gráfica y ventana del layout.")]
        public int Escala { get; set; } = 1000;
        [Grupo(2), Category(cG), DisplayName("Tamaño del norte")]
        public double TamanoNorte { get; set; } = 15;
        [Grupo(2), Category(cG), DisplayName("Declinación magnética (°)"), Description("Grados decimales; Oeste negativa (ej. Lima ≈ -4).")]
        public double Declinacion { get; set; } = -4.0;

        [Grupo(2), Category(cM), DisplayName("Formato de hoja"), TypeConverter(typeof(HojasConverter))]
        public string FormatoHoja { get; set; } = "ISO A1";
        [Grupo(2), Grupo(3), Category(cM), DisplayName("Proyecto")]
        public string Proyecto { get; set; } = "LEVANTAMIENTO TOPOGRÁFICO";
        [Grupo(2), Grupo(3), Category(cM), DisplayName("Propietario / solicitante")]
        public string Propietario { get; set; } = "";
        [Grupo(2), Grupo(3), Category(cM), DisplayName("Distrito")]
        public string Distrito { get; set; } = "";
        [Grupo(2), Grupo(3), Category(cM), DisplayName("Provincia")]
        public string Provincia { get; set; } = "";
        [Grupo(2), Grupo(3), Category(cM), DisplayName("Departamento")]
        public string Departamento { get; set; } = "";
        [Grupo(2), Grupo(3), Category(cM), DisplayName("Profesional responsable")]
        public string Profesional { get; set; } = "Ing. Ronald Muro Sandoval";
        [Grupo(2), Grupo(3), Category(cM), DisplayName("Registro CIP")]
        public string RegistroCIP { get; set; } = "";
        [Grupo(2), Category(cM), DisplayName("Lámina"), Description("Código de la lámina (PT-01). AUTOLAYOUT numera los layouts con su prefijo.")]
        public string Lamina { get; set; } = "PT-01";
        [Grupo(3), Category(cM), DisplayName("Colindante por defecto"), Description("Texto de colindancia en la memoria descriptiva.")]
        public string Colindante { get; set; } = "propiedad de terceros";

        // ------------------------------- GNSS -------------------------------
        [Grupo(3), Category(cP), DisplayName("Formato de importación"), TypeConverter(typeof(PuntosConverter)), Description("P número, N norte, E este, Z cota, D descripción.")]
        public string FormatoPuntos { get; set; } = "PNEZD";
        [Grupo(3), Category(cP), DisplayName("Crear puntos COGO (Civil 3D)"), Description("En AutoCAD se crean puntos con textos en capas BR-PTO.")]
        public bool PuntosCogo { get; set; } = true;
        [Grupo(3), Grupo(4), Category(cP), DisplayName("Altura de texto de puntos")]
        public double AlturaTextoPuntos { get; set; } = 0.5;
        [Grupo(3), Category(cP), DisplayName("Formato de exportación"), TypeConverter(typeof(ExportarConverter)), Description("PENZD, PNEZD o GEO (latitud, longitud WGS84).")]
        public string FormatoExportar { get; set; } = "PENZD";
        [Grupo(3), Grupo(4), Category(cP), DisplayName("Color KML (ACI)")]
        public short ColorKml { get; set; } = 1;
        [Grupo(3), Category(cP), DisplayName("Opacidad del relleno KML %")]
        public int OpacidadKml { get; set; } = 40;
        [Grupo(3), Category(cP), DisplayName("Vértices en KML")]
        public bool KmlVertices { get; set; } = true;
        [Grupo(3), Category(cP), DisplayName("Abrir archivo al terminar")]
        public bool AbrirArchivo { get; set; } = true;

        // ------------------------------- Capas -------------------------------
        /// <summary>Colores de capa personalizados (si una capa no figura se usa el color por defecto).</summary>
        [Browsable(false)]
        public List<CapaColor> ColoresCapas { get; set; } = new List<CapaColor>();

        public short ColorCapa(string capa, short defecto)
        {
            foreach (var c in ColoresCapas) if (string.Equals(c.Capa, capa, StringComparison.OrdinalIgnoreCase)) return c.Color;
            return defecto;
        }

        // =====================================================================
        private static ConfigTopo _actual;
        public static string Archivo => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BIM_ROMS", "topografia.xml");

        public static ConfigTopo Actual
        {
            get
            {
                if (_actual != null) return _actual;
                try
                {
                    if (File.Exists(Archivo))
                        using (var f = File.OpenRead(Archivo)) _actual = (ConfigTopo)new XmlSerializer(typeof(ConfigTopo)).Deserialize(f);
                }
                catch (Exception ex) { Log.Info("No se pudo leer la configuración de topografía (se usan valores por defecto): " + ex.Message); }
                return _actual ??= new ConfigTopo();
            }
        }

        public static void Guardar()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Archivo));
                using var f = File.Create(Archivo);
                new XmlSerializer(typeof(ConfigTopo)).Serialize(f, Actual);
            }
            catch (Exception ex) { Log.Info("No se pudo guardar la configuración de topografía: " + ex.Message); }
        }

        public static void Restablecer() { _actual = new ConfigTopo(); Guardar(); }
    }
}

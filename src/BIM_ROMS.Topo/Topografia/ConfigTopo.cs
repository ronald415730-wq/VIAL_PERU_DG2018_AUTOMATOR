// =====================================================================================
//  Opciones de BIM_ROMS_UTILIDADES (se guardan en %APPDATA%\BIM_ROMS\topografia.xml).
//  Las usan los comandos (TOPOPOLIG, POLIG, ...) y la ventana BIM_ROMS_UTILIDADES,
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

    /// <summary>Equipo de precisión con su certificado de calibración (para la memoria descriptiva).</summary>
    public sealed class EquipoTopo
    {
        [DisplayName("1. Equipo")] public string Equipo { get; set; } = "";
        [DisplayName("2. Marca")] public string Marca { get; set; } = "";
        [DisplayName("3. Modelo")] public string Modelo { get; set; } = "";
        [DisplayName("4. N° de serie")] public string Serie { get; set; } = "";
        [DisplayName("5. Precisión")] public string Precision { get; set; } = "";
        [DisplayName("6. Certificado N°")] public string Certificado { get; set; } = "";
        [DisplayName("7. Laboratorio")] public string Laboratorio { get; set; } = "";
        [DisplayName("8. Fecha de calibración")] public string FechaCalibracion { get; set; } = "";
        [DisplayName("9. Vigente hasta")] public string Vencimiento { get; set; } = "";
        [DisplayName("Cantidad")] public int Cantidad { get; set; } = 1;
        public override string ToString() => string.IsNullOrWhiteSpace(Equipo) ? "(equipo)" : $"{Equipo} {Marca} {Modelo}".Trim();
    }

    public sealed class ConfigTopo
    {
        private const string cV = "1. Vértices", cC = "2. Cotas y ángulos", cA = "3. Achurado y resumen", cT = "4. Cuadros y Excel",
                             cU = "5. Sistema UTM", cR = "6. Replanteo y Bowditch", cG = "7. Grilla, norte y escala", cM = "8. Membrete y layout",
                             cP = "9. Puntos GNSS y archivos", cD = "10. Memoria descriptiva";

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

        // ------------------------- Memoria descriptiva -------------------------
        // En los textos, {PROYECTO} {PROPIETARIO} {UBICACION} {TIPO} {FINALIDAD} {AREA} {PERIMETRO} {FECHA} {PROFESIONAL} se reemplazan al generar.
        [Grupo(3), Category(cD), DisplayName("01 Tipo de trabajo"), Description("Aparece en la portada y en la definición.")]
        public string TipoTrabajo { get; set; } = "LEVANTAMIENTO TOPOGRÁFICO Y PERIMÉTRICO";
        [Grupo(3), Category(cD), DisplayName("02 Finalidad"), Description("Para qué se elabora (saneamiento físico legal, independización, expediente técnico…).")]
        public string Finalidad { get; set; } = "el saneamiento físico legal y la inscripción registral del predio";
        [Grupo(3), Category(cD), DisplayName("03 Antecedentes"), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Antecedentes registrales, documentos y solicitudes previas. Un párrafo por línea.")]
        public string Antecedentes { get; set; } =
            "El predio materia del presente trabajo es de propiedad de {PROPIETARIO}, según consta en los documentos de propiedad presentados por el solicitante (partida electrónica / título de propiedad N° ________ del Registro de Predios de la SUNARP).\r\n" +
            "El solicitante requirió la ejecución del {TIPO} con la finalidad de {FINALIDAD}, contándose para ello con la documentación técnica y legal proporcionada.\r\n" +
            "No se cuenta con levantamientos topográficos anteriores georreferenciados al sistema oficial; por ello se efectuó el presente trabajo con equipos de precisión debidamente calibrados.";
        [Grupo(3), Category(cD), DisplayName("04 Accesos"), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Vías y tiempos de acceso al predio.")]
        public string Accesos { get; set; } = "Desde la capital del distrito se accede al predio por vía asfaltada/afirmada en un tiempo aproximado de ___ minutos en vehículo.";
        [Grupo(3), Category(cD), DisplayName("05 Descripción del terreno"), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Topografía, uso actual, edificaciones, cercos, clima.")]
        public string DescripcionTerreno { get; set; } = "El terreno presenta una topografía de pendiente suave a moderada. Actualmente se encuentra ________ (uso actual), con cerco perimétrico de ________. El clima de la zona es ________.";
        [Grupo(3), Category(cD), DisplayName("06 Altitud promedio (m s.n.m.)"), Description("Para el factor de elevación y las distancias topográficas.")]
        public double Altitud { get; set; } = 150;
        [Grupo(3), Category(cD), DisplayName("07 Puntos de control geodésico"), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Punto(s) geodésicos de partida, orden y coordenadas.")]
        public string PuntosControl { get; set; } = "Se enlazó el levantamiento a la Red Geodésica Geocéntrica Nacional (REGGEN) del IGN mediante posicionamiento GNSS estático diferencial, a partir de la estación de rastreo permanente / punto geodésico de orden ___ código ______.";
        [Grupo(3), Category(cD), DisplayName("08 Fecha del trabajo de campo")]
        public string FechaCampo { get; set; } = "";
        [Grupo(3), Category(cD), DisplayName("09 Equipos de precisión"), Description("Lista editable de equipos con su certificado de calibración (pulse … para agregar o quitar).")]
        public List<EquipoTopo> Equipos { get; set; } = new List<EquipoTopo>();
        [Grupo(3), Category(cD), DisplayName("10 Software"), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a")]
        public string Software { get; set; } = "Autodesk Civil 3D (procesamiento, superficies y planos)\r\nBIM_ROMS_UTILIDADES (poligonales, cuadros técnicos, memorias y láminas)\r\nSoftware de post-proceso GNSS del fabricante\r\nMicrosoft Office (informes y hojas de cálculo)";
        [Grupo(3), Category(cD), DisplayName("11 Materiales"), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Un material por línea.")]
        public string Materiales { get; set; } = "Hitos de concreto f'c = 140 kg/cm² de 0.15 × 0.15 × 0.40 m con placa de bronce\r\nPintura esmalte (rojo y blanco) para marcar vértices\r\nClavos de acero de 3\" y estacas de madera\r\nWincha metálica de 50 m y flexómetros\r\nJalones, porta prismas y trípodes\r\nRadios de comunicación\r\nLibreta de campo, croquis y formatos de registro\r\nCámara fotográfica y GPS navegador\r\nEquipos de protección personal (casco, chaleco, botas)";
        [Grupo(3), Category(cD), DisplayName("12 Personal"), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Un cargo por línea.")]
        public string Personal { get; set; } = "01 Ingeniero responsable (CIP)\r\n01 Topógrafo operador de estación total / GNSS\r\n02 Ayudantes de topografía (prismeros)\r\n01 Dibujante CAD";
        [Grupo(3), Category(cD), DisplayName("13 Base legal y normativa"), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Una norma por línea. Verifique la vigencia antes de presentar.")]
        public string BaseLegal { get; set; } = "Ley N° 28294, Ley que crea el Sistema Nacional Integrado de Catastro y su vinculación con el Registro de Predios, y su reglamento\r\nDirectivas técnicas de la SUNARP sobre planos y memorias descriptivas para inscripción\r\nNormas técnicas del Instituto Geográfico Nacional (IGN) para levantamientos geodésicos con GNSS\r\nReglamento de Inscripciones del Registro de Predios de la SUNARP\r\nReglamento Nacional de Edificaciones (RNE)";
        [Grupo(3), Category(cD), DisplayName("14 Conclusiones"), Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Un párrafo por línea. Admite {AREA} y {PERIMETRO}.")]
        public string Conclusiones { get; set; } = "El predio tiene un área de {AREA} y un perímetro de {PERIMETRO}, referidos al sistema UTM WGS84.\r\nLos linderos y medidas perimétricas descritos corresponden a lo verificado en campo con equipos de precisión calibrados.\r\nSe recomienda conservar los hitos colocados en los vértices y utilizar las coordenadas del cuadro técnico para cualquier replanteo.";
        [Grupo(3), Category(cD), DisplayName("15 Carpeta del panel fotográfico"), Editor("System.Windows.Forms.Design.FolderNameEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Fotos JPG/PNG. El nombre del archivo es la leyenda (o un leyendas.txt con 'archivo|leyenda').")]
        public string CarpetaFotos { get; set; } = "";
        [Grupo(3), Category(cD), DisplayName("16 Carpeta de certificados de calibración"), Editor("System.Windows.Forms.Design.FolderNameEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"), Description("Escaneos JPG/PNG se insertan en el anexo; los PDF se listan para adjuntarlos.")]
        public string CarpetaCertificados { get; set; } = "";
        [Grupo(3), Category(cD), DisplayName("17 Fotos por página")]
        public int FotosPorPagina { get; set; } = 2;
        [Grupo(3), Category(cD), DisplayName("18 Incluir memoria de cálculo"), Description("Anexo con coordenadas, ángulos, Gauss, factores de escala y distancias topográficas.")]
        public bool IncluirMemoriaCalculo { get; set; } = true;

        public static List<EquipoTopo> EquiposPorDefecto() => new List<EquipoTopo>
        {
            new EquipoTopo { Equipo = "Estación total", Marca = "(marca)", Modelo = "(modelo)", Precision = "Angular 1\" · distancia 1.5 mm + 2 ppm" },
            new EquipoTopo { Equipo = "Receptor GNSS base", Marca = "(marca)", Modelo = "(modelo)", Precision = "Estático H 2.5 mm + 0.5 ppm · V 5 mm + 0.5 ppm" },
            new EquipoTopo { Equipo = "Receptor GNSS rover (RTK)", Marca = "(marca)", Modelo = "(modelo)", Precision = "RTK H 8 mm + 1 ppm · V 15 mm + 1 ppm" },
            new EquipoTopo { Equipo = "Nivel automático", Marca = "(marca)", Modelo = "(modelo)", Precision = "±1.5 mm/km doble nivelada" },
            new EquipoTopo { Equipo = "Prismas con bastón", Marca = "(marca)", Modelo = "(modelo)", Cantidad = 2, Precision = "Constante 0 mm" },
        };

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
                _actual ??= new ConfigTopo();
                if (_actual.Equipos == null || _actual.Equipos.Count == 0) _actual.Equipos = EquiposPorDefecto();
                return _actual;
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

// =====================================================================================
//  Opciones del Plano Perimétrico A3-A2-A1 (comando PLANOPERIMETRICO).
//  Se guardan en %APPDATA%\BIM_ROMS\plano_perimetrico.xml.
//  Los tamaños están en mm de papel para A3; en A2 y A1 se amplían en proporción a la hoja.
// =====================================================================================
using System;
using System.IO;
using System.Xml.Serialization;

namespace VialPeru.Plugin.Topo
{
    /// <summary>Grilla de coordenadas de un viewport (perimétrico o ubicación).</summary>
    public sealed class GrillaPlano
    {
        public bool Activa { get; set; } = true;
        /// <summary>0 = automático según la escala, 1 = un solo intervalo, 2 = intervalo por eje.</summary>
        public int ModoIntervalo { get; set; }
        public double Paso { get; set; } = 10;
        public double PasoE { get; set; } = 10;
        public double PasoN { get; set; } = 10;
        public bool Discontinua { get; set; }
        /// <summary>false = números sobre la línea (dentro), true = fuera del viewport.</summary>
        public bool NumerosFuera { get; set; }
        public bool Arriba { get; set; } = true;
        public bool Abajo { get; set; } = true;
        public bool Izquierda { get; set; } = true;
        public bool Derecha { get; set; } = true;
        public double Tamano { get; set; } = 2.0;
        public int Formato { get; set; } = 1;
        public bool Negrita { get; set; } = true;
        public bool Marcas { get; set; } = true;
        public short ColorLineas { get; set; } = 8;
        public short ColorNumeros { get; set; } = 7;
        public string Capa { get; set; } = "BR-PLANO-GRILLA";
    }

    public sealed class ConfigPlano
    {
        // ------------------------------ Plano ------------------------------
        public string Formato { get; set; } = "A3";
        public int EscalaPerimetrico { get; set; } = 200;
        public int EscalaUbicacion { get; set; } = 1500;
        public bool AjustarAlPoligono { get; set; } = true;
        public bool TextosSegunEscala { get; set; } = true;
        public short ColorPrincipal { get; set; } = 5;     // azul del membrete y cuadros
        public short ColorAcento { get; set; } = 1;        // rojo de títulos y lámina
        public bool Ubicacion { get; set; } = true;

        // ------------------------------ Polígono ------------------------------
        public bool Vertices { get; set; } = true;
        public double TamVertice { get; set; } = 3.0;
        public bool VerticesLetras { get; set; } = true;
        public string PrefijoVertice { get; set; } = "";
        public short ColorVertice { get; set; } = 7;

        public bool Marcadores { get; set; } = true;
        public double RadioMarcador { get; set; } = 1.0;
        public bool MarcadorConHatch { get; set; }
        public short ColorMarcadorHatch { get; set; } = 14;
        public short ColorMarcador { get; set; } = 1;

        public bool Cotas { get; set; } = true;
        public double TamCota { get; set; } = 2.5;
        public bool SufijoM { get; set; }
        public bool CotasInterior { get; set; } = true;
        public short ColorCota { get; set; } = 7;

        public bool Angulos { get; set; } = true;
        public double TamAngulo { get; set; } = 2.0;
        /// <summary>0 = solo texto, 1 = arco, 2 = arco doble, 3 = arco con relleno.</summary>
        public int EstiloArco { get; set; } = 1;
        public short ColorAngulo { get; set; } = 7;
        public short ColorRellenoAngulo { get; set; } = 4;

        public bool LineaPoligono { get; set; } = true;
        public short ColorPoligono { get; set; } = 5;
        public double GrosorPoligono { get; set; } = 0.50;
        public string TextoPredio { get; set; } = "";
        public double TamTextoPredio { get; set; } = 6;

        public bool Hatch { get; set; } = true;
        public bool HatchRayado { get; set; }
        public short ColorRelleno { get; set; } = 51;
        public short ColorRayado { get; set; } = 5;

        // ------------------------------ Tabla ------------------------------
        public bool Tabla { get; set; } = true;
        public double TamTabla { get; set; } = 2.0;
        public string TituloTabla { get; set; } = "CUADRO DE DATOS TÉCNICOS WGS-84";
        /// <summary>0 = área y perímetro en el pie, 1 = con totales, 2 = simple.</summary>
        public int FormatoTabla { get; set; }

        // ------------------------------ Grilla ------------------------------
        public GrillaPlano GrillaPerimetrico { get; set; } = new GrillaPlano();
        public GrillaPlano GrillaUbicacion { get; set; } = new GrillaPlano { Tamano = 1.5, Arriba = false, Derecha = false, Marcas = false };

        // ------------------------------ Norte ------------------------------
        public bool Norte { get; set; } = true;
        public double GiroPerimetrico { get; set; }
        public double GiroUbicacion { get; set; }
        public double TamNorte { get; set; } = 12;

        // ------------------------------ Membrete ------------------------------
        public bool Membrete { get; set; } = true;
        public string Propietario { get; set; } = "";
        public string Proyecto { get; set; } = "";
        public string Plano { get; set; } = "PERIMÉTRICO - UBICACIÓN";
        public string Region { get; set; } = "";
        public string Provincia { get; set; } = "";
        public string Distrito { get; set; } = "";
        public string Direccion { get; set; } = "";
        public string Profesional { get; set; } = "";
        public string Ubigeo { get; set; } = "";
        public string Lamina { get; set; } = "PU-01";
        public string Fecha { get; set; } = "";

        // ------------------------------ Etiquetas ------------------------------
        public double TamEtiqueta { get; set; } = 2.2;

        // ------------------------------ Persistencia ------------------------------
        private static ConfigPlano _actual;
        private static string Archivo => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BIM_ROMS", "plano_perimetrico.xml");

        public static ConfigPlano Actual
        {
            get
            {
                if (_actual != null) return _actual;
                try
                {
                    if (File.Exists(Archivo))
                        using (var f = File.OpenRead(Archivo)) _actual = (ConfigPlano)new XmlSerializer(typeof(ConfigPlano)).Deserialize(f);
                }
                catch { _actual = null; }
                if (_actual == null)
                {
                    _actual = new ConfigPlano();
                    // Primera vez: toma los datos del proyecto de BIM_ROMS_UTILIDADES
                    var t = ConfigTopo.Actual;
                    _actual.Propietario = t.Propietario; _actual.Proyecto = t.Proyecto; _actual.Distrito = t.Distrito;
                    _actual.Provincia = t.Provincia; _actual.Region = t.Departamento; _actual.Profesional = t.Profesional;
                }
                _actual.GrillaPerimetrico ??= new GrillaPlano();
                _actual.GrillaUbicacion ??= new GrillaPlano { Tamano = 1.5 };
                return _actual;
            }
        }

        public static void Guardar()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Archivo));
                using (var f = File.Create(Archivo)) new XmlSerializer(typeof(ConfigPlano)).Serialize(f, Actual);
            }
            catch { /* sin permisos de escritura: se usa en memoria */ }
        }

        public static void Restablecer() { _actual = new ConfigPlano(); Guardar(); }
    }
}

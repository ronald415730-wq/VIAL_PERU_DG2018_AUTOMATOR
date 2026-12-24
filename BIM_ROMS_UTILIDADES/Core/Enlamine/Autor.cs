// =====================================================================================
//  BIM_ROMS_UTILIDADES · Módulo maestro de Enlamine (láminas automáticas)
//  Datos de autoría y constantes comunes del módulo.
// =====================================================================================
using System.Globalization;

namespace BimRomsSanea.Enlamine.Core
{
    /// <summary>Datos del autor y de la marca que se escriben en membretes, tooltips y reportes.</summary>
    public static class Autor
    {
        public const string Nombre = "Ing. Ronald Octavio Muro Sandoval";
        public const string Cip = "CIP 292149";
        public const string Dni = "DNI 41573037";
        public const string Marca = "BIM_ROMS";
        public const string Empresa = "HMX Ingeniería & Capacitación";
        public const string Linea = "BIM_ROMS_TOPOGRAFIA_POLIGONA";
        public const string Telefono = "906490045";
        public const string Correo = "ronald415730@gmail.com";
        public const string Ciudad = "Chiclayo, Lambayeque, Perú";
        public const string Modulo = "BIM_ROMS_UTILIDADES · Enlamine automático";
        public const string Version = "2026.12.24";

        public static string Firma => Nombre + " — " + Cip + " | " + Dni;
        public static string Contacto => "Tel. " + Telefono + " · " + Correo + " · " + Ciudad;
    }

    /// <summary>Formato numérico del módulo: 3 decimales (0.000), punto decimal.</summary>
    public static class Fmt
    {
        public static readonly CultureInfo Ci = CultureInfo.InvariantCulture;
        public static string N3(double v) => v.ToString("0.000", Ci);
        public static string N3Miles(double v) => v.ToString("#,##0.000", Ci);
        public static string N6(double v) => v.ToString("0.000000", Ci);
        public static string N0(double v) => v.ToString("0", Ci);
    }

    /// <summary>Rutas fijas del módulo (raíz C:\BIM_ROMS_UTILIDADES).</summary>
    public static class RutasEnlamine
    {
        public const string Raiz = @"C:\BIM_ROMS_UTILIDADES";
        public static string PlanosPdf => System.IO.Path.Combine(Raiz, "Planos_PDF");
        public static string Excel => System.IO.Path.Combine(Raiz, "Excel");
        public static string Configuracion => System.IO.Path.Combine(Raiz, "Config");

        /// <summary>Crea la carpeta; si C:\ no es escribible usa Documentos\BIM_ROMS_UTILIDADES.</summary>
        public static string Asegurar(string carpeta)
        {
            try { System.IO.Directory.CreateDirectory(carpeta); return carpeta; }
            catch
            {
                string alt = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
                    "BIM_ROMS_UTILIDADES", System.IO.Path.GetFileName(carpeta));
                System.IO.Directory.CreateDirectory(alt);
                return alt;
            }
        }
    }
}

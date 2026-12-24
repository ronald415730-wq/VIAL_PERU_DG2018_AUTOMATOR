// =====================================================================================
//  BIM_ROMS - Licencia de BIM_ROMS_CARRETERAS
//  Clave: <código BIM_ROMS>_<meses>   (meses entre 1 y 120). El código no se guarda en el
//  fuente: solo su hash SHA-256, así el repositorio público no revela la clave.
//  Archivo: %APPDATA%\BIM_ROMS\licencia.dat
//  La validación de la clave vive SOLO en este archivo: ningún otro módulo conoce su formato.
//  El archivo guarda la clave, la fecha de activación, la de vencimiento y el equipo, con una
//  firma SHA-256 para detectar ediciones manuales.
// =====================================================================================
using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace VialPeru.Plugin.Core
{
    public sealed class EstadoLicencia
    {
        public bool Valida { get; init; }
        public DateTime Vencimiento { get; init; }
        public int DiasRestantes { get; init; }
        public string Mensaje { get; init; }
    }

    public static class Licencia
    {
        public const string Empresa = "BIM_ROMS";
        public const string Autor = "Ing. Ronald Muro Sandoval";
        public const string Correo = "ronald415730@gmail.com";
        public const string WhatsApp = "+51 906 490 045";

        private const string HashCodigo = "6af3af5b98af8ccc31956e4b9bf72e9a9d423dd55d5d165eae3022450b8fc72c";
        private const int MesesMaximo = 120;
        private const string Sal = "BIM_ROMS_C3D|licencia|v1";

        public static string Carpeta => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BIM_ROMS");
        public static string Archivo => Path.Combine(Carpeta, "licencia.dat");

        /// <summary>Identificador del equipo (se muestra al usuario para soporte).</summary>
        public static string Equipo => (Environment.MachineName + "-" + Environment.UserName).ToUpperInvariant();

        /// <summary>Devuelve los meses de la clave, o 0 si la clave no es válida.</summary>
        public static int MesesDeClave(string clave)
        {
            clave = (clave ?? "").Trim();
            int sep = clave.LastIndexOf('_');
            if (sep <= 0) return 0;
            string codigo = clave.Substring(0, sep);
            if (!IgualesTiempoConstante(Sha256Hex("BIM_ROMS|clave|" + codigo), HashCodigo)) return 0;
            return int.TryParse(clave.Substring(sep + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int m)
                   && m >= 1 && m <= MesesMaximo ? m : 0;
        }

        private static string Sha256Hex(string texto)
        {
            using var sha = SHA256.Create();   // compatible con .NET Framework 4.8 (Civil 3D 2024) y .NET 8/10
            var sb = new StringBuilder();
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(texto))) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        /// <summary>Comparación sin cortocircuito (no revela cuántos caracteres coinciden).</summary>
        private static bool IgualesTiempoConstante(string a, string b)
        {
            if (a.Length != b.Length) return false;
            int d = 0;
            for (int i = 0; i < a.Length; i++) d |= a[i] ^ b[i];
            return d == 0;
        }

        /// <summary>Activa la licencia: vence a los N meses de hoy. Devuelve el estado resultante.</summary>
        public static EstadoLicencia Activar(string clave)
        {
            int meses = MesesDeClave(clave);
            if (meses == 0)
                return new EstadoLicencia { Valida = false, Mensaje = "Clave no válida. Verifique la clave enviada por BIM_ROMS." };
            DateTime hoy = DateTime.Today;
            DateTime vence = hoy.AddMonths(meses);
            Directory.CreateDirectory(Carpeta);
            string datos = string.Join("|", clave.Trim(), hoy.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                                       vence.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Equipo);
            File.WriteAllText(Archivo, datos + "|" + Firma(datos), Encoding.UTF8);
            return Estado();
        }

        /// <summary>Lee y comprueba el archivo de licencia.</summary>
        public static EstadoLicencia Estado()
        {
            try
            {
                if (!File.Exists(Archivo))
                    return new EstadoLicencia { Valida = false, Mensaje = "No hay licencia activada en este equipo." };
                string[] p = File.ReadAllText(Archivo, Encoding.UTF8).Trim().Split('|');
                if (p.Length != 5) return Invalida("El archivo de licencia está dañado.");
                string datos = string.Join("|", p[0], p[1], p[2], p[3]);
                if (!string.Equals(Firma(datos), p[4], StringComparison.Ordinal)) return Invalida("El archivo de licencia fue modificado.");
                if (MesesDeClave(p[0]) == 0) return Invalida("La clave guardada no es válida.");
                if (!string.Equals(p[3], Equipo, StringComparison.Ordinal)) return Invalida("La licencia pertenece a otro equipo.");
                DateTime activ = DateTime.ParseExact(p[1], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                DateTime vence = DateTime.ParseExact(p[2], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (DateTime.Today < activ) return Invalida("La fecha del sistema es anterior a la activación.");
                int dias = (int)(vence - DateTime.Today).TotalDays;
                return dias < 0
                    ? new EstadoLicencia { Valida = false, Vencimiento = vence, Mensaje = $"La licencia venció el {vence:dd/MM/yyyy}." }
                    : new EstadoLicencia { Valida = true, Vencimiento = vence, DiasRestantes = dias, Mensaje = $"Licencia activa hasta el {vence:dd/MM/yyyy} ({dias} días)." };
            }
            catch (Exception ex) { return Invalida("No se pudo leer la licencia: " + ex.Message); }
        }

        private static EstadoLicencia Invalida(string m) => new EstadoLicencia { Valida = false, Mensaje = m };

        private static string Firma(string datos)
        {
            // Hexadecimal en MAYÚSCULAS (igual que Convert.ToHexString) para que las licencias ya activadas sigan valiendo
            return Sha256Hex(Sal + "|" + datos + "|" + Sal).ToUpperInvariant();
        }
    }
}

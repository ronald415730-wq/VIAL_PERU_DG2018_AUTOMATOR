// =====================================================================================
//  LICENCIA SEGURA v2 · BIM_ROMS_SANEA
//  Ing. Ronald Octavio Muro Sandoval · CIP 292149 · BIM_ROMS | HMX Ingeniería & Capacitación
//
//  Diseño:
//   · El PLUGIN solo VERIFICA: contiene la clave PÚBLICA (no es secreta). No puede crear licencias.
//   · Solo el GENERADOR interno FIRMA, con la clave PRIVADA guardada cifrada en el PC del autor.
//   · Código:  ROMS2-<datos base64url>.<firma RSA-3072 SHA-256 base64url>
//     Los datos van atados al ID del equipo, al plan y a las fechas; cualquier cambio invalida la firma.
//   · Control de reloj: si la fecha del PC retrocede, la licencia se bloquea hasta corregirla.
//  Compila en .NET Framework 4.8 (2024) y .NET 8/10 (2025–2027).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace BimRomsSanea.Licencias
{
    /// <summary>Datos de una licencia v2 ya verificada.</summary>
    public class LicenciaV2
    {
        public string Producto = "BIM_ROMS_SANEA";
        public string Cliente = "";
        public string IdEquipo = "";
        public string Plan = "M12";          // M1…M120 = meses · D1…D30 = días de prueba · P = permanente
        public DateTime Emision;
        public DateTime Vence;
        public string Serie = "";
        public string Codigo = "";          // código completo tal como se entregó

        public bool Permanente => Plan == "P";
        public int Meses => Plan.StartsWith("M") ? int.Parse(Plan.Substring(1), CultureInfo.InvariantCulture) : 0;
        public int Dias => Plan.StartsWith("D") ? int.Parse(Plan.Substring(1), CultureInfo.InvariantCulture) : 0;
    }

    public static class LicenciaSegura
    {
        public enum Estado { Valida, NoExiste, FormatoAntiguo, Alterada, OtroEquipo, OtroProducto, Vencida, RelojAtrasado, SinClavePublica }

        // ---------------------------------------------------------------------------------
        //  CLAVE PÚBLICA (pegue aquí lo que muestra el Generador v2 → "Crear par de claves").
        //  Es pública: puede verse sin riesgo. Mientras esté vacía, ninguna licencia es válida.
        // ---------------------------------------------------------------------------------
        public const string ClavePublicaModulo = "";
        public const string ClavePublicaExponente = "AQAB";
        // Copia interna (las pruebas automáticas la cambian; el plugin no expone forma pública de hacerlo).
        internal static string ModuloActivo = ClavePublicaModulo, ExponenteActivo = ClavePublicaExponente;

        public const string Prefijo = "ROMS2-";
        public const string ProductoPorDefecto = "BIM_ROMS_SANEA";
        public const int TamanoClave = 3072;

        /// <summary>ID del equipo. SANEA lo conecta a LicenciaCore.IdEquipo para conservar los ID ya emitidos.</summary>
        public static Func<string> ObtenerIdEquipo = IdEquipoPorDefecto;

        // ================================================================= formato
        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        public static string Datos(LicenciaV2 l) =>
            "v=2;prod=" + Limpiar(l.Producto) + ";cli=" + Limpiar(l.Cliente) + ";id=" + Limpiar(l.IdEquipo).ToUpperInvariant() +
            ";plan=" + l.Plan + ";emi=" + l.Emision.ToString("yyyy-MM-dd", Ci) + ";ven=" + l.Vence.ToString("yyyy-MM-dd", Ci) + ";serie=" + Limpiar(l.Serie);

        static string Limpiar(string s) => (s ?? "").Replace(";", ",").Replace("=", "-").Replace("\r", " ").Replace("\n", " ").Trim();

        public static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        public static byte[] DeB64(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4) { case 2: s += "=="; break; case 3: s += "="; break; case 1: throw new FormatException(); }
            return Convert.FromBase64String(s);
        }

        /// <summary>Longitud exacta de la firma RSA-3072 en base64url (384 bytes → 512 caracteres).</summary>
        public const int LargoFirma = 512;

        /// <summary>
        /// Extrae el código aunque venga dentro del mensaje de WhatsApp o cortado en varias líneas:
        /// toma desde "ROMS2-", ignora espacios y saltos, y se detiene al completar la firma.
        /// </summary>
        public static string Normalizar(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";
            int i = texto.IndexOf(Prefijo, StringComparison.OrdinalIgnoreCase);
            if (i < 0) return new string(texto.Where(c => !char.IsWhiteSpace(c)).ToArray());
            var sb = new StringBuilder(Prefijo);
            int firma = -1;
            for (int k = i + Prefijo.Length; k < texto.Length; k++)
            {
                char c = texto[k];
                if (char.IsWhiteSpace(c)) continue;
                bool b64 = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (c == '.' && firma < 0) { sb.Append(c); firma = 0; continue; }
                if (!b64) break;
                sb.Append(c);
                if (firma >= 0 && ++firma == LargoFirma) break;
            }
            return sb.ToString();
        }

        // ================================================================= verificación
        /// <summary>Lee y VERIFICA la firma de un código. Devuelve null si no es auténtico.</summary>
        public static LicenciaV2 LeerCodigo(string codigo, out Estado estado)
        {
            estado = Estado.Alterada;
            codigo = Normalizar(codigo);
            if (codigo.Length == 0) { estado = Estado.NoExiste; return null; }
            if (!codigo.StartsWith(Prefijo, StringComparison.OrdinalIgnoreCase)) { estado = Estado.FormatoAntiguo; return null; }
            if (string.IsNullOrEmpty(ModuloActivo)) { estado = Estado.SinClavePublica; return null; }
            var partes = codigo.Substring(Prefijo.Length).Split('.');
            if (partes.Length != 2) return null;
            byte[] datos, firma;
            try { datos = DeB64(partes[0]); firma = DeB64(partes[1]); } catch { return null; }
            if (!Verificar(datos, firma)) return null;

            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var par in Encoding.UTF8.GetString(datos).Split(';'))
            { int k = par.IndexOf('='); if (k > 0) d[par.Substring(0, k)] = par.Substring(k + 1); }
            try
            {
                if (!d.TryGetValue("v", out var v) || v != "2") return null;
                var l = new LicenciaV2
                {
                    Producto = d["prod"], Cliente = d["cli"], IdEquipo = d["id"], Plan = d["plan"], Serie = d["serie"],
                    Emision = DateTime.ParseExact(d["emi"], "yyyy-MM-dd", Ci), Vence = DateTime.ParseExact(d["ven"], "yyyy-MM-dd", Ci),
                    Codigo = codigo,
                };
                if (!PlanValido(l.Plan)) return null;
                estado = Estado.Valida;
                return l;
            }
            catch { return null; }
        }

        static bool Verificar(byte[] datos, byte[] firma)
        {
            try
            {
                using (var rsa = RSA.Create())
                {
                    rsa.ImportParameters(new RSAParameters { Modulus = DeB64(ModuloActivo), Exponent = DeB64(ExponenteActivo) });
                    if (rsa.KeySize < 2048) return false;
                    return rsa.VerifyData(datos, firma, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                }
            }
            catch { return false; }
        }

        /// <summary>Valida el archivo de licencia instalado en este equipo.</summary>
        public static Estado Validar(string archivo, out LicenciaV2 lic, string archivoControl = null, string producto = ProductoPorDefecto)
        {
            lic = null;
            if (string.IsNullOrEmpty(archivo) || !File.Exists(archivo)) return Estado.NoExiste;
            string texto;
            try { texto = File.ReadAllText(archivo); } catch { return Estado.NoExiste; }
            lic = LeerCodigo(texto, out var est);
            if (lic == null) return est;
            return Comprobar(lic, archivoControl, producto);
        }

        /// <summary>Comprueba producto, equipo, vencimiento y reloj de una licencia ya verificada.</summary>
        public static Estado Comprobar(LicenciaV2 lic, string archivoControl = null, string producto = ProductoPorDefecto)
        {
            if (!string.Equals(lic.Producto, producto, StringComparison.OrdinalIgnoreCase)) return Estado.OtroProducto;
            string id = "";
            try { id = ObtenerIdEquipo() ?? ""; } catch { }
            if (!string.Equals(lic.IdEquipo, id.Trim(), StringComparison.OrdinalIgnoreCase)) return Estado.OtroEquipo;
            var hoy = DateTime.Today;
            if (archivoControl != null && RelojAtrasado(archivoControl, hoy)) return Estado.RelojAtrasado;
            if (!lic.Permanente && hoy > lic.Vence) return Estado.Vencida;
            return Estado.Valida;
        }

        /// <summary>Guarda la fecha más reciente vista; si el reloj retrocede más de 1 día, avisa.</summary>
        static bool RelojAtrasado(string archivoControl, DateTime hoy)
        {
            try
            {
                DateTime ultima = DateTime.MinValue;
                if (File.Exists(archivoControl))
                    DateTime.TryParseExact(File.ReadAllText(archivoControl).Trim(), "yyyy-MM-dd", Ci, DateTimeStyles.None, out ultima);
                if (ultima != DateTime.MinValue && hoy < ultima.AddDays(-1)) return true;
                if (hoy > ultima)
                {
                    var dir = Path.GetDirectoryName(archivoControl);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(archivoControl, hoy.ToString("yyyy-MM-dd", Ci));
                }
            }
            catch { }
            return false;
        }

        // ================================================================= planes y mensajes
        public static bool PlanValido(string p)
        {
            if (p == "P") return true;
            if (p == null || p.Length < 2 || (p[0] != 'M' && p[0] != 'D')) return false;
            if (!int.TryParse(p.Substring(1), NumberStyles.None, Ci, out int n)) return false;
            return p[0] == 'M' ? n >= 1 && n <= 120 : n >= 1 && n <= 30;
        }

        public static DateTime CalcularVence(DateTime emision, string plan) =>
            plan == "P" ? new DateTime(2099, 12, 31) : plan[0] == 'D' ? emision.AddDays(int.Parse(plan.Substring(1), Ci)) : emision.AddMonths(int.Parse(plan.Substring(1), Ci));

        public static string DescribirPlan(string plan) =>
            plan == "P" ? "Permanente" : plan[0] == 'D' ? $"Prueba {plan.Substring(1)} días" : plan == "M1" ? "1 mes" : $"{plan.Substring(1)} meses";

        public static int DiasRestantes(LicenciaV2 l) => l == null ? 0 : l.Permanente ? int.MaxValue : (int)(l.Vence - DateTime.Today).TotalDays;

        public static string Mensaje(Estado e)
        {
            switch (e)
            {
                case Estado.Valida: return "Licencia válida";
                case Estado.NoExiste: return "Sin licencia instalada";
                case Estado.FormatoAntiguo: return "Licencia de formato antiguo: solicite la reemisión gratuita al autor";
                case Estado.Alterada: return "Licencia no válida o alterada";
                case Estado.OtroEquipo: return "La licencia pertenece a otro equipo";
                case Estado.OtroProducto: return "La licencia es de otro producto";
                case Estado.Vencida: return "Licencia vencida";
                case Estado.RelojAtrasado: return "La fecha del equipo es anterior a la última usada: corrija la fecha y hora";
                case Estado.SinClavePublica: return "Plugin sin clave pública configurada (contacte al autor)";
                default: return e.ToString();
            }
        }

        /// <summary>ID propio (solo si no se conecta LicenciaCore.IdEquipo): MachineGuid de Windows, resumido.</summary>
        public static string IdEquipoPorDefecto()
        {
            string guid = "";
            try
            {
                using (var k = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64).OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                    guid = k?.GetValue("MachineGuid") as string ?? "";
            }
            catch { }
            if (guid == "") guid = Environment.MachineName;
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(Encoding.UTF8.GetBytes("BIM_ROMS|" + guid.ToUpperInvariant()));
                var s = BitConverter.ToString(h, 0, 8).Replace("-", "");
                return "BR-" + s.Substring(0, 4) + "-" + s.Substring(4, 4) + "-" + s.Substring(8, 4) + "-" + s.Substring(12, 4);
            }
        }
    }
}

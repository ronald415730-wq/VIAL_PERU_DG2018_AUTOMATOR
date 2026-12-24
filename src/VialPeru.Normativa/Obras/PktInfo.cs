// =====================================================================================
//  Lector de archivos .pkt (Subassembly Composer). Un .pkt es un ZIP con la definición XML
//  del subensamblaje. Se leen (en lo posible) nombre, descripción, parámetros de entrada,
//  objetivos y códigos, para mostrarlos antes de importarlo. Solo lectura.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace VialPeru.Normativa.Obras
{
    public sealed class PktInfo
    {
        public string Ruta, Nombre, Descripcion = "";
        public long Tamano; public DateTime Fecha;
        public bool Valido; public string Error = "";
        public List<string> Archivos = new List<string>();
        public List<string> Parametros = new List<string>();
        public List<string> Objetivos = new List<string>();
        public List<string> Codigos = new List<string>();

        public static bool PareceZip(string ruta)
        {
            try
            {
                using var f = File.OpenRead(ruta);
                return f.Length > 4 && f.ReadByte() == 'P' && f.ReadByte() == 'K';
            }
            catch { return false; }
        }

        public static PktInfo Leer(string ruta)
        {
            var i = new PktInfo { Ruta = ruta, Nombre = Path.GetFileNameWithoutExtension(ruta) };
            try
            {
                var fi = new FileInfo(ruta); i.Tamano = fi.Length; i.Fecha = fi.LastWriteTime;
                if (!PareceZip(ruta)) { i.Error = "No es un paquete .pkt válido (no es ZIP)."; return i; }
                using var z = ZipFile.OpenRead(ruta);
                i.Archivos = z.Entries.Select(e => e.FullName).ToList();
                foreach (var e in z.Entries.Where(e => e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
                {
                    XDocument x;
                    using (var s = e.Open()) { try { x = XDocument.Load(s); } catch { continue; } }
                    foreach (var el in x.Descendants())
                    {
                        string ln = el.Name.LocalName;
                        string nom = Atr(el, "DisplayName", "Name", "name", "Key");
                        if (string.IsNullOrEmpty(nom)) continue;
                        if (ln.IndexOf("Parameter", StringComparison.OrdinalIgnoreCase) >= 0 && ln.IndexOf("Collection", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            string def = Atr(el, "DefaultValue", "Default", "Value");
                            string tipo = Atr(el, "Type", "DataType");
                            Agregar(i.Parametros, nom + (tipo != "" ? $" ({tipo})" : "") + (def != "" ? $" = {def}" : ""));
                        }
                        else if (ln.IndexOf("Target", StringComparison.OrdinalIgnoreCase) >= 0)
                            Agregar(i.Objetivos, nom + (Atr(el, "Type") is string t && t != "" ? $" ({t})" : ""));
                        else if (ln.IndexOf("Code", StringComparison.OrdinalIgnoreCase) >= 0)
                            Agregar(i.Codigos, nom);
                    }
                    var desc = x.Descendants().FirstOrDefault(el => el.Name.LocalName.Equals("Description", StringComparison.OrdinalIgnoreCase));
                    if (desc != null && string.IsNullOrEmpty(i.Descripcion)) i.Descripcion = desc.Value.Trim();
                }
                i.Valido = true;
            }
            catch (Exception ex) { i.Error = ex.Message; }
            return i;
        }

        static string Atr(XElement e, params string[] nombres)
        {
            foreach (var n in nombres) { var a = e.Attributes().FirstOrDefault(x => x.Name.LocalName == n); if (a != null && a.Value.Trim() != "") return a.Value.Trim(); }
            return "";
        }

        static void Agregar(List<string> l, string v) { if (!l.Contains(v) && l.Count < 200) l.Add(v); }

        public string Resumen()
        {
            var s = new System.Text.StringBuilder();
            s.AppendLine($"{Nombre}.pkt · {Tamano / 1024.0:0.0} KB · {Fecha:dd/MM/yyyy HH:mm}");
            s.AppendLine(Ruta);
            if (!Valido) { s.AppendLine("✖ " + Error); return s.ToString(); }
            if (Descripcion != "") s.AppendLine("Descripción: " + Descripcion);
            s.AppendLine($"Parámetros de entrada ({Parametros.Count}):");
            foreach (var p in Parametros.Take(60)) s.AppendLine("   · " + p);
            if (Objetivos.Count > 0) { s.AppendLine($"Objetivos ({Objetivos.Count}):"); foreach (var o in Objetivos) s.AppendLine("   · " + o); }
            if (Codigos.Count > 0) s.AppendLine("Códigos: " + string.Join(", ", Codigos.Take(40)));
            if (Parametros.Count == 0) s.AppendLine("   (no se pudieron leer: el formato interno varía según la versión de Subassembly Composer)");
            return s.ToString();
        }
    }
}

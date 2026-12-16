// =====================================================================================
//  Carga de dependencias desde la carpeta del plugin.
//  AutoCAD / Civil 3D 2024 (.NET Framework 4.8) no lee app.config del plugin: si una DLL pide
//  otra versión de System.Memory, System.Buffers, DocumentFormat.OpenXml, etc., la carga falla
//  ("Could not load file or assembly ..."). Este resolvedor entrega la copia que está junto a
//  BIM_ROMS_Topo.dll sin importar la versión pedida. En .NET 8/10 casi nunca se necesita.
// =====================================================================================
using System;
using System.IO;
using System.Reflection;

namespace VialPeru.Plugin.Core
{
    public static class ResolverDependencias
    {
        private static bool _registrado;
        private static readonly string Carpeta = Path.GetDirectoryName(typeof(ResolverDependencias).Assembly.Location);

        public static void Registrar()
        {
            if (_registrado) return;
            _registrado = true;
            AppDomain.CurrentDomain.AssemblyResolve += Resolver;
        }

        private static Assembly Resolver(object sender, ResolveEventArgs e)
        {
            try
            {
                string nombre = new AssemblyName(e.Name).Name;
                if (nombre.EndsWith(".resources", StringComparison.OrdinalIgnoreCase)) return null;
                // ¿Ya está cargada (otra versión)? Se reutiliza.
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                    if (string.Equals(a.GetName().Name, nombre, StringComparison.OrdinalIgnoreCase) && !a.IsDynamic) return a;
                string ruta = Path.Combine(Carpeta ?? "", nombre + ".dll");
                return File.Exists(ruta) ? Assembly.LoadFrom(ruta) : null;
            }
            catch { return null; }
        }
    }
}

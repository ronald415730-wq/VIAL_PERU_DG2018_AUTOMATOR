// =====================================================================================
//  Puente con la suite VBA BIM_ROMS_TOPOGRAFIA_POLIGONA (estilos de ángulo/tramo/vértice,
//  resúmenes, 6 cuadros, láminas ISO, memorias Word, informes y Excel con 4 temas).
//
//  El bundle trae los módulos .bas en Contents\VBA\POLIGONA. La primera vez que se usa un
//  comando BR_POL*, este puente:
//    1) carga BIM_ROMS_TOPOGRAFIA_POLIGONA.dvb si ya se generó antes (carpeta de confianza
//       del bundle), o
//    2) crea un proyecto VBA nuevo, importa los .bas, crea el formulario no modal desde
//       BIM_ROMS_frmPoligonalROMS_codigo.txt y guarda el .dvb para las siguientes sesiones.
//  Luego ejecuta la macro con -VBARUN. La licencia la comprueba ComandosTopo.Ejecutar.
// =====================================================================================
using System;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.AutoCAD.ApplicationServices;
using VialPeru.Plugin.Core;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.Topo
{
    public static class modPoligonaVba
    {
        public const string Version = "2.0.0";
        private const string ModuloClave = "BIM_ROMS_modFormulario";
        private const string NombreForm = "BIM_ROMS_frmPoligonalROMS";
        private const string ArchivoForm = "BIM_ROMS_frmPoligonalROMS_codigo.txt";
        private const string NombreProyecto = "BIM_ROMS_POLIGONA";
        private const string NombreDvb = "BIM_ROMS_TOPOGRAFIA_POLIGONA_v" + Version + ".dvb";

        /// <summary>Contents\VBA\POLIGONA del bundle (la DLL está en Contents\&lt;versión&gt;).</summary>
        public static string CarpetaFuente
        {
            get
            {
                string dll = Path.GetDirectoryName(typeof(modPoligonaVba).Assembly.Location) ?? "";
                foreach (var c in new[] { Path.Combine(dll, "..", "VBA", "POLIGONA"), Path.Combine(dll, "VBA", "POLIGONA") })
                {
                    string r = Path.GetFullPath(c);
                    if (Directory.Exists(r)) return r;
                }
                return Path.GetFullPath(Path.Combine(dll, "..", "VBA", "POLIGONA"));
            }
        }

        private static string RutaDvb => Path.Combine(CarpetaFuente, NombreDvb);

        /// <summary>Abre el formulario o ejecuta una macro de la suite (POLIROMS, POL_DIBUJAR, ...).</summary>
        public static void Ejecutar(string macro)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            if (!Asegurar(doc)) return;
            doc.SendStringToExecute("_-VBARUN " + macro + " ", true, false, true);
        }

        /// <summary>Quita el proyecto cargado y el .dvb guardado, y lo vuelve a crear desde los .bas.</summary>
        public static void Reinstalar()
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            dynamic acad = AcApp.AcadApplication;
            dynamic vbe = ObtenerVbe(acad);
            if (vbe == null) return;
            dynamic proy = ProyectoCargado(vbe);
            if (proy != null)
            {
                string archivo = "";
                try { archivo = (string)proy.FileName; } catch { }
                try { if (!string.IsNullOrEmpty(archivo)) acad.UnloadDVB(archivo); else vbe.VBProjects.Remove(proy); }
                catch (Exception ex) { Log.Info("No se pudo descargar el proyecto VBA anterior: " + ex.Message); }
            }
            try { if (File.Exists(RutaDvb)) File.Delete(RutaDvb); } catch { }
            if (Asegurar(doc)) Log.Info("Suite de poligonales VBA reinstalada.");
        }

        private static dynamic ObtenerVbe(dynamic acad)
        {
            try
            {
                dynamic vbe = acad.VBE;
                if (vbe != null) return vbe;
            }
            catch { }
            Log.Info("El módulo VBA de AutoCAD no está instalado. Descargue e instale \"AutoCAD VBA Enabler\" " +
                     "de su misma versión desde el sitio de Autodesk y reinicie AutoCAD / Civil 3D.");
            return null;
        }

        private static bool Asegurar(Document doc)
        {
            dynamic acad = AcApp.AcadApplication;
            dynamic vbe = ObtenerVbe(acad);
            if (vbe == null) return false;
            if (ProyectoCargado(vbe) != null) return true;

            // 1) .dvb ya generado en una sesión anterior
            if (File.Exists(RutaDvb))
            {
                try { acad.LoadDVB(RutaDvb); } catch (Exception ex) { Log.Info("No se pudo cargar " + NombreDvb + ": " + ex.Message); }
                if (ProyectoCargado(vbe) != null) return true;
            }

            // 2) Crear el proyecto desde los .bas del bundle
            string carpeta = CarpetaFuente;
            var modulos = Directory.Exists(carpeta) ? Directory.GetFiles(carpeta, "BIM_ROMS_*.bas").OrderBy(f => f).ToArray() : new string[0];
            if (modulos.Length == 0)
            {
                Log.Info("No se encontraron los módulos VBA de la suite en " + carpeta + ". Vuelva a instalar BIM_ROMS.");
                return false;
            }

            dynamic proy = NuevoProyecto(doc, vbe);
            if (proy == null) { Log.Info("No se pudo crear el proyecto VBA (comando VBANEW)."); return false; }
            try { proy.Name = NombreProyecto; } catch { }

            foreach (string f in modulos)
            {
                try { proy.VBComponents.Import(f); }
                catch (Exception ex) { Log.Info("No se pudo importar " + Path.GetFileName(f) + ": " + ex.Message); return false; }
            }
            CrearFormulario(proy, Path.Combine(carpeta, ArchivoForm));

            try { proy.SaveAs(RutaDvb); Log.Info("Suite de poligonales lista (" + NombreDvb + ")."); }
            catch { Log.Info("Suite de poligonales cargada en esta sesión (no se pudo guardar el .dvb; se volverá a crear al abrir AutoCAD)."); }
            return ProyectoCargado(vbe) != null;
        }

        private static dynamic NuevoProyecto(Document doc, dynamic vbe)
        {
            int antes = 0;
            try { antes = (int)vbe.VBProjects.Count; } catch { }
            try { doc.Editor.Command("_.VBANEW"); } catch (Exception ex) { Log.Info("VBANEW: " + ex.Message); }
            try
            {
                int ahora = (int)vbe.VBProjects.Count;
                if (ahora > antes) return vbe.VBProjects.Item(ahora);
            }
            catch { }
            try { return vbe.ActiveVBProject; } catch { return null; }
        }

        private static void CrearFormulario(dynamic proy, string archivo)
        {
            if (!File.Exists(archivo)) { Log.Info("Falta " + ArchivoForm + "; el formulario se creará desde el módulo al abrirlo."); return; }
            try
            {
                string codigo = File.ReadAllText(archivo, Cp1252());
                dynamic comp = proy.VBComponents.Add(3);          // 3 = UserForm
                comp.Name = NombreForm;
                dynamic cm = comp.CodeModule;
                int n = (int)cm.CountOfLines;
                if (n > 0) cm.DeleteLines(1, n);
                cm.AddFromString(codigo);
            }
            catch (Exception ex)
            {
                Log.Info("El formulario se creará desde el módulo al abrirlo (" + ex.Message + ").");
            }
        }

        private static Encoding Cp1252()
        {
#if !NETFX
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
#endif
            return Encoding.GetEncoding(1252);
        }

        private static dynamic ProyectoCargado(dynamic vbe)
        {
            try
            {
                int n = (int)vbe.VBProjects.Count;
                for (int i = 1; i <= n; i++)
                {
                    dynamic p = vbe.VBProjects.Item(i);
                    try
                    {
                        dynamic c = p.VBComponents.Item(ModuloClave);
                        if (c != null) return p;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }
    }
}

// =====================================================================================
//  Compilación INDEPENDIENTE del Enlamine (DLL complementaria de BIM_ROMS_SANEA).
//  No tiene licencia propia: delega en la licencia de BIM_ROMS_SANEA ya cargada en AutoCAD.
//  Si SANEA no está cargado o su licencia no es válida, los comandos NO se ejecutan.
//  (Cuando el módulo se integra dentro de SANEA, este archivo no se compila: se usa App.cs real).
// =====================================================================================
using System;
using System.Linq;
using System.Reflection;

namespace BimRomsSanea
{
    public static class Info
    {
        public const string Producto = "BIM ROMS SANEA · Enlamine";
        public const string Autor = "Ing. Ronald Octavio Muro Sandoval";
        public const string Cip = "CIP 292149";
    }

    public class App
    {
        public static bool ExigirLicencia()
        {
            try
            {
                var propio = typeof(App).Assembly;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (asm == propio || asm.IsDynamic) continue;
                    if (asm.GetName().Name.IndexOf("SANEA", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var t = asm.GetType("BimRomsSanea.App", false);
                    var m = t?.GetMethod("ExigirLicencia", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                    if (m != null && m.ReturnType == typeof(bool)) return (bool)m.Invoke(null, null);
                }
            }
            catch (Exception ex) { Msg("No se pudo verificar la licencia de BIM_ROMS_SANEA: " + ex.Message); return false; }
            Msg("El módulo Enlamine requiere BIM_ROMS_SANEA cargado y con licencia activa (NETLOAD de BIM_ROMS_SANEA.dll o instale el bundle).");
            return false;
        }

        public static void Msg(string s)
        {
            try { Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\n[BIM_ROMS] " + s); } catch { }
        }
    }
}

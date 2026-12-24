// Registro de operaciones compartido por BIM_ROMS_Topo y BIM_ROMS_CARRETERAS.
using System;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.Core
{
    public static class Log
    {
        /// <summary>El formulario se suscribe para mostrar el registro en su ListBox.</summary>
        public static event Action<string> Mensaje;

        public static void Info(string texto)
        {
            string linea = $"[{DateTime.Now:HH:mm:ss}] {texto}";
            Mensaje?.Invoke(linea);
            try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\nBIM_ROMS: " + texto); } catch { /* sin documento */ }
        }

        public static void Error(string contexto, Exception ex) => Info($"ERROR en {contexto}: {ex.Message}");
    }

}

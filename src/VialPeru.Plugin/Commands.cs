// =====================================================================================
//  Punto de entrada del plugin: NETLOAD VialPeruDG2018.dll  →  comando VIALDG2018
// =====================================================================================
using System;
using Autodesk.AutoCAD.Runtime;
using VialPeru.Plugin.Core;
using VialPeru.Plugin.UI;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(VialPeru.Plugin.Comandos))]
[assembly: CommandClass(typeof(VialPeru.Plugin.Comandos))]

namespace VialPeru.Plugin
{
    public sealed class Comandos : IExtensionApplication
    {
        private static frmVialDG2018 _formulario;

        public void Initialize()
        {
            try
            {
                AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
                    "\nVIAL PERÚ DG-2018 AUTOMATOR cargado. Escriba VIALDG2018 para abrir el formulario.");
            }
            catch { /* Civil 3D aún iniciando */ }
        }

        public void Terminate() { }

        /// <summary>Abre (o trae al frente) el formulario principal no modal.</summary>
        [CommandMethod("VIALDG2018", CommandFlags.Session)]
        public static void AbrirFormulario()
        {
            try
            {
                if (_formulario == null || _formulario.IsDisposed)
                {
                    _formulario = new frmVialDG2018();
                    AcApp.ShowModelessDialog(_formulario);
                }
                else
                {
                    _formulario.Visible = true;
                    _formulario.Activate();
                }
            }
            catch (System.Exception ex) { Log.Error("VIALDG2018", ex); }
        }
    }
}

// =====================================================================================
//  BIM_ROMS_C3D - Punto de entrada del plugin
//  NETLOAD BIM_ROMS_C3D.dll  →  comando BIM_ROMS_C3D  (alias: BRC3D y VIALDG2018)
//  Antes de abrir el formulario se comprueba la licencia BIM_ROMS.
// =====================================================================================
using System;
using System.Windows.Forms;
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
                    "\nBIM_ROMS_C3D cargado (" + Licencia.Empresa + " · " + Licencia.Autor + "). Escriba BIM_ROMS_C3D para abrir el formulario.");
            }
            catch { /* Civil 3D aún iniciando */ }
        }

        public void Terminate() { }

        [CommandMethod("BIM_ROMS_C3D", CommandFlags.Session)]
        public static void AbrirFormulario()
        {
            try
            {
                if (!LicenciaValida()) return;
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
            catch (System.Exception ex) { Log.Error("BIM_ROMS_C3D", ex); }
        }

        [CommandMethod("BRC3D", CommandFlags.Session)]
        public static void Alias() => AbrirFormulario();

        [CommandMethod("VIALDG2018", CommandFlags.Session)]
        public static void AliasAnterior() => AbrirFormulario();

        /// <summary>Muestra la ventana de activación de la licencia BIM_ROMS.</summary>
        /// <summary>Abre BIM_ROMS_C3D directamente en la pestaña de membretes (mismo comando del sistema VBA).</summary>
        [CommandMethod("PLOTMEMB", CommandFlags.Session)]
        public static void PloteoMembretes()
        {
            AbrirFormulario();
            if (_formulario != null && !_formulario.IsDisposed) _formulario.IrAPestana(7);
        }

        [CommandMethod("BIM_ROMS_LICENCIA", CommandFlags.Session)]
        public static void ActivarLicencia()
        {
            using var f = new frmLicencia(Licencia.Estado().Mensaje);
            AcApp.ShowModalDialog(f);
        }

        private static bool LicenciaValida()
        {
            var e = Licencia.Estado();
            if (e.Valida) return true;
            using var f = new frmLicencia(e.Mensaje);
            return AcApp.ShowModalDialog(f) == DialogResult.OK && Licencia.Estado().Valida;
        }
    }
}

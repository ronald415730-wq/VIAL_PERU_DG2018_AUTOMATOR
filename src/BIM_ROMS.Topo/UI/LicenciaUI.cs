using System.Windows.Forms;
using VialPeru.Plugin.Core;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.UI
{
    /// <summary>Comprobación de licencia compartida por BIM_ROMS_Topo y BIM_ROMS_CARRETERAS.</summary>
    public static class LicenciaUI
    {
        /// <summary>Devuelve true si hay licencia válida; si no, muestra la ventana de activación (clave oculta).</summary>
        public static bool Comprobar()
        {
            var e = Licencia.Estado();
            if (e.Valida) return true;
            using var f = new frmLicencia(e.Mensaje);
            return AcApp.ShowModalDialog(f) == DialogResult.OK && Licencia.Estado().Valida;
        }

        public static void Mostrar()
        {
            using var f = new frmLicencia(Licencia.Estado().Mensaje);
            AcApp.ShowModalDialog(f);
        }
    }
}

// =====================================================================================
//  BIM_ROMS_CARRETERAS - Punto de entrada del plugin
//  NETLOAD BIM_ROMS_C3D.dll (o el instalador)  →  comando BIM_ROMS_CARRETERAS  (alias: BRC3D y VIALDG2018)
//  Al cargar se crea la pestaña de cinta "BIM_ROMS_CARRETERAS" y el menú desplegable BIM_ROMS_CARRETERAS.
//  Antes de abrir el formulario se comprueba la licencia BIM_ROMS.
// =====================================================================================
using System;
using Autodesk.AutoCAD.EditorInput;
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
            ResolverDependencias.Registrar();   // Civil 3D 2024: dependencias desde la carpeta del plugin
            try
            {
                AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
                    "\nBIM_ROMS_CARRETERAS cargado (" + Licencia.Empresa + " · " + Licencia.Autor + "). Use la pestaña de cinta BIM_ROMS_CARRETERAS o escriba BIM_ROMS_CARRETERAS.");
            }
            catch { /* Civil 3D aún iniciando */ }
            // BIM_ROMS_Topo.dll (topografía) se carga junto con BIM_ROMS_CARRETERAS si no se cargó con NETLOAD o el instalador
            try
            {
                var topo = typeof(Topo.TopoApp).Assembly;
                if (!ExtensionLoader.IsLoaded(topo.Location)) ExtensionLoader.Load(topo.Location);
            }
            catch (System.Exception ex) { Log.Error("Carga de BIM_ROMS_Topo", ex); }
            try { CintaBIMROMS.Inicializar(); }
            catch (System.Exception ex) { Log.Error("Cinta BIM_ROMS_CARRETERAS", ex); }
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
            catch (System.Exception ex) { Log.Error("BIM_ROMS_CARRETERAS", ex); }
        }

        [CommandMethod("BIM_ROMS_CARRETERAS", CommandFlags.Session)]
        public static void AbrirCarreteras() => AbrirFormulario();

        [CommandMethod("BRC3D", CommandFlags.Session)]
        public static void Alias() => AbrirFormulario();

        [CommandMethod("VIALDG2018", CommandFlags.Session)]
        public static void AliasAnterior() => AbrirFormulario();

        /// <summary>Abre BIM_ROMS_CARRETERAS directamente en la pestaña de membretes (mismo comando del sistema VBA).</summary>
        [CommandMethod("PLOTMEMB", CommandFlags.Session)]
        public static void PloteoMembretes()
        {
            AbrirEnPestana(7);
        }

        // ------------------------------------------------------------------
        //  Una orden por pestaña (las usan la cinta y el menú desplegable)
        // ------------------------------------------------------------------
        [CommandMethod("BR_PLANTILLA", CommandFlags.Session)] public static void Tab0() => AbrirEnPestana(0);
        [CommandMethod("BR_PUNTOS", CommandFlags.Session)] public static void Tab1() => AbrirEnPestana(1);
        [CommandMethod("BR_ALINEAMIENTO", CommandFlags.Session)] public static void Tab2() => AbrirEnPestana(2);
        [CommandMethod("BR_PERFIL", CommandFlags.Session)] public static void Tab3() => AbrirEnPestana(3);
        [CommandMethod("BR_CORREDOR", CommandFlags.Session)] public static void Tab4() => AbrirEnPestana(4);
        [CommandMethod("BR_SECCIONES", CommandFlags.Session)] public static void Tab5() => AbrirEnPestana(5);
        [CommandMethod("BR_METRADOS", CommandFlags.Session)] public static void Tab6() => AbrirEnPestana(6);
        [CommandMethod("BR_MEMBRETES", CommandFlags.Session)] public static void Tab7() => AbrirEnPestana(7);
        [CommandMethod("BR_LAYOUTS", CommandFlags.Session)] public static void Tab8() => AbrirEnPestana(8);
        [CommandMethod("BR_PLOTEO", CommandFlags.Session)] public static void Tab9() => AbrirEnPestana(9);
        [CommandMethod("BR_CANALES", CommandFlags.Session)] public static void Tab11() => AbrirEnPestana(11);
        [CommandMethod("BR_GAVIONES", CommandFlags.Session)] public static void Tab12() => AbrirEnPestana(12);
        [CommandMethod("BR_DIQUES", CommandFlags.Session)] public static void Tab13() => AbrirEnPestana(13);
        [CommandMethod("BR_MUROS", CommandFlags.Session)] public static void Tab14() => AbrirEnPestana(14);

        /// <summary>Ejecuta una acción del formulario por el nombre de su botón (p. ej. BR_ACCION btnCrearTin).</summary>
        [CommandMethod("BR_ACCION", CommandFlags.Session)]
        public static void AccionPorNombre()
        {
            var ed = AcApp.DocumentManager.MdiActiveDocument?.Editor;
            if (ed == null) return;
            var r = ed.GetString("\nAcción BIM_ROMS_CARRETERAS (nombre del botón, p. ej. btnCrearTin): ");
            if (r.Status == PromptStatus.OK && !string.IsNullOrWhiteSpace(r.StringResult)) EjecutarAccion(r.StringResult.Trim());
        }

        /// <summary>Vuelve a crear la pestaña de cinta y el menú BIM_ROMS_CARRETERAS.</summary>
        [CommandMethod("BR_CINTA", CommandFlags.Session)]
        public static void RecrearCinta() => CintaBIMROMS.Crear();

        public static void AbrirEnPestana(int indice)
        {
            AbrirFormulario();
            if (_formulario != null && !_formulario.IsDisposed) _formulario.IrAPestana(indice);
        }

        public static void EjecutarAccion(string boton)
        {
            AbrirFormulario();
            if (_formulario != null && !_formulario.IsDisposed) _formulario.EjecutarAccion(boton);
        }

        /// <summary>Punto único de los botones de la cinta: APP, LIC, CINTA, TAB:n, BTN:campo, TOPO o CMD:comando.</summary>
        internal static void Despachar(string parametro)
        {
            try
            {
                if (parametro == "APP") AbrirFormulario();
                else if (parametro == "LIC") ActivarLicencia();
                else if (parametro == "CINTA") CintaBIMROMS.Crear();
                else if (parametro.StartsWith("TAB:", StringComparison.Ordinal)) AbrirEnPestana(int.Parse(parametro.Substring(4), System.Globalization.CultureInfo.InvariantCulture));
                else if (parametro.StartsWith("BTN:", StringComparison.Ordinal)) EjecutarAccion(parametro.Substring(4));
                else if (parametro == "TOPO") Topo.ComandosTopo.AbrirVentana(0);
                else if (parametro.StartsWith("CMD:", StringComparison.Ordinal)) CintaTopo.Enviar(parametro.Substring(4));
            }
            catch (System.Exception ex) { Log.Error("Cinta BIM_ROMS_CARRETERAS", ex); }
        }

        /// <summary>Ventana de activación de la licencia (el comando BIM_ROMS_LICENCIA está en BIM_ROMS_Topo).</summary>
        public static void ActivarLicencia() => LicenciaUI.Mostrar();

        private static bool LicenciaValida() => LicenciaUI.Comprobar();
    }
}

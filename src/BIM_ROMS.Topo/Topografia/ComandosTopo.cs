// =====================================================================================
//  BIM_ROMS_Topo - Punto de entrada (AutoCAD y Civil 3D 2024-2027)
//  NETLOAD BIM_ROMS_Topo.dll (o el instalador) → pestaña y menú "BIM_ROMS Topografía".
//  Cada comando comprueba la licencia BIM_ROMS antes de ejecutarse.
// =====================================================================================
using System;
using Autodesk.AutoCAD.Runtime;
using VialPeru.Plugin.Core;
using VialPeru.Plugin.UI;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(VialPeru.Plugin.Topo.TopoApp))]
[assembly: CommandClass(typeof(VialPeru.Plugin.Topo.ComandosTopo))]

namespace VialPeru.Plugin.Topo
{
    public sealed class TopoApp : IExtensionApplication
    {
        public void Initialize()
        {
            ResolverDependencias.Registrar();
            try
            {
                AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
                    $"\n{CatalogoTopo.Nombre} cargado ({Licencia.Empresa} · {Licencia.Autor}). Use la pestaña o el menú {CatalogoTopo.Nombre}, o escriba BR_TOPO.");
            }
            catch { /* el programa aún inicia */ }
            try { CintaTopo.Inicializar(); }
            catch (System.Exception ex) { Log.Error("Cinta " + CatalogoTopo.Nombre, ex); }
        }

        public void Terminate() { try { ConfigTopo.Guardar(); } catch { } }
    }

    public static class ComandosTopo
    {
        private const CommandFlags Normal = CommandFlags.Modal | CommandFlags.UsePickSet | CommandFlags.Redraw;
        private static frmTopografia _ventana;

        /// <summary>Licencia + manejo de errores comunes a todos los comandos.</summary>
        private static void Ejecutar(string nombre, Action accion)
        {
            if (!LicenciaUI.Comprobar()) { Log.Info("Se necesita una licencia BIM_ROMS activa."); return; }
            try { accion(); }
            catch (Autodesk.AutoCAD.Runtime.Exception ex) when (ex.ErrorStatus == ErrorStatus.UserBreak) { Log.Info(nombre + " cancelado."); }
            catch (System.Exception ex) { Log.Error(nombre, ex); }
        }

        // ---------------------- 1. Poligonales, curvas y replanteo ----------------------
        [CommandMethod("BIM_ROMS_TOPO", "TOPOPOLIG", Normal)] public static void TopoPolig() => Ejecutar("TOPOPOLIG", () => modPoligonal.Ejecutar(true));
        [CommandMethod("BIM_ROMS_TOPO", "TRAZAPOL", Normal)] public static void TrazaPol() => Ejecutar("TRAZAPOL", modPoligonal.Trazar);
        [CommandMethod("BIM_ROMS_TOPO", "POLIG", Normal)] public static void Polig() => Ejecutar("POLIG", () => modPoligonal.Ejecutar(false));
        [CommandMethod("BIM_ROMS_TOPO", "ACOTACURVA", Normal)] public static void AcotaCurva() => Ejecutar("ACOTACURVA", modPoligonal.AcotarCurvas);
        [CommandMethod("BIM_ROMS_TOPO", "BOWDITCH", Normal)] public static void Bowditch() => Ejecutar("BOWDITCH", modReplanteo.Bowditch);
        [CommandMethod("BIM_ROMS_TOPO", "REPLANTEO", Normal)] public static void Replanteo() => Ejecutar("REPLANTEO", modReplanteo.Replanteo);

        // ---------------------- 2. Cartografía y láminas ISO ----------------------
        [CommandMethod("BIM_ROMS_TOPO", "GRILLAUTM", Normal)] public static void GrillaUtm() => Ejecutar("GRILLAUTM", modCartografia.GrillaUtm);
        [CommandMethod("BIM_ROMS_TOPO", "NORTESC", Normal)] public static void NorteEsc() => Ejecutar("NORTESC", modCartografia.NorteYEscala);
        [CommandMethod("BIM_ROMS_TOPO", "LEYENDA", Normal)] public static void Leyenda() => Ejecutar("LEYENDA", modCartografia.Leyenda);
        [CommandMethod("BIM_ROMS_TOPO", "MEMBRETE", Normal)] public static void Membrete() => Ejecutar("MEMBRETE", modCartografia.Membrete);
        [CommandMethod("BIM_ROMS_TOPO", "AUTOLAYOUT", CommandFlags.Modal | CommandFlags.NoBlockEditor)] public static void AutoLayout() => Ejecutar("AUTOLAYOUT", modCartografia.AutoLayout);

        // ---------------------- 3. GNSS, Google Earth y memorias ----------------------
        [CommandMethod("BIM_ROMS_TOPO", "IMPORTCSV", Normal)] public static void ImportCsv() => Ejecutar("IMPORTCSV", modGnss.ImportarCsv);
        [CommandMethod("BIM_ROMS_TOPO", "EXPORTGNSS", Normal)] public static void ExportGnss() => Ejecutar("EXPORTGNSS", modGnss.ExportarGnss);
        [CommandMethod("BIM_ROMS_TOPO", "EXPORTKML", Normal)] public static void ExportKml() => Ejecutar("EXPORTKML", modGnss.ExportarKml);
        [CommandMethod("BIM_ROMS_TOPO", "MEMORIAWORD", Normal)] public static void MemoriaWord() => Ejecutar("MEMORIAWORD", modGnss.MemoriaWord);

        // ---------------------- Ventana, licencia y cinta ----------------------
        [CommandMethod("BIM_ROMS_TOPO", "BR_TOPO", CommandFlags.Session)]
        public static void Ventana() => AbrirVentana(0);

        public static void AbrirVentana(int pagina)
        {
            if (!LicenciaUI.Comprobar()) return;
            if (_ventana == null || _ventana.IsDisposed) _ventana = new frmTopografia();
            _ventana.IrAPagina(pagina);
            if (!_ventana.Visible) AcApp.ShowModelessDialog(_ventana);
            else _ventana.Activate();
        }

        [CommandMethod("BIM_ROMS_TOPO", "BIM_ROMS_LICENCIA", CommandFlags.Session)]
        public static void Licencia_() => LicenciaUI.Mostrar();

        [CommandMethod("BIM_ROMS_TOPO", "BR_TOPO_CINTA", CommandFlags.Session)]
        public static void RecrearCinta() => CintaTopo.Crear();
    }
}

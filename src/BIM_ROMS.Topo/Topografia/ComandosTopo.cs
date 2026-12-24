// =====================================================================================
//  BIM_ROMS_Topo - Punto de entrada (AutoCAD y Civil 3D 2024-2027)
//  NETLOAD BIM_ROMS_Topo.dll (o el instalador) → pestaña y menú "BIM_ROMS_UTILIDADES".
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
        // TOPOPOLIG, POLIG y BOWDITCH abren la ventana con vista previa; con guion (-TOPOPOLIG...) trabajan en la línea de comandos.
        private const CommandFlags Ventana_ = CommandFlags.Session;
        [CommandMethod("BIM_ROMS_TOPO", "TOPOPOLIG", Ventana_)] public static void TopoPolig() => Ejecutar("TOPOPOLIG", () => frmPoligonalEstilos.Mostrar(ModoPoligonal.Suite));
        [CommandMethod("BIM_ROMS_TOPO", "POLIG", Ventana_)] public static void Polig() => Ejecutar("POLIG", () => frmPoligonalEstilos.Mostrar(ModoPoligonal.Acotar));
        [CommandMethod("BIM_ROMS_TOPO", "BOWDITCH", Ventana_)] public static void Bowditch() => Ejecutar("BOWDITCH", () => frmPoligonalEstilos.Mostrar(ModoPoligonal.Compensar));
        [CommandMethod("BIM_ROMS_TOPO", "-TOPOPOLIG", Normal)] public static void TopoPoligL() => Ejecutar("-TOPOPOLIG", () => modPoligonal.Ejecutar(true));
        [CommandMethod("BIM_ROMS_TOPO", "-POLIG", Normal)] public static void PoligL() => Ejecutar("-POLIG", () => modPoligonal.Ejecutar(false));
        [CommandMethod("BIM_ROMS_TOPO", "-BOWDITCH", Normal)] public static void BowditchL() => Ejecutar("-BOWDITCH", modReplanteo.Bowditch);
        [CommandMethod("BIM_ROMS_TOPO", "BR_TOPOREAP", Normal)] public static void Reaplicar() => Ejecutar("BR_TOPOREAP", modEstiloPoligonal.Reaplicar);
        [CommandMethod("BIM_ROMS_TOPO", "BR_TOPOTOMAR", Normal)] public static void Tomar() => Ejecutar("BR_TOPOTOMAR", modEstiloPoligonal.Tomar);
        [CommandMethod("BIM_ROMS_TOPO", "BR_COMPDIB", Normal)] public static void CompDib() => Ejecutar("BR_COMPDIB", modEstiloPoligonal.DibujarCompensacion);
        [CommandMethod("BIM_ROMS_TOPO", "BR_ESTILOS", Ventana_)] public static void Estilos() => Ejecutar("BR_ESTILOS", () => frmPoligonalEstilos.Mostrar(ModoPoligonal.Suite));
        [CommandMethod("BIM_ROMS_TOPO", "TRAZAPOL", Normal)] public static void TrazaPol() => Ejecutar("TRAZAPOL", modPoligonal.Trazar);
        [CommandMethod("BIM_ROMS_TOPO", "ACOTACURVA", Normal)] public static void AcotaCurva() => Ejecutar("ACOTACURVA", modPoligonal.AcotarCurvas);
        [CommandMethod("BIM_ROMS_TOPO", "REPLANTEO", Normal)] public static void Replanteo() => Ejecutar("REPLANTEO", modReplanteo.Replanteo);

        // ---------------------- 2. Cartografía y láminas ISO ----------------------
        [CommandMethod("BIM_ROMS_TOPO", "GRILLAUTM", Normal)] public static void GrillaUtm() => Ejecutar("GRILLAUTM", modCartografia.GrillaUtm);
        [CommandMethod("BIM_ROMS_TOPO", "NORTESC", Normal)] public static void NorteEsc() => Ejecutar("NORTESC", modCartografia.NorteYEscala);
        [CommandMethod("BIM_ROMS_TOPO", "LEYENDA", Normal)] public static void Leyenda() => Ejecutar("LEYENDA", modCartografia.Leyenda);
        [CommandMethod("BIM_ROMS_TOPO", "MEMBRETE", Normal)] public static void Membrete() => Ejecutar("MEMBRETE", modCartografia.Membrete);
        [CommandMethod("BIM_ROMS_TOPO", "AUTOLAYOUT", CommandFlags.Modal | CommandFlags.NoBlockEditor)] public static void AutoLayout() => Ejecutar("AUTOLAYOUT", modCartografia.AutoLayout);
        [CommandMethod("BIM_ROMS_TOPO", "PLANOPERIMETRICO", Ventana_)] public static void PlanoPerimetrico() => Ejecutar("PLANOPERIMETRICO", frmPlanoPerimetrico.Mostrar);
        [CommandMethod("BIM_ROMS_TOPO", "BR_PLANOPER", Ventana_)] public static void PlanoPer() => Ejecutar("PLANOPERIMETRICO", frmPlanoPerimetrico.Mostrar);
        // Comandos que lanza la ventana del plano perimétrico
        [CommandMethod("BIM_ROMS_TOPO", "BR_PLANO_SEL", Normal)] public static void PlanoSel() => Ejecutar("BR_PLANO_SEL", modPlanoPerimetrico.Seleccionar);
        [CommandMethod("BIM_ROMS_TOPO", "BR_PLANO_APLICAR", Normal)] public static void PlanoAplicar() => Ejecutar("BR_PLANO_APLICAR", () => { modPlanoPerimetrico.Aplicar(); frmPlanoPerimetrico.Instancia?.Refrescar(); });
        [CommandMethod("BIM_ROMS_TOPO", "BR_PLANO_GENERAR", CommandFlags.Modal | CommandFlags.NoBlockEditor | CommandFlags.UsePickSet)] public static void PlanoGenerar() => Ejecutar("BR_PLANO_GENERAR", () => { modPlanoPerimetrico.Generar(); frmPlanoPerimetrico.Instancia?.Refrescar(); });
        // Lámina automática: seleccionar predios (o una capa) y generar todas sus láminas con las opciones guardadas
        [CommandMethod("BIM_ROMS_TOPO", "LAMINAAUTO", CommandFlags.Modal | CommandFlags.NoBlockEditor | CommandFlags.UsePickSet)] public static void LaminaAuto() => Ejecutar("LAMINAAUTO", modPlanoPerimetrico.Generar);
        // Láminas de carretera: seleccionar el eje (polilínea o alineamiento) y generar las láminas de planta
        [CommandMethod("BIM_ROMS_TOPO", "LAMINAVIAL", CommandFlags.Modal | CommandFlags.NoBlockEditor)] public static void LaminaVial() => Ejecutar("LAMINAVIAL", modPlanoPerimetrico.GenerarVial);
        [CommandMethod("BIM_ROMS_TOPO", "BR_LAMVIAL", CommandFlags.Modal | CommandFlags.NoBlockEditor)] public static void BrLamVial() => Ejecutar("LAMINAVIAL", modPlanoPerimetrico.GenerarVial);
        [CommandMethod("BIM_ROMS_TOPO", "BR_LAMINAS", CommandFlags.Modal | CommandFlags.NoBlockEditor | CommandFlags.UsePickSet)] public static void BrLaminas() => Ejecutar("LAMINAAUTO", modPlanoPerimetrico.Generar);
        [CommandMethod("BIM_ROMS_TOPO", "BR_PLANO_CENTROIDE", Normal)] public static void PlanoCentroide() => Ejecutar("BR_PLANO_CENTROIDE", modPlanoPerimetrico.Centroide);
        [CommandMethod("BIM_ROMS_TOPO", "BR_PLANO_LEYENDA", Normal)] public static void PlanoLeyenda() => Ejecutar("BR_PLANO_LEYENDA", modPlanoPerimetrico.Leyenda);

        // ---------------------- 3. GNSS, Google Earth y memorias ----------------------
        [CommandMethod("BIM_ROMS_TOPO", "IMPORTCSV", Normal)] public static void ImportCsv() => Ejecutar("IMPORTCSV", modGnss.ImportarCsv);
        [CommandMethod("BIM_ROMS_TOPO", "EXPORTGNSS", Normal)] public static void ExportGnss() => Ejecutar("EXPORTGNSS", modGnss.ExportarGnss);
        [CommandMethod("BIM_ROMS_TOPO", "EXPORTKML", Normal)] public static void ExportKml() => Ejecutar("EXPORTKML", modGnss.ExportarKml);
        [CommandMethod("BIM_ROMS_TOPO", "MEMORIAWORD", Normal)] public static void MemoriaWord() => Ejecutar("MEMORIAWORD", modGnss.MemoriaWord);
        [CommandMethod("BIM_ROMS_TOPO", "MEMORIACALCULO", Normal)] public static void MemoriaCalculo() => Ejecutar("MEMORIACALCULO", modGnss.MemoriaCalculo);

        // ---------------------- 4. Poligonal ROMS (suite VBA integrada) ----------------------
        private const CommandFlags Vba = CommandFlags.Modal | CommandFlags.NoBlockEditor;
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLIGONA", Vba)] public static void PolForm() => Ejecutar("BR_POLIGONA", () => modPoligonaVba.Ejecutar("POLIROMS"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLDIB", Vba)] public static void PolDib() => Ejecutar("BR_POLDIB", () => modPoligonaVba.Ejecutar("POL_DIBUJAR"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLREAP", Vba)] public static void PolReap() => Ejecutar("BR_POLREAP", () => modPoligonaVba.Ejecutar("POL_REAPLICAR"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLBOR", Vba)] public static void PolBor() => Ejecutar("BR_POLBOR", () => modPoligonaVba.Ejecutar("POL_BORRAR"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLRES", Vba)] public static void PolRes() => Ejecutar("BR_POLRES", () => modPoligonaVba.Ejecutar("POL_RESUMEN"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLCUADRO", Vba)] public static void PolCuadro() => Ejecutar("BR_POLCUADRO", () => modPoligonaVba.Ejecutar("POL_CUADRO"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLLAM", Vba)] public static void PolLam() => Ejecutar("BR_POLLAM", () => modPoligonaVba.Ejecutar("POL_LAMINA"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLXLS", Vba)] public static void PolXls() => Ejecutar("BR_POLXLS", () => modPoligonaVba.Ejecutar("POL_EXCEL"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLCSV", Vba)] public static void PolCsv() => Ejecutar("BR_POLCSV", () => modPoligonaVba.Ejecutar("POL_CSV"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLMEM", Vba)] public static void PolMem() => Ejecutar("BR_POLMEM", () => modPoligonaVba.Ejecutar("POL_MEMORIA"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLINF", Vba)] public static void PolInf() => Ejecutar("BR_POLINF", () => modPoligonaVba.Ejecutar("POL_INFORME"));
        [CommandMethod("BIM_ROMS_TOPO", "BR_POLREINST", Vba)] public static void PolReinst() => Ejecutar("BR_POLREINST", modPoligonaVba.Reinstalar);

        // ---------------------- Ventana, licencia y cinta ----------------------
        [CommandMethod("BIM_ROMS_TOPO", "BR_TOPO", CommandFlags.Session)]
        public static void Ventana() => AbrirVentana(0);

        [CommandMethod("BIM_ROMS_TOPO", "BIM_ROMS_UTILIDADES", CommandFlags.Session)]
        public static void VentanaUtilidades() => AbrirVentana(0);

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

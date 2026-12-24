// =====================================================================================
//  Pestaña de cinta "BIM_ROMS_UTILIDADES" y menú desplegable "BIM_ROMS_UTILIDADES"
//  (AutoCAD y Civil 3D 2024-2027). Submenús iguales al menú original:
//    1. Poligonales, Curvas y Replanteo · 2. Cartografía y Láminas ISO · 3. GNSS, Google Earth y Memorias Word
// =====================================================================================
using System;
using System.Linq;
using Autodesk.Windows;
using VialPeru.Plugin.Core;
using VialPeru.Plugin.Topo;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using WOrientation = System.Windows.Controls.Orientation;

namespace VialPeru.Plugin.UI
{
    public static class CintaTopo
    {
        public const string IdTab = "BIM_ROMS_TOPO_TAB";
        private const string cancelar = "\u0003\u0003";
        private static bool _iniciado;
        private static readonly Manejador Clic = new Manejador();

        public static void Inicializar()
        {
            if (_iniciado) return;
            _iniciado = true;
            AcApp.Idle += AlPrimerIdle;
            AcApp.SystemVariableChanged += (s, e) =>
            {
                if (string.Equals(e.Name, "WSCURRENT", StringComparison.OrdinalIgnoreCase)) AcApp.Idle += AlPrimerIdle;
            };
        }

        private static void AlPrimerIdle(object sender, EventArgs e)
        {
            AcApp.Idle -= AlPrimerIdle;
            if (ComponentManager.Ribbon == null) ComponentManager.ItemInitialized += AlCrearseCinta;
            else Crear();
        }

        private static void AlCrearseCinta(object sender, RibbonItemEventArgs e)
        {
            if (ComponentManager.Ribbon == null) return;
            ComponentManager.ItemInitialized -= AlCrearseCinta;
            Crear();
        }

        public static void Crear()
        {
            try { CrearCinta(); } catch (Exception ex) { Log.Error("Cinta " + CatalogoTopo.Nombre, ex); }
            try { CrearMenu(); } catch (Exception ex) { Log.Error("Menú " + CatalogoTopo.Nombre, ex); }
        }

        /// <summary>Ejecuta un comando en el dibujo activo (cancela el que esté en curso).</summary>
        public static void Enviar(string comando)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            doc.SendStringToExecute(cancelar + "_" + comando + " ", true, false, true);
        }

        private static void CrearCinta()
        {
            var cinta = ComponentManager.Ribbon;
            if (cinta == null) return;
            foreach (var viejo in cinta.Tabs.Where(t => t.Id == IdTab).ToList()) cinta.Tabs.Remove(viejo);
            var tab = new RibbonTab { Title = CatalogoTopo.Nombre, Id = IdTab, Name = CatalogoTopo.Nombre };

            // Panel de la aplicación
            var oscuro = System.Drawing.Color.FromArgb(15, 23, 42);
            var lima = Tema.Modulos[Tema.Modulos.Length - 1].Acento;
            var ps = new RibbonPanelSource { Title = "BIM_ROMS" };
            ps.Items.Add(Boton("Opciones\nTopografía", "BR_TOPO", "Ventana BIM_ROMS_UTILIDADES: opciones, colores, capas y todos los comandos. Comando: BR_TOPO",
                               lima, "BR", true));
            var fila = new RibbonRowPanel();
            fila.Items.Add(Boton("Licencia BIM_ROMS", "BIM_ROMS_LICENCIA", "Activa o renueva la licencia (la clave no se muestra).", oscuro, "L", false));
            fila.Items.Add(new RibbonRowBreak());
            fila.Items.Add(Boton("Recrear cinta y menú", "BR_TOPO_CINTA", "Vuelve a crear esta pestaña y el menú. Comando: BR_TOPO_CINTA", oscuro, "↻", false));
            ps.Items.Add(fila);
            tab.Panels.Add(new RibbonPanel { Source = ps });

            foreach (var g in CatalogoTopo.Grupos)
            {
                var color = Tema.ModulosTopo[g.Indice - 1].Acento;
                var src = new RibbonPanelSource { Title = $"{g.Indice}. {g.Titulo}" };
                foreach (var c in g.Comandos)
                    src.Items.Add(Boton(c.Corto, c.Comando, $"{c.Texto}\n{c.Ayuda}\nComando: {c.Comando}", color, IconoDe(c.Comando), true));
                tab.Panels.Add(new RibbonPanel { Source = src });
            }
            cinta.Tabs.Add(tab);
        }

        private static string IconoDe(string comando)
            => comando.StartsWith("BR_POL", StringComparison.OrdinalIgnoreCase) && comando.Length >= 8 ? comando.Substring(6, 2)
             : comando.StartsWith("BR_TOPO", StringComparison.OrdinalIgnoreCase) && comando.Length >= 9 ? comando.Substring(7, 2)
             : comando.Substring(0, 2);

        private static RibbonButton Boton(string texto, string comando, string ayuda, System.Drawing.Color color, string icono, bool grande)
            => new RibbonButton
            {
                Text = texto,
                Id = IdTab + "_" + comando,
                ShowText = true,
                ShowImage = true,
                Size = grande ? RibbonItemSize.Large : RibbonItemSize.Standard,
                Orientation = grande ? WOrientation.Vertical : WOrientation.Horizontal,
                LargeImage = IconosCinta.Crear(color, icono, 32),
                Image = IconosCinta.Crear(color, icono, 16),
                ToolTip = ayuda,
                CommandParameter = comando,
                CommandHandler = Clic,
            };

        private sealed class Manejador : System.Windows.Input.ICommand
        {
            public event EventHandler CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object parameter) => true;
            public void Execute(object parameter)
            {
                if (parameter is RibbonCommandItem item && item.CommandParameter is string c) Enviar(c);
            }
        }

        // =====================================================================
        //  Menú desplegable (barra de menús, MENUBAR = 1)
        // =====================================================================
        private static void CrearMenu()
        {
            dynamic acad = AcApp.AcadApplication;
            dynamic grupos = acad.MenuGroups;
            if ((int)grupos.Count == 0) return;
            dynamic menus = grupos.Item(0).Menus;
            dynamic menu = null;
            for (int i = 0; i < (int)menus.Count; i++)
            {
                dynamic pm = menus.Item(i);
                if (string.Equals((string)pm.NameNoMnemonic, CatalogoTopo.Nombre, StringComparison.OrdinalIgnoreCase)) { menu = pm; break; }
            }
            for (int i = 0; i < (int)menus.Count; i++)   // menú con el nombre anterior
            {
                dynamic pm = menus.Item(i);
                if (string.Equals((string)pm.NameNoMnemonic, "BIM_ROMS Topografía", StringComparison.OrdinalIgnoreCase) && (bool)pm.OnMenuBar)
                    try { pm.RemoveFromMenuBar(); } catch { }
            }
            if (menu == null) menu = menus.Add(CatalogoTopo.Nombre);
            else for (int i = (int)menu.Count - 1; i >= 0; i--) menu.Item(i).Delete();

            foreach (var g in CatalogoTopo.Grupos)
            {
                dynamic sub = menu.AddSubMenu((int)menu.Count, $"&{g.Indice}. {g.Titulo}");
                foreach (var c in g.Comandos) sub.AddMenuItem((int)sub.Count, c.TextoMenu, cancelar + "_" + c.Comando + " ");
            }
            menu.AddSeparator((int)menu.Count);
            menu.AddMenuItem((int)menu.Count, "Opciones, colores y capas (BR_TOPO)", cancelar + "_BR_TOPO ");
            menu.AddMenuItem((int)menu.Count, "Licencia BIM_ROMS…", cancelar + "_BIM_ROMS_LICENCIA ");
            menu.AddMenuItem((int)menu.Count, "Recrear cinta y menú", cancelar + "_BR_TOPO_CINTA ");
            if (!(bool)menu.OnMenuBar) menu.InsertInMenuBar((int)acad.MenuBar.Count);
        }
    }
}

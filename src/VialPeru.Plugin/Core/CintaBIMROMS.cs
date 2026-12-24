// =====================================================================================
//  Pestaña de cinta "BIM_ROMS_CARRETERAS" y menú desplegable "BIM_ROMS_CARRETERAS" para Civil 3D
//  - Se crean solos al cargar el plugin (y otra vez si se cambia de espacio de trabajo).
//  - Panel "Aplicación": abrir la ventana completa, licencia y recrear la cinta.
//  - Un panel por módulo (0 a 9): abrir su pestaña, acciones destacadas y una lista
//    desplegable con TODAS las acciones del módulo.
//  - Menú en la barra de menús (MENUBAR = 1) con un submenú por módulo, igual a la cinta.
//  Cada acción pulsa el botón correspondiente del formulario (mismos datos y opciones).
// =====================================================================================
using System;
using System.Globalization;
using System.Linq;
using Autodesk.Windows;
using VialPeru.Plugin.UI;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using ImageSource = System.Windows.Media.ImageSource;
using WOrientation = System.Windows.Controls.Orientation;

namespace VialPeru.Plugin.Core
{
    internal static class CintaBIMROMS
    {
        public const string IdTab = "BIM_ROMS_C3D_TAB";
        public const string NombreMenu = "BIM_ROMS_CARRETERAS";
        private static bool _iniciado;
        private static readonly ManejadorCinta Manejador = new ManejadorCinta();

        /// <summary>Se llama al cargar el plugin: crea la cinta y el menú en cuanto Civil 3D esté listo.</summary>
        public static void Inicializar()
        {
            if (_iniciado) return;
            _iniciado = true;
            AcApp.Idle += AlPrimerIdle;
            // Al cambiar de espacio de trabajo Civil 3D reconstruye la cinta y el menú: se vuelven a agregar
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

        /// <summary>Crea (o vuelve a crear) la pestaña de cinta y el menú desplegable.</summary>
        public static void Crear()
        {
            try { CrearCinta(); }
            catch (Exception ex) { Log.Error("Cinta BIM_ROMS_CARRETERAS", ex); }
            try { CrearMenu(); }
            catch (Exception ex) { Log.Error("Menú BIM_ROMS_CARRETERAS", ex); }
        }

        // =====================================================================
        //  Cinta (ribbon)
        // =====================================================================
        private static void CrearCinta()
        {
            var cinta = ComponentManager.Ribbon;
            if (cinta == null) return;
            foreach (var viejo in cinta.Tabs.Where(t => t.Id == IdTab).ToList()) cinta.Tabs.Remove(viejo);

            var tab = new RibbonTab { Title = "BIM_ROMS_CARRETERAS", Id = IdTab, Name = "BIM_ROMS_CARRETERAS" };
            tab.Panels.Add(PanelAplicacion());
            foreach (var m in CatalogoAcciones.Modulos) tab.Panels.Add(PanelModulo(m));
            tab.Panels.Add(PanelTopografia());
            cinta.Tabs.Add(tab);
        }

        private static RibbonPanel PanelAplicacion()
        {
            var color = System.Drawing.Color.FromArgb(15, 23, 42);
            var src = new RibbonPanelSource { Title = "BIM_ROMS", Id = IdTab + "_APP" };
            src.Items.Add(Grande("Abrir BIM_ROMS_CARRETERAS", "APP",
                "Abre la ventana completa de BIM_ROMS_CARRETERAS (módulos 0 a 9). Comando: BIM_ROMS_CARRETERAS / BRC3D",
                Icono(System.Drawing.Color.FromArgb(37, 99, 235), "BR", 32), Icono(System.Drawing.Color.FromArgb(37, 99, 235), "BR", 16)));
            var fila = new RibbonRowPanel();
            fila.Items.Add(Pequeno("Licencia BIM_ROMS", "LIC", "Activa o renueva la licencia. Comando: BIM_ROMS_LICENCIA", Icono(color, "L", 16)));
            fila.Items.Add(new RibbonRowBreak());
            fila.Items.Add(Pequeno("Ploteo de membretes", "TAB:7", "Abre la pestaña de membretes. Comando: PLOTMEMB", Icono(Tema.Modulos[7].Acento, "7", 16)));
            fila.Items.Add(new RibbonRowBreak());
            fila.Items.Add(Pequeno("Recrear cinta y menú", "CINTA", "Vuelve a crear esta pestaña y el menú. Comando: BR_CINTA", Icono(color, "↻", 16)));
            src.Items.Add(fila);
            return new RibbonPanel { Source = src };
        }

        /// <summary>Módulo 10: BIM_ROMS_UTILIDADES (los 15 comandos de BIM_ROMS_Topo en una lista desplegable).</summary>
        private static RibbonPanel PanelTopografia()
        {
            var color = Tema.Modulos[10].Acento;
            var src = new RibbonPanelSource { Title = "10 · Topografía", Id = IdTab + "_P10" };
            src.Items.Add(Grande("Topografía\nBIM_ROMS", "TOPO", "Ventana BIM_ROMS_UTILIDADES (también es su propia pestaña de cinta). Comando: BR_TOPO",
                Icono(color, "10", 32), Icono(color, "10", 16)));
            src.Items.Add(Grande("Suite\nMaestra", "CMD:TOPOPOLIG", "Suite Maestra Automática de poligonales. Comando: TOPOPOLIG",
                Icono(color, "TP", 32), Icono(color, "TP", 16)));
            var lista = new RibbonSplitButton
            {
                Text = "Comandos", ShowText = true, ShowImage = true, Size = RibbonItemSize.Large, Orientation = WOrientation.Vertical,
                LargeImage = Icono(Tema.Oscurecer(color, 0.25), "≡", 32), Image = Icono(Tema.Oscurecer(color, 0.25), "≡", 16),
                IsSplit = false, ListStyle = RibbonSplitButtonListStyle.List,
            };
            foreach (var g in Topo.CatalogoTopo.Grupos)
                foreach (var c in g.Comandos)
                    lista.Items.Add(Pequeno(c.TextoMenu, "CMD:" + c.Comando, c.Ayuda, Icono(color, g.Indice.ToString(CultureInfo.InvariantCulture), 16)));
            src.Items.Add(lista);
            return new RibbonPanel { Source = src };
        }

        private static RibbonPanel PanelModulo(ModuloBR m)
        {
            var color = Tema.Modulos[m.Indice].Acento;
            string n = m.Indice.ToString(CultureInfo.InvariantCulture);
            var src = new RibbonPanelSource { Title = $"{n} · {m.Titulo}", Id = $"{IdTab}_P{n}" };

            src.Items.Add(Grande(m.Titulo, "TAB:" + n,
                $"Abre BIM_ROMS_CARRETERAS en la pestaña {n} · {m.Titulo}. Comando: {m.Comando}",
                Icono(color, n, 32), Icono(color, n, 16)));

            // Hasta 3 acciones destacadas como botones directos
            var destacadas = m.Acciones.Where(a => a.Destacada).Take(3).ToList();
            if (destacadas.Count > 0)
            {
                var fila = new RibbonRowPanel();
                for (int i = 0; i < destacadas.Count; i++)
                {
                    if (i > 0) fila.Items.Add(new RibbonRowBreak());
                    fila.Items.Add(Accion(m, destacadas[i], color));
                }
                src.Items.Add(fila);
            }

            // Lista desplegable con todas las acciones del módulo
            var lista = new RibbonSplitButton
            {
                Text = "Todas las acciones",
                Id = $"{IdTab}_L{n}",
                ShowText = true,
                ShowImage = true,
                Size = RibbonItemSize.Large,
                Orientation = WOrientation.Vertical,
                LargeImage = Icono(Tema.Oscurecer(color, 0.25), "≡", 32),
                Image = Icono(Tema.Oscurecer(color, 0.25), "≡", 16),
                IsSplit = false,
                IsSynchronizedWithCurrentItem = false,
                ListStyle = RibbonSplitButtonListStyle.List,
            };
            foreach (var a in m.Acciones) lista.Items.Add(Accion(m, a, color));
            src.Items.Add(lista);
            return new RibbonPanel { Source = src };
        }

        private static RibbonButton Accion(ModuloBR m, AccionBR a, System.Drawing.Color color)
            => Pequeno(a.Texto, "BTN:" + a.Boton,
                $"{a.Texto}\nMódulo {m.Indice} · {m.Titulo}. Usa los datos y opciones de esa pestaña del formulario.\nComando: BR_ACCION {a.Boton}",
                Icono(color, m.Indice.ToString(CultureInfo.InvariantCulture), 16));

        private static RibbonButton Grande(string texto, string parametro, string ayuda, ImageSource img32, ImageSource img16)
            => new RibbonButton
            {
                Text = texto,
                Id = IdTab + "_" + parametro,
                ShowText = true,
                ShowImage = true,
                Size = RibbonItemSize.Large,
                Orientation = WOrientation.Vertical,
                LargeImage = img32,
                Image = img16,
                ToolTip = ayuda,
                CommandParameter = parametro,
                CommandHandler = Manejador,
            };

        private static RibbonButton Pequeno(string texto, string parametro, string ayuda, ImageSource img16)
            => new RibbonButton
            {
                Text = texto,
                Id = IdTab + "_" + parametro,
                ShowText = true,
                ShowImage = true,
                Size = RibbonItemSize.Standard,
                Orientation = WOrientation.Horizontal,
                Image = img16,
                LargeImage = img16,
                ToolTip = ayuda,
                CommandParameter = parametro,
                CommandHandler = Manejador,
            };

        private static ImageSource Icono(System.Drawing.Color c, string texto, int px) => IconosCinta.Crear(c, texto, px);

        /// <summary>Recibe los clics de la cinta (contexto de aplicación, hilo de la interfaz).</summary>
        private sealed class ManejadorCinta : System.Windows.Input.ICommand
        {
            public event EventHandler CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object parameter) => true;
            public void Execute(object parameter)
            {
                if (parameter is RibbonCommandItem item && item.CommandParameter is string p) Comandos.Despachar(p);
            }
        }

        // =====================================================================
        //  Menú desplegable en la barra de menús (como "BIM_ROMS_UTILIDADES")
        // =====================================================================
        /// <summary>Quita de la barra de menús el menú con el nombre anterior del plugin.</summary>
        internal static void QuitarMenuAntiguo(dynamic menus, string nombre)
        {
            for (int i = 0; i < (int)menus.Count; i++)
            {
                dynamic pm = menus.Item(i);
                if (string.Equals((string)pm.NameNoMnemonic, nombre, StringComparison.OrdinalIgnoreCase) && (bool)pm.OnMenuBar)
                    try { pm.RemoveFromMenuBar(); } catch { }
            }
        }

        private static void CrearMenu()
        {
            dynamic acad = AcApp.AcadApplication;
            dynamic grupos = acad.MenuGroups;
            if ((int)grupos.Count == 0) return;
            dynamic menus = grupos.Item(0).Menus;

            // Reutiliza el menú si ya existe (se vacía y se vuelve a llenar)
            dynamic menu = null;
            for (int i = 0; i < (int)menus.Count; i++)
            {
                dynamic pm = menus.Item(i);
                if (string.Equals((string)pm.NameNoMnemonic, NombreMenu, StringComparison.OrdinalIgnoreCase)) { menu = pm; break; }
            }
            QuitarMenuAntiguo(menus, "BIM_ROMS_C3D");
            if (menu == null) menu = menus.Add(NombreMenu);
            else for (int i = (int)menu.Count - 1; i >= 0; i--) menu.Item(i).Delete();

            const string cancelar = "\u0003\u0003";
            menu.AddMenuItem((int)menu.Count, "Abrir BIM_ROMS_CARRETERAS (ventana completa)", cancelar + "_BIM_ROMS_CARRETERAS ");
            menu.AddSeparator((int)menu.Count);
            foreach (var m in CatalogoAcciones.Modulos)
            {
                dynamic sub = menu.AddSubMenu((int)menu.Count, $"&{m.Indice}. {m.Titulo}");
                sub.AddMenuItem((int)sub.Count, $"Abrir pestaña {m.Indice} · {m.Titulo}", cancelar + "_" + m.Comando + " ");
                sub.AddSeparator((int)sub.Count);
                foreach (var a in m.Acciones)
                    sub.AddMenuItem((int)sub.Count, a.Texto, cancelar + "_BR_ACCION " + a.Boton + " ");
            }
            dynamic topo = menu.AddSubMenu((int)menu.Count, "&10. Topografía BIM_ROMS");
            topo.AddMenuItem((int)topo.Count, "Ventana BIM_ROMS_UTILIDADES (BR_TOPO)", cancelar + "_BR_TOPO ");
            foreach (var g in Topo.CatalogoTopo.Grupos)
            {
                topo.AddSeparator((int)topo.Count);
                foreach (var c in g.Comandos) topo.AddMenuItem((int)topo.Count, $"{g.Indice}. {c.TextoMenu}", cancelar + "_" + c.Comando + " ");
            }
            menu.AddSeparator((int)menu.Count);
            menu.AddMenuItem((int)menu.Count, "Licencia BIM_ROMS…", cancelar + "_BIM_ROMS_LICENCIA ");
            menu.AddMenuItem((int)menu.Count, "Recrear cinta y menú", cancelar + "_BR_CINTA ");

            if (!(bool)menu.OnMenuBar) menu.InsertInMenuBar((int)acad.MenuBar.Count);
        }
    }
}

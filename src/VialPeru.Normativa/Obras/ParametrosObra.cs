// =====================================================================================
//  Base de los parámetros de cada obra. Las propiedades públicas llevan [Category],
//  [DisplayName] y [Description]: la ventana las muestra en una grilla de propiedades
//  (cada cambio redibuja la vista previa) y se guardan dentro del dibujo para poder
//  seleccionar la obra, modificar un dato (p. ej. la altura de la uña) y actualizarla.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace VialPeru.Normativa.Obras
{
    public enum Lado { Derecha, Izquierda }

    public abstract class ParametrosObra
    {
        [Browsable(false)] public abstract string TipoObra { get; }

        [Category("0. Dibujo"), DisplayName("Lado / sentido"), Description("Derecha: la obra se dibuja hacia la derecha del punto de inserción. Izquierda: espejada.")]
        public Lado Sentido { get; set; } = Lado.Derecha;

        [Category("0. Dibujo"), DisplayName("Cota del punto de inserción (m)"), Description("Cota absoluta del punto donde se inserta (se lee sola si pica dentro de una vista de sección).")]
        public double CotaInsercion { get; set; } = 100.00;

        [Category("0. Dibujo"), DisplayName("Etiquetas de elementos"), Description("Dibujar textos con directriz que describen cada elemento.")]
        public bool Etiquetar { get; set; } = true;

        [Category("0. Dibujo"), DisplayName("Cotas (dimensiones)"), Description("Dibujar dimensiones de la sección.")]
        public bool Acotar { get; set; } = true;

        [Category("0. Dibujo"), DisplayName("Altura de texto (m)"), Description("Altura de los textos en unidades del dibujo.")]
        public double AlturaTexto { get; set; } = 0.15;

        [Category("0. Dibujo"), DisplayName("Título del detalle"), Description("Texto del título que se dibuja bajo la sección.")]
        public string TituloDetalle { get; set; } = "";

        /// <summary>Genera la geometría, los cálculos y los metrados.</summary>
        public DibujoObra Generar()
        {
            var d = Construir();
            if (!string.IsNullOrWhiteSpace(TituloDetalle)) d.Titulo = TituloDetalle;
            if (Sentido == Lado.Izquierda) d.Espejar();
            return d;
        }

        protected abstract DibujoObra Construir();

        /// <summary>Cota absoluta de una Y local.</summary>
        protected string C(double yLocal) => Fmt.Cota(CotaInsercion + yLocal);

        // ---------------------------------------------------------------- persistencia
        static IEnumerable<PropertyInfo> Props(Type t) =>
            t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.CanWrite);

        /// <summary>Serializa como "Tipo;Prop=Valor;Prop=Valor" (texto invariable, sin dependencias).</summary>
        public string Serializar()
        {
            var partes = new List<string> { "TIPO=" + TipoObra };
            foreach (var p in Props(GetType()))
            {
                object v = p.GetValue(this, null);
                string s = v is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : v?.ToString() ?? "";
                partes.Add(p.Name + "=" + Uri.EscapeDataString(s));
            }
            return string.Join(";", partes);
        }

        public void Cargar(string texto)
        {
            var props = Props(GetType()).ToDictionary(p => p.Name);
            foreach (var par in (texto ?? "").Split(';'))
            {
                int i = par.IndexOf('=');
                if (i <= 0 || !props.TryGetValue(par.Substring(0, i), out var p)) continue;
                string s = Uri.UnescapeDataString(par.Substring(i + 1));
                try
                {
                    var t = p.PropertyType;
                    object v = t.IsEnum ? Enum.Parse(t, s) : t == typeof(string) ? s : Convert.ChangeType(s, t, CultureInfo.InvariantCulture);
                    p.SetValue(this, v, null);
                }
                catch { /* valor antiguo o inválido: se conserva el actual */ }
            }
        }

        public static string TipoDe(string texto)
        {
            var p = (texto ?? "").Split(';').FirstOrDefault(x => x.StartsWith("TIPO="));
            return p?.Substring(5) ?? "";
        }

        public static ParametrosObra Crear(string tipo)
        {
            switch (tipo)
            {
                case "CANAL": return new ParametrosCanal();
                case "GAVION": return new ParametrosGavion();
                case "DIQUE": return new ParametrosDique();
                case "MURO": return new ParametrosMuro();
                default: return null;
            }
        }

        public static ParametrosObra Deserializar(string texto)
        {
            var o = Crear(TipoDe(texto));
            o?.Cargar(texto);
            return o;
        }

        public ParametrosObra Clonar() => Deserializar(Serializar());
    }

    /// <summary>Lista desplegable de geotextiles para la grilla de propiedades (incluye los agregados a mano).</summary>
    public sealed class ListaGeotextiles : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext c) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext c) => false;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext c) => new StandardValuesCollection(Geotextiles.Lista.Select(g => g.Nombre).ToList());
    }
}

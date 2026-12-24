// =====================================================================================
//  Estilo de dibujo de cada material: capa, color ACI, achurado (patrón y escala), descripción.
//  El usuario puede cambiar la tabla (se guarda en %APPDATA%\BIM_ROMS\obras_materiales.cfg).
//  Catálogo de geotextiles editable (se pueden agregar tipos que no estén en la lista).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace VialPeru.Normativa.Obras
{
    public sealed class EstiloMaterial
    {
        public Material Material;
        public string Capa, Patron, Descripcion;
        public short Color;
        public double Escala, Angulo;
        /// <summary>Color de relleno para la vista previa (R,G,B).</summary>
        public int R, G, B;
        public double Grosor;   // grosor de línea (mm) para polilíneas abiertas (geotextil, acero)

        public EstiloMaterial(Material m, string capa, short color, string patron, double escala, string desc, int r, int g, int b, double angulo = 0, double grosor = 0)
        { Material = m; Capa = capa; Color = color; Patron = patron; Escala = escala; Descripcion = desc; R = r; G = g; B = b; Angulo = angulo; Grosor = grosor; }
    }

    public static class Materiales
    {
        static readonly Dictionary<Material, EstiloMaterial> _tabla = PorDefecto().ToDictionary(e => e.Material);

        public static IEnumerable<EstiloMaterial> PorDefecto() => new[]
        {
            new EstiloMaterial(Material.ConcretoArmado,   "BR-OBRA-CONCRETO-ARMADO", 8,  "AR-CONC", 0.010, "Concreto armado f'c=210 kg/cm²", 190, 190, 190),
            new EstiloMaterial(Material.ConcretoCiclopeo, "BR-OBRA-CONCRETO-CICLOPEO", 9, "AR-CONC", 0.020, "Concreto ciclópeo f'c=175 kg/cm² + 30% P.G.", 205, 200, 185),
            new EstiloMaterial(Material.ConcretoSimple,   "BR-OBRA-CONCRETO-SIMPLE", 252, "AR-CONC", 0.012, "Concreto simple f'c=175 kg/cm²", 200, 200, 200),
            new EstiloMaterial(Material.Solado,           "BR-OBRA-SOLADO",   253, "AR-SAND", 0.010, "Solado e=0.10 m, C:H 1:12", 215, 215, 205),
            new EstiloMaterial(Material.Mamposteria,      "BR-OBRA-MAMPOSTERIA", 33, "AR-RSHKE", 0.006, "Mampostería de piedra asentada con C:A 1:4", 196, 170, 140),
            new EstiloMaterial(Material.Enrocado,         "BR-OBRA-ENROCADO-TALUD", 31, "GRAVEL", 0.060, "Enrocado en talud (roca seleccionada D50)", 150, 140, 125),
            new EstiloMaterial(Material.EnrocadoUna,      "BR-OBRA-ENROCADO-UNA", 32, "GRAVEL", 0.080, "Enrocado en uña (roca de mayor tamaño)", 125, 115, 100),
            new EstiloMaterial(Material.Grava,            "BR-OBRA-GRAVA", 41, "AR-SAND", 0.012, "Filtro de grava (3/4\" – 2\")", 210, 190, 140),
            new EstiloMaterial(Material.Arena,            "BR-OBRA-ARENA", 51, "AR-SAND", 0.006, "Cama de arena", 235, 220, 170),
            new EstiloMaterial(Material.Gavion,           "BR-OBRA-GAVION", 30, "GRAVEL", 0.025, "Gavión caja (malla 10x12 cm, alambre Ø2.7 mm galvanizado + PVC)", 170, 150, 120),
            new EstiloMaterial(Material.ColchonReno,      "BR-OBRA-COLCHON-RENO", 40, "GRAVEL", 0.015, "Colchón Reno (malla 6x8 cm, alambre Ø2.2 mm)", 185, 165, 130),
            new EstiloMaterial(Material.RellenoCompactado,"BR-OBRA-RELLENO", 42, "EARTH", 0.030, "Relleno compactado al 95% Proctor modificado", 205, 175, 120, 45),
            new EstiloMaterial(Material.RellenoFiltrante, "BR-OBRA-RELLENO-FILTRANTE", 43, "GRAVEL", 0.010, "Material filtrante (grava drenante)", 200, 185, 150),
            new EstiloMaterial(Material.Terreno,          "BR-OBRA-TERRENO", 34, "EARTH", 0.050, "Terreno natural", 160, 130, 90, 45),
            new EstiloMaterial(Material.Agua,             "BR-OBRA-AGUA", 150, "SOLID", 1.0, "Lámina de agua", 150, 200, 240),
            new EstiloMaterial(Material.Geotextil,        "BR-OBRA-GEOTEXTIL", 5, "", 0, "Geotextil no tejido", 30, 90, 230, 0, 0.50),
            new EstiloMaterial(Material.Geomembrana,      "BR-OBRA-GEOMEMBRANA", 6, "", 0, "Geomembrana HDPE e=1.5 mm", 120, 40, 160, 0, 0.50),
            new EstiloMaterial(Material.Acero,            "BR-OBRA-ACERO", 1, "", 0, "Acero de refuerzo fy=4200 kg/cm²", 220, 40, 40, 0, 0.35),
            new EstiloMaterial(Material.Tuberia,          "BR-OBRA-TUBERIA", 4, "", 0, "Tubería", 60, 160, 160, 0, 0.30),
            new EstiloMaterial(Material.Excavacion,       "BR-OBRA-EXCAVACION", 8, "", 0, "Línea de excavación", 120, 120, 120),
            new EstiloMaterial(Material.Ninguno,          "BR-OBRA-LINEAS", 7, "", 0, "", 60, 60, 60),
        };

        public static EstiloMaterial De(Material m) => _tabla.TryGetValue(m, out var e) ? e : _tabla[Material.Ninguno];
        public static IEnumerable<EstiloMaterial> Todos => _tabla.Values.OrderBy(e => e.Material.ToString());

        // ---------- persistencia simple: Material|Capa|Color|Patron|Escala|Angulo|Descripcion
        public static void Guardar(string archivo)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(archivo));
            File.WriteAllLines(archivo, _tabla.Values.Select(e => string.Join("|", e.Material, e.Capa, e.Color, e.Patron,
                e.Escala.ToString(CultureInfo.InvariantCulture), e.Angulo.ToString(CultureInfo.InvariantCulture), e.Descripcion)));
        }

        public static void Cargar(string archivo)
        {
            if (!File.Exists(archivo)) return;
            foreach (var l in File.ReadAllLines(archivo))
            {
                var c = l.Split('|');
                if (c.Length < 7 || !Enum.TryParse(c[0], out Material m) || !_tabla.TryGetValue(m, out var e)) continue;
                e.Capa = c[1];
                if (short.TryParse(c[2], out var col)) e.Color = col;
                e.Patron = c[3];
                if (double.TryParse(c[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var esc)) e.Escala = esc;
                if (double.TryParse(c[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var ang)) e.Angulo = ang;
                e.Descripcion = string.Join("|", c.Skip(6));
            }
        }
    }

    /// <summary>Tipo de geotextil (catálogo editable).</summary>
    public sealed class TipoGeotextil
    {
        public string Nombre, Tipo; public double Gramaje, ResistenciaTraccion; public string Uso;
        public TipoGeotextil(string nombre, string tipo, double gramaje, double resistencia, string uso)
        { Nombre = nombre; Tipo = tipo; Gramaje = gramaje; ResistenciaTraccion = resistencia; Uso = uso; }
        public string Descripcion => $"Geotextil {Tipo} {Nombre} ({Gramaje:0} g/m², {ResistenciaTraccion:0.#} kN/m) – {Uso}";
        public override string ToString() => Nombre;
    }

    public static class Geotextiles
    {
        static readonly List<TipoGeotextil> _lista = PorDefecto();

        static List<TipoGeotextil> PorDefecto() => new List<TipoGeotextil>
        {
            new TipoGeotextil("NT 1600", "no tejido", 150, 9, "separación"),
            new TipoGeotextil("NT 2000", "no tejido", 200, 11, "separación y filtración"),
            new TipoGeotextil("NT 2500", "no tejido", 250, 14, "filtración bajo enrocado"),
            new TipoGeotextil("NT 3000", "no tejido", 300, 17, "filtración bajo enrocado pesado"),
            new TipoGeotextil("NT 4000", "no tejido", 400, 22, "protección de geomembrana"),
            new TipoGeotextil("T 2400", "tejido", 200, 40, "refuerzo y separación"),
            new TipoGeotextil("T 3000", "tejido", 250, 60, "refuerzo de terraplenes"),
            new TipoGeotextil("Geocompuesto drenante", "geocompuesto", 500, 15, "drenaje en trasdós de muros"),
        };

        public static IReadOnlyList<TipoGeotextil> Lista => _lista;
        public static TipoGeotextil Buscar(string nombre) => _lista.FirstOrDefault(g => string.Equals(g.Nombre, nombre, StringComparison.OrdinalIgnoreCase)) ?? _lista[2];

        /// <summary>Agrega (o reemplaza) un geotextil que no está en la lista.</summary>
        public static TipoGeotextil Agregar(string nombre, string tipo, double gramaje, double resistencia, string uso)
        {
            if (string.IsNullOrWhiteSpace(nombre)) throw new ArgumentException("Escriba el nombre del geotextil.");
            _lista.RemoveAll(g => string.Equals(g.Nombre, nombre.Trim(), StringComparison.OrdinalIgnoreCase));
            var t = new TipoGeotextil(nombre.Trim(), string.IsNullOrWhiteSpace(tipo) ? "no tejido" : tipo.Trim(), gramaje, resistencia, uso ?? "");
            _lista.Add(t);
            return t;
        }

        public static void Guardar(string archivo)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(archivo));
            File.WriteAllLines(archivo, _lista.Select(g => string.Join("|", g.Nombre, g.Tipo, g.Gramaje.ToString(CultureInfo.InvariantCulture),
                g.ResistenciaTraccion.ToString(CultureInfo.InvariantCulture), g.Uso)));
        }

        public static void Cargar(string archivo)
        {
            if (!File.Exists(archivo)) return;
            foreach (var l in File.ReadAllLines(archivo))
            {
                var c = l.Split('|');
                if (c.Length < 5) continue;
                double.TryParse(c[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var gr);
                double.TryParse(c[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var rt);
                Agregar(c[0], c[1], gr, rt, c[4]);
            }
        }
    }
}

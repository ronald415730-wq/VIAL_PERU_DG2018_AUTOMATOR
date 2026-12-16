// =====================================================================================
//  ComandosCinta - lanza los comandos nativos de la cinta contextual "Alignment" de
//  Civil 3D con el alineamiento elegido ya preseleccionado (selección implícita).
//  Los nombres de comando son los documentados por Autodesk para Civil 3D.
// =====================================================================================
using Autodesk.AutoCAD.DatabaseServices;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.Core
{
    /// <summary>Botón de la cinta: texto visible y comando de Civil 3D que ejecuta.</summary>
    public sealed class ComandoCinta
    {
        public string Texto { get; }
        public string Comando { get; }
        public bool Preseleccionar { get; }
        public ComandoCinta(string texto, string comando, bool preseleccionar = true)
        { Texto = texto; Comando = comando; Preseleccionar = preseleccionar; }
    }

    public static class ComandosCinta
    {
        /// <summary>Comandos de la cinta contextual Alignment (paneles Labels &amp; Tables, General Tools, Modify, Analyze, Launch Pad).</summary>
        public static readonly ComandoCinta[] Alineamiento =
        {
            // Labels & Tables
            new ComandoCinta("Agregar etiquetas", "AddAlignLabels"),
            new ComandoCinta("Editar etiquetas", "EditAlignmentLabels"),
            new ComandoCinta("Tabla de segmentos", "AddAlignmentSegmentTable"),
            new ComandoCinta("Tabla de líneas", "AddAlignmentLineTable"),
            new ComandoCinta("Tabla de curvas", "AddAlignmentCurveTable"),
            new ComandoCinta("Tabla de espirales", "AddAlignmentSpiralTable"),
            new ComandoCinta("Renumerar tags", "EditAlignmentTagNumbers"),
            // General Tools
            new ComandoCinta("Consultas (Inquiry)", "ShowInquiry", false),
            new ComandoCinta("Propiedades", "PROPERTIES"),
            new ComandoCinta("Visor de objetos", "ObjectViewer"),
            new ComandoCinta("Aislar objetos", "IsolateObjects"),
            new ComandoCinta("Terminar aislamiento", "UnisolateObjects", false),
            // Modify
            new ComandoCinta("Propiedades del alineamiento", "EditAlignmentProperties"),
            new ComandoCinta("Editor de geometría", "EditAlignment"),
            new ComandoCinta("Editor de criterios de diseño", "DesignCriteriaEditor"),
            // Analyze
            new ComandoCinta("Peralte: calcular / editar", "CalcEditSuperelevation"),
            new ComandoCinta("Peralte: vista gráfica", "CreateSuperelevationView"),
            new ComandoCinta("Peralte: vista tabular", "AeccCallSETabularViewOnAlign"),
            new ComandoCinta("Distancia de visibilidad", "SightDistanceCheck"),
            new ComandoCinta("Recorrido (Drive)", "Drive"),
            new ComandoCinta("Rastreador de progresivas", "StationTrackerAll", false),
            new ComandoCinta("Rastreador: apagar", "StationTrackerOff", false),
            // Launch Pad
            new ComandoCinta("Perfil de superficie", "CreateProfileFromSurface"),
            new ComandoCinta("Vista de perfil", "CreateProfileView"),
            new ComandoCinta("Accesos directos (Data Shortcut)", "CreateDataShortcuts", false),
            new ComandoCinta("Alineamiento offset (nativo)", "CreateOffsetAlignment"),
            new ComandoCinta("Alineamiento conectado", "CreateAlignmentConnected", false),
            new ComandoCinta("Corredor", "CreateCorridor"),
        };

        /// <summary>
        /// Envía el comando a la línea de comandos. Si corresponde, primero preselecciona el objeto
        /// con (sssetfirst) para que el comando lo use sin pedirlo.
        /// </summary>
        public static void Enviar(ObjectId objeto, ComandoCinta c)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) { Log.Info("Abra un dibujo de Civil 3D primero."); return; }
            string previo = "";
            if (c.Preseleccionar && !objeto.IsNull)
                previo = $"(sssetfirst nil (ssadd (handent \"{objeto.Handle}\")))\n";
            doc.SendStringToExecute($"{previo}_.{c.Comando}\n", true, false, true);
            Log.Info($"Comando enviado: {c.Comando} ({c.Texto}).");
        }
    }
}

// =====================================================================================
//  BOWDITCH: compensación de poligonal por el método de la brújula.
//  REPLANTEO: planilla de replanteo para estación total (azimut, ángulo horizontal y distancia).
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using VialPeru.Normativa;
using VialPeru.Plugin.Core;
using static VialPeru.Plugin.Topo.AcadTopo;

namespace VialPeru.Plugin.Topo
{
    public static class modReplanteo
    {
        private static ConfigTopo C => ConfigTopo.Actual;

        // =====================================================================
        //  BOWDITCH
        // =====================================================================
        public static void Bowditch()
        {
            var ed = Ed;
            var pe = new PromptEntityOptions("\nSeleccione la poligonal medida (polilínea; p. ej. trazada con TRAZAPOL): ");
            pe.SetRejectMessage("\nDebe ser una polilínea.");
            pe.AddAllowedClass(typeof(Polyline), false);
            pe.AddAllowedClass(typeof(Polyline2d), false);
            pe.AddAllowedClass(typeof(Polyline3d), false);
            var re = ed.GetEntity(pe);
            if (re.Status != PromptStatus.OK) return;

            List<(double X, double Y)> v;
            bool cerrada;
            using (var tr = Doc.TransactionManager.StartTransaction())
                v = Vertices(tr, (Curve)tr.GetObject(re.ObjectId, OpenMode.ForRead), out cerrada);

            // Cierre: punto inicial (poligonal cerrada) o un punto de control conocido
            var po = new PromptPointOptions("\nPunto de cierre conocido (control) o [Inicio] <Inicio>: ") { AllowNone = true };
            po.Keywords.Add("Inicio");
            var rp = ed.GetPoint(po);
            if (rp.Status == PromptStatus.Cancel) return;
            (double X, double Y) cierre = rp.Status == PromptStatus.OK ? (rp.Value.X, rp.Value.Y) : v[0];
            bool alInicio = rp.Status != PromptStatus.OK;
            // Una polilínea con la propiedad "cerrada" no tiene error visible: el último tramo es solo un dibujo.
            // Para una poligonal cerrada medida, trácela ABIERTA (TRAZAPOL sin "Cerrar") hasta volver cerca del inicio.
            if (cerrada)
            {
                v.Add(v[0]);
                Log.Info("La polilínea está cerrada: su error de cierre es cero. Para compensar, use la poligonal abierta medida (TRAZAPOL sin Cerrar).");
            }
            var r = Topografia.Bowditch(v, cierre);
            string prec = double.IsInfinity(r.Precision) ? "∞ (cierre perfecto)" : "1/" + F(r.Precision, 0);
            Log.Info($"Error de cierre: ΔE = {r.ErrorX:F4} m · ΔN = {r.ErrorY:F4} m · lineal = {r.ErrorLineal:F4} m · precisión {prec} · longitud {F(r.Longitud, 3)} m");
            if (!double.IsInfinity(r.Precision) && r.Precision < C.ToleranciaCierre)
                Log.Info($"ATENCIÓN: la precisión {prec} es menor que la tolerancia 1/{F(C.ToleranciaCierre, 0)}. Revise las mediciones.");

            var nombres = Enumerable.Range(0, v.Count).Select(i => C.PrefijoVertice + (C.NumeroInicial + i)).ToArray();
            var d = new DatosTabla
            {
                Hoja = "BOWDITCH", Titulo = $"COMPENSACIÓN DE POLIGONAL - MÉTODO BOWDITCH  ({modPoligonal.Datum})",
                Cabecera = new[] { "VÉRTICE", "ESTE MEDIDO", "NORTE MEDIDO", "CORR. ΔE", "CORR. ΔN", "ESTE COMPENSADO", "NORTE COMPENSADO" },
                Colores = new short[] { 1, 8, 8, 30, 30, 3, 3 },
            };
            for (int i = 0; i < v.Count; i++)
                d.Filas.Add(new[] { nombres[i], Fx(v[i].X, 3), Fx(v[i].Y, 3), Fx(r.Correcciones[i].dX, 4), Fx(r.Correcciones[i].dY, 4), Fx(r.Compensados[i].X, 3), Fx(r.Compensados[i].Y, 3) });
            d.Pies.Add($"ERROR ΔE = {r.ErrorX:F4} m  ·  ΔN = {r.ErrorY:F4} m  ·  LINEAL = {r.ErrorLineal:F4} m");
            d.Pies.Add($"LONGITUD = {F(r.Longitud, 3)} m  ·  PRECISIÓN = {prec}  ·  TOLERANCIA 1/{F(C.ToleranciaCierre, 0)}");

            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var ms = Modelo(tr);
                var pl = new Polyline();
                var comp = r.Compensados.ToList();
                bool cerrar = alInicio && comp.Count > 3;
                if (cerrar) comp.RemoveAt(comp.Count - 1);     // el último coincide con el primero
                for (int i = 0; i < comp.Count; i++) pl.AddVertexAt(i, new Point2d(comp[i].X, comp[i].Y), 0, 0, 0);
                pl.Closed = cerrar;
                Agregar(tr, ms, pl, "BR-TOPO-COMPENSADA");
                pl.LineWeight = LineWeight.LineWeight035;
                tr.Commit();
            }
            Log.Info("Poligonal compensada dibujada en la capa BR-TOPO-COMPENSADA (puede acotarla con TOPOPOLIG o POLIG).");

            var rt = ed.GetPoint(new PromptPointOptions("\nPunto de inserción del cuadro de compensación <omitir>: ") { AllowNone = true });
            if (rt.Status == PromptStatus.OK)
                using (var tr = Doc.TransactionManager.StartTransaction()) { DibujarTabla(tr, Modelo(tr), d, rt.Value, C.AlturaTextoTabla); tr.Commit(); }
            if (C.ExportarExcel)
            {
                string ruta = RutaSalida("Bowditch", "xlsx");
                Excel(ruta, new[] { d });
                Log.Info("Excel: " + ruta);
                if (C.AbrirExcel) Abrir(ruta);
            }
        }

        // =====================================================================
        //  REPLANTEO
        // =====================================================================
        public static void Replanteo()
        {
            var ed = Ed;
            var re = ed.GetPoint("\nPunto de ESTACIÓN (donde se instala la estación total): ");
            if (re.Status != PromptStatus.OK) return;
            var po = new PromptPointOptions("\nPunto de VISTA ATRÁS (referencia) o [Norte] <Norte>: ") { AllowNone = true, BasePoint = re.Value, UseBasePoint = true };
            po.Keywords.Add("Norte");
            var rv = ed.GetPoint(po);
            if (rv.Status == PromptStatus.Cancel) return;
            var est = (re.Value.X, re.Value.Y);
            double azAtras = rv.Status == PromptStatus.OK ? Topografia.Azimut(est, (rv.Value.X, rv.Value.Y)) : 0;
            string refTxt = rv.Status == PromptStatus.OK ? $"V. ATRÁS E {Fx(rv.Value.X, 3)} N {Fx(rv.Value.Y, 3)} (Az {Topografia.GMS(azAtras)})" : "REFERENCIA: NORTE (Az 0°)";

            var ids = Seleccionar("\nSeleccione los puntos a replantear (puntos COGO, puntos, polilíneas, bloques o círculos): ",
                                  "AECC_COGO_POINT,POINT,LWPOLYLINE,POLYLINE,INSERT,CIRCLE");
            if (ids.Length == 0) return;
            List<PuntoTopo> pts;
            using (var tr = Doc.TransactionManager.StartTransaction()) pts = AcadTopo.Puntos(tr, ids);
            if (pts.Count == 0) { Log.Info("No se encontraron puntos en la selección."); return; }

            var d = new DatosTabla
            {
                Hoja = "REPLANTEO",
                Titulo = $"PLANILLA DE REPLANTEO - ESTACIÓN E {Fx(est.Item1, 3)} N {Fx(est.Item2, 3)}  ·  {refTxt}",
                Cabecera = new[] { "PUNTO", "DESCRIPCIÓN", "ESTE (X)", "NORTE (Y)", "COTA (Z)", "AZIMUT", "ÁNG. HORIZONTAL", "DISTANCIA (m)" },
                Colores = new short[] { 1, 7, 5, 5, 3, 4, 6, 2 },
            };
            foreach (var p in pts)
            {
                double az = Topografia.Azimut(est, (p.X, p.Y));
                double hz = Topografia.Normalizar360(az - azAtras);
                double dist = Topografia.Distancia(est, (p.X, p.Y));
                d.Filas.Add(new[] { p.Nombre, p.Descripcion, Fx(p.X, 3), Fx(p.Y, 3), Fx(p.Z, 3),
                    Topografia.GMS(az, C.DecimalesSegundos), Topografia.GMS(hz, C.DecimalesSegundos), Fx(dist, 3) });
            }
            d.Pies.Add($"{pts.Count} puntos  ·  Ángulo horizontal medido en sentido horario desde la vista atrás  ·  {modPoligonal.Datum}");

            using (var tr = Doc.TransactionManager.StartTransaction())
            {
                var ms = Modelo(tr);
                var arial = Arial(tr);
                Agregar(tr, ms, new Circle(re.Value, Vector3d.ZAxis, C.RadioVertice * 1.5), "BR-TOPO-REPLANTEO");
                Texto(tr, ms, "EST", new Point3d(re.Value.X, re.Value.Y + C.AlturaTexto * 1.5, 0), C.AlturaTexto, arial, "BR-TOPO-REPLANTEO");
                if (C.RadialesReplanteo)
                    foreach (var p in pts) Agregar(tr, ms, new Line(new Point3d(est.Item1, est.Item2, 0), new Point3d(p.X, p.Y, 0)), "BR-TOPO-REPLANTEO");
                tr.Commit();
            }
            var rt = ed.GetPoint(new PromptPointOptions("\nPunto de inserción de la planilla <omitir>: ") { AllowNone = true });
            if (rt.Status == PromptStatus.OK)
                using (var tr = Doc.TransactionManager.StartTransaction()) { DibujarTabla(tr, Modelo(tr), d, rt.Value, C.AlturaTextoTabla); tr.Commit(); }
            if (C.ExportarExcel)
            {
                string ruta = RutaSalida("Replanteo", "xlsx");
                Excel(ruta, new[] { d });
                Log.Info("Planilla de replanteo en Excel: " + ruta);
                if (C.AbrirExcel) Abrir(ruta);
            }
            Log.Info($"Replanteo: {pts.Count} puntos desde la estación.");
        }
    }
}

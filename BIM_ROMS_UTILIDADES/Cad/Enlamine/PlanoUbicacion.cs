// =====================================================================================
//  Plano de ubicación en el papel (zona superior de la columna): Perú → Departamento →
//  Provincia (con el distrito resaltado), etiquetas sin traslape, cuadro con zona UTM,
//  factor de escala k y convergencia. Opcional: ventana secundaria a 1/5000 … 1/25000.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using BimRomsSanea.Enlamine.Core;

namespace BimRomsSanea.Enlamine.Cad
{
    public static class PlanoUbicacion
    {
        /// <summary>Dibuja el plano de ubicación en la caja (mm de papel). Devuelve el texto "DISTRITO - PROVINCIA - DEPARTAMENTO".</summary>
        public static string Dibujar(Transaction tr, BlockTableRecord papel, Caja zona, EstiloUbicacion est, P2 centroideUtm, DatosProyecto d, double hBase)
        {
            var capa = CadEnl.Capa(tr, CapasEnlamine.Ubicacion);
            var stB = CadEnl.EstiloTexto(tr, FuentesEnlamine.EstiloArialBlack);
            var st = CadEnl.EstiloTexto(tr, FuentesEnlamine.EstiloArial);

            // ---- localizar
            Ambito dep = null, prov = null, dist = null;
            double lat = 0, lon = 0;
            if (ProyeccionUtm.EsteValido(centroideUtm.X))
            {
                (lat, lon) = ProyeccionUtm.AGeograficas(centroideUtm.X, centroideUtm.Y, d.ZonaUtm);
                (dep, prov, dist) = MapaPeru.Localizar(lon, lat);
            }
            dep ??= MapaPeru.Buscar('D', d.Departamento);
            if (dep != null) prov ??= MapaPeru.Buscar('P', d.Provincia, dep.Codigo);
            if (prov != null) dist ??= MapaPeru.Buscar('T', d.Distrito, prov.Codigo);
            if (dep != null) d.Departamento = dep.Nombre;
            if (prov != null) d.Provincia = prov.Nombre;
            if (dist != null) d.Distrito = dist.Nombre;

            // ---- 3 paneles (o 1 si no hay datos)
            double hTit = Math.Min(hBase * 2.0, zona.Alto * 0.9);
            var util = new Caja(zona.X0 + 1, zona.Y0 + 1, zona.X1 - 1, zona.Y1 - hTit - 1);
            double hCuadro = est.ConCuadroFactor ? Math.Min(util.Alto * 0.22, hBase * 5) : 0;
            var mapas = new Caja(util.X0, util.Y0 + hCuadro, util.X1, util.Y1);
            var paneles = new List<(Caja c, IEnumerable<Ambito> fondo, Ambito resalte, string titulo, Ambito marcoDe)>();
            if (est.TresNiveles && dep != null && prov != null)
            {
                double w3 = mapas.Ancho / 3;
                paneles.Add((new Caja(mapas.X0, mapas.Y0, mapas.X0 + w3, mapas.Y1), MapaPeru.Departamentos, dep, "PERÚ", null));
                paneles.Add((new Caja(mapas.X0 + w3, mapas.Y0, mapas.X0 + 2 * w3, mapas.Y1), MapaPeru.ProvinciasDe(dep.Codigo), prov, "DPTO. " + dep.Nombre, null));
                paneles.Add((new Caja(mapas.X0 + 2 * w3, mapas.Y0, mapas.X1, mapas.Y1), MapaPeru.DistritosDe(prov.Codigo), dist, "PROV. " + prov.Nombre, null));
            }
            else paneles.Add((mapas, MapaPeru.Departamentos, dep, "PERÚ", null));

            foreach (var p in paneles)
            {
                var caja = p.c.Reducir(1);
                Agregar(tr, papel, CadEnl.Rect(p.c), capa, est.AciBorde);
                double hT = Math.Min(hBase * 0.75, caja.Alto * 0.08);
                Agregar(tr, papel, CadEnl.Texto(stB, p.titulo, new P2(caja.Centro.X, caja.Y1 - hT * 0.8), hT, 0, TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid, 0.85), capa, est.AciBorde);
                var lista = p.fondo.ToList(); if (lista.Count == 0) continue;
                var dib = new Caja(caja.X0, caja.Y0, caja.X1, caja.Y1 - hT * 1.8);
                var tf = Transformacion(lista, dib);
                var etiquetas = new List<EtiquetasSinTraslape.Etiqueta>();
                foreach (var a in lista)
                {
                    bool res = p.resalte != null && a.Codigo == p.resalte.Codigo;
                    foreach (var anillo in a.Anillos)
                    {
                        var pts = anillo.Select(tf).ToList();
                        if (res) CadEnl.Solido(tr, papel, capa, pts, est.AciResalte);
                        else if (est.AciRelleno != 7) { var h = CadEnl.Solido(tr, papel, capa, pts, est.AciRelleno, 40); Rotulador12.AlFondo(tr, papel, h.ObjectId); }
                        Agregar(tr, papel, CadEnl.Polilinea(pts, true), capa, est.AciBorde);
                    }
                    if (lista.Count <= 60 || res)
                    {
                        double he = Math.Min(hBase * 0.42, dib.Alto * 0.035);
                        etiquetas.Add(new EtiquetasSinTraslape.Etiqueta { Texto = a.Nombre, Ancla = tf(a.Centro), Alto = he, Ancho = he * 0.62 * a.Nombre.Length });
                    }
                }
                // el ámbito resaltado se etiqueta primero (prioridad)
                var orden = etiquetas.OrderByDescending(e => p.resalte != null && e.Texto == p.resalte.Nombre).ToList();
                EtiquetasSinTraslape.Colocar(orden, (dib.X0, dib.Y0, dib.X1, dib.Y1));
                foreach (var e in orden.Where(x => x.Colocada))
                {
                    bool res = p.resalte != null && e.Texto == p.resalte.Nombre;
                    var t = CadEnl.Texto(res ? stB : st, e.Texto, new P2(e.Pos.X, e.Pos.Y), e.Alto, 0, TextHorizontalMode.TextLeft, TextVerticalMode.TextBottom, 0.85);
                    Agregar(tr, papel, t, capa, res ? (short)7 : est.AciBorde);
                }
                // punto del proyecto en el panel del distrito/provincia
                if (lat != 0 && p.titulo.StartsWith("PROV"))
                {
                    var pp = tf(new P2(lon, lat));
                    Agregar(tr, papel, new Circle(CadEnl.P3(pp), Vector3d.ZAxis, hBase * 0.5), capa, 1);
                    Agregar(tr, papel, CadEnl.Texto(stB, "PROYECTO", pp + new P2(hBase * 0.7, hBase * 0.3), hBase * 0.45, 0), capa, 1);
                }
            }

            // ---- cuadro: zona UTM, factor k, convergencia, coordenadas geográficas
            if (hCuadro > 0)
            {
                var c = new Caja(util.X0, util.Y0, util.X1, util.Y0 + hCuadro);
                Agregar(tr, papel, CadEnl.Rect(c), capa, est.AciBorde);
                double k = ProyeccionUtm.EsteValido(centroideUtm.X) ? ProyeccionUtm.FactorEscala(centroideUtm.X, centroideUtm.Y, d.ZonaUtm) : 0.9996;
                double g = ProyeccionUtm.EsteValido(centroideUtm.X) ? ProyeccionUtm.Convergencia(centroideUtm.X, centroideUtm.Y, d.ZonaUtm) : 0;
                string[] l =
                {
                    $"DATUM {d.Datum} · PROYECCIÓN UTM ZONA {d.ZonaUtm}S · k0 = 0.999600",
                    $"FACTOR DE ESCALA k = {Fmt.N6(k)} · CONVERGENCIA γ = {Fmt.N3(g)}°",
                    lat != 0 ? $"LAT. {ProyeccionUtm.GradosSexagesimales(lat, true)} · LONG. {ProyeccionUtm.GradosSexagesimales(lon, false)}" : "Coordenadas fuera de las zonas UTM del Perú",
                };
                double hl = Math.Min(hBase * 0.5, c.Alto / 4.2);
                for (int i = 0; i < l.Length; i++)
                    Agregar(tr, papel, CadEnl.Texto(st, l[i], new P2(c.X0 + 1.5, c.Y1 - (i + 0.8) * c.Alto / 3.3), hl, 0, TextHorizontalMode.TextLeft, TextVerticalMode.TextVerticalMid, 0.85), capa, 7);
            }
            return string.Join(" - ", new[] { d.Distrito, d.Provincia, d.Departamento }.Where(s => !string.IsNullOrWhiteSpace(s)));
        }

        static Entity Ent(Entity e, ObjectId capa, short aci) { e.LayerId = capa; e.Color = Color.FromColorIndex(ColorMethod.ByAci, aci); return e; }
        static void Agregar(Transaction tr, BlockTableRecord b, Entity e, ObjectId capa, short aci) { CadEnl.Agregar(tr, b, e, capa); e.Color = Color.FromColorIndex(ColorMethod.ByAci, aci); }

        /// <summary>lon/lat → papel, con corrección cos(lat) y ajuste a la caja conservando proporciones.</summary>
        static Func<P2, P2> Transformacion(List<Ambito> lista, Caja c)
        {
            double x0 = lista.Min(a => a.Caja.x0), y0 = lista.Min(a => a.Caja.y0), x1 = lista.Max(a => a.Caja.x1), y1 = lista.Max(a => a.Caja.y1);
            double cl = Math.Cos((y0 + y1) / 2 * Math.PI / 180);
            double w = (x1 - x0) * cl, h = y1 - y0;
            double s = Math.Min(c.Ancho / Math.Max(w, 1e-9), c.Alto / Math.Max(h, 1e-9));
            double ox = c.X0 + (c.Ancho - w * s) / 2, oy = c.Y0 + (c.Alto - h * s) / 2;
            return p => new P2(ox + (p.X - x0) * cl * s, oy + (p.Y - y0) * s);
        }

        /// <summary>Ventana secundaria del entorno a escala 1/E centrada en el lote.</summary>
        public static Viewport VentanaSecundaria(Transaction tr, Database db, BlockTableRecord papel, Caja c, P2 centro, int escala)
        {
            var vp = new Viewport { CenterPoint = CadEnl.P3(c.Centro), Width = c.Ancho, Height = c.Alto };
            CadEnl.Agregar(tr, papel, vp, CadEnl.Capa(tr, CapasEnlamine.Ventanas));
            vp.ViewDirection = Vector3d.ZAxis; vp.ViewTarget = CadEnl.P3(centro); vp.ViewCenter = Point2d.Origin;
            vp.CustomScale = 1000.0 / escala; vp.On = true; vp.Locked = true;
            GeneradorNortes.MarcarSecundaria(tr, db, vp);
            return vp;
        }
    }
}

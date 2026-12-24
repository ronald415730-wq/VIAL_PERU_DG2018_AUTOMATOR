// =====================================================================================
//  Grilla UTM sobre la ventana gráfica (en el papel): grosor 0.13 mm, espaciamiento
//  automático, cruces o líneas, etiquetas internas o externas, también con vista girada.
//  Barra de escala gráfica dinámica.
// =====================================================================================
using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using BimRomsSanea.Enlamine.Core;

namespace BimRomsSanea.Enlamine.Cad
{
    public static class GrillaUtmLamina
    {
        public static int Dibujar(Transaction tr, BlockTableRecord papel, Viewport vp, OpcionesEnlamine o, double hTexto)
        {
            var capa = CadEnl.Capa(tr, CapasEnlamine.Grilla, 8, LineWeight.LineWeight013);
            var st = CadEnl.EstiloTexto(tr, FuentesEnlamine.EstiloRomans);
            var m = CadEnl.ModeloAPapel(vp); var inv = m.Inverse();
            double x0p = vp.CenterPoint.X - vp.Width / 2, y0p = vp.CenterPoint.Y - vp.Height / 2, x1p = x0p + vp.Width, y1p = y0p + vp.Height;
            double ex0 = double.MaxValue, ny0 = double.MaxValue, ex1 = double.MinValue, ny1 = double.MinValue;
            foreach (var c in new[] { new Point3d(x0p, y0p, 0), new Point3d(x1p, y0p, 0), new Point3d(x1p, y1p, 0), new Point3d(x0p, y1p, 0) })
            { var q = c.TransformBy(inv); ex0 = Math.Min(ex0, q.X); ny0 = Math.Min(ny0, q.Y); ex1 = Math.Max(ex1, q.X); ny1 = Math.Max(ny1, q.Y); }
            double esp = o.GrillaEspaciamiento > 0 ? o.GrillaEspaciamiento : Escalas.EspaciamientoGrilla(Math.Min(ex1 - ex0, ny1 - ny0));
            if ((ex1 - ex0) / esp > 400 || (ny1 - ny0) / esp > 400) esp = Escalas.EspaciamientoGrilla(Math.Max(ex1 - ex0, ny1 - ny0), 8);
            int n = 0; double cruz = hTexto * 1.6, off = o.GrillaEtiquetasExternas ? hTexto * 0.8 : -hTexto * 0.8;
            var rc = (x0p, y0p, x1p, y1p);
            void Add(Entity e) { CadEnl.Agregar(tr, papel, e, capa); e.LineWeight = LineWeight.LineWeight013; n++; }
            string F(double v) => esp < 1 ? Fmt.N3(v) : Fmt.N0(v);

            for (int pasada = 0; pasada < 2; pasada++)   // 0: Este constante, 1: Norte constante
            {
                double ini = Math.Ceiling((pasada == 0 ? ex0 : ny0) / esp) * esp, fin = pasada == 0 ? ex1 : ny1;
                for (double v = ini; v <= fin + 1e-9; v += esp)
                {
                    var a = (pasada == 0 ? new Point3d(v, ny0, 0) : new Point3d(ex0, v, 0)).TransformBy(m);
                    var b = (pasada == 0 ? new Point3d(v, ny1, 0) : new Point3d(ex1, v, 0)).TransformBy(m);
                    if (!Recortar(ref a, ref b, rc)) continue;
                    if (!o.GrillaCruces) Add(new Line(a, b));
                    var dir = (b - a).GetNormal(); double ang = Math.Atan2(dir.Y, dir.X);
                    string txt = (pasada == 0 ? "E " : "N ") + F(v);
                    foreach (var (p, signo) in new[] { (a, -1.0), (b, 1.0) })
                    {
                        var pos = p + dir * signo * off;
                        double rot = Geometria.AnguloLegible(ang);
                        var hm = (signo > 0) == (Math.Abs(rot - ang) < 1e-6) ^ !o.GrillaEtiquetasExternas ? TextHorizontalMode.TextLeft : TextHorizontalMode.TextRight;
                        var t = CadEnl.Texto(st, txt, new P2(pos.X, pos.Y), hTexto, rot, hm, TextVerticalMode.TextVerticalMid);
                        CadEnl.Agregar(tr, papel, t, capa); t.Color = Color.FromColorIndex(ColorMethod.ByAci, 8); n++;
                    }
                }
            }
            if (o.GrillaCruces)
                for (double e = Math.Ceiling(ex0 / esp) * esp; e <= ex1 + 1e-9; e += esp)
                    for (double nn = Math.Ceiling(ny0 / esp) * esp; nn <= ny1 + 1e-9; nn += esp)
                    {
                        var p = new Point3d(e, nn, 0).TransformBy(m);
                        if (p.X < x0p + cruz || p.X > x1p - cruz || p.Y < y0p + cruz || p.Y > y1p - cruz) continue;
                        var ux = Vector3d.XAxis.TransformBy(m).GetNormal() * cruz / 2; var uy = Vector3d.YAxis.TransformBy(m).GetNormal() * cruz / 2;
                        Add(new Line(p - ux, p + ux)); Add(new Line(p - uy, p + uy));
                    }
            Add(CadEnl.Rect(x0p, y0p, x1p, y1p));
            return n;
        }

        static bool Recortar(ref Point3d a, ref Point3d b, (double x0, double y0, double x1, double y1) r)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, t0 = 0, t1 = 1;
            double[] p = { -dx, dx, -dy, dy }, q = { a.X - r.x0, r.x1 - a.X, a.Y - r.y0, r.y1 - a.Y };
            for (int i = 0; i < 4; i++)
            {
                if (Math.Abs(p[i]) < 1e-12) { if (q[i] < 0) return false; continue; }
                double t = q[i] / p[i];
                if (p[i] < 0) { if (t > t1) return false; if (t > t0) t0 = t; } else { if (t < t0) return false; if (t < t1) t1 = t; }
            }
            var a0 = a; a = new Point3d(a0.X + t0 * dx, a0.Y + t0 * dy, 0); b = new Point3d(a0.X + t1 * dx, a0.Y + t1 * dy, 0);
            return a.DistanceTo(b) > 1e-9;
        }

        /// <summary>Barra de escala gráfica (blanco/negro alternado) centrada en la caja.</summary>
        public static void BarraEscala(Transaction tr, BlockTableRecord papel, Caja c, int escala, double h)
        {
            var capa = CadEnl.Capa(tr, CapasEnlamine.Membrete);
            var st = CadEnl.EstiloTexto(tr, FuentesEnlamine.EstiloArial);
            var (total, div) = Escalas.BarraEscala(escala, c.Ancho * 0.72);
            double largo = total * 1000.0 / escala, x0 = c.Centro.X - largo / 2, y0 = c.Y0 + c.Alto * 0.42, alto = Math.Min(h * 0.8, c.Alto * 0.14);
            for (int i = 0; i < div; i++)
            {
                double xa = x0 + largo * i / div, xb = x0 + largo * (i + 1) / div;
                var pts = new[] { new P2(xa, y0), new P2(xb, y0), new P2(xb, y0 + alto), new P2(xa, y0 + alto) };
                if (i % 2 == 0) CadEnl.Solido(tr, papel, capa, pts, 7);
                CadEnl.Agregar(tr, papel, CadEnl.Polilinea(pts, true), capa);
                CadEnl.Agregar(tr, papel, CadEnl.Texto(st, Fmt.N0(total * i / div), new P2(xa, y0 + alto + h * 0.5), h * 0.6, 0, TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid), capa);
            }
            CadEnl.Agregar(tr, papel, CadEnl.Texto(st, Fmt.N0(total) + " m", new P2(x0 + largo, y0 + alto + h * 0.5), h * 0.6, 0, TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid), capa);
        }
    }
}

// =====================================================================================
//  Utilidades comunes: acceso al documento activo, transacciones con bloqueo de documento
//  (necesario porque el formulario es no modal), registro de mensajes y búsqueda de estilos.
// =====================================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.DatabaseServices.Styles;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace VialPeru.Plugin.Core
{
    /// <summary>Par nombre / ObjectId para llenar ComboBoxes.</summary>
    public sealed class ItemEstilo
    {
        public string Nombre { get; }
        public ObjectId Id { get; }
        public ItemEstilo(string nombre, ObjectId id) { Nombre = nombre; Id = id; }
        public override string ToString() => Nombre;
    }

    public static class Log
    {
        /// <summary>El formulario se suscribe para mostrar el registro en su ListBox.</summary>
        public static event Action<string> Mensaje;

        public static void Info(string texto)
        {
            string linea = $"[{DateTime.Now:HH:mm:ss}] {texto}";
            Mensaje?.Invoke(linea);
            try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\nBIM_ROMS_C3D: " + texto); } catch { /* sin documento */ }
        }

        public static void Error(string contexto, Exception ex) => Info($"ERROR en {contexto}: {ex.Message}");
    }

    public static class CivilContext
    {
        public static Document Doc => AcApp.DocumentManager.MdiActiveDocument
            ?? throw new InvalidOperationException("No hay un dibujo abierto en Civil 3D.");
        public static Database Db => Doc.Database;
        public static Editor Ed => Doc.Editor;
        public static CivilDocument CivDoc => CivilApplication.ActiveDocument;

        /// <summary>
        /// Ejecuta <paramref name="accion"/> dentro de una transacción con el documento bloqueado.
        /// Si la acción lanza una excepción, la transacción se descarta y el error se registra.
        /// </summary>
        public static T Ejecutar<T>(string nombreOperacion, Func<Transaction, T> accion)
        {
            Document doc = Doc;
            using (doc.LockDocument())
            using (Transaction tr = doc.Database.TransactionManager.StartTransaction())
            {
                try
                {
                    T resultado = accion(tr);
                    tr.Commit();
                    return resultado;
                }
                catch (Exception ex)
                {
                    tr.Abort();
                    Log.Error(nombreOperacion, ex);
                    throw;
                }
            }
        }

        public static void Ejecutar(string nombreOperacion, Action<Transaction> accion)
            => Ejecutar<bool>(nombreOperacion, tr => { accion(tr); return true; });

        public static T Abrir<T>(this Transaction tr, ObjectId id, OpenMode modo = OpenMode.ForRead) where T : DBObject
            => (T)tr.GetObject(id, modo);

        /// <summary>Recorre cualquier colección de Civil 3D que enumere ObjectIds.</summary>
        public static IEnumerable<ObjectId> Ids(object coleccion)
        {
            if (coleccion is IEnumerable e)
                foreach (object o in e)
                    if (o is ObjectId id) yield return id;
        }

        /// <summary>Lista los estilos de una colección (incluye estilos hijos de etiquetas).</summary>
        public static List<ItemEstilo> ListarEstilos(Transaction tr, object coleccion)
        {
            // Recorrido recursivo de estilos hijos (equivale a GetDescendantIds, que no existe en Civil 3D 2025)
            var lista = new List<ItemEstilo>();
            var pila = new Stack<ObjectId>(Ids(coleccion).Reverse());
            var vistos = new HashSet<ObjectId>();
            while (pila.Count > 0)
            {
                ObjectId id = pila.Pop();
                if (id.IsNull || id.IsErased || !vistos.Add(id)) continue;
                if (tr.GetObject(id, OpenMode.ForRead) is not StyleBase sb) continue;
                lista.Add(new ItemEstilo(sb.Name, id));
                if (sb is LabelStyle ls)
                    for (int i = ls.ChildrenCount - 1; i >= 0; i--) pila.Push(ls[i]);
            }
            return lista.OrderBy(x => x.Nombre, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>Devuelve el ObjectId del estilo con ese nombre, o el primero de la colección, o Null.</summary>
        public static ObjectId EstiloPorNombre(Transaction tr, object coleccion, string nombre)
        {
            var lista = ListarEstilos(tr, coleccion);
            var item = lista.FirstOrDefault(x => string.Equals(x.Nombre, nombre, StringComparison.OrdinalIgnoreCase))
                       ?? lista.FirstOrDefault();
            return item?.Id ?? ObjectId.Null;
        }

        /// <summary>Capa por defecto (0) para los Create(...) que piden layerId.</summary>
        public static ObjectId CapaCero(Transaction tr)
        {
            var lt = (LayerTable)tr.GetObject(Db.LayerTableId, OpenMode.ForRead);
            return lt["0"];
        }

        /// <summary>Crea la capa si no existe y devuelve su ObjectId.</summary>
        public static ObjectId Capa(Transaction tr, string nombre, short color = 7)
        {
            var lt = (LayerTable)tr.GetObject(Db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(nombre)) return lt[nombre];
            lt.UpgradeOpen();
            var ltr = new LayerTableRecord { Name = nombre, Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, color) };
            ObjectId id = lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
            return id;
        }

        public static BlockTableRecord EspacioModelo(Transaction tr)
        {
            var bt = (BlockTable)tr.GetObject(Db.BlockTableId, OpenMode.ForRead);
            return (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
        }

        /// <summary>Nombre único: agrega (2), (3)... si ya existe.</summary>
        public static string NombreUnico(string baseNombre, Func<string, bool> existe)
        {
            string n = baseNombre; int i = 2;
            while (existe(n)) n = $"{baseNombre} ({i++})";
            return n;
        }
    }
}

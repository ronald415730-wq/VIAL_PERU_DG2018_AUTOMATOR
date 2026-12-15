# Arquitectura de VIAL_PERU_DG2018_AUTOMATOR

## 1. Decisión: .NET puro, no híbrido VBA + .NET

El pedido original planteaba un posible híbrido: VBA para la interfaz y .NET para lo pesado.
Se descartó por estas razones:

1. **Cobertura de la API.** La API COM de Civil 3D (la que usa VBA) no expone, o expone a medias:
   - la configuración de regiones de corredor (frecuencias, `AppliedAssemblySetting`) y sus objetivos;
   - la importación de subensamblajes `.pkt` (`SubassemblyCollection.ImportSACSubassembly`);
   - las listas de materiales QTO y los resultados de volumen (`QuantityTakeoffResult`);
   - las tablas de volumen en vistas de sección y la colocación en modo producción.

   Esos son justamente los módulos 4, 5 y 6.
2. **Dos tecnologías = dos despliegues.** VBA exige instalar el complemento VBA aparte, firmar
   macros y mantener un `.dvb`. Además, la comunicación VBA→.NET (COM interop) añade fragilidad.
3. **Calidad de software.** C# permite pruebas unitarias (la normativa está en una biblioteca
   sin dependencias de Autodesk), control de versiones en texto plano y depuración en Visual Studio.
4. **Futuro.** Autodesk mantiene VBA sólo como complemento heredado. .NET es la API principal y
   la que se actualiza en cada versión (Civil 3D 2025/2026 en .NET 8; 2027 en .NET 10).

Si se necesita un botón en la cinta, basta un `.cuix` con la macro `^C^CVIALDG2018`.

## 2. Capas

```
┌─────────────────────────────────────────────────────────────┐
│ UI/frmVialDG2018 (WinForms no modal, 7 pestañas)            │  ← sólo lee controles y llama módulos
├─────────────────────────────────────────────────────────────┤
│ Modules/mod*  (uno por pestaña)                             │  ← lógica Civil 3D, sin controles
├─────────────────────────────────────────────────────────────┤
│ Core/CivilContext (transacción + LockDocument + Log)        │
├───────────────────────────────┬─────────────────────────────┤
│ Autodesk AcDbMgd/AcCoreMgd/   │ VialPeru.Normativa (net8.0) │  ← fórmulas DG-2018, muestreo,
│ AcMgd/AeccDbMgd (Civil3D.NET) │ + DG2018.json               │    áreas medias; con pruebas xUnit
└───────────────────────────────┴─────────────────────────────┘
```

- **Normativa sin Autodesk.** Todo cálculo normativo (Rmín, peralte, espirales, K, Dp, sobreancho,
  estaciones de peralte, progresivas de muestreo, áreas medias) vive en `VialPeru.Normativa`.
  Se prueba en cualquier PC sin Civil 3D.
- **Módulos estáticos.** Cada `mod*` expone métodos públicos con parámetros simples (`ObjectId`,
  `string`, clases `Parametros*`). El formulario no toca la API de Civil 3D directamente.
- **`CivilContext.Ejecutar`.** Bloquea el documento, abre una transacción, hace *commit* si todo va
  bien o *abort* si hay excepción, y escribe el error en el registro.
- **Contexto de comando.** El formulario es no modal. Cada botón ejecuta su acción con
  `DocumentManager.ExecuteInCommandContextAsync`, para que `GetPoint`, `GetEntity` y `GetSelection`
  funcionen y el deshacer (`U`) agrupe la operación.
- **Estilos centralizados.** `ConfiguracionEstilos` guarda el nombre elegido por categoría en la
  pestaña 0. Cada módulo lo resuelve a `ObjectId`; si no existe, usa el primero disponible.
- **Registro.** `Log.Info` emite un evento que el formulario muestra en su `ListBox` y también lo
  escribe en la línea de comandos.

## 3. Flujo de datos entre módulos

```
.dwt ─► mod0 estilos ─────────────────────────────────────────────┐ (ConfiguracionEstilos)
puntos ─► mod1 grupo ─► TIN "TN" ─┬───────────────► mod3 perfil TN│
                                  │                               │
polilínea ─► mod2 alineamiento ───┼─► peralte ─┐                  │
                                  │            ▼                  ▼
                                  │      mod3 rasante ─► mod4 corredor (+ ensamblaje .pkt)
                                  │                          │
                                  │                          ├─► superficies TOP / DATUM
                                  ▼                          ▼
                         mod5 líneas de muestreo (fuentes: TN, corredor, TOP, DATUM)
                                  │
                                  ▼
                         mod6 lista QTO (TN base vs DATUM; formas) ─► tablas en secciones
                                  └─► reporte: tabla AutoCAD + Excel (.xlsx) + CSV
```

## 4. Versiones de Civil 3D

| Civil 3D | AutoCAD | .NET | Paquetes (AutoCAD.NET / Civil3D.NET) | Comando |
|---|---|---|---|---|
| 2025 | R25.0 | 8 | 25.0.1 / 13.7.1175 | `dotnet build -p:Civil3DVersion=2025` |
| 2026 (por defecto) | R25.1 | 8 | 25.1.0 / 13.8.1516 | `dotnet build` |
| 2027 | R26.0 | 10 | 26.0.0 / 13.9.628 | `dotnet build -p:Civil3DVersion=2027` |

Para Civil 3D 2024 o anteriores (.NET Framework 4.8) habría que cambiar el `TargetFramework` a
`net48` y adaptar la sintaxis de C# moderno (por ejemplo, `using var`).

## 5. Puntos de extensión

- **Nuevas tablas normativas:** agregar la clave en `DG2018.json` y un método en `DG2018.cs`
  con su prueba.
- **Otro país o norma:** duplicar `DG2018.json` y la clase; los módulos sólo usan la API pública.
- **Paleta acoplable:** se puede envolver el contenido del formulario en un `PaletteSet` sin
  cambiar los módulos.

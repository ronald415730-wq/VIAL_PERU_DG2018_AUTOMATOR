# VIAL_PERU_DG2018_AUTOMATOR

Plugin .NET (C#) para **Autodesk Civil 3D** que automatiza el flujo de diseño vial según el
**Manual de Carreteras: Diseño Geométrico DG-2018 (Perú)**. Cubre todo el flujo: plantilla y estilos,
topografía, alineamiento, rasante, corredor con subensamblajes `.pkt`, secciones y metrados.

![Vista previa del formulario](docs/img/vista_previa_frmVialDG2018.png)

*Vista previa aproximada (maqueta HTML con los mismos colores del tema): barra lateral con un color por módulo,
tarjetas blancas, grillas con cabecera de color, registro oscuro con mensajes en verde/ámbar/rojo y barra de estado.*

## Arquitectura recomendada (resumen)

**Una DLL .NET pura en C#, cargada con `NETLOAD`. No se recomienda una solución híbrida VBA + .NET.**

| Criterio | VBA / COM (AeccXUiLand) | .NET (AeccDbMgd / AcDbMgd) |
|---|---|---|
| Corredores, regiones, objetivos, frecuencias | Muy limitado | Completo |
| Líneas de muestreo, vistas de sección, grupos | Parcial | Completo |
| QTO / listas de materiales / volúmenes | No | Completo |
| Importar `.pkt` (Subassembly Composer) | No | `ImportSACSubassembly` |
| Futuro | VBA es un complemento aparte, en modo de mantenimiento | API principal de Autodesk |
| Depuración, pruebas, control de versiones | Pobre | Visual Studio, xUnit, git |

Un VBA sólo aportaría un botón lanzador. Lo mismo se logra con un comando (`VIALDG2018`) y un
`.cuix` o una macro de cinta. Más detalle en [docs/ARQUITECTURA.md](docs/ARQUITECTURA.md).

## Estructura

```
VIAL_PERU_DG2018_AUTOMATOR.sln
src/VialPeru.Normativa/        Biblioteca pura (sin Autodesk): fórmulas DG-2018, muestreo, metrados
    DG2018.json                Tablas normativas editables (velocidades, emáx, f, Dp, K, rampas...)
src/VialPeru.Plugin/           Plugin de Civil 3D
    Commands.cs                Comando VIALDG2018 (abre el formulario no modal)
    Core/CivilContext.cs       Transacciones, bloqueo de documento, registro, utilidades de estilos
    Modules/modPlantillaEstilos.cs        Módulo 0
    Modules/modPuntosSuperficie.cs        Módulo 1
    Modules/modAlineamientoDG2018.cs      Módulo 2
    Modules/modPerfilRasante.cs           Módulo 3
    Modules/modCorredorPKT.cs             Módulo 4
    Modules/modSeccionesTransversales.cs  Módulo 5
    Modules/modMetradosReportes.cs        Módulo 6
    UI/frmVialDG2018.cs        Formulario principal con 7 pestañas
tests/VialPeru.Normativa.Tests/ 28 pruebas unitarias de las fórmulas
docs/                          Arquitectura y diseño de controles del formulario
```

## Compilar

Requisitos: Windows, **.NET 8 SDK** (Civil 3D 2025/2026) o **.NET 10 SDK** (Civil 3D 2027).
Las referencias de Autodesk vienen de los paquetes NuGet oficiales `AutoCAD.NET` y `Civil3D.NET`.
No hace falta copiar DLLs de la carpeta de instalación.

```bash
dotnet build -c Release
```

```bash
dotnet build -c Release -p:Civil3DVersion=2025
```

```bash
dotnet test
```

Salida: `src/VialPeru.Plugin/bin/Release/net8.0-windows/`. Copie **toda la carpeta**: la DLL,
`VialPeru.Normativa.dll`, `DG2018.json` y las DLL de ClosedXML/OpenXml.

## Cargar en Civil 3D

1. Civil 3D → comando `NETLOAD` → seleccione `VialPeruDG2018.dll`.
2. Escriba `VIALDG2018` para abrir el formulario.
3. Para carga automática: agregue la carpeta a *Ubicaciones de confianza* (`TRUSTEDPATHS`) y use
   un `.bundle` en `%APPDATA%\Autodesk\ApplicationPlugins`, o `(command "NETLOAD" "...")` en `acaddoc.lsp`.

## Flujo de trabajo típico

1. **Plantilla**: elegir `.dwt` → *Importar estilos* → elegir un estilo por categoría.
2. **Puntos**: importar PNEZD/PENZD → *Crear superficie TIN* (con longitud máxima automática
   y contorno envolvente) → etiquetar curvas de nivel.
3. **Alineamiento**: clasificación, orografía y velocidad (la etiqueta azul muestra Rmín, emáx,
   longitud de espiral y sobreancho) → crear desde polilínea → *Insertar curvas DG-2018* →
   *Verificar* → *Etiquetar* → *Peralte*.
4. **Perfil**: perfil de terreno + vista → llenar la grilla de PIV → *Crear rasante*. La
   longitud 0 usa el K mínimo DG-2018 → *Verificar K/L*.
5. **Corredor**: carpeta de `.pkt` → armar derecha/izquierda → *Armar ensamblaje* → *Crear corredor*
   → *Crear superficies TOP y DATUM*.
6. **Secciones**: rango, anchos, incrementos y puntos obligatorios → *Crear líneas de muestreo* →
   *Crear vistas de sección* (con plantilla de láminas, en modo producción).
7. **Metrados**: TN vs DATUM y capas estructurales → *Crear lista de materiales* → *Insertar tablas*
   → *REPORTE CONSOLIDADO*. Genera tablas en el espacio modelo, un `.xlsx` con 3 hojas y un `.csv`.

## Normativa editable: `DG2018.json`

Los valores van incrustados en la DLL. Si existe un `DG2018.json` junto a la DLL, se usa esa copia.
Así se pueden corregir tablas sin recompilar.

> **Importante:** los valores marcados con `"_verificar"` se transcribieron de forma aproximada.
> Deben contrastarse con el texto oficial del DG-2018 (MTC) antes de usarse en un expediente.
> Revise sobre todo: rangos de velocidad por clasificación y orografía, fricción lateral f por
> velocidad, tabla de distancia de adelantamiento, rampas de peralte y la variación J de la espiral.

Fórmulas implementadas (en `src/VialPeru.Normativa/DG2018.cs`):

- Radio mínimo: `Rmín = V² / (127·(0.01·emáx + fmáx))`
- Distancia de parada: `Dp = 0.278·V·tp + V² / (254·(a/g ± i))`, con tp = 2.5 s y a = 3.4 m/s²
- K convexo: `K = D² / (200·(√h1 + √h2)²)`, con h1 = 1.08 m, h2 = 0.60 m (parada) o 1.08 m (adelantamiento)
- K cóncavo: `K = D² / (120 + 3.5·D)`
- L de curva vertical: `L = máx(K·A, 0.6·V)`
- Espiral mínima: el mayor de los criterios J dinámico, rampa de peralte, A ≥ R/3 y 30 m
- Sobreancho: `Sa = n·(R − √(R² − L²)) + V / (10·√R)`
- Peralte de diseño: interpolación parabólica entre emáx y el bombeo normal de 2 %

## Qué está verificado y qué no

| Verificado | No verificado |
|---|---|
| Compila contra las API oficiales de Civil 3D 2026 (Civil3D.NET 13.8, AutoCAD.NET 25.1) sin errores ni advertencias | Ejecución real dentro de Civil 3D (no se probó en una sesión de Civil 3D) |
| 28 pruebas unitarias de fórmulas, muestreo y metrados | Valores normativos marcados `_verificar` |
| | Unidades de pendiente que espera `SetSlope` del peralte (se envían en decimales) |
| | Enganche de cada `.pkt` al punto más exterior del anterior (depende de cada `.pkt`) |
| | Aceptación de las estaciones críticas de peralte creadas manualmente |

Pruébelo primero en un dibujo de ensayo y revise el registro inferior del formulario.

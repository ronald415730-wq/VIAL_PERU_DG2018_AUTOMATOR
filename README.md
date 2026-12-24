# BIM_ROMS_CARRETERAS  (antes VIAL_PERU_DG2018_AUTOMATOR)

**BIM_ROMS · Ing. Ronald Muro Sandoval** — plugin de diseño vial DG-2018 para Civil 3D y **BIM_ROMS_UTILIDADES** para AutoCAD y Civil 3D **2024, 2025, 2026 y 2027**.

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

Requisitos: **.NET 8 SDK** (2024 a 2026; 2024 compila para .NET Framework 4.8) y **.NET 10 SDK** (2027).
Versiones: `-p:Civil3DVersion=2024|2025|2026|2027` (2026 por defecto). Ver `src/Directory.Build.props`.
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

Salida: `src/VialPeru.Plugin/bin/Release/<versión>/`. Copie **toda la carpeta**: `BIM_ROMS_C3D.dll`, `BIM_ROMS_Topo.dll`,
`VialPeru.Normativa.dll`, `DG2018.json` y las DLL de ClosedXML/OpenXml.

| DLL | Programa | Contenido |
|---|---|---|
| `BIM_ROMS_Topo.dll` (`src/BIM_ROMS.Topo`) | AutoCAD y Civil 3D | 15 comandos de topografía, licencia, tema visual |
| `BIM_ROMS_C3D.dll` (`src/VialPeru.Plugin`) | Solo Civil 3D | Diseño vial DG-2018, membretes, layouts y ploteo (módulos 0 a 9) + módulo 10 · Topografía |

## Instalar en AutoCAD y Civil 3D (instalador con pestañas de cinta)

El instalador vale para **AutoCAD y Civil 3D 2024, 2025, 2026 y 2027** con un solo paquete:

1. Genere el paquete: `bash instalador/empaquetar.sh` → `instalador/salida/BIM_ROMS_Instalador.zip`.
   Para un `.exe`, compile `instalador/BIM_ROMS.iss` con Inno Setup en Windows.
2. En Windows: desbloquee el ZIP (Propiedades → Desbloquear), descomprímalo y ejecute `Instalar_BIM_ROMS.bat`.
   Copia `BIM_ROMS.bundle` a `%APPDATA%\Autodesk\ApplicationPlugins`, que es una ubicación de confianza.
   No pide administrador.
3. AutoCAD y Civil 3D cargan **BIM_ROMS_UTILIDADES**: pestaña de cinta y menú `BIM_ROMS_UTILIDADES` con los submenús
   *1. Poligonales, Curvas y Replanteo*, *2. Cartografía y Láminas ISO* y *3. GNSS, Google Earth y Memorias Word*
   (ver `instalador/LEEME.md`). Además, Civil 3D carga BIM_ROMS_CARRETERAS y crea:
   - la **pestaña de cinta `BIM_ROMS_CARRETERAS`**: panel *BIM_ROMS* (abrir la ventana, licencia, ploteo y recrear la cinta) y un panel por módulo 0–9 (abrir la pestaña, acciones directas y la lista **Todas las acciones**);
   - el **menú desplegable `BIM_ROMS_CARRETERAS`** en la barra de menús (`MENUBAR` = 1), con un submenú por módulo.
4. La primera vez se pide la **licencia BIM_ROMS** (clave enviada por BIM_ROMS, válida de 1 a 120 meses).
   Se guarda en `%APPDATA%\BIM_ROMS\licencia.dat`, ligada al equipo y usuario de Windows.
   Comando `BIM_ROMS_LICENCIA` para ver o renovar la licencia. La barra inferior muestra los días restantes.

Desinstalar: `Desinstalar_BIM_ROMS.bat`. La licencia se conserva.
Carga manual sin instalador: `NETLOAD` → `BIM_ROMS_Topo.dll` (AutoCAD) o `BIM_ROMS_C3D.dll` (Civil 3D, carga también la topografía).

### Comandos

| Comando | Qué hace |
|---|---|
| `BIM_ROMS_CARRETERAS` (y los nombres anteriores `BIM_ROMS_C3D`, `BRC3D`, `VIALDG2018`) | Abre la ventana completa de carreteras |
| `BR_PLANTILLA` … `BR_PLOTEO` | Abre la pestaña 0 a 9: `BR_PLANTILLA`, `BR_PUNTOS`, `BR_ALINEAMIENTO`, `BR_PERFIL`, `BR_CORREDOR`, `BR_SECCIONES`, `BR_METRADOS`, `BR_MEMBRETES`, `BR_LAYOUTS`, `BR_PLOTEO` |
| `BR_ACCION <botón>` | Pulsa un botón del formulario (p. ej. `BR_ACCION btnCrearTin`). Lo usan la cinta y el menú |
| `PLOTMEMB` | Abre la pestaña de membretes |
| `BR_CINTA` | Vuelve a crear la pestaña de cinta y el menú |
| `BIM_ROMS_LICENCIA` | Licencia (la clave se escribe oculta) |
| `TOPOPOLIG`, `TRAZAPOL`, `POLIG`, `ACOTACURVA`, `BOWDITCH`, `REPLANTEO`, `GRILLAUTM`, `NORTESC`, `LEYENDA`, `MEMBRETE`, `AUTOLAYOUT`, `IMPORTCSV`, `EXPORTGNSS`, `EXPORTKML`, `MEMORIAWORD` | BIM_ROMS_UTILIDADES (AutoCAD y Civil 3D) |
| `BIM_ROMS_UTILIDADES`, `BR_TOPO`, `BR_TOPO_CINTA` | Ventana de BIM_ROMS_UTILIDADES; recrear su cinta y menú |
| `PLANOPERIMETRICO` (`BR_PLANOPER`) | Plano perimétrico y de ubicación A3-A2-A1 (ver abajo) |
| `LAMINAVIAL` (`BR_LAMVIAL`) | Láminas de carretera: seleccione el eje (polilínea o alineamiento) y crea las láminas de planta a lo largo de la vía |
| `LAMINAAUTO` (`BR_LAMINAS`) | Láminas automáticas: seleccione uno o varios predios (o una capa) y genera una lámina por predio |

La cinta, el menú y los comandos salen de una sola lista: `Core/CatalogoAcciones.cs`, con 67 acciones.
Cada acción pulsa el botón del formulario, con los datos y opciones de esa pestaña.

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

## Novedades v1.7

- **Láminas automáticas por lote** (`LAMINAAUTO`): solo seleccionando la poligonal (una, varias o toda una capa) crea por cada predio el layout completo: anotaciones, viewport perimétrico con grilla y norte, ubicación, cuadro técnico, escala gráfica y membrete. Láminas PU-01, PU-02… con correlativo.
- Formato **AUTO** (la hoja más pequeña donde entra el predio) y **giro automático** por rectángulo de área mínima (como el enlaminado de SANEA).
- **Norte magnético** en 4 estilos (Flecha, Estrella, Mono de Nasca, Colibrí de Nasca) con color, esquina y tamaño para el perimétrico y la ubicación.
- **Mapa de ubicación del Perú**: provincia con distritos, distrito resaltado y recuadro del departamento; región, provincia, distrito y **ubigeo** automáticos en el membrete. Límites INEI simplificados (fuente: proyecto público `juaneladio/peru-geojson`, sin licencia declarada): sirven para ubicación, no para deslindes.
- Rótulo del lote: el texto dentro del polígono se usa como `{LOTE}` en el membrete y en el texto del predio; también `{AREA}`, `{PERIMETRO}` y `{LAMINA}`.
- Cotas y ángulos ocultos en el viewport de ubicación.
- **Láminas de carretera** (`LAMINAVIAL`): eje de polilínea o alineamiento de Civil 3D → láminas PP-01, PP-02… con viewport girado por tramo, progresivas, líneas de corte, plano clave, grilla, norte, escala gráfica y membrete con el distrito de cada tramo. También desde la pestaña 8 de BIM_ROMS_CARRETERAS.

## Novedades v1.6

- **Nombres nuevos**: el plugin de carreteras se llama **BIM_ROMS_CARRETERAS** (antes BIM_ROMS_C3D) y el de topografía **BIM_ROMS_UTILIDADES** (antes BIM_ROMS Topografía). Pestañas de cinta, menús y ventanas usan los nombres nuevos.
  - Los comandos anteriores (`BIM_ROMS_C3D`, `BRC3D`, `VIALDG2018`, `BR_TOPO`) siguen funcionando.
  - Los nombres de las DLL no cambian (`BIM_ROMS_C3D.dll`, `BIM_ROMS_Topo.dll`), ni la licencia.
  - El paquete se instala como `BIM_ROMS.bundle`; el instalador quita el `BIM_ROMS_C3D.bundle` anterior para que no se cargue dos veces.
- **Plano perimétrico A3-A2-A1** (`PLANOPERIMETRICO`, BIM_ROMS_UTILIDADES): ventana oscura con secciones Plano, Polígono, Tabla, Grilla, Norte, Membrete y Etiquetas.
  - **Aplicar** anota el predio en el modelo: vértices, marcadores, cotas exterior/interior, ángulos con arco o relleno, hatch.
  - **Generar** crea el layout ISO con:
    - el viewport perimétrico y el de ubicación, cada uno con su escala y su rotación;
    - la grilla de coordenadas recortada al viewport, con 5 formatos de rótulo;
    - el norte y los títulos;
    - el cuadro de datos técnicos WGS-84 en 3 formatos;
    - el membrete editable.
  - Incluye las etiquetas de centroide y de leyenda.
  - La geometría (escala ajustada, grilla girada, cuadro con totales) está en `VialPeru.Normativa/Poligonal/PlanoPerimetrico.cs` y tiene pruebas.

## Novedades de BIM_ROMS_CARRETERAS

**Alineamiento (pestaña 2)**
- Grilla de curvas **por PI**: *Leer PIs* trae deflexión, curva actual, Rmín y Le mín DG-2018. En cada PI se elige
  *Espiral-Curva-Espiral*, *Circular*, *Espiral-Espiral* o *Sin curva*, con radio y Le de entrada/salida propios
  (0 = valor DG-2018). Opción *Reemplazar las curvas existentes*.
- **Offsets a ambos lados**: distancias izquierda y derecha (varias con `;`), con estilo propio.
- Estilo y conjunto de etiquetas del alineamiento.
- Botones de la **cinta Alignment** de Civil 3D (etiquetas, tablas, renumerar tags, Inquiry, propiedades, visor,
  aislar, editor de geometría, criterios de diseño, peralte, visibilidad, Drive, station tracker, perfil de
  superficie, vista de perfil, data shortcuts, offset, conectado, corredor) con el alineamiento ya preseleccionado.

**Perfil y rasante (pestaña 3)**
- *Crear perfil de terreno + vista (1 paso)*: reconoce la superficie, crea el perfil TN y la vista.
  Los nombres repetidos se numeran solos (corrige *The profile name already exists* y *Duplicate ProfileView name*).
- Varias rasantes en el mismo perfil: *Nombre libre (otra rasante)* y *Crear rasante*.
- PIV verticales: *Picar PIV en la vista de perfil*, *Leer PIV de la rasante*, *Actualizar rasante con la grilla*,
  *Agregar PIV*. Curva por PIV: parábola simétrica, asimétrica, **circular** (radio o R = L/A) o sin curva.
- Estilos de rasante y de vista; etiquetas de curvas **convexas** (cresta), **cóncavas** (columpio) y tangentes.
- **Bandas**: cotas de terreno, cotas de rasante, altura de corte/relleno (Perfil 1 = TN, Perfil 2 = rasante),
  geometría horizontal (curvas del alineamiento) y geometría vertical (tangentes y curvas de la rasante).
- **Achurados**: corte, relleno, achurado personalizado con varios límites superiores/inferiores y
  combinación de superficies (estratos), con el estilo de forma elegido.

**Curvas de nivel (pestaña 1)**
- *Crear alineamiento de recorrido* (picando puntos, sin curvas) y *Etiquetar curvas a lo largo del recorrido*:
  cada curva que cruza el recorrido recibe su elevación con el estilo mayor/menor elegido.

**Membretes, layouts y ploteo (pestañas 7, 8 y 9) — sistema BIM_ROMS Ploteo y membretes integrado**
- Comando directo: `PLOTMEMB` abre BIM_ROMS_CARRETERAS en la pestaña de membretes.
- **7 · Membretes**: 20 estilos BIM_ROMS (cajetín derecho, franja inferior, franja vertical; doble marco,
  zonas, logo BIM_ROMS y tabla de revisiones) para 15 formatos (ISO A4–A0, ANSI A–E, ARCH A–E), horizontal o
  vertical, en mm a escala 1:1. Catálogo visual, bloques del dibujo o de una plantilla .dwg/.dwt externa,
  bloques dinámicos (tamaño y orientación), 10 atributos (PROYECTO, PLANO, LAMINA, ESCALA, FECHA, DIBUJO,
  REVISO, APROBO, CODIGO, UBICACION), numeración automática 01/NN, ventana gráfica en el área útil,
  crear layouts numerados y *Sincronizar TODOS los layouts*.
- **8 · Layouts y página**: auto-ajuste de cada layout a su membrete (trazador, papel exacto o el menor donde
  cabe, rotación, área de trazado, escala 1:1 o ajustada, centrado/desfase, CTB, grosores, espacio papel al
  final, ventanas sombreadas) y configuraciones de página guardadas (aplicar / guardar).
- **9 · Ploteo y PDF**: CTB/STB masivo, PDF individual (nombre por layout, lámina, dibujo-layout o
  lámina-plano), PDF multipágina con `.dsd` + `-PUBLISH` (400 a 2400 dpi, sello de trazado), impresión
  directa con copias y transparencias.

**Limitaciones conocidas**
- El PDF multipágina necesita el dibujo guardado y se ejecuta al terminar la operación (PUBLISH en la línea
  de comandos).
- Nada de esto se ha probado aún dentro de Civil 3D (solo compila y pasan las pruebas de la normativa).
- El texto de la banda de corte/relleno depende del contenido del estilo de banda elegido (debe mostrar la
  diferencia de cotas entre Perfil 1 y Perfil 2).
- *Propiedades* abre la paleta PROPERTIES con el alineamiento preseleccionado; no se encontró un nombre de comando
  documentado para el cuadro *Alignment Properties*.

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

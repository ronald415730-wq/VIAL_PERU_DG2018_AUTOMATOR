# BIM_ROMS Topografía + BIM_ROMS_C3D — Estructura, diagnóstico y plan de entregas

Autor: Ing. Ronald Octavio Muro Sandoval – CIP 292149 | Tel: 906490045 | ronald415730@gmail.com | BIM_ROMS

## 1. Dónde vive cada cosa

```
BIM_ROMS_C3D.bundle\                         (lo instala Instalar_BIM_ROMS_C3D.bat)
├─ PackageContents.xml                       carga automática en AutoCAD / Civil 3D 2024-2027
└─ Contents\
   ├─ 2024\ 2025\ 2026\ 2027\                BIM_ROMS_Topo.dll (paneles 0-4) y BIM_ROMS_C3D.dll (módulos 0-10)
   └─ VBA\POLIGONA\                          suite VBA (panel 4): se instala sola con BR_POLIGONA
      ├─ BIM_ROMS_modGlobales.bas            marca, capas, configuración, formato DMS/rumbo, colores
      ├─ BIM_ROMS_modEstilos.bas             MOTOR CENTRAL DE ESTILOS (v2, Entrega 1)
      ├─ BIM_ROMS_modGeometria.bas           lectura, ángulos, área, UTM->geo, 4 compensaciones (v2, Entrega 1)
      ├─ BIM_ROMS_modDibujoPoligonal.bas     ángulos, nodos, vértices, tramos (usa todas las opciones v2)
      ├─ BIM_ROMS_modTablasYResumen.bas      6 resúmenes y 6 cuadros
      ├─ BIM_ROMS_modMembretes.bas           láminas ISO A1-A4 y 4 membretes dibujados
      ├─ BIM_ROMS_modExportExcel.bas         4 temas, fórmulas vivas, 4 métodos, gráfico XY
      ├─ BIM_ROMS_modMemoriasWord.bas        memorias e informes
      ├─ BIM_ROMS_modFormulario.bas          POLIROMS + instalador del formulario
      ├─ BIM_ROMS_frmPoligonalROMS_codigo.txt formulario no modal de 7 pestañas
      └─ POLIROMS.lsp                        cargador AutoLISP de los paneles 0-4

%APPDATA%\BIM_ROMS\BIM_ROMS_LIB\  (o C:\BIM_ROMS_LIB si existe)   biblioteca del usuario
   Membretes\ISO_A1 ... ISO_A4      Leyendas\Topografia, Saneamiento, Vial_DG2018, Catastro, Generales
   Notas_Multileader\               Estilos\  (estilos_personalizados.txt para exportar/importar)
```

## 2. Lo nuevo en la Entrega 1 (suite v2.0.0)

| Pieza | Qué hace |
|---|---|
| `modEstilos` v2 | 10 fuentes (ROMANS, Arial, Arial Black, Calibri, ISOCP, SIMPLEX, Times New Roman, Tahoma, Segoe UI, Consolas), 10 tipos de línea, 9 grosores, 12 patrones de hatch. Cada estilo de ángulo, tramo, vértice, encabezado de cuadro y estilo Word tiene campos ON/OFF, colores ACI/RGB, fuente, altura, tipo de línea, grosor, patrón, escala, transparencia, prefijos/sufijos y rótulos editables. Estilos personalizados: guardar campo, restablecer estilo, restablecer todos, exportar/importar a archivo. Catálogos: 10 membretes con atributos, 6 tipos de memoria × 6 estilos Word, 6 modelos de norte, 4 colectoras GNSS (Trimble, Leica, SurvCE, Topcon), carpetas de la biblioteca y "Refrescar biblioteca". |
| `modGeometria` v2 | Compensación por **mínimos cuadrados** (ecuaciones de condición con pesos: 5", 3 mm + 2 ppm), además de Bowditch, Tránsito y Crandall. Verificación de la suma (n−2)·180°. Normal exterior de cada lado y punto de texto con desplazamiento perpendicular y rotación legible. |
| Dibujo | Usa todas las opciones nuevas: mostrar/ocultar nodo, sombreado, arco, valor, etiqueta y cota; patrón y escala del sombreado; tipo de línea y grosor del arco y de la polilínea; prefijos y sufijos; rótulos VERTICE/NORTE/ESTE/COTA editables. |
| Excel | Lista de métodos con «Mínimos cuadrados» (sus correcciones se calculan en AutoCAD y van en columnas ocultas W y X). |
| Formulario | Nueva pestaña **6 Personalizar estilo**: elegir componente y estilo, ver todos los campos con su valor actual, cambiar cualquiera (listas para fuentes, tipos de línea, patrones y grosores), guardar, restablecer, exportar e importar. Con «vista previa» activa, la última poligonal se redibuja al instante. |
| `POLIROMS.lsp` | Todos los comandos de los paneles 0 a 4. Si el plugin está cargado no los redefine; si no, usa la suite VBA o explica qué hace falta. |

Verificado sin AutoCAD: bloques del código, codificación ANSI, paréntesis del LISP, macros existentes y la matemática de mínimos cuadrados y Crandall (cierre = 0). **No se ha probado dentro de AutoCAD.**

## 3. Diagnóstico de los .dvb que enviaste

| Proyecto | Contenido | Problemas encontrados |
|---|---|---|
| BIM_ROMS_POLIGONALES.dvb | 15 módulos: lotizador, subdivisión por área (Gauss + bisección), anotaciones, tablas, Excel/Word/CSV | **Nombres públicos duplicados en varios módulos** (error de compilación «Nombre ambiguo»): `SubdividirPoligonal` en 3 módulos; `IniciarLotizadorBIM`, `AbrirSubdivisionDirecta`, `ExportarExcelDirecto`, `ExportarWordDirecto`, `ExportarCSVDirecto` en modInicio y modLanzadorBIM; `ReiniciarRegistroVisualVertices`, `DibujarAnotacionesEntidad`, `EscalarTextosDinamicamente` en modAnotaciones y modAnotacionesCAD. Hay que dejar una sola versión de cada uno. |
| BIM_ROMS_UTILITARIOS.dvb | 8 macros: gestor de membretes, ploteo masivo, exportar DWG, bloques dinámicos, poligonales, tablas Excel, catastro PNEZD, lotización masiva | Compila sin nombres duplicados. Se integrará en las entregas 3 y 4. |
| BIM_ROMS_GENERAR_PROTOCLOS_CAD_A_EXCEL.dvb | Protocolos COMI y TOPO, estacado, MLeader de aviso, tabla CAD, Excel en tiempo real | Sin duplicados. Se integrará en la entrega 5. |
| BIM_ROMS_COMPLETO.dvb | 39 componentes (~40 000 líneas): lotes, parcelas, manzanas, vías, memorias, replanteo, Bolivia | `Boundary` y `Menor` públicos en 3 componentes (C_DIVIDE_ARE, UserForm2, Module10); 14 módulos sin `Option Explicit`; bloque «método área negativa» copiado 14 veces (conviene una sola función). Contiene validación de licencia: no se publica su código. |
| POLITAB.lsp | POLITAB, POLIXLS, POLIESC: poligonales con cuadros, numeración continua, Excel | Funciona como programa aparte; sus opciones (numeración continua entre poligonales, cuadro resumen) se pasarán al panel 1. |

## 4. Plan de entregas hacia el plugin de Civil 3D

La meta es que **todo** quede dentro del plugin (C#, sin depender del módulo VBA), con una pantalla propia y visor en vivo por botón.

| Entrega | Contenido |
|---|---|
| 1 (hecha, 1.4.0) | Motor de estilos v2, geometría v2 con mínimos cuadrados, personalización completa, cargador LISP, diagnóstico. |
| 2 (hecha, 1.5.0) | Motor de estilos y compensación en C#. Cálculo en VialPeru.Normativa con 35 pruebas automáticas: `Poligonal/Compensacion.cs` (4 métodos), `EstiloPoligonal.cs` (estilos A-F y personales, XML) y `DisenoAnotacion.cs` (geometría común a dibujo y vista previa). Dibujo en BIM_ROMS_Topo con `modEstiloPoligonal.cs`. Ventana `frmPoligonalEstilos` con visor en vivo para TOPOPOLIG, POLIG y BOWDITCH; comandos -TOPOPOLIG, -POLIG, -BOWDITCH y BR_TOPOREAP. Los estilos C# se guardan en `%APPDATA%\BIM_ROMS\estilos_poligonal.xml`, separados del registro de estilos VBA. |
| 3 | Pantallas con visor de TRAZAPOL, ACOTACURVA, REPLANTEO y del panel 4 completo en C#; lotizador y subdivisión por área (de BIM_ROMS_POLIGONALES, ya sin duplicados). |
| 4 | Panel 2 y gestor de láminas: 10 membretes con atributos, biblioteca BIM_ROMS_LIB con «Refrescar», edición masiva de atributos con Excel, renombrado de layouts, leyendas y MLEADER replicados en la misma coordenada de todos los layouts (de BIM_ROMS_UTILITARIOS). |
| 5 | Panel 3 y memorias Word: 6 tipos × 6 estilos, portada, índice, gráficos 300 DPI, anexo fotográfico, .docx + .pdf; colectoras GNSS; protocolos COMI/TOPO. |
| 6 | Módulo 3 Perfil y rasante con bandas, y la integración de BIM_ROMS_COMPLETO (lotes, parcelas, manzanas, vías). |

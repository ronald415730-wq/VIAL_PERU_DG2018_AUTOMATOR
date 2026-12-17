# BIM_ROMS_TOPOGRAFIA_POLIGONA v2.0.0

Suite VBA para AutoCAD / Civil 3D: dibujo, cuadros, láminas, memorias, informes y Excel de poligonales.
Autor: Ing. Ronald Octavio Muro Sandoval – CIP 292149 | Tel: 906490045 | ronald415730@gmail.com – © 2026 BIM_ROMS.

## Estructura modular

| Módulo | Función |
|---|---|
| `BIM_ROMS_modGlobales` | Constantes de marca, capas, estilos de texto, tipos `TPoligonal`/`TConfig`, formato (DMS, rumbo, miles), colores RGB/ACI, transparencia, XData, configuración en el registro, gancho de licencia. |
| `BIM_ROMS_modEstilos` | Enums y parámetros de **todos** los estilos (4 ángulo, 4 tramo, 4 vértice, 6 resumen, 6 modelos de tabla, 4 temas Excel, 4 membretes, 4 memorias, 3 informes, 3 métodos). Los estilos son datos: el dibujo no repite código. |
| `BIM_ROMS_modGeometria` | Lectura de LW/2D/3D-polilíneas (con arcos), ángulos internos, azimuts, área/perímetro/centroide, UTM→geográficas WGS84 + factor k, compensación Bowditch / Tránsito / Crandall. |
| `BIM_ROMS_modDibujoPoligonal` | `POL_DIBUJAR`, `POL_REAPLICAR`, `POL_BORRAR`: sectores sombreados, cotas angulares DMS, nodos, MLeader de vértice, etiquetas de tramo por plantilla `{L} {AZ} {RUMBO} {TRAMO} {INFO}`. |
| `BIM_ROMS_modTablasYResumen` | `POL_RESUMEN` (6 estilos en el centroide) y `POL_CUADRO` (6 modelos como AcadTable con cebra y totales). |
| `BIM_ROMS_modMembretes` | `POL_LAMINA`: layout ISO A1–A4, DWG To PDF.pc3, ventana a escala, 4 membretes. |
| `BIM_ROMS_modExportExcel` | `POL_EXCEL` (4 temas; hojas Resumen, Cuadro Construcción, Cálculo Compensación, PNEZD con fórmulas vivas y gráfico XY) y `POL_CSV`. |
| `BIM_ROMS_modMemoriasWord` | `POL_MEMORIA` (SUNARP, subdivisión, levantamiento/GNSS, alcantarillado/vías) y `POL_INFORME` (cierre y compensación, control de calidad, resumen ejecutivo). |
| `BIM_ROMS_modFormulario` | `POLIROMS` (punto de entrada), `POL_ACERCA`, `POL_REINSTALAR_FORM`. Crea solo el UserForm desde el bloque `'|`. |
| `BIM_ROMS_frmPoligonalROMS` | Formulario NO modal con MultiPage de 6 páginas y vista previa en vivo (se genera desde `BIM_ROMS_frmPoligonalROMS_codigo.txt`). |
| `lisp/POLIROMS.lsp` | Lanzador: carga el `.dvb`, banner de créditos, comando `POLIROMS` y atajos. |

## Instalación (una sola vez)

1. AutoCAD > `VBAIDE` > Archivo > Importar: los 9 archivos `src/*.bas`.
2. En AutoCAD active el acceso al modelo de objetos de VBA si se lo pide (`Herramientas > Opciones` del VBAIDE / seguridad de macros).
3. Escriba `-VBARUN POLIROMS`. La primera vez crea el formulario `BIM_ROMS_frmPoligonalROMS`.
4. En VBAIDE: Archivo > Guardar como `BIM_ROMS_TOPOGRAFIA_POLIGONA.dvb`, en la carpeta de `POLIROMS.lsp`.
5. `APPLOAD` > `POLIROMS.lsp` (agréguelo al Conjunto de inicio). Desde entonces basta con escribir **POLIROMS**.

## Comandos

`POLIROMS` (formulario) · `POLDIB` · `POLREAP` · `POLBOR` · `POLRES` · `POLCUADRO` · `POLLAM` · `POLXLS` · `POLCSV` · `POLMEM` · `POLINF`
(o `-VBARUN POL_DIBUJAR`, `POL_EXCEL`, etc.)

## Notas

- Precisión: coordenadas y distancias 0.000, área en ha 0.0000, segundos con 0 o 2 decimales (configurable).
- Licencia: `#Const CON_LICENCIA = 0` en `modGlobales`. Para exigirla, póngala en 1 y ajuste en `LicenciaOK` el nombre real de la función de `BIM_ROMS_Licencia`.
- Estado: solo revisión estática (bloques, cp1252, macros, matemática de Crandall). **Aún no se ha probado en AutoCAD.**

Vea ESTRUCTURA_Y_PLAN.md: novedades de la v2.0 (Entrega 1), diagnóstico de los .dvb anteriores y plan de entregas.

# BIM_ROMS · Instalador para AutoCAD y Civil 3D 2024 / 2025 / 2026 / 2027

BIM_ROMS · Ing. Ronald Muro Sandoval

> **Manual completo:** abra `Manual_BIM_ROMS.html` (doble clic, se ve en cualquier navegador). Tiene índice, buscador de comandos e imágenes. Después de instalar también queda en `%APPDATA%\Autodesk\ApplicationPlugins\BIM_ROMS.bundle\Contents\`.

## Instalar

1. Cierre AutoCAD y Civil 3D.
2. Clic derecho en el ZIP → **Propiedades** → marque **Desbloquear** → **Aceptar**.
3. Descomprima **todo** el ZIP.
4. Doble clic en **`Instalar_BIM_ROMS.bat`**.
5. Abra el programa:
   - **AutoCAD y Civil 3D**: pestaña de cinta y menú **BIM_ROMS_UTILIDADES**.
   - **Civil 3D** además: pestaña de cinta y menú **BIM_ROMS_CARRETERAS** (con el módulo 10 · Topografía).
   - Si no ve la barra de menús, escriba `MENUBAR` y luego `1`.

No hace falta NETLOAD, APPLOAD ni agregar ubicaciones de confianza. Si antes cargaba las DLL con APPLOAD (Startup Suite), quítelas de esa lista.
Si usa otra aplicación "BIM_ROMS_UTILIDADES" (LISP o VBA) con los mismos nombres de comando, descárguela para evitar choques.

El grupo 4 (Poligonal ROMS) usa el módulo VBA de AutoCAD: si no lo tiene, instale "AutoCAD VBA Enabler" de su versión (descarga gratuita de Autodesk). La primera vez que use un comando BR_POL* la suite se instala sola (unos segundos) y queda guardada para las siguientes sesiones.

La licencia se pide la primera vez. La clave se escribe oculta y no se muestra en pantalla.

## BIM_ROMS_UTILIDADES (AutoCAD y Civil 3D)

| Menú | Comando | Qué hace |
|---|---|---|
| 1. Poligonales, Curvas y Replanteo | `TOPOPOLIG` | Suite maestra con ventana y vista previa en vivo. Trae 6 estilos de fábrica (A Clásico, B Catastral SUNARP, C Moderno a colores, D Minimalista, E Ingeniería vial, F Presentación ejecutiva) y permite crear estilos personales. Cada opción es editable: colores ACI/RGB (con el diálogo de color de AutoCAD), 10 fuentes, tipos y grosores de línea, patrón, escala y transparencia del achurado, prefijos y sufijos, e interruptores ON/OFF por elemento. Botones: Aplicar, Reaplicar, Guardar estilo, Renombrar, Restablecer, Eliminar, Exportar, Importar y Ajustar tamaños. `-TOPOPOLIG` trabaja en la línea de comandos con el estilo activo. |
| | `TRAZAPOL` | Trazar poligonal por azimut o rumbo y distancia |
| | `POLIG` | La misma ventana, en modo solo acotar y cuadro (sin achurado ni Excel). `-POLIG` en la línea de comandos |
| | `ACOTACURVA` | Acotar longitud de arco en curvas (R, L, Δ, cuerda) |
| | `BOWDITCH` | Ventana de compensación con libreta de campo (ángulos G-M-S y lados) o polilínea. Tiene 4 métodos: Bowditch, Tránsito, Crandall y mínimos cuadrados (σ ángulo, mm + ppm). Calcula tolerancias angular (k√n) y lineal (1/N), compara los métodos y dibuja la poligonal compensada anotada, con su cuadro y Excel. `-BOWDITCH` es el Bowditch clásico en la línea de comandos |
| | `BR_TOPOREAP` | Reaplica el estilo activo a todas las poligonales ya anotadas |
| | `REPLANTEO` | Planilla de replanteo con estación total: azimut, ángulo y distancia |
| 2. Cartografía y Láminas ISO | `GRILLAUTM` | Grilla de coordenadas UTM |
| | `NORTESC` | Norte geográfico y magnético, y escala gráfica |
| | `LEYENDA` | Cuadro de leyenda de las capas |
| | `MEMBRETE` | Marco ISO A0 a A4 con membrete CIP a escala |
| | `AUTOLAYOUT` | Layout automático: papel ISO, marco y ventana a escala |
| | `PLANOPERIMETRICO` | Plano perimétrico y de ubicación A3-A2-A1: anotación del predio, grilla, norte, cuadro técnico y membrete |
| `LAMINAVIAL` | Láminas de carretera a lo largo del eje (polilínea o alineamiento): progresivas, líneas de corte, plano clave y membrete |
| `LAMINAAUTO` | Láminas automáticas: seleccione los predios (o una capa) y crea una lámina por predio con grilla, norte, cuadro, ubicación y membrete |
| 3. GNSS, Google Earth y Memorias Word | `IMPORTCSV` | Importar puntos de campo (PNEZD, PENZD, ...): puntos COGO en Civil 3D, puntos con textos en AutoCAD |
| | `EXPORTGNSS` | Exportar puntos para la colectora (PENZD, PNEZD o lat/lon) |
| | `EXPORTKML` | Exportar poligonales y puntos a Google Earth |
| | `MEMORIAWORD` | Memoria descriptiva Word con linderos, área y cuadro técnico |
| 4. Poligonal ROMS (suite de estilos) | `BR_POLIGONA` | Ventana no modal con vista previa: 4 estilos de ángulo, 4 de tramo, 4 de vértice/MLeader, 6 resúmenes, 6 cuadros, 4 membretes, 4 memorias, 3 informes y 4 temas de Excel |
| | `BR_POLDIB` · `BR_POLREAP` · `BR_POLBOR` | Dibujar, reaplicar o borrar las anotaciones con el estilo activo |
| | `BR_POLRES` · `BR_POLCUADRO` | Resumen en el centroide (6 estilos) y cuadro técnico (6 modelos) |
| | `BR_POLLAM` | Lámina ISO A1–A4 con DWG To PDF y membrete |
| | `BR_POLXLS` · `BR_POLCSV` | Excel con fórmulas vivas y compensación Bowditch/Tránsito/Crandall; CSV |
| | `BR_POLMEM` · `BR_POLINF` | Memorias Word (SUNARP, subdivisión, GNSS, alcantarillado) e informes de cierre y calidad |
| | `BR_POLREINST` | Vuelve a instalar la suite VBA desde el paquete |
| Opciones | `BR_TOPO` | Ventana de opciones: colores, radios, textos, patrones, escala, datos del proyecto, colores de capas |

Cuadro de datos técnicos: VÉRTICE · TRAMO · DISTANCIA · RUMBO (G-M-S) · AZIMUT · ÁNGULO · ESTE · NORTE (UTM). Cada elemento va en su capa BR-TOPO-*, BR-CARTO-* o BR-PTO-*, con su color.

## BIM_ROMS_CARRETERAS (Civil 3D)

| Opción | Cómo |
|---|---|
| **Ventana completa** | Botón **Abrir BIM_ROMS_CARRETERAS** de la cinta, o el comando `BIM_ROMS_CARRETERAS` / `BRC3D` |
| **Cinta y menú** | Un panel por módulo (0 a 10): botón para abrir esa pestaña, acciones directas y la lista de acciones |

| Comando | Qué hace |
|---|---|
| `BIM_ROMS_CARRETERAS`, `BRC3D` | Abre la ventana completa |
| `BR_PLANTILLA` … `BR_PLOTEO` | Abre la pestaña 0 a 9 |
| `BR_ACCION` | Ejecuta una acción por el nombre de su botón (p. ej. `BR_ACCION btnCrearTin`) |
| `PLOTMEMB` | Abre la pestaña de membretes |
| `BIM_ROMS_LICENCIA` | Activa o renueva la licencia |
| `BR_CINTA`, `BR_TOPO_CINTA` | Vuelven a crear las pestañas de cinta y los menús |

## Desinstalar

Doble clic en **`Desinstalar_BIM_ROMS.bat`**. La licencia y las opciones se conservan.

## Estilos de poligonal (Entrega 2, versión 1.5.0)

Los estilos se guardan en `%APPDATA%\BIM_ROMS\estilos_poligonal.xml`. Para compartir un estilo, use Exportar e Importar (archivo .xml). Los estilos de fábrica A-F no se pueden borrar, pero sí restablecer. Lo que muestra la vista previa se calcula con la misma geometría que el dibujo.

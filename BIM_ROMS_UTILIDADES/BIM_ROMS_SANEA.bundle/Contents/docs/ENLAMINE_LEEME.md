# BIM_ROMS_SANEA · Enlamine automático

**Ing. Ronald Octavio Muro Sandoval** · CIP 292149 | DNI 41573037
BIM_ROMS | HMX Ingeniería & Capacitación | BIM_ROMS_TOPOGRAFIA_POLIGONA
Tel. 906490045 · ronald415730@gmail.com · Chiclayo, Lambayeque, Perú

El módulo funciona en AutoCAD y Civil 3D 2024, 2025, 2026 y 2027. Las coordenadas se muestran con precisión 0.000.

## Instalar, reinstalar o desinstalar

1. Descomprima **todo** el ZIP.
2. Ejecute **`Instalador\BIM_ROMS_SANEA_Instalador.bat`**. Se abre este menú:

| Opción | Qué hace |
|---|---|
| **1 Instalar** | Copia `BIM_ROMS_SANEA.bundle` a `%APPDATA%\Autodesk\ApplicationPlugins` y crea `C:\BIM_ROMS_UTILIDADES\Planos_PDF`, `Excel` y `Config`. Si el plugin ya estaba instalado, lo actualiza. |
| **2 Reinstalar** | Guarda un respaldo, borra la instalación y vuelve a instalar. Si algo falla, restaura la versión anterior. |
| **3 Desinstalar** | Borra el bundle. Pide confirmación. **La licencia se conserva.** |
| **4 Estado** | Muestra la versión instalada y las versiones de AutoCAD listas. |

Cada opción tiene también su propio `.bat` de un clic: `Instalar_…`, `Reinstalar_…` y `Desinstalar_…`. Para scripts, use:

```
Gestor_BIM_ROMS_SANEA.ps1 -Accion Instalar|Reinstalar|Desinstalar|Estado -Silencioso
```

AutoCAD debe estar cerrado. El instalador lo detecta y espera a que lo cierre. No hacen falta permisos de administrador.

## Comandos

Cada comando abre la **misma ventana**, con todas las herramientas y la **vista previa en vivo** de la lámina. La ventana se abre en la pestaña que corresponde al comando.

| Comando | Atajo LISP | Pestaña / función |
|---|---|---|
| `ROMS_ENLAMINAR_AUTO` | `ENL` | 1 · Poligonales: seleccionar en el dibujo o por capas (LOTE, MANZANA, PARCELA, DME_PLATAFORMA), marcar o desmarcar, resaltar |
| `ROMS_MEMBRETE_12` | `MBR12` | 2 · 12 membretes ISO A0–A4 (horizontal / vertical), formato AUTO, escala 1/50…1/50000, margen de 5 % a 25 % |
| `ROMS_NORTE_12` | `NOR12` | 3 · 12 nortes que giran solos con la ventana gráfica (TwistAngle) |
| `ROMS_UBICACION_12` | `UBI12` | 4 · 12 planos de ubicación: Perú → departamento → provincia → distrito, zona 17S/18S/19S, factor k, ventana secundaria de 1/5000 a 1/25000 |
| `ROMS_TEXTOS_12` | `TXT12` | 5 · 12 diseños de rótulos del lote: color de números, letras, máscara y relleno, **transparencia**, 12 estilos de texto |
| `ROMS_GRILLA_UTM_VP` | `GRUTM` | 6 · Grilla UTM de 0.13 mm: cruces o líneas, etiquetas internas o externas, espaciamiento automático |
| `ROMS_ENLAMINE_PROYECTO` | — | 7 · Datos del membrete (proyecto, propietario, ubicación, fecha, CIP…) |
| `ROMS_EXPORTAR_PDF` / `ROMS_ENLAMINE_EXCEL` | `EPDF` / `EXLS` | 8 · Salida: PDF a `C:\BIM_ROMS_UTILIDADES\Planos_PDF\`, Excel de ida y vuelta |
| `-ROMS_ENLAMINAR_AUTO` | `ENLL` | Lo mismo por línea de comandos, sin ventana |
| `ROMS_NORTE_SINCRONIZAR` | `NORS` | Gira todos los nortes según su ventana gráfica |
| `ROMS_ENLAMINE_DESDE_EXCEL` | `EXLI` | Escribe en los membretes los cambios hechos en el Excel |

La configuración se guarda en `C:\BIM_ROMS_UTILIDADES\Config\enlamine.cfg`.

## Flujo de ROMS_ENLAMINAR_AUTO

1. Seleccione las polilíneas cerradas.
2. El módulo calcula el área, el perímetro, el centroide y los vértices únicos (tolerancia de 0.001), y el rectángulo de área mínima.
3. Elige el formato y una escala normalizada. Gira la vista para el mejor ajuste, con un margen de 10 a 15 %.
4. Crea el layout `LAMINA_01_LT-01` (dispositivo DWG To PDF, papel ISO, 1:1 en mm).
5. Inserta el membrete con sus atributos, la ventana bloqueada, el norte, la escala gráfica, la grilla UTM y el plano de ubicación (localizado automáticamente desde el centroide).
6. Agrega los rótulos del lote en el modelo y hace ZOOM EXTENSIÓN.
7. **Modo masivo:** crea un layout por lote.

## Limitaciones (léalas)

- **Bloques dinámicos:** la API .NET de AutoCAD no permite crear parámetros dinámicos. Los membretes son bloques con atributos, uno por estilo y formato. La rotación del norte se sincroniza por código con un reactor al terminar cada comando. Si quiere un bloque dinámico, puede convertirlo con BEDIT.
- **Límites del Perú:** los polígonos INEI se tomaron del repositorio público `juaneladio/peru-geojson`, que no declara licencia. Son simplificados (unos 225 KB) y sirven para planos de ubicación, **no para deslindes**.
- **Pruebas:** el código compila para 2024, 2025, 2026 y 2027, y las pruebas del núcleo pasan. **Todavía no se ha probado dentro de AutoCAD.** Haga la primera prueba en un dibujo de copia.

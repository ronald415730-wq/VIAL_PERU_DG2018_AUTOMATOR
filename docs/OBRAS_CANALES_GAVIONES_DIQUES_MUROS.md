# BIM_ROMS_CARRETERAS · Obras: canales, gaviones, diques y muros (módulos 11–14)

Comandos: `BR_CANALES`, `BR_GAVIONES`, `BR_DIQUES`, `BR_MUROS` (o las pestañas 11–14 de `BIM_ROMS_CARRETERAS`).

## Cómo se trabaja (igual en las 4 pestañas)
1. **Modelo de inicio**: elija uno y pulse *Aplicar modelo*.
2. **Grilla de parámetros**: cada cambio redibuja la **vista previa en vivo** (rueda = zoom, arrastrar = mover, doble clic = encuadrar) y recalcula verificaciones y metrados.
3. **Dibujar (pide punto)**: pique el punto de inserción.
   - Dentro de una **vista de sección** o de **perfil**: se leen la cota, la exageración vertical y, si eligió una superficie, la cota del terreno.
   - Gaviones, diques y muros piden además (opcional) el punto de la **corona**: con Enter se usa la cota escrita.
4. Se dibuja con polilíneas en capas `BR-OBRA-*`, achurados por material, etiquetas con directriz y descripción, cotas, niveles, título y cuadro de metrados. Todo queda en un **grupo** con sus parámetros guardados.
5. **Seleccionar obra del dibujo** → cambie datos → **Actualizar obra activa**: se redibuja en el mismo sitio (por ejemplo, cambie la socavación y la uña del dique se actualiza sola).
6. **Dibujar y crear subensamblaje**: deja seleccionados los contornos y lanza `CreateSubFromPline` de Civil 3D. Indique el origen (el punto de inserción) y el nombre; luego agréguelo al ensamblaje.
7. **Capas, colores y achurados…**: tabla editable (capa, color ACI, patrón, escala, ángulo, descripción). Se guarda en `%APPDATA%\BIM_ROMS\obras_materiales.cfg`.

## 11 · Canales y revestimientos
- Formas: rectangular, trapezoidal, triangular y circular.
- Tirante: dato, o normal por caudal (Manning). Tirante crítico, Froude y borde libre USBR automático.
- Revestimiento: concreto simple, concreto armado, mampostería, geomembrana o sin revestir; uña de coronación, solado, juntas y excavación.
- Herramientas: base de máxima eficiencia y curva tirante–caudal.

## 12 · Gaviones y colchón Reno
- Cajas 1×1×1, 1.5×1×1, 2×1×1, 3×1×1, 4×1×1, 2×1×0.5, 3×1×0.5 y 2×1.5×1.
- Reno 5×2×0.50, 5×2×0.30, 6×2×0.30/0.23/0.17 y 4×2×0.30.
- Modelos: escalonado exterior, escalonado interior, vertical y solo colchón.
- Hileras automáticas por cotas: base (subrasante) → corona. Inclinación, desplante, colchón antisocavación, geotextil y filtro.
- Estabilidad: volteo, deslizamiento, excentricidad y presión.
- **Distribuir en planta**: cajas a lo largo de una polilínea, hacia el lado indicado.

## 13 · Diques de protección ribereña
- Enrocado en talud: espesor automático 2·D50 (Isbash) o dato. Altura dato, hasta la corona o hasta NAME + resguardo. Berma (ancho de corona del enrocado).
- Uña de enrocado: profundidad automática = socavación + margen; ancho automático = 1.5 × profundidad.
- Filtro de grava y geotextil a elegir. **➕ Agregar geotextil a la lista** permite añadir uno que no esté (se guarda en `%APPDATA%\BIM_ROMS\geotextiles.cfg`).
- Verificaciones: borde libre, espesor ≥ 2·D50, enrocado ≥ NAME, talud ≥ 1.5:1 y uña ≥ socavación.

## 14 · Muros de contención
- Tipos: gravedad ciclópeo, semigravedad ciclópeo, voladizo T, voladizo L y con contrafuertes.
- Elementos: zapata (punta, talón, solado), pantalla con talud frontal, diente, contrafuertes, filtro, geotextil, lloraderos y relleno.
- Cálculo: Rankine con sobrecarga y sismo (Mononobe-Okabe simplificado, kh), FSv, FSd, excentricidad, presiones, y acero de pantalla, talón y punta (predimensionamiento).
- **Predimensionar** y **Ampliar zapata hasta cumplir**: los modelos de inicio ya salen cumpliendo todas las verificaciones.

> Los cálculos son de predimensionamiento: verifique corte, anclajes y la memoria definitiva con el especialista.

## Pestaña 4 · Subensamblajes .pkt (mejorado)
- Carpeta **con subcarpetas**, **agregar archivos sueltos** (selección múltiple), **arrastrar y soltar** archivos o carpetas, y buscador por nombre.
- **Ver parámetros del .pkt**: lee del paquete los parámetros de entrada, objetivos y códigos.
- Ordenar con ▲/▼, vaciar las listas, espejo izquierda = derecha y tipo de ensamblaje.
- **Importar al dibujo** sin crear ensamblaje, o **agregar a un ensamblaje existente**.
- Guardar y cargar la configuración (`.brpkt`). La última configuración se recuerda sola.
- Se validan los archivos inexistentes o dañados antes de armar.

## Corrección
- Pestañas 8 y 9 (Layouts y Ploteo): se corrigió *"Unable to cast DictionaryEntry to DBDictionaryEntry"* en Civil 3D 2025, 2026 y 2027.

# BIM_ROMS Topografía · Memoria descriptiva y memoria de cálculo

Comandos:
- `MEMORIAWORD`: memoria descriptiva completa con anexos.
- `MEMORIACALCULO`: solo la memoria de cálculo.

En ambos se seleccionan las poligonales cerradas del predio.

## Contenido de la memoria descriptiva
- **Portada**: tipo de trabajo, proyecto, propietario, ubicación, profesional y CIP, empresa y fecha.
- **Índice automático**: Word lo actualiza al abrir; acepte «actualizar campos».
- **Encabezado y pie** con «Página X de Y».

1. **Generalidades**: definición, objetivo general, objetivos específicos, alcance, base legal y normativa.
2. **Antecedentes**.
3. **Ubicación**:
   - política y geográfica (centroide en UTM, latitud/longitud y altitud);
   - **croquis del predio con grilla UTM, norte geográfico y magnético (con la declinación configurada) y barra de escala gráfica**;
   - accesos y descripción del terreno.
4. **Sistema de referencia y control geodésico**: parámetros WGS84/UTM y puntos de control.
5. **Metodología**: trabajos preliminares, campo y gabinete.
6. **Equipos de precisión**: tabla con marca, modelo, serie, precisión y cantidad; además el software usado.
7. **Materiales y recursos**.
8. **Personal**.
9. **Descripción técnica del predio**: linderos por frente, área y perímetro (UTM y topográficos) y cuadro de datos técnicos.
10. **Conclusiones y recomendaciones**, y firma.

### Anexos
- **Anexo 1 · Certificados de calibración**: tabla con N° de certificado, laboratorio y vigencia. Los escaneos JPG/PNG de la carpeta se insertan a página completa; los PDF se listan para adjuntarlos.
- **Anexo 2 · Panel fotográfico**: fotos de la carpeta (1 a 4 por página) con leyenda numerada.
  - La leyenda es el nombre del archivo, por ejemplo `01_vista_general.jpg` → «Vista general».
  - Para leyendas propias, use `leyendas.txt` con líneas `archivo.jpg|leyenda`.
- **Anexo 3 · Memoria de cálculo**:
  - criterios y fórmulas;
  - coordenadas UTM y geográficas;
  - ángulos internos con comprobación (n−2)·180°;
  - azimuts, rumbos, distancias UTM y topográficas, factor k por lado, proyecciones ΔE/ΔN y cierre;
  - área por Gauss con productos cruzados;
  - factores de escala, elevación y combinado;
  - área y perímetro topográficos.
- **Anexo 4 · Relación de planos**.

## Dónde se llenan los datos
Ventana **BIM_ROMS Topografía → pestaña 3 → categoría «10. Memoria descriptiva»**:
- tipo de trabajo, finalidad, antecedentes, accesos, descripción del terreno, altitud, puntos de control y fecha de campo;
- **lista de equipos** (botón …): agregar o quitar equipos con serie, certificado, laboratorio y fechas;
- software, materiales, personal, base legal y conclusiones (un ítem por línea);
- carpeta de fotos, carpeta de certificados, fotos por página e incluir memoria de cálculo.

Los textos admiten los campos `{PROYECTO}`, `{PROPIETARIO}`, `{UBICACION}`, `{TIPO}`, `{FINALIDAD}`, `{AREA}`, `{PERIMETRO}`, `{FECHA}` y `{PROFESIONAL}`.

> Revise la vigencia de las normas citadas antes de presentar el expediente.

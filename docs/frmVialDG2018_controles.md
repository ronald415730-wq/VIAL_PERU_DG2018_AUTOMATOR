# Diseño de controles de `frmVialDG2018`

Formulario no modal (`Application.ShowModelessDialog`), abierto con el comando `VIALDG2018`.
Tiene dos partes: arriba un `TabControl` (`tabPrincipal`) con 7 pestañas desplazables; abajo el
registro (`lstLog`) y los botones generales. Cada botón llama a un solo método de módulo mediante
`Ejecutar(nombre, acción)`, que corre en contexto de comando y vuelve a llenar las listas al terminar.

Convención de nombres: `btn` botón, `txt` cuadro de texto, `cbo` lista desplegable, `num` valor
numérico, `chk` casilla, `rb` opción, `lst` lista, `clb` lista con casillas, `dgv` grilla.

## Controles generales

| Control | Tipo | Función |
|---|---|---|
| `tabPrincipal` | TabControl | Contiene las 7 pestañas |
| `lstLog` | ListBox | Registro: recibe `Log.Mensaje` (también va a la línea de comandos) |
| `btnActualizarListas` | Button | `ActualizarTodo()`: vuelve a leer estilos, grupos, superficies, alineamientos, ensamblajes y corredores |
| `btnLimpiarLog` | Button | Limpia el registro |

## Pestaña 0 · Plantilla y estilos → `modPlantillaEstilos`

| Control | Tipo | Módulo / método | Función |
|---|---|---|---|
| `txtPlantillaDwt` + `btnExaminarDwt` | TextBox + Button | — | Ruta del `.dwt` |
| `btnNuevoDesdeDwt` | Button | `NuevoDibujoDesdePlantilla(dwt)` | Abre un dibujo nuevo basado en la plantilla |
| `btnImportarEstilos` | Button | `ImportarEstilosDesdePlantilla(dwt)` | Copia todos los estilos de la plantilla al dibujo actual (los sobrescribe) |
| `btnListarEstilos` | Button | `ListarEstilosDibujo()` | Llena los 23 combos |
| `cboEstilo[CategoriaEstilo]` (23) | ComboBox | `ConfiguracionEstilos` | Un combo por categoría: punto, etiqueta de punto, superficie, etiqueta de curva de nivel, alineamiento, conjunto de etiquetas de alineamiento, perfil, etiquetas de perfil, vista de perfil, bandas de perfil, línea de muestreo, etiqueta de línea de muestreo, sección, etiquetas de sección, vista de sección, bandas de sección, ensamblaje, corredor, conjunto de códigos, forma, tabla de material, tabla de volumen total y tabla QTO |

## Pestaña 1 · Puntos y superficie → `modPuntosSuperficie`

| Control | Tipo | Módulo / método | Función |
|---|---|---|---|
| `txtArchivoPuntos` + `btnExaminarPuntos` | TextBox + Button | — | Archivo CSV/TXT/PRN |
| `cboFormatoPuntos` | ComboBox | `FormatosPuntos()` | Formatos de importación de Civil 3D (PNEZD, PENZD, coma o espacio) |
| `cboGrupoPuntos` | ComboBox editable | `GruposDePuntos()` | Grupo de destino u origen; si no existe, se crea |
| `btnImportarPuntos` | Button | `ImportarPuntos(archivo, formato, grupo, estilos)` | Importa y aplica los estilos de punto y etiqueta al grupo |
| `cboSeparador`, `chkOrdenPENZD`, `chkSoloSeleccion` | ComboBox, CheckBox | — | Opciones de exportación |
| `btnExportarPuntos` | Button | `ExportarPuntos(archivo, grupo, penzd, sep, selección)` | Exporta el grupo o los puntos picados |
| `txtNombreSuperficie` | TextBox | — | Nombre de la TIN |
| `numIntMenor`, `numIntMayor` | NumericUpDown | — | Intervalos de curvas de nivel (m) |
| `chkLimpiarTin`, `numLongMaxima` | CheckBox, NumericUpDown | — | Longitud máxima de triángulo; 0 = automática (3 × espaciamiento medio) |
| `chkEnvolvente` | CheckBox | `AplicarContornoEnvolvente` | Aplica el contorno exterior tras crear la TIN |
| `btnCrearTin` | Button | `CrearSuperficieTin(...)` | Crea la TIN desde el grupo |
| `cboSuperficie` | ComboBox | `Superficies()` | Superficie existente |
| `btnContorno` | Button | `AplicarContornoEnvolvente(id)` | Contorno exterior (shrinkwrap) no destructivo |
| `cboEtiquetaMayor`, `cboEtiquetaMenor`, `numSeparacionEtiq` | ComboBox, NumericUpDown | — | Estilos y separación de etiquetas |
| `btnEtiquetarCurvas` | Button | `EtiquetarCurvasNivel(...)` | Etiquetas de curvas de nivel a intervalo |

## Pestaña 2 · Alineamiento DG-2018 → `modAlineamientoDG2018`

| Control | Tipo | Módulo / método | Función |
|---|---|---|---|
| `cboClasificacion` | ComboBox | `ClasificacionVia` | Autopista 1.ª o 2.ª, carretera 1.ª, 2.ª o 3.ª clase |
| `cboOrografia` | ComboBox | `Orografia` | Plano, ondulado, accidentado o escarpado; sugiere la zona de peralte |
| `cboZonaPeralte` | ComboBox | `ZonaPeralte` | Define emáx (6/8/12/8 %) |
| `numVelocidad` | NumericUpDown | — | Velocidad de diseño (km/h); se copia a la pestaña 3 |
| `numAnchoCarril`, `numCarrilesGiran`, `numCarrilesTotales` | NumericUpDown | — | Para espiral mínima y sobreancho |
| `chkEspirales` | CheckBox | — | Curva espiral-circular-espiral o sólo circular |
| `numRadioDefecto`, `txtRadiosPorPI` | NumericUpDown, TextBox | — | Radio por PI (`;`); 0 = Rmín |
| `lblCriterios` | Label | `DG2018.*` | Muestra en vivo el rango de V, emáx, Rmín, Le mín y sobreancho, y avisa si V está fuera de rango |
| `txtNombreAlineamiento` | TextBox | — | Nombre |
| `btnAlinPolilinea` | Button | `CrearDesdePolilinea(...)` | Pide una polilínea y crea el eje |
| `btnAlinDesdeCero` | Button | `CrearDesdeCero(...)` | Pica PIs en pantalla y crea tangentes |
| `cboAlineamiento` | ComboBox | `Alineamientos()` | Alineamiento de trabajo |
| `btnInsertarCurvas` | Button | `InsertarCurvas(id, par)` | Inserta espiral-circular-espiral o circular en cada PI con el radio y la espiral DG-2018 |
| `btnVerificarAlin` | Button | `VerificarAlineamiento(id, par)` | Llena `dgvCurvas` y marca en rojo lo que no cumple |
| `btnEtiquetarAlin` | Button | `EtiquetarAlineamiento(id, estilos)` | Etiquetas de geometría (PC, PT, PI, TE, EC, CE, ET) |
| `btnPeralte` | Button | `AplicarPeralte(id, par)` | Calcula y aplica las estaciones críticas de peralte |
| `btnExportarVerif` | Button | `ExportarVerificacion(filas, csv)` | Exporta la tabla de curvas |
| `dgvCurvas` | DataGridView | `FilaCurva` | PI, tipo, progresivas, R, Rmín, Le, Le mín, e, sobreancho, cumple y observaciones |

## Pestaña 3 · Perfil y rasante → `modPerfilRasante`

| Control | Tipo | Módulo / método | Función |
|---|---|---|---|
| `cboAlinPerfil`, `cboSupPerfil`, `txtNombrePerfilTN` | ComboBox, TextBox | — | Datos del perfil de terreno |
| `btnPerfilTerreno` | Button | `PerfilTerreno(al, sup, nombre, estilos)` | Perfil desde la superficie |
| `btnVistaPerfil` | Button | `VistaPerfil(al, nombre, estilos)` | Pide un punto e inserta la vista con bandas |
| `rbMetodoA` / `rbMetodoB` | RadioButton | — | A: PIV con parábolas simétricas o asimétricas. B: tangentes fijas más curvas libres |
| `numVelPerfil`, `chkAdelantamiento` | NumericUpDown, CheckBox | — | Criterio de K (parada o adelantamiento) |
| `lblKmin` | Label | `DistanciaParada`, `KConvexo`, `KConcavo` | Dp, K mínimos y L mínima en vivo |
| `txtNombreRasante` | TextBox | — | Nombre |
| `dgvPIV` | DataGridView editable | `VerticePIV` | Progresiva, cota, L (0 = K mínimo DG) y L de salida (asimétrica) |
| `btnCrearRasante` | Button | `RasantePorPIV` / `RasantePorTangentes` | Crea la rasante y verifica |
| `cboRasante` | ComboBox | `Perfiles(al)` | Rasante existente |
| `btnContinuarRasante` | Button | `ContinuarRasante(id, vértices, V, adel.)` | Agrega los vértices de la grilla al final |
| `btnVerificarRasante` | Button | `VerificarRasante(id, V, adel.)` | Llena `dgvCurvasVert` |
| `dgvCurvasVert` | DataGridView | `FilaCurvaVertical` | N.º, tipo, PIV, cota, pendientes, L, K, K mínimo y cumple |

## Pestaña 4 · Ensamblaje y corredor → `modCorredorPKT`

| Control | Tipo | Módulo / método | Función |
|---|---|---|---|
| `txtCarpetaPKT` + `btnExaminarPKT` | TextBox + Button | `ListarPKT(carpeta)` | Llena `lstPKT` |
| `lstPKT` | ListBox (multiselección) | — | `.pkt` disponibles |
| `btnPktDer`, `btnPktIzq`, `btnPktQuitar`, `btnPktEspejo` | Button | — | Arman el orden del eje hacia afuera en `lstPktDerecha` y `lstPktIzquierda` |
| `txtNombreEnsamblaje` | TextBox | — | Nombre |
| `btnArmarEnsamblaje` | Button | `ArmarEnsamblaje(nombre, der, izq, punto, estilos)` | Importa cada `.pkt` y lo engancha al anterior |
| `txtNombreCorredor`, `cboAlinCorr`, `cboRasCorr`, `cboEnsamblaje`, `cboTerrenoCorr` | TextBox, ComboBox | — | Entradas del corredor |
| `numFreqTan`, `numFreqCurv`, `numFreqEsp`, `numFreqVert` | NumericUpDown | `ParametrosCorredor` | Frecuencias (m) |
| `chkFreqGeoH`, `chkFreqGeoV`, `chkFreqPeralte` | CheckBox | `ParametrosCorredor` | Muestrear en puntos de geometría y de peralte |
| `btnObjetivosAncho` | Button | — | Selecciona alineamientos o polilíneas para objetivos de desfase |
| `btnCrearCorredor` | Button | `CrearCorredor(p, estilos)` | Crea el corredor, aplica frecuencias y objetivos (superficie y anchos), y lo reconstruye |
| `cboCorredor` | ComboBox | `Corredores()` | Corredor de trabajo |
| `txtCodigosTop`, `txtCodigosDatum` | TextBox | — | Códigos de enlace (separados por coma) |
| `btnVerCodigos` | Button | `CodigosEnlace`, `CodigosForma` | Muestra los códigos en `lstCodigos` |
| `btnSupCorredor` | Button | `CrearSuperficiesCorredor(id, p, estilos)` | Superficies TOP y DATUM con contorno *Corridor Extents* |

## Pestaña 5 · Secciones transversales → `modSeccionesTransversales`

| Control | Tipo | Módulo / método | Función |
|---|---|---|---|
| `cboAlinSec`, `cboRasSec`, `txtNombreGrupoLM` | ComboBox, TextBox | — | Alineamiento, rasante (para PCV/PIV/PTV) y nombre |
| `chkTodoAlineamiento`, `numPkIni`, `numPkFin` | CheckBox, NumericUpDown | — | Rango de progresivas |
| `numAnchoIzq`, `numAnchoDer` | NumericUpDown | — | Ancho a cada lado (m) |
| `numIncTan`, `numIncCurva` | NumericUpDown | — | Incremento en tangente y en curva (m) |
| `chkLmInicioFin`, `chkLmCurvaH`, `chkLmCurvaV`, `chkLmPeralte` | CheckBox | `CalcularProgresivas` | Progresivas obligatorias |
| `clbFuentes` | CheckedListBox | — | Superficies y corredores a muestrear (TN, corredor, TOP, DATUM) |
| `btnCrearLineas` | Button | `CrearLineasMuestreo(p, estilos)` | Crea el grupo y las líneas (nombre `km+m`) |
| `cboGrupoLM` | ComboBox | `GruposMuestreo(al)` | Grupo de trabajo |
| `txtPlantillaLaminas` + `btnExaminarLaminas`, `cboPresentacion` | TextBox, ComboBox | `PresentacionesDePlantilla` | Plantilla y presentación para producción |
| `btnVistasSeccion` | Button | `CrearVistasSeccion(grupo, estilos, dwt, layout)` | Vistas de sección en modo producción (con plantilla) o borrador |

## Pestaña 6 · Metrados y reportes → `modMetradosReportes`

| Control | Tipo | Módulo / método | Función |
|---|---|---|---|
| `cboAlinMet`, `cboGrupoMet`, `cboCorredorMet` | ComboBox | — | Origen de los metrados |
| `cboTerrenoMet`, `cboDatumMet` | ComboBox | — | TN (base) frente a DATUM (comparación) para corte y relleno |
| `clbFormas` + `btnLeerFormas` | CheckedListBox + Button | `CodigosForma(corredor)` | Capas estructurales a cuantificar |
| `numEsponjamiento`, `numCompactacion` | NumericUpDown | — | Factores de corte y relleno |
| `txtNombreLista` | TextBox | — | Nombre de la lista QTO |
| `btnCrearLista` | Button | `CrearListaMateriales(p, estilos)` | Material de corte y relleno, y materiales de estructura por forma (áreas medias) |
| `chkTablaTotal`, `chkTablaMaterial` | CheckBox | — | Tipos de tabla |
| `btnTablasSecciones` | Button | `InsertarTablasEnSecciones(...)` | Tabla de volumen total y de materiales en cada vista de sección |
| `clbSupArea` + `btnAreas` | CheckedListBox + Button | `AreasSuperficies(ids)` | Área en planta (2D) e inclinada (3D) |
| `cboRasMet` + `btnLongRasante` | ComboBox + Button | `LongitudRasante(al, rasante)` | Longitud horizontal e inclinada del eje |
| `btnLongSeleccion` | Button | `LongitudesSeleccion()` | Longitudes horizontal e inclinada de polilíneas o líneas características |
| `dgvMediciones` | DataGridView | `FilaMedicion` | Acumula áreas y longitudes para el reporte |
| `txtArchivoXlsx` + `btnExaminarXlsx` | TextBox + Button | — | Ruta del Excel |
| `chkDibujarTablas` | CheckBox | — | Dibujar también tablas en el espacio modelo |
| `btnReporte` | Button | `ReporteConsolidado(p, mediciones, xlsx, dibujar)` | En un clic: corte, relleno, neto y acumulados por progresiva, capas y mediciones → tablas de AutoCAD + `.xlsx` (3 hojas) + `.csv` |
| `lblResumen` | Label | — | Corte total, relleno total y neto |

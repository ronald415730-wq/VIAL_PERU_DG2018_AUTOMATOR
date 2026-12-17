Attribute VB_Name = "BIM_ROMS_modEstilos"
'=====================================================================================
'   BIM_ROMS_TOPOGRAFIA_POLIGONA  -  modEstilos
'   Catálogo de estilos seleccionables: un "enum" por componente y una función que
'   devuelve los parámetros del estilo (colores, fuente, sombreado, alturas en mm
'   de papel). El dibujo, los cuadros, Excel y Word leen SOLO de aquí: para crear un
'   estilo nuevo basta con agregar un Case.
'
'   Colores: ACI (1 rojo, 2 amarillo, 3 verde, 4 cian, 5 azul, 6 magenta, 7 blanco)
'            o RGB(r, g, b) en los campos que terminan en RGB.
'   v2.0 (Entrega 1): 10 fuentes, tipos de línea, grosores, patrones de hatch,
'   visibilidad ON/OFF por sub-elemento, estilos personalizados (guardar / restablecer /
'   exportar / importar), catálogos de 10 membretes, 6 memorias x 6 estilos Word,
'   modelos de norte, colectoras GNSS y 4 métodos de compensación.
'
'   Personalización: cada campo de un estilo puede sobrescribirse sin tocar el código
'   con GuardarEstiloPersonal "ANG", 1, "SectorRGB", RGB(0,0,255). Se guarda en
'   HKCU\Software\VB and VBA Program Settings\BIM_ROMS\EST_ANG_1 y se aplica cada vez
'   que se pide el estilo. RestablecerEstilo "ANG", 1 vuelve a los valores de fábrica.
'   Ing. Ronald Octavio Muro Sandoval - CIP 292149 - BIM_ROMS (c) 2026
'=====================================================================================
Option Explicit

'Caché de estilos personalizados (sección del registro -> colección clave/valor)
Private mCache As Collection

'------------------------------ Enumeraciones --------------------------------------
Public Enum eEstiloAngulo
    angSombreadoAzul = 1          ' 1  Nodo rojo sólido + sector azul + texto magenta 94°34'43"
    angDoradoTraslucido = 2       ' 2  Nodo granate traslúcido + sector dorado + texto blanco .07"
    angDoradoAmplio = 3           ' 3  Igual al 2 con arco y sector ampliados (1:500 - 1:2000)
    angLimpioSoloArco = 4         ' 4  Sin sombreado: solo arco magenta con flechas
End Enum
Public Const N_EST_ANGULO As Long = 4

Public Enum eEstiloTramo
    trTuberia = 1                 ' L=28.57m  /  DN 200mm - PVC
    trLongitud = 2                ' L=28.57m
    trTramoLongitud = 3           ' V1-V2  /  L=28.57m
    trAzimutLongitud = 4          ' AZ=45°30'15"  /  L=28.57m
End Enum
Public Const N_EST_TRAMO As Long = 4

Public Enum eEstiloVertice
    vtSimple = 1                  ' V1 amarillo sobre nodo
    vtMLeaderCaja = 2             ' directriz blanca + recuadro + texto amarillo
    vtMLeaderCoord = 3            ' directriz magenta + VERTICE/NORTE/ESTE/COTA subrayado
    vtPuntoDiscontinuo = 4        ' nodo discontinuo rojo + P1
End Enum
Public Const N_EST_VERTICE As Long = 4

Public Enum eEstiloResumen
    rsMinimalista = 1
    rsCorporativo = 2
    rsTarjetaKPI = 3
    rsSelloCatastral = 4
    rsTablaCebra = 5
    rsEjecutivo = 6
End Enum
Public Const N_EST_RESUMEN As Long = 6

Public Enum eModeloTabla
    tbClasico = 1
    tbCatastralSunarp = 2
    tbTopografico3D = 3
    tbGeodesicoGnss = 4
    tbSaneamiento = 5
    tbEjecutivoCurvas = 6
End Enum
Public Const N_MOD_TABLA As Long = 6

Public Enum eTemaExcel
    txCorporativoAzul = 1
    txOscuroTecnico = 2
    txVerdeIngenieria = 3
    txGrisImpresion = 4
End Enum
Public Const N_TEMA_EXCEL As Long = 4

Public Enum eMembrete
    mbIsoBimRoms = 1
    mbMunicipalCatastro = 2
    mbExpedienteTecnico = 3
    mbMinimalistaModerno = 4
End Enum
Public Const N_MEMBRETE As Long = 4

Public Enum eMemoria
    memCatastralSunarp = 1
    memLotizacion = 2
    memLevantamientoGnss = 3
    memSaneamientoVial = 4
End Enum
Public Const N_MEMORIA As Long = 4

Public Enum eInforme
    infCierreCompensacion = 1
    infControlCalidad = 2
    infResumenEjecutivo = 3
End Enum
Public Const N_INFORME As Long = 3

Public Enum eMetodoComp
    cmpBowditch = 1
    cmpTransito = 2
    cmpCrandall = 3
    cmpMinCuadrados = 4           ' ecuaciones de condición con pesos (ángulos y distancias)
End Enum
Public Const N_METODO As Long = 4

'Fuentes seleccionables en toda la suite
Public Enum eFuente
    fnRomans = 1
    fnArial = 2
    fnArialBlack = 3
    fnCalibri = 4
    fnIsocp = 5
    fnSimplex = 6
    fnTimes = 7
    fnTahoma = 8
    fnSegoe = 9
    fnConsolas = 10
End Enum
Public Const N_FUENTE As Long = 10

'Biblioteca de 10 membretes (bloques .dwg con atributos en BIM_ROMS_LIB\Membretes)
Public Const N_MEMBRETE_LIB As Long = 10

'Memorias descriptivas: 6 tipos x 6 estilos visuales de Word
Public Enum eMemoriaTipo
    mtCatastralSunarp = 1
    mtLotizacion = 2
    mtLevantamientoGnss = 3
    mtSaneamiento = 4
    mtVialDG2018 = 5
    mtPeritajeReplanteo = 6
End Enum
Public Const N_MEMORIA_TIPO As Long = 6

Public Enum eEstiloWord
    ewCorporativo = 1             ' azul / dorado BIM_ROMS
    ewExpediente = 2              ' gris / rojo
    ewCatastralBN = 3             ' blanco y negro
    ewMinimalistaVerde = 4
    ewGerencialOscuro = 5         ' oscuro / ámbar
    ewAcademico = 6
End Enum
Public Const N_ESTILO_WORD As Long = 6

'Modelos de norte y escala gráfica
Public Const N_NORTE As Long = 6

'Colectoras / formatos de exportación GNSS
Public Enum eColectora
    colTrimble = 1
    colLeica = 2
    colSurvCE = 3
    colTopcon = 4
End Enum
Public Const N_COLECTORA As Long = 4

'------------------------------ Parámetros de estilo -------------------------------
Public Type TEstiloAngulo
    Nombre As String
    NodoRGB As Long
    NodoRelleno As Boolean
    NodoTransp As Long            ' 0..90 %
    NodoRadioMM As Double
    SectorHatch As Boolean
    SectorRGB As Long
    SectorTransp As Long
    ArcoRadioMM As Double
    ArcoACI As Long
    Flechas As Boolean
    FlechaMM As Double
    TextoACI As Long
    TextoAltMM As Double
    TextoFuente As String
    DecSeg As Integer
    EtiqACI As Long               ' color de "V1" cuando el estilo de vértice es simple
    EtiqAltMM As Double
    EtiqFuente As String
    ' v2: visibilidad y personalización granular
    VerNodo As Boolean
    VerSector As Boolean
    VerArco As Boolean
    VerTexto As Boolean
    SectorPatron As String        ' SOLID, ANSI31, NET, DOTS...
    SectorEscala As Double        ' escala del patrón (1 = normal)
    ArcoTipoLinea As String       ' Continuous, DASHED, CENTER...
    ArcoGrosor As Long            ' centésimas de mm (-1 = por capa)
    Prefijo As String             ' antes del valor del ángulo
    Sufijo As String
End Type

Public Type TEstiloTramo
    Nombre As String
    Linea1 As String              ' plantilla: {L} {AZ} {RUMBO} {TRAMO} {INFO} {PEND} {DINC}
    Linea2 As String
    TextoACI As Long
    AltMM As Double
    Fuente As String
    SeparacionMM As Double        ' distancia del texto a la línea
    LineaACI As Long              ' color para la polilínea (-1 = no cambiar)
    DecDist As Integer
    ' v2
    VerLinea1 As Boolean
    VerLinea2 As Boolean
    Prefijo As String             ' se antepone a la línea 1
    Sufijo As String              ' se agrega al final de la última línea
    LineaTipo As String           ' tipo de línea para la polilínea ("" = no cambiar)
    LineaGrosor As Long           ' centésimas de mm (-2 = no cambiar, -1 = por capa)
End Type

Public Type TEstiloVertice
    Nombre As String
    Tipo As eEstiloVertice
    Prefijo As String             ' vacío = el del formulario
    EtiqACI As Long
    AltMM As Double
    Fuente As String
    LeaderACI As Long
    Marco As Boolean
    Subrayado As Boolean
    NodoDiscontinuo As Boolean
    NodoACI As Long
    NodoRadioMM As Double
    DesplazMM As Double           ' largo de la directriz / separación de la etiqueta
    ' v2
    VerNodo As Boolean
    VerEtiqueta As Boolean
    VerCota As Boolean            ' línea COTA en el MLEADER de coordenadas
    Sufijo As String
    TxtVertice As String          ' "VERTICE: "
    TxtNorte As String            ' "NORTE: N: "
    TxtEste As String             ' "ESTE: E: "
    TxtCota As String             ' "COTA: Z: "
    NodoTipoLinea As String       ' para el nodo discontinuo
End Type

Public Type TEstiloResumen
    Nombre As String
    Titulo As String
    TextoACI As Long
    TituloACI As Long
    MarcoACI As Long
    FondoRGB As Long              ' -1 = sin fondo
    FondoTransp As Long
    AcentoRGB As Long
    AltMM As Double
    Fuente As String
    FuenteValor As String
End Type

Public Type TEstiloTabla
    Nombre As String
    Titulo As String
    Claves As String              ' columnas separadas por coma (ver EncabezadoColumna)
    TituloACI As Long
    EncabezadoRGB As Long
    EncabezadoTxtACI As Long
    CuerpoACI As Long
    Cebra As Boolean
    CebraRGB As Long
    AltMM As Double
    Fuente As String
End Type

Public Type TTemaExcel
    Nombre As String
    Fuente As String
    TituloRGB As Long
    TituloTxtRGB As Long
    EncRGB As Long
    EncTxtRGB As Long
    Banda1RGB As Long
    Banda2RGB As Long
    TxtRGB As Long
    BordeRGB As Long
    FondoHojaRGB As Long          ' -1 = blanco por defecto
    SerieRGB As Long
    TotalRGB As Long
End Type

'Catálogos v2
Public Type TModeloMembrete
    Nombre As String
    Archivo As String             ' nombre del .dwg / bloque
    Formato As String             ' A1, A2, A3, A4
    Orientacion As String         ' H = horizontal (lateral), V = franja inferior
    ColorPrincipalRGB As Long
    Campos As String              ' atributos separados por coma
End Type

Public Type TEstiloWord
    Nombre As String
    FuenteTitulo As String
    FuenteCuerpo As String
    TamCuerpo As Double
    PrimarioRGB As Long           ' títulos y cabeceras de tabla
    SecundarioRGB As Long         ' líneas, acentos
    TablaEncTxtRGB As Long
    TablaBandaRGB As Long
    PortadaFondoRGB As Long       ' -1 = sin fondo
End Type

Public Type TColectora
    Nombre As String
    Extension As String
    Separador As String
    Columnas As String            ' P N E Z D en el orden del archivo
    Encabezado As Boolean
End Type

'=====================================================================================
'  A. Ángulos internos y vértices
'=====================================================================================
Public Function EstiloAngulo(ByVal id As Long) As TEstiloAngulo
    Dim s As TEstiloAngulo
    ' Valores comunes
    s.ArcoACI = 6: s.Flechas = True: s.FlechaMM = 1.8
    s.TextoAltMM = 2.5: s.TextoFuente = "Arial"
    s.EtiqACI = 2: s.EtiqAltMM = 3.5: s.EtiqFuente = "Arial Black"
    s.NodoRadioMM = 0.8: s.ArcoRadioMM = 6
    s.VerNodo = True: s.VerSector = True: s.VerArco = True: s.VerTexto = True
    s.SectorPatron = "SOLID": s.SectorEscala = 1: s.ArcoTipoLinea = "Continuous": s.ArcoGrosor = -1
    Select Case id
        Case angSombreadoAzul
            s.Nombre = "1 - Sombreado azul + segundos enteros"
            s.NodoRGB = RGB(255, 0, 0): s.NodoRelleno = True: s.NodoTransp = 0
            s.SectorHatch = True: s.SectorRGB = RGB(0, 0, 128): s.SectorTransp = 40
            s.TextoACI = 6: s.DecSeg = 0
        Case angDoradoTraslucido
            s.Nombre = "2 - Sombreado dorado + nodo traslúcido"
            s.NodoRGB = RGB(128, 0, 0): s.NodoRelleno = True: s.NodoTransp = 50
            s.SectorHatch = True: s.SectorRGB = RGB(204, 170, 0): s.SectorTransp = 50
            s.TextoACI = 7: s.DecSeg = 2
        Case angDoradoAmplio
            s.Nombre = "3 - Sombreado dorado amplio (enfático)"
            s.NodoRGB = RGB(128, 0, 0): s.NodoRelleno = True: s.NodoTransp = 35
            s.NodoRadioMM = 1.2
            s.SectorHatch = True: s.SectorRGB = RGB(204, 170, 0): s.SectorTransp = 45
            s.ArcoRadioMM = 9: s.TextoAltMM = 3: s.EtiqAltMM = 4.2: s.FlechaMM = 2.2
            s.TextoACI = 7: s.DecSeg = 2
        Case Else ' angLimpioSoloArco
            s.Nombre = "4 - Limpio sin sombreado (solo arco)"
            s.NodoRGB = RGB(128, 0, 0): s.NodoRelleno = True: s.NodoTransp = 0
            s.SectorHatch = False: s.VerSector = False
            s.TextoACI = 7: s.DecSeg = 2
    End Select
    ' Personalización guardada por el usuario
    Const C As String = "ANG"
    s.NodoRGB = Ov(C, id, "NodoRGB", s.NodoRGB): s.NodoRelleno = Ov(C, id, "NodoRelleno", s.NodoRelleno)
    s.NodoTransp = Ov(C, id, "NodoTransp", s.NodoTransp): s.NodoRadioMM = Ov(C, id, "NodoRadioMM", s.NodoRadioMM)
    s.SectorHatch = Ov(C, id, "SectorHatch", s.SectorHatch): s.SectorRGB = Ov(C, id, "SectorRGB", s.SectorRGB)
    s.SectorTransp = Ov(C, id, "SectorTransp", s.SectorTransp)
    s.SectorPatron = Ov(C, id, "SectorPatron", s.SectorPatron): s.SectorEscala = Ov(C, id, "SectorEscala", s.SectorEscala)
    s.ArcoRadioMM = Ov(C, id, "ArcoRadioMM", s.ArcoRadioMM): s.ArcoACI = Ov(C, id, "ArcoACI", s.ArcoACI)
    s.ArcoTipoLinea = Ov(C, id, "ArcoTipoLinea", s.ArcoTipoLinea): s.ArcoGrosor = Ov(C, id, "ArcoGrosor", s.ArcoGrosor)
    s.Flechas = Ov(C, id, "Flechas", s.Flechas): s.FlechaMM = Ov(C, id, "FlechaMM", s.FlechaMM)
    s.TextoACI = Ov(C, id, "TextoACI", s.TextoACI): s.TextoAltMM = Ov(C, id, "TextoAltMM", s.TextoAltMM)
    s.TextoFuente = Ov(C, id, "TextoFuente", s.TextoFuente): s.DecSeg = Ov(C, id, "DecSeg", s.DecSeg)
    s.EtiqACI = Ov(C, id, "EtiqACI", s.EtiqACI): s.EtiqAltMM = Ov(C, id, "EtiqAltMM", s.EtiqAltMM)
    s.EtiqFuente = Ov(C, id, "EtiqFuente", s.EtiqFuente)
    s.VerNodo = Ov(C, id, "VerNodo", s.VerNodo): s.VerSector = Ov(C, id, "VerSector", s.VerSector)
    s.VerArco = Ov(C, id, "VerArco", s.VerArco): s.VerTexto = Ov(C, id, "VerTexto", s.VerTexto)
    s.Prefijo = Ov(C, id, "Prefijo", s.Prefijo): s.Sufijo = Ov(C, id, "Sufijo", s.Sufijo)
    If Not s.VerSector Then s.SectorHatch = False
    If TieneEstiloPersonal(C, id) Then s.Nombre = s.Nombre & " *"
    EstiloAngulo = s
End Function

'=====================================================================================
'  B. Etiquetado de tramos
'=====================================================================================
Public Function EstiloTramo(ByVal id As Long) As TEstiloTramo
    Dim s As TEstiloTramo
    s.TextoACI = 3: s.AltMM = 2.5: s.Fuente = "Arial": s.SeparacionMM = 1#
    s.LineaACI = 4: s.DecDist = 2
    s.VerLinea1 = True: s.VerLinea2 = True: s.LineaGrosor = -2
    Select Case id
        Case trTuberia
            s.Nombre = "1 - Tubería / saneamiento (L + DN material)"
            s.Linea1 = "L={L}m": s.Linea2 = "{INFO}"
        Case trTramoLongitud
            s.Nombre = "3 - Tramo + longitud"
            s.Linea1 = "{TRAMO}": s.Linea2 = "L={L}m"
        Case trAzimutLongitud
            s.Nombre = "4 - Azimut + longitud"
            s.Linea1 = "AZ={AZ}": s.Linea2 = "L={L}m"
            s.AltMM = 2.8
        Case Else ' trLongitud
            s.Nombre = "2 - Longitud simple"
            s.Linea1 = "L={L}m": s.Linea2 = ""
    End Select
    Const C As String = "TRAMO"
    s.Linea1 = Ov(C, id, "Linea1", s.Linea1): s.Linea2 = Ov(C, id, "Linea2", s.Linea2)
    s.TextoACI = Ov(C, id, "TextoACI", s.TextoACI): s.AltMM = Ov(C, id, "AltMM", s.AltMM)
    s.Fuente = Ov(C, id, "Fuente", s.Fuente): s.SeparacionMM = Ov(C, id, "SeparacionMM", s.SeparacionMM)
    s.LineaACI = Ov(C, id, "LineaACI", s.LineaACI): s.DecDist = Ov(C, id, "DecDist", s.DecDist)
    s.VerLinea1 = Ov(C, id, "VerLinea1", s.VerLinea1): s.VerLinea2 = Ov(C, id, "VerLinea2", s.VerLinea2)
    s.Prefijo = Ov(C, id, "Prefijo", s.Prefijo): s.Sufijo = Ov(C, id, "Sufijo", s.Sufijo)
    s.LineaTipo = Ov(C, id, "LineaTipo", s.LineaTipo): s.LineaGrosor = Ov(C, id, "LineaGrosor", s.LineaGrosor)
    If Not s.VerLinea1 Then s.Linea1 = ""
    If Not s.VerLinea2 Then s.Linea2 = ""
    If TieneEstiloPersonal(C, id) Then s.Nombre = s.Nombre & " *"
    EstiloTramo = s
End Function

'=====================================================================================
'  C. Etiquetas de vértice y MLEADER
'=====================================================================================
Public Function EstiloVertice(ByVal id As Long) As TEstiloVertice
    Dim s As TEstiloVertice
    s.EtiqACI = 2: s.AltMM = 3.5: s.Fuente = "Arial Black"
    s.NodoACI = 1: s.NodoRadioMM = 0.8: s.DesplazMM = 4
    s.VerNodo = True: s.VerEtiqueta = True: s.VerCota = True: s.NodoTipoLinea = "DASHED"
    s.TxtVertice = "VERTICE: ": s.TxtNorte = "NORTE: N: ": s.TxtEste = "ESTE: E: ": s.TxtCota = "COTA: Z: "
    Select Case id
        Case vtMLeaderCaja
            s.Nombre = "2 - MLEADER en caja"
            s.Tipo = vtMLeaderCaja: s.LeaderACI = 7: s.Marco = True
            s.AltMM = 3: s.DesplazMM = 8
        Case vtMLeaderCoord
            s.Nombre = "3 - MLEADER de coordenadas (N, E, Z)"
            s.Tipo = vtMLeaderCoord: s.LeaderACI = 6: s.Subrayado = True
            s.AltMM = 2: s.Fuente = "Arial": s.DesplazMM = 10
        Case vtPuntoDiscontinuo
            s.Nombre = "4 - Punto topográfico P1 (nodo discontinuo)"
            s.Tipo = vtPuntoDiscontinuo: s.Prefijo = "P": s.NodoDiscontinuo = True
            s.NodoRadioMM = 1.5
        Case Else
            s.Nombre = "1 - Simple V1"
            s.Tipo = vtSimple
    End Select
    Const C As String = "VERT"
    s.Prefijo = Ov(C, id, "Prefijo", s.Prefijo): s.Sufijo = Ov(C, id, "Sufijo", s.Sufijo)
    s.EtiqACI = Ov(C, id, "EtiqACI", s.EtiqACI): s.AltMM = Ov(C, id, "AltMM", s.AltMM)
    s.Fuente = Ov(C, id, "Fuente", s.Fuente): s.LeaderACI = Ov(C, id, "LeaderACI", s.LeaderACI)
    s.Marco = Ov(C, id, "Marco", s.Marco): s.Subrayado = Ov(C, id, "Subrayado", s.Subrayado)
    s.NodoDiscontinuo = Ov(C, id, "NodoDiscontinuo", s.NodoDiscontinuo): s.NodoACI = Ov(C, id, "NodoACI", s.NodoACI)
    s.NodoRadioMM = Ov(C, id, "NodoRadioMM", s.NodoRadioMM): s.DesplazMM = Ov(C, id, "DesplazMM", s.DesplazMM)
    s.NodoTipoLinea = Ov(C, id, "NodoTipoLinea", s.NodoTipoLinea)
    s.VerNodo = Ov(C, id, "VerNodo", s.VerNodo): s.VerEtiqueta = Ov(C, id, "VerEtiqueta", s.VerEtiqueta)
    s.VerCota = Ov(C, id, "VerCota", s.VerCota)
    s.TxtVertice = Ov(C, id, "TxtVertice", s.TxtVertice): s.TxtNorte = Ov(C, id, "TxtNorte", s.TxtNorte)
    s.TxtEste = Ov(C, id, "TxtEste", s.TxtEste): s.TxtCota = Ov(C, id, "TxtCota", s.TxtCota)
    If TieneEstiloPersonal(C, id) Then s.Nombre = s.Nombre & " *"
    EstiloVertice = s
End Function

'=====================================================================================
'  2. Resumen dentro de la poligonal (6 modelos)
'=====================================================================================
Public Function EstiloResumen(ByVal id As Long) As TEstiloResumen
    Dim s As TEstiloResumen
    s.AltMM = 3: s.Fuente = "Arial": s.FuenteValor = "Arial Black"
    s.TextoACI = 2: s.TituloACI = 7: s.MarcoACI = 7: s.FondoRGB = -1: s.AcentoRGB = RGB(0, 84, 166)
    Select Case id
        Case rsMinimalista
            s.Nombre = "1 - Minimalista técnico"
            s.Fuente = "Arial Black": s.TextoACI = 2
        Case rsCorporativo
            s.Nombre = "2 - Recuadro corporativo BIM_ROMS"
            s.Titulo = "RESUMEN DEL PREDIO / LOTE"
            s.FondoRGB = RGB(0, 84, 166): s.FondoTransp = 0: s.TituloACI = 7: s.TextoACI = 7
        Case rsTarjetaKPI
            s.Nombre = "3 - Tarjeta / KPI vertical"
            s.FondoRGB = RGB(30, 41, 59): s.FondoTransp = 30: s.AcentoRGB = RGB(16, 185, 129)
            s.TextoACI = 7: s.AltMM = 2.5
        Case rsSelloCatastral
            s.Nombre = "4 - Sello catastral circular"
            s.MarcoACI = 1: s.TextoACI = 7: s.TituloACI = 2
        Case rsTablaCebra
            s.Nombre = "5 - Tabla compacta 2 columnas (cebra)"
            s.Titulo = "CUADRO DE ÁREAS"
            s.FondoRGB = RGB(226, 232, 240): s.FondoTransp = 60: s.TextoACI = 7: s.AltMM = 2.5
        Case Else
            s.Nombre = "6 - Ejecutivo (centroide, cota media)"
            s.Titulo = "DATOS TÉCNICOS"
            s.FondoRGB = RGB(15, 23, 42): s.FondoTransp = 25: s.AcentoRGB = RGB(234, 179, 8)
            s.TextoACI = 7: s.TituloACI = 2: s.AltMM = 2.3
    End Select
    EstiloResumen = s
End Function

'=====================================================================================
'  3. Cuadros de construcción (6 modelos). Claves de columna:
'     VERT LADO DIST ANG RUMBO AZ E N Z COL DINC PEND PENDMIL LAT LON K OBS
'     TRAMO VINIFIN DN COTAT COTAF LONG RADIO DEFL H
'=====================================================================================
Public Function EstiloTabla(ByVal id As Long) As TEstiloTabla
    Dim s As TEstiloTabla
    s.TituloACI = 2: s.EncabezadoTxtACI = 7: s.CuerpoACI = 7
    s.AltMM = 2: s.Fuente = "Arial": s.Cebra = True
    Select Case id
        Case tbCatastralSunarp
            s.Nombre = "2 - Catastral / registral (SUNARP)"
            s.Titulo = "CUADRO DE DATOS TÉCNICOS - SUNARP"
            s.Claves = "VERT,LADO,DIST,ANG,E,N,COL"
            s.EncabezadoRGB = RGB(127, 29, 29): s.CebraRGB = RGB(254, 226, 226)
        Case tbTopografico3D
            s.Nombre = "3 - Topográfico 3D (cota y pendiente)"
            s.Titulo = "CUADRO TOPOGRÁFICO 3D"
            s.Claves = "VERT,E,N,Z,LADO,DIST,DINC,PEND"
            s.EncabezadoRGB = RGB(6, 95, 70): s.CebraRGB = RGB(209, 250, 229)
        Case tbGeodesicoGnss
            s.Nombre = "4 - Geodésico / GNSS"
            s.Titulo = "CUADRO GEODÉSICO WGS84 - UTM"
            s.Claves = "VERT,E,N,H,LAT,LON,K,OBS"
            s.EncabezadoRGB = RGB(49, 46, 129): s.CebraRGB = RGB(224, 231, 255)
        Case tbSaneamiento
            s.Nombre = "5 - Infraestructura / saneamiento (redes)"
            s.Titulo = "CUADRO DE TRAMOS - REDES"
            s.Claves = "TRAMO,VINIFIN,LONG,DN,AZ,COTAT,COTAF,PENDMIL"
            s.EncabezadoRGB = RGB(14, 116, 144): s.CebraRGB = RGB(207, 250, 254)
        Case tbEjecutivoCurvas
            s.Nombre = "6 - Ejecutivo compacto (con curvas)"
            s.Titulo = "CUADRO DE ELEMENTOS"
            s.Claves = "VERT,LADO,LONG,RADIO,DEFL,E,N"
            s.EncabezadoRGB = RGB(30, 41, 59): s.CebraRGB = RGB(241, 245, 249)
        Case Else
            s.Nombre = "1 - Cuadro de construcción estándar"
            s.Titulo = "CUADRO DE CONSTRUCCIÓN"
            s.Claves = "VERT,LADO,DIST,ANG,RUMBO,AZ,E,N"
            s.EncabezadoRGB = RGB(0, 84, 166): s.CebraRGB = RGB(219, 234, 254)
    End Select
    EstiloTabla = s
End Function

Public Function ColumnasModelo(ByVal id As Long) As Variant
    ColumnasModelo = Split(EstiloTabla(id).Claves, ",")
End Function

Public Function EncabezadoColumna(ByVal clave As String) As String
    EncabezadoColumna = EncabezadoFabrica(clave)
    EncabezadoColumna = Ov("TAB", 0, "ENC_" & clave, EncabezadoColumna)   ' renombrado por el usuario
End Function

Private Function EncabezadoFabrica(ByVal clave As String) As String
    Select Case clave
        Case "VERT": EncabezadoFabrica = "VÉRTICE"
        Case "LADO": EncabezadoFabrica = "LADO"
        Case "DIST": EncabezadoFabrica = "DISTANCIA (m)"
        Case "ANG": EncabezadoFabrica = "ÁNG. INTERNO"
        Case "RUMBO": EncabezadoFabrica = "RUMBO"
        Case "AZ": EncabezadoFabrica = "AZIMUT"
        Case "E": EncabezadoFabrica = "ESTE (X)"
        Case "N": EncabezadoFabrica = "NORTE (Y)"
        Case "Z": EncabezadoFabrica = "COTA (Z)"
        Case "H": EncabezadoFabrica = "ALTURA (H)"
        Case "COL": EncabezadoFabrica = "COLINDANTE"
        Case "DINC": EncabezadoFabrica = "DIST. INCL. (m)"
        Case "PEND": EncabezadoFabrica = "PENDIENTE (%)"
        Case "PENDMIL": EncabezadoFabrica = "PENDIENTE (" & Chr$(137) & ")"
        Case "LAT": EncabezadoFabrica = "LATITUD"
        Case "LON": EncabezadoFabrica = "LONGITUD"
        Case "K": EncabezadoFabrica = "FACTOR ESCALA"
        Case "OBS": EncabezadoFabrica = "PRECISIÓN / OBS."
        Case "TRAMO": EncabezadoFabrica = "TRAMO"
        Case "VINIFIN": EncabezadoFabrica = "INICIO - FIN"
        Case "DN": EncabezadoFabrica = "DIÁMETRO / MATERIAL"
        Case "COTAT": EncabezadoFabrica = "COTA TERRENO"
        Case "COTAF": EncabezadoFabrica = "COTA FONDO"
        Case "LONG": EncabezadoFabrica = "LONGITUD / ARCO (m)"
        Case "RADIO": EncabezadoFabrica = "RADIO (m)"
        Case "DEFL": EncabezadoFabrica = "ÁNG. / DEFLEXIÓN"
        Case Else: EncabezadoFabrica = clave
    End Select
End Function

'Ancho de columna en mm de papel (cuadro CAD) y en caracteres (Excel = mm * 0.55)
Public Function AnchoColumnaMM(ByVal clave As String) As Double
    Select Case clave
        Case "VERT", "TRAMO", "H", "Z", "K": AnchoColumnaMM = 16
        Case "LADO", "VINIFIN": AnchoColumnaMM = 18
        Case "DIST", "DINC", "PEND", "PENDMIL", "COTAT", "COTAF", "RADIO": AnchoColumnaMM = 20
        Case "ANG", "AZ", "DEFL": AnchoColumnaMM = 24
        Case "RUMBO", "LAT", "LON": AnchoColumnaMM = 28
        Case "E", "N", "LONG": AnchoColumnaMM = 24
        Case "COL", "DN", "OBS": AnchoColumnaMM = 34
        Case Else: AnchoColumnaMM = 20
    End Select
End Function

'=====================================================================================
'  4. Temas de Excel
'=====================================================================================
Public Function TemaExcel(ByVal id As Long) As TTemaExcel
    Dim t As TTemaExcel
    t.Fuente = "Calibri": t.FondoHojaRGB = -1
    Select Case id
        Case txOscuroTecnico
            t.Nombre = "Oscuro técnico"
            t.Fuente = "Consolas"
            t.TituloRGB = RGB(15, 23, 42): t.TituloTxtRGB = RGB(250, 204, 21)
            t.EncRGB = RGB(30, 41, 59): t.EncTxtRGB = RGB(34, 211, 238)
            t.Banda1RGB = RGB(17, 24, 39): t.Banda2RGB = RGB(31, 41, 55)
            t.TxtRGB = RGB(229, 231, 235): t.BordeRGB = RGB(75, 85, 99)
            t.FondoHojaRGB = RGB(17, 24, 39): t.SerieRGB = RGB(250, 204, 21): t.TotalRGB = RGB(55, 65, 81)
        Case txVerdeIngenieria
            t.Nombre = "Verde ingeniería"
            t.TituloRGB = RGB(6, 78, 59): t.TituloTxtRGB = RGB(255, 255, 255)
            t.EncRGB = RGB(5, 150, 105): t.EncTxtRGB = RGB(255, 255, 255)
            t.Banda1RGB = RGB(255, 255, 255): t.Banda2RGB = RGB(236, 253, 245)
            t.TxtRGB = RGB(6, 78, 59): t.BordeRGB = RGB(110, 231, 183)
            t.SerieRGB = RGB(5, 150, 105): t.TotalRGB = RGB(167, 243, 208)
        Case txGrisImpresion
            t.Nombre = "Gris impresión (blanco y negro)"
            t.Fuente = "Arial"
            t.TituloRGB = RGB(64, 64, 64): t.TituloTxtRGB = RGB(255, 255, 255)
            t.EncRGB = RGB(191, 191, 191): t.EncTxtRGB = RGB(0, 0, 0)
            t.Banda1RGB = RGB(255, 255, 255): t.Banda2RGB = RGB(242, 242, 242)
            t.TxtRGB = RGB(0, 0, 0): t.BordeRGB = RGB(128, 128, 128)
            t.SerieRGB = RGB(0, 0, 0): t.TotalRGB = RGB(217, 217, 217)
        Case Else
            t.Nombre = "Corporativo azul BIM_ROMS"
            t.TituloRGB = RGB(0, 51, 102): t.TituloTxtRGB = RGB(255, 255, 255)
            t.EncRGB = RGB(0, 84, 166): t.EncTxtRGB = RGB(255, 255, 255)
            t.Banda1RGB = RGB(255, 255, 255): t.Banda2RGB = RGB(219, 234, 254)
            t.TxtRGB = RGB(15, 23, 42): t.BordeRGB = RGB(147, 197, 253)
            t.SerieRGB = RGB(0, 84, 166): t.TotalRGB = RGB(191, 219, 254)
    End Select
    TemaExcel = t
End Function

'=====================================================================================
'  Listas para los combos del formulario
'=====================================================================================
Public Function ListaEstilos(ByVal componente As String) As Variant
    Dim r() As String, i As Long, n As Long
    Select Case componente
        Case "ANG": n = N_EST_ANGULO
        Case "TRAMO": n = N_EST_TRAMO
        Case "VERT": n = N_EST_VERTICE
        Case "RES": n = N_EST_RESUMEN
        Case "TAB": n = N_MOD_TABLA
        Case "XLS": n = N_TEMA_EXCEL
        Case "MBT": n = N_MEMBRETE
        Case "MEM": n = N_MEMORIA
        Case "INF": n = N_INFORME
        Case "CMP": n = N_METODO
        Case "FMT": n = 4
        Case "FUENTE": n = N_FUENTE
        Case "LT": n = 10
        Case "LW": n = 9
        Case "HATCH": n = 12
        Case "MBTLIB": n = N_MEMBRETE_LIB
        Case "MEMTIPO": n = N_MEMORIA_TIPO
        Case "WORD": n = N_ESTILO_WORD
        Case "NORTE": n = N_NORTE
        Case "GNSS": n = N_COLECTORA
        Case Else: n = 0
    End Select
    If n = 0 Then ListaEstilos = Array(): Exit Function
    ReDim r(0 To n - 1)
    For i = 1 To n
        Select Case componente
            Case "ANG": r(i - 1) = EstiloAngulo(i).Nombre
            Case "TRAMO": r(i - 1) = EstiloTramo(i).Nombre
            Case "VERT": r(i - 1) = EstiloVertice(i).Nombre
            Case "RES": r(i - 1) = EstiloResumen(i).Nombre
            Case "TAB": r(i - 1) = EstiloTabla(i).Nombre
            Case "XLS": r(i - 1) = i & " - " & TemaExcel(i).Nombre
            Case "MBT": r(i - 1) = NombreMembrete(i)
            Case "MEM": r(i - 1) = NombreMemoria(i)
            Case "INF": r(i - 1) = NombreInforme(i)
            Case "CMP": r(i - 1) = Choose(i, "Bowditch (brújula)", "Tránsito", "Crandall", "Mínimos cuadrados (pesos)")
            Case "FUENTE": r(i - 1) = NombreFuente(i)
            Case "LT": r(i - 1) = TipoLineaLista(i)
            Case "LW": r(i - 1) = NombreGrosor(i)
            Case "HATCH": r(i - 1) = PatronHatchLista(i)
            Case "MBTLIB": r(i - 1) = ModeloMembrete(i).Nombre
            Case "MEMTIPO": r(i - 1) = NombreMemoriaTipo(i)
            Case "WORD": r(i - 1) = EstiloWord(i).Nombre
            Case "NORTE": r(i - 1) = NombreNorte(i)
            Case "GNSS": r(i - 1) = Colectora(i).Nombre
            Case "FMT": r(i - 1) = Choose(i, "A1 (841 x 594)", "A2 (594 x 420)", "A3 (420 x 297)", "A4 (297 x 210)")
        End Select
    Next i
    ListaEstilos = r
End Function

Public Function NombreMembrete(ByVal id As Long) As String
    Select Case id
        Case mbMunicipalCatastro: NombreMembrete = "2 - Municipal / catastro (cuadro de áreas y ubicación)"
        Case mbExpedienteTecnico: NombreMembrete = "3 - Expediente técnico / obra pública"
        Case mbMinimalistaModerno: NombreMembrete = "4 - Minimalista moderno (barra lateral)"
        Case Else: NombreMembrete = "1 - Estándar BIM_ROMS ISO"
    End Select
End Function

Public Function NombreMemoria(ByVal id As Long) As String
    Select Case id
        Case memLotizacion: NombreMemoria = "2 - Lotización / habilitación urbana"
        Case memLevantamientoGnss: NombreMemoria = "3 - Levantamiento topográfico y control GNSS"
        Case memSaneamientoVial: NombreMemoria = "4 - Obras de saneamiento / viales"
        Case Else: NombreMemoria = "1 - Catastral / titulación (SUNARP)"
    End Select
End Function

Public Function NombreInforme(ByVal id As Long) As String
    Select Case id
        Case infControlCalidad: NombreInforme = "2 - Control de calidad de campo"
        Case infResumenEjecutivo: NombreInforme = "3 - Resumen gerencial (1 página)"
        Case Else: NombreInforme = "1 - Cierre y compensación de poligonal"
    End Select
End Function

'=====================================================================================
'  Vista previa lógica (texto descriptivo para el formulario)
'=====================================================================================
Public Function DescribirEstilos() As String
    Dim a As TEstiloAngulo, t As TEstiloTramo, v As TEstiloVertice, s As String, ej As String
    AsegurarConfig
    a = EstiloAngulo(gCfg.EstAng): t = EstiloTramo(gCfg.EstTramo): v = EstiloVertice(gCfg.EstVert)
    ej = DMS(94.578631, DecSegEfectivo(a.DecSeg), Chr$(176))
    s = "ÁNGULO: " & a.Nombre & vbCrLf & _
        "   nodo " & IIf(a.NodoRelleno, "relleno", "contorno") & IIf(a.NodoTransp > 0, " (" & a.NodoTransp & "% transp.)", "") & _
        ", sector " & IIf(a.SectorHatch, "sombreado", "sin sombreado") & ", arco R=" & Fmt(a.ArcoRadioMM, 1) & " mm, texto " & ej & vbCrLf
    s = s & "TRAMO: " & t.Nombre & vbCrLf & "   " & TextoTramoEjemplo(t) & vbCrLf
    s = s & "VÉRTICE: " & v.Nombre & vbCrLf
    s = s & "RESUMEN: " & EstiloResumen(gCfg.EstResumen).Nombre & vbCrLf
    s = s & "CUADRO: " & EstiloTabla(gCfg.EstTabla).Nombre & vbCrLf & "   " & Replace(EstiloTabla(gCfg.EstTabla).Claves, ",", " | ") & vbCrLf
    s = s & "Escala 1:" & gCfg.Escala & "  -  texto " & Fmt(gCfg.AltTxtMM, 1) & " mm = " & Fmt(MM(gCfg.AltTxtMM), 3) & " m en el modelo"
    DescribirEstilos = s
End Function

Private Function TextoTramoEjemplo(t As TEstiloTramo) As String
    Dim s As String
    s = Replace(t.Linea1, "{L}", "28.57")
    s = Replace(s, "{AZ}", "45" & Chr$(176) & "30'15""")
    s = Replace(s, "{TRAMO}", "V1-V2")
    s = Replace(s, "{INFO}", gCfg.InfoTramo)
    If Len(t.Linea2) > 0 Then
        s = s & "  /  " & Replace(Replace(Replace(t.Linea2, "{L}", "28.57"), "{INFO}", gCfg.InfoTramo), "{TRAMO}", "V1-V2")
    End If
    TextoTramoEjemplo = s
End Function

'Colores aproximados para los recuadros de muestra del formulario (RGB)
Public Function RGBDeACI(ByVal aci As Long) As Long
    Select Case aci
        Case 1: RGBDeACI = RGB(255, 0, 0)
        Case 2: RGBDeACI = RGB(255, 255, 0)
        Case 3: RGBDeACI = RGB(0, 255, 0)
        Case 4: RGBDeACI = RGB(0, 255, 255)
        Case 5: RGBDeACI = RGB(0, 0, 255)
        Case 6: RGBDeACI = RGB(255, 0, 255)
        Case 8: RGBDeACI = RGB(128, 128, 128)
        Case Else: RGBDeACI = RGB(255, 255, 255)
    End Select
End Function

'=====================================================================================
'  5. Estilos personalizados (guardar / restablecer / exportar / importar)
'     Sección del registro: EST_<COMPONENTE>_<id>   (COMPONENTE = ANG, TRAMO, VERT, TAB...)
'     Los números se guardan con punto decimal (Str/Val) para no depender del idioma.
'=====================================================================================
Private Function SeccionEstilo(ByVal comp As String, ByVal id As Long) As String
    SeccionEstilo = "EST_" & UCase$(comp) & "_" & id
End Function

Private Sub CargarSeccion(ByVal sec As String)
    Dim col As Collection, arr As Variant, i As Long
    If mCache Is Nothing Then Set mCache = New Collection
    On Error Resume Next
    Set col = mCache(sec)
    If Not col Is Nothing Then Exit Sub
    Err.Clear
    Set col = New Collection
    arr = GetAllSettings(BR_EMPRESA, sec)
    If Err.Number = 0 And IsArray(arr) Then
        For i = LBound(arr, 1) To UBound(arr, 1)
            col.Add CStr(arr(i, 1)), UCase$(CStr(arr(i, 0)))
        Next i
    End If
    Err.Clear
    mCache.Add col, sec
End Sub

'Valor personalizado del campo, o el valor por defecto si el usuario no lo cambió
Public Function Ov(ByVal comp As String, ByVal id As Long, ByVal campo As String, ByVal defecto As Variant) As Variant
    Dim sec As String, col As Collection, v As String
    Ov = defecto
    sec = SeccionEstilo(comp, id)
    CargarSeccion sec
    On Error Resume Next
    Set col = mCache(sec)
    v = col(UCase$(campo))
    If Err.Number <> 0 Then Exit Function
    On Error GoTo 0
    Select Case VarType(defecto)
        Case vbBoolean: Ov = (v = "1" Or UCase$(v) = "TRUE" Or UCase$(v) = "VERDADERO")
        Case vbInteger: Ov = CInt(Val(v))
        Case vbLong: Ov = CLng(Val(v))
        Case vbSingle, vbDouble, vbCurrency: Ov = Val(v)
        Case Else: Ov = v
    End Select
End Function

Public Function TieneEstiloPersonal(ByVal comp As String, ByVal id As Long) As Boolean
    Dim sec As String
    sec = SeccionEstilo(comp, id)
    CargarSeccion sec
    TieneEstiloPersonal = (mCache(sec).Count > 0)
End Function

'Guarda un campo del estilo (texto, número o booleano)
Public Sub GuardarEstiloPersonal(ByVal comp As String, ByVal id As Long, ByVal campo As String, ByVal valor As Variant)
    Dim v As String
    Select Case VarType(valor)
        Case vbBoolean: v = IIf(valor, "1", "0")
        Case vbInteger, vbLong, vbSingle, vbDouble, vbCurrency: v = Trim$(Str$(valor))
        Case Else: v = CStr(valor)
    End Select
    SaveSetting BR_EMPRESA, SeccionEstilo(comp, id), campo, v
    Set mCache = Nothing
End Sub

'Vuelve un estilo a sus valores de fábrica
Public Sub RestablecerEstilo(ByVal comp As String, ByVal id As Long)
    On Error Resume Next
    DeleteSetting BR_EMPRESA, SeccionEstilo(comp, id)
    Err.Clear
    Set mCache = Nothing
End Sub

'Restablece todos los estilos personalizados de la suite
Public Sub RestablecerTodosLosEstilos()
    Dim comps As Variant, i As Long, id As Long
    comps = Array("ANG", "TRAMO", "VERT", "RES", "TAB", "XLS", "MBT", "WORD")
    For i = 0 To UBound(comps)
        For id = 0 To 12
            RestablecerEstilo CStr(comps(i)), id
        Next id
    Next i
End Sub

'Exporta los estilos personalizados a un archivo de texto (para compartirlos o respaldarlos)
'Formato de cada línea:  COMPONENTE|id|campo=valor
Public Function ExportarEstilos(ByVal archivo As String) As Long
    Dim comps As Variant, i As Long, id As Long, arr As Variant, k As Long, f As Integer, n As Long
    comps = Array("ANG", "TRAMO", "VERT", "RES", "TAB", "XLS", "MBT", "WORD")
    f = FreeFile
    Open archivo For Output As #f
    Print #f, "# Estilos personalizados " & BR_APP & " v" & BR_VERSION & " - " & Format$(Now, "yyyy-mm-dd hh:nn")
    For i = 0 To UBound(comps)
        For id = 0 To 12
            arr = Empty
            On Error Resume Next
            arr = GetAllSettings(BR_EMPRESA, SeccionEstilo(CStr(comps(i)), id))
            On Error GoTo 0
            If IsArray(arr) Then
                For k = LBound(arr, 1) To UBound(arr, 1)
                    Print #f, comps(i) & "|" & id & "|" & arr(k, 0) & "=" & arr(k, 1)
                    n = n + 1
                Next k
            End If
        Next id
    Next i
    Close #f
    ExportarEstilos = n
End Function

Public Function ImportarEstilos(ByVal archivo As String) As Long
    Dim f As Integer, linea As String, partes() As String, kv As Long, n As Long
    If Len(Dir$(archivo)) = 0 Then Exit Function
    f = FreeFile
    Open archivo For Input As #f
    Do While Not EOF(f)
        Line Input #f, linea
        If Len(linea) > 0 And Left$(linea, 1) <> "#" Then
            partes = Split(linea, "|")
            If UBound(partes) = 2 Then
                kv = InStr(partes(2), "=")
                If kv > 1 Then
                    SaveSetting BR_EMPRESA, SeccionEstilo(partes(0), CLng(Val(partes(1)))), _
                                Left$(partes(2), kv - 1), Mid$(partes(2), kv + 1)
                    n = n + 1
                End If
            End If
        End If
    Loop
    Close #f
    Set mCache = Nothing
    ImportarEstilos = n
End Function

'=====================================================================================
'  6. Fuentes, tipos de línea, grosores y patrones de sombreado
'=====================================================================================
Public Function NombreFuente(ByVal id As Long) As String
    Select Case id
        Case fnRomans: NombreFuente = "ROMANS"
        Case fnArialBlack: NombreFuente = "Arial Black"
        Case fnCalibri: NombreFuente = "Calibri"
        Case fnIsocp: NombreFuente = "ISOCP"
        Case fnSimplex: NombreFuente = "SIMPLEX"
        Case fnTimes: NombreFuente = "Times New Roman"
        Case fnTahoma: NombreFuente = "Tahoma"
        Case fnSegoe: NombreFuente = "Segoe UI"
        Case fnConsolas: NombreFuente = "Consolas"
        Case Else: NombreFuente = "Arial"
    End Select
End Function

'Datos para crear el estilo de texto: archivo .shx o familia TrueType, y factor de ancho
Public Sub DatosFuente(ByVal nombre As String, ByRef archivoShx As String, ByRef familiaTTF As String, ByRef ancho As Double)
    archivoShx = "": familiaTTF = "": ancho = 1#
    Select Case UCase$(Replace(nombre, ".SHX", ""))
        Case "ROMANS": archivoShx = "romans.shx": ancho = 0.85
        Case "ISOCP": archivoShx = "isocp.shx": ancho = 0.9
        Case "SIMPLEX": archivoShx = "simplex.shx": ancho = 0.85
        Case "ARIAL BLACK", "ARIALBLACK": familiaTTF = "Arial Black"
        Case "CALIBRI": familiaTTF = "Calibri"
        Case "TIMES NEW ROMAN", "TIMES": familiaTTF = "Times New Roman"
        Case "TAHOMA": familiaTTF = "Tahoma"
        Case "SEGOE UI", "SEGOE": familiaTTF = "Segoe UI"
        Case "CONSOLAS": familiaTTF = "Consolas"
        Case Else: familiaTTF = "Arial"
    End Select
End Sub

'Nombre del estilo de texto BIM_ROMS para una fuente (BR_ARIAL, BR_ROMANS, BR_SEGOE_UI...)
Public Function NombreEstiloTexto(ByVal fuente As String) As String
    Dim shx As String, ttf As String, w As Double
    DatosFuente fuente, shx, ttf, w
    If Len(shx) > 0 Then
        NombreEstiloTexto = "BR_" & UCase$(Replace(shx, ".shx", ""))
    Else
        NombreEstiloTexto = "BR_" & UCase$(Replace(ttf, " ", "_"))
    End If
End Function

Public Function TipoLineaLista(ByVal id As Long) As String
    TipoLineaLista = Choose(IIf(id < 1 Or id > 10, 1, id), "Continuous", "DASHED", "HIDDEN", "CENTER", "PHANTOM", _
                            "DOT", "DASHDOT", "BORDER", "DIVIDE", "ACAD_ISO02W100")
End Function

'Grosores en centésimas de mm (-1 = por capa)
Public Function GrosorLista(ByVal id As Long) As Long
    GrosorLista = Choose(IIf(id < 1 Or id > 9, 1, id), -1, 0, 13, 18, 25, 35, 50, 70, 100)
End Function

Public Function NombreGrosor(ByVal id As Long) As String
    Dim g As Long
    g = GrosorLista(id)
    Select Case g
        Case -1: NombreGrosor = "Por capa"
        Case 0: NombreGrosor = "0.00 mm"
        Case Else: NombreGrosor = Replace(Format$(g / 100#, "0.00"), ",", ".") & " mm"
    End Select
End Function

Public Function PatronHatchLista(ByVal id As Long) As String
    PatronHatchLista = Choose(IIf(id < 1 Or id > 12, 1, id), "SOLID", "ANSI31", "ANSI32", "ANSI37", "NET", "DOTS", _
                              "AR-SAND", "GRAVEL", "HONEY", "EARTH", "CROSS", "SQUARE")
End Function

'=====================================================================================
'  7. Biblioteca de 10 membretes (bloques con atributos en BIM_ROMS_LIB\Membretes\ISO_Ax)
'=====================================================================================

Public Function ModeloMembrete(ByVal id As Long) As TModeloMembrete
    Dim m As TModeloMembrete
    m.Campos = "PROYECTO,PROPIETARIO,UBICACION,DISTRITO,PROVINCIA,DEPARTAMENTO,PLANO,LAMINA,ESCALA,FECHA,DIBUJO,REVISO,PROFESIONAL,CIP"
    m.Orientacion = "V": m.ColorPrincipalRGB = RGB(0, 84, 166)
    Select Case id
        Case 2: m.Nombre = "02 BIM_ROMS Lateral A1": m.Archivo = "02_BIM_ROMS_Lateral_A1": m.Formato = "A1": m.Orientacion = "H"
        Case 3: m.Nombre = "03 Expediente obra pública A1": m.Archivo = "03_Expediente_Obra_Publica_A1": m.Formato = "A1"
                m.ColorPrincipalRGB = RGB(127, 29, 29): m.Campos = m.Campos & ",ENTIDAD,CODIGO_SNIP,CONTRATISTA,SUPERVISOR"
        Case 4: m.Nombre = "04 Catastro SUNARP A3": m.Archivo = "04_Catastro_SUNARP_A3": m.Formato = "A3"
                m.ColorPrincipalRGB = RGB(0, 0, 0): m.Campos = m.Campos & ",PARTIDA,CODIGO_PREDIO,AREA,PERIMETRO,DATUM,ZONA"
        Case 5: m.Nombre = "05 Saneamiento redes A1": m.Archivo = "05_Saneamiento_Redes_A1": m.Formato = "A1"
                m.ColorPrincipalRGB = RGB(14, 116, 144): m.Campos = m.Campos & ",EPS,SISTEMA,CODIGO"
        Case 6: m.Nombre = "06 Vial DG-2018 A1": m.Archivo = "06_Vial_DG2018_A1": m.Formato = "A1"
                m.ColorPrincipalRGB = RGB(217, 119, 6): m.Campos = m.Campos & ",TRAMO,KM_INICIO,KM_FIN,CLASIFICACION"
        Case 7: m.Nombre = "07 Minimalista ejecutivo A3": m.Archivo = "07_Minimalista_Ejecutivo_A3": m.Formato = "A3"
                m.ColorPrincipalRGB = RGB(30, 41, 59): m.Orientacion = "H"
        Case 8: m.Nombre = "08 Lotización / habilitación A1": m.Archivo = "08_Lotizacion_Habilitacion_A1": m.Formato = "A1"
                m.ColorPrincipalRGB = RGB(5, 150, 105): m.Campos = m.Campos & ",AREA_BRUTA,AREA_UTIL,N_LOTES,N_MANZANAS"
        Case 9: m.Nombre = "09 Control de calidad / replanteo A3": m.Archivo = "09_Control_Calidad_Replanteo_A3": m.Formato = "A3"
                m.ColorPrincipalRGB = RGB(124, 58, 237): m.Campos = m.Campos & ",EQUIPO,SERIE,PRECISION,CONTROL"
        Case 10: m.Nombre = "10 Compacto detalles A4": m.Archivo = "10_Compacto_Detalles_A4": m.Formato = "A4"
                m.ColorPrincipalRGB = RGB(64, 64, 64)
                m.Campos = "PROYECTO,PLANO,LAMINA,ESCALA,FECHA,PROFESIONAL,CIP"
        Case Else: m.Nombre = "01 BIM_ROMS Corporativo A1": m.Archivo = "01_BIM_ROMS_Corporativo_A1": m.Formato = "A1"
    End Select
    ModeloMembrete = m
End Function

'Raíz de la biblioteca: C:\BIM_ROMS_LIB si existe; si no, %APPDATA%\BIM_ROMS\BIM_ROMS_LIB
Public Function RaizBiblioteca() As String
    If Len(Dir$("C:\BIM_ROMS_LIB", vbDirectory)) > 0 Then
        RaizBiblioteca = "C:\BIM_ROMS_LIB"
    Else
        RaizBiblioteca = Environ$("APPDATA") & "\BIM_ROMS\BIM_ROMS_LIB"
    End If
End Function

'Carpetas de la biblioteca (relativas a la raíz), en el orden en que se muestran
Public Function CarpetasBiblioteca() As Variant
    CarpetasBiblioteca = Array("Membretes\ISO_A1", "Membretes\ISO_A2", "Membretes\ISO_A3", "Membretes\ISO_A4", _
                               "Leyendas\Topografia", "Leyendas\Saneamiento", "Leyendas\Vial_DG2018", _
                               "Leyendas\Catastro", "Leyendas\Generales", "Notas_Multileader", "Estilos")
End Function

'Crea las carpetas de la biblioteca que falten. Devuelve la raíz.
Public Function AsegurarBiblioteca() As String
    Dim raiz As String, c As Variant, partes() As String, i As Long, ruta As String
    raiz = RaizBiblioteca()
    On Error Resume Next
    If Len(Dir$(Environ$("APPDATA") & "\BIM_ROMS", vbDirectory)) = 0 Then MkDir Environ$("APPDATA") & "\BIM_ROMS"
    If Len(Dir$(raiz, vbDirectory)) = 0 Then MkDir raiz
    For Each c In CarpetasBiblioteca()
        partes = Split(c, "\")
        ruta = raiz
        For i = 0 To UBound(partes)
            ruta = ruta & "\" & partes(i)
            If Len(Dir$(ruta, vbDirectory)) = 0 Then MkDir ruta
        Next i
    Next c
    AsegurarBiblioteca = raiz
End Function

'Lista los .dwg de una carpeta de la biblioteca ("Refrescar biblioteca")
Public Function ArchivosBiblioteca(ByVal carpetaRelativa As String) As Collection
    Dim col As New Collection, ruta As String, f As String
    ruta = RaizBiblioteca() & "\" & carpetaRelativa & "\"
    On Error Resume Next
    f = Dir$(ruta & "*.dwg")
    Do While Len(f) > 0
        col.Add ruta & f
        f = Dir$()
    Loop
    Set ArchivosBiblioteca = col
End Function

'=====================================================================================
'  8. Memorias descriptivas: 6 tipos x 6 estilos visuales de Word
'=====================================================================================

Public Function NombreMemoriaTipo(ByVal id As Long) As String
    Select Case id
        Case mtLotizacion: NombreMemoriaTipo = "2 - Lotización / habilitación urbana / subdivisión"
        Case mtLevantamientoGnss: NombreMemoriaTipo = "3 - Levantamiento topográfico y control geodésico GNSS"
        Case mtSaneamiento: NombreMemoriaTipo = "4 - Obras de saneamiento (agua potable y alcantarillado)"
        Case mtVialDG2018: NombreMemoriaTipo = "5 - Obras viales / carreteras (DG-2018)"
        Case mtPeritajeReplanteo: NombreMemoriaTipo = "6 - Peritaje, replanteo y control de calidad de obra"
        Case Else: NombreMemoriaTipo = "1 - Catastral / registral / titulación (SUNARP)"
    End Select
End Function

Public Function EstiloWord(ByVal id As Long) As TEstiloWord
    Dim w As TEstiloWord
    w.FuenteTitulo = "Arial Black": w.FuenteCuerpo = "Arial": w.TamCuerpo = 11
    w.TablaEncTxtRGB = RGB(255, 255, 255): w.PortadaFondoRGB = -1
    Select Case id
        Case ewExpediente
            w.Nombre = "2 - Expediente técnico (gris / rojo)"
            w.PrimarioRGB = RGB(64, 64, 64): w.SecundarioRGB = RGB(185, 28, 28): w.TablaBandaRGB = RGB(243, 244, 246)
        Case ewCatastralBN
            w.Nombre = "3 - Catastral / SUNARP (blanco y negro)"
            w.FuenteTitulo = "Times New Roman": w.FuenteCuerpo = "Times New Roman"
            w.PrimarioRGB = RGB(0, 0, 0): w.SecundarioRGB = RGB(0, 0, 0): w.TablaBandaRGB = RGB(242, 242, 242)
        Case ewMinimalistaVerde
            w.Nombre = "4 - Minimalista moderno (verde ingeniería)"
            w.FuenteTitulo = "Segoe UI": w.FuenteCuerpo = "Segoe UI": w.TamCuerpo = 10.5
            w.PrimarioRGB = RGB(5, 150, 105): w.SecundarioRGB = RGB(6, 78, 59): w.TablaBandaRGB = RGB(236, 253, 245)
        Case ewGerencialOscuro
            w.Nombre = "5 - Presentación gerencial (oscuro / ámbar)"
            w.FuenteTitulo = "Calibri": w.FuenteCuerpo = "Calibri"
            w.PrimarioRGB = RGB(15, 23, 42): w.SecundarioRGB = RGB(217, 119, 6): w.TablaBandaRGB = RGB(254, 243, 199)
            w.PortadaFondoRGB = RGB(15, 23, 42)
        Case ewAcademico
            w.Nombre = "6 - Académico / técnico detallado"
            w.FuenteTitulo = "Times New Roman": w.FuenteCuerpo = "Times New Roman": w.TamCuerpo = 12
            w.PrimarioRGB = RGB(30, 58, 138): w.SecundarioRGB = RGB(100, 116, 139): w.TablaBandaRGB = RGB(239, 246, 255)
        Case Else
            w.Nombre = "1 - Corporativo BIM_ROMS (azul / dorado)"
            w.PrimarioRGB = RGB(0, 51, 102): w.SecundarioRGB = RGB(202, 138, 4): w.TablaBandaRGB = RGB(219, 234, 254)
    End Select
    Const C As String = "WORD"
    w.FuenteTitulo = Ov(C, id, "FuenteTitulo", w.FuenteTitulo): w.FuenteCuerpo = Ov(C, id, "FuenteCuerpo", w.FuenteCuerpo)
    w.TamCuerpo = Ov(C, id, "TamCuerpo", w.TamCuerpo)
    w.PrimarioRGB = Ov(C, id, "PrimarioRGB", w.PrimarioRGB): w.SecundarioRGB = Ov(C, id, "SecundarioRGB", w.SecundarioRGB)
    w.TablaBandaRGB = Ov(C, id, "TablaBandaRGB", w.TablaBandaRGB)
    EstiloWord = w
End Function

'=====================================================================================
'  9. Norte y escala gráfica; colectoras GNSS
'=====================================================================================
Public Function NombreNorte(ByVal id As Long) As String
    Select Case id
        Case 2: NombreNorte = "2 - Rosa de 4 puntos (N, E, S, O)"
        Case 3: NombreNorte = "3 - Norte geográfico y magnético (declinación)"
        Case 4: NombreNorte = "4 - Círculo con flecha bicolor"
        Case 5: NombreNorte = "5 - Minimalista (N sobre triángulo)"
        Case 6: NombreNorte = "6 - Rosa de 8 puntos con cuadrícula"
        Case Else: NombreNorte = "1 - Flecha clásica con N"
    End Select
End Function


Public Function Colectora(ByVal id As Long) As TColectora
    Dim c As TColectora
    Select Case id
        Case colLeica
            c.Nombre = "Leica (Captivate / FlexField) - CSV P,E,N,Z,D": c.Extension = "csv"
            c.Separador = ",": c.Columnas = "PENZD"
        Case colSurvCE
            c.Nombre = "Carlson SurvCE / SurvPC - TXT P,N,E,Z,D": c.Extension = "txt"
            c.Separador = ",": c.Columnas = "PNEZD"
        Case colTopcon
            c.Nombre = "Topcon Magnet Field - TXT P,N,E,Z,D (espacios)": c.Extension = "txt"
            c.Separador = " ": c.Columnas = "PNEZD"
        Case Else
            c.Nombre = "Trimble Access - CSV P,N,E,Z,D": c.Extension = "csv"
            c.Separador = ",": c.Columnas = "PNEZD"
    End Select
    Colectora = c
End Function

'=====================================================================================
'  10. Metadatos de campos para la pestaña "Personalizar estilo"
'      Cada campo: "Campo|Tipo|Descripción". Tipos:
'      C = color RGB (r,g,b)   A = color ACI (1..255)   B = sí/no   N = número
'      T = texto   F = fuente   L = tipo de línea   W = grosor (centésimas mm)   H = patrón hatch
'=====================================================================================
Public Function CamposEstilo(ByVal comp As String) As Variant
    Dim claves As Variant, r() As String, i As Long
    Select Case UCase$(comp)
        Case "ANG"
            CamposEstilo = Array("VerNodo|B|Mostrar nodo del vértice", "NodoRGB|C|Color del nodo", "NodoRelleno|B|Nodo relleno", _
                "NodoTransp|N|Transparencia del nodo (0-90 %)", "NodoRadioMM|N|Radio del nodo (mm papel)", _
                "VerSector|B|Mostrar sombreado del ángulo", "SectorHatch|B|Sombrear el sector", "SectorRGB|C|Color del sombreado", _
                "SectorTransp|N|Transparencia del sombreado (%)", "SectorPatron|H|Patrón del sombreado", "SectorEscala|N|Escala del patrón", _
                "VerArco|B|Mostrar arco de la cota", "ArcoRadioMM|N|Radio del arco (mm papel)", "ArcoACI|A|Color del arco (ACI)", _
                "ArcoTipoLinea|L|Tipo de línea del arco", "ArcoGrosor|W|Grosor del arco", "Flechas|B|Flechas en el arco", _
                "FlechaMM|N|Tamaño de flecha (mm)", "VerTexto|B|Mostrar valor del ángulo", "TextoACI|A|Color del texto (ACI)", _
                "TextoAltMM|N|Altura del texto (mm)", "TextoFuente|F|Fuente del texto", "DecSeg|N|Decimales de segundos (0 o 2)", _
                "Prefijo|T|Prefijo del valor", "Sufijo|T|Sufijo del valor", "EtiqACI|A|Color del nombre V1 (ACI)", _
                "EtiqAltMM|N|Altura del nombre (mm)", "EtiqFuente|F|Fuente del nombre")
        Case "TRAMO"
            CamposEstilo = Array("VerLinea1|B|Mostrar línea 1", "Linea1|T|Plantilla línea 1 ({L} {AZ} {RUMBO} {TRAMO} {INFO} {PEND} {DINC})", _
                "VerLinea2|B|Mostrar línea 2", "Linea2|T|Plantilla línea 2", "Prefijo|T|Prefijo (antes de la línea 1)", _
                "Sufijo|T|Sufijo (al final)", "TextoACI|A|Color del texto (ACI)", "AltMM|N|Altura del texto (mm)", _
                "Fuente|F|Fuente", "SeparacionMM|N|Separación texto-línea (mm)", "DecDist|N|Decimales de la distancia", _
                "LineaACI|A|Color de la polilínea (ACI, -1 = no cambiar)", "LineaTipo|L|Tipo de línea de la polilínea", _
                "LineaGrosor|W|Grosor de la polilínea (-2 = no cambiar)")
        Case "VERT"
            CamposEstilo = Array("VerEtiqueta|B|Mostrar etiqueta del vértice", "Prefijo|T|Prefijo (vacío = el del formulario)", _
                "Sufijo|T|Sufijo del nombre", "EtiqACI|A|Color de la etiqueta (ACI)", "AltMM|N|Altura (mm)", "Fuente|F|Fuente", _
                "LeaderACI|A|Color de la directriz (ACI)", "Marco|B|Recuadro del MLEADER", "Subrayado|B|Texto subrayado", _
                "DesplazMM|N|Largo de la directriz (mm)", "TxtVertice|T|Rótulo VERTICE", "TxtNorte|T|Rótulo NORTE", _
                "TxtEste|T|Rótulo ESTE", "VerCota|B|Mostrar la cota Z", "TxtCota|T|Rótulo COTA", "VerNodo|B|Mostrar nodo", _
                "NodoDiscontinuo|B|Nodo discontinuo (P1)", "NodoACI|A|Color del nodo discontinuo (ACI)", _
                "NodoRadioMM|N|Radio del nodo discontinuo (mm)", "NodoTipoLinea|L|Tipo de línea del nodo")
        Case "TAB"
            claves = Array("VERT", "LADO", "DIST", "ANG", "RUMBO", "AZ", "E", "N", "Z", "H", "COL", "DINC", "PEND", "PENDMIL", _
                           "LAT", "LON", "K", "OBS", "TRAMO", "VINIFIN", "DN", "COTAT", "COTAF", "LONG", "RADIO", "DEFL")
            ReDim r(0 To UBound(claves))
            For i = 0 To UBound(claves)
                r(i) = "ENC_" & claves(i) & "|T|Encabezado de la columna " & claves(i)
            Next i
            CamposEstilo = r
        Case "WORD"
            CamposEstilo = Array("FuenteTitulo|F|Fuente de títulos", "FuenteCuerpo|F|Fuente del texto", "TamCuerpo|N|Tamaño del texto (pt)", _
                "PrimarioRGB|C|Color principal", "SecundarioRGB|C|Color de acento", "TablaBandaRGB|C|Color de banda de tablas")
        Case Else
            CamposEstilo = Array()
    End Select
End Function

'Valor actual (efectivo) de un campo, como texto para mostrar/editar
Public Function ValorCampo(ByVal comp As String, ByVal id As Long, ByVal campo As String) As String
    Dim a As TEstiloAngulo, t As TEstiloTramo, v As TEstiloVertice, w As TEstiloWord, x As Variant
    Select Case UCase$(comp)
        Case "ANG"
            a = EstiloAngulo(id)
            Select Case campo
                Case "VerNodo": x = a.VerNodo
                Case "NodoRGB": x = TextoRGB(a.NodoRGB)
                Case "NodoRelleno": x = a.NodoRelleno
                Case "NodoTransp": x = a.NodoTransp
                Case "NodoRadioMM": x = a.NodoRadioMM
                Case "VerSector": x = a.VerSector
                Case "SectorHatch": x = a.SectorHatch
                Case "SectorRGB": x = TextoRGB(a.SectorRGB)
                Case "SectorTransp": x = a.SectorTransp
                Case "SectorPatron": x = a.SectorPatron
                Case "SectorEscala": x = a.SectorEscala
                Case "VerArco": x = a.VerArco
                Case "ArcoRadioMM": x = a.ArcoRadioMM
                Case "ArcoACI": x = a.ArcoACI
                Case "ArcoTipoLinea": x = a.ArcoTipoLinea
                Case "ArcoGrosor": x = a.ArcoGrosor
                Case "Flechas": x = a.Flechas
                Case "FlechaMM": x = a.FlechaMM
                Case "VerTexto": x = a.VerTexto
                Case "TextoACI": x = a.TextoACI
                Case "TextoAltMM": x = a.TextoAltMM
                Case "TextoFuente": x = a.TextoFuente
                Case "DecSeg": x = a.DecSeg
                Case "Prefijo": x = a.Prefijo
                Case "Sufijo": x = a.Sufijo
                Case "EtiqACI": x = a.EtiqACI
                Case "EtiqAltMM": x = a.EtiqAltMM
                Case "EtiqFuente": x = a.EtiqFuente
            End Select
        Case "TRAMO"
            t = EstiloTramo(id)
            Select Case campo
                Case "VerLinea1": x = t.VerLinea1
                Case "Linea1": x = Ov("TRAMO", id, "Linea1", EstiloTramoFabrica(id).Linea1)
                Case "VerLinea2": x = t.VerLinea2
                Case "Linea2": x = Ov("TRAMO", id, "Linea2", EstiloTramoFabrica(id).Linea2)
                Case "Prefijo": x = t.Prefijo
                Case "Sufijo": x = t.Sufijo
                Case "TextoACI": x = t.TextoACI
                Case "AltMM": x = t.AltMM
                Case "Fuente": x = t.Fuente
                Case "SeparacionMM": x = t.SeparacionMM
                Case "DecDist": x = t.DecDist
                Case "LineaACI": x = t.LineaACI
                Case "LineaTipo": x = t.LineaTipo
                Case "LineaGrosor": x = t.LineaGrosor
            End Select
        Case "VERT"
            v = EstiloVertice(id)
            Select Case campo
                Case "VerEtiqueta": x = v.VerEtiqueta
                Case "Prefijo": x = v.Prefijo
                Case "Sufijo": x = v.Sufijo
                Case "EtiqACI": x = v.EtiqACI
                Case "AltMM": x = v.AltMM
                Case "Fuente": x = v.Fuente
                Case "LeaderACI": x = v.LeaderACI
                Case "Marco": x = v.Marco
                Case "Subrayado": x = v.Subrayado
                Case "DesplazMM": x = v.DesplazMM
                Case "TxtVertice": x = v.TxtVertice
                Case "TxtNorte": x = v.TxtNorte
                Case "TxtEste": x = v.TxtEste
                Case "VerCota": x = v.VerCota
                Case "TxtCota": x = v.TxtCota
                Case "VerNodo": x = v.VerNodo
                Case "NodoDiscontinuo": x = v.NodoDiscontinuo
                Case "NodoACI": x = v.NodoACI
                Case "NodoRadioMM": x = v.NodoRadioMM
                Case "NodoTipoLinea": x = v.NodoTipoLinea
            End Select
        Case "TAB"
            x = EncabezadoColumna(Mid$(campo, 5))
        Case "WORD"
            w = EstiloWord(id)
            Select Case campo
                Case "FuenteTitulo": x = w.FuenteTitulo
                Case "FuenteCuerpo": x = w.FuenteCuerpo
                Case "TamCuerpo": x = w.TamCuerpo
                Case "PrimarioRGB": x = TextoRGB(w.PrimarioRGB)
                Case "SecundarioRGB": x = TextoRGB(w.SecundarioRGB)
                Case "TablaBandaRGB": x = TextoRGB(w.TablaBandaRGB)
            End Select
    End Select
    Select Case VarType(x)
        Case vbBoolean: ValorCampo = IIf(x, "Sí", "No")
        Case vbSingle, vbDouble: ValorCampo = Replace(CStr(x), ",", ".")
        Case vbEmpty: ValorCampo = ""
        Case Else: ValorCampo = CStr(x)
    End Select
End Function

'Las plantillas vacías por "Ver = No" no deben perderse al mostrarlas
Private Function EstiloTramoFabrica(ByVal id As Long) As TEstiloTramo
    Dim s As TEstiloTramo
    Select Case id
        Case trTuberia: s.Linea1 = "L={L}m": s.Linea2 = "{INFO}"
        Case trTramoLongitud: s.Linea1 = "{TRAMO}": s.Linea2 = "L={L}m"
        Case trAzimutLongitud: s.Linea1 = "AZ={AZ}": s.Linea2 = "L={L}m"
        Case Else: s.Linea1 = "L={L}m": s.Linea2 = ""
    End Select
    EstiloTramoFabrica = s
End Function

'Guarda el texto escrito en la pestaña Personalizar, convertido según el tipo del campo
Public Function GuardarCampoTexto(ByVal comp As String, ByVal id As Long, ByVal campo As String, _
                                  ByVal tipo As String, ByVal texto As String) As Boolean
    Dim c As Long
    texto = Trim$(texto)
    Select Case UCase$(tipo)
        Case "B"
            GuardarEstiloPersonal comp, id, campo, (UCase$(Left$(texto, 1)) = "S" Or texto = "1" Or UCase$(texto) = "TRUE")
        Case "C"
            If Not LeerRGB(texto, c) Then Exit Function
            GuardarEstiloPersonal comp, id, campo, c
        Case "A", "W"
            If Not IsNumeric(texto) Then Exit Function
            GuardarEstiloPersonal comp, id, campo, CLng(Val(texto))
        Case "N"
            If Len(texto) = 0 Then Exit Function
            GuardarEstiloPersonal comp, id, campo, Val(Replace(texto, ",", "."))
        Case Else
            GuardarEstiloPersonal comp, id, campo, texto
    End Select
    GuardarCampoTexto = True
End Function

Public Function TextoRGB(ByVal c As Long) As String
    If c < 0 Then TextoRGB = "-1": Exit Function
    TextoRGB = (c And &HFF&) & "," & ((c \ &H100&) And &HFF&) & "," & ((c \ &H10000) And &HFF&)
End Function

'Acepta "r,g,b", "r;g;b", "r g b" o "-1"
Public Function LeerRGB(ByVal texto As String, ByRef color As Long) As Boolean
    Dim p() As String
    texto = Replace(Replace(Trim$(texto), ";", ","), " ", ",")
    Do While InStr(texto, ",,") > 0: texto = Replace(texto, ",,", ","): Loop
    If texto = "-1" Then color = -1: LeerRGB = True: Exit Function
    p = Split(texto, ",")
    If UBound(p) <> 2 Then Exit Function
    If Not (IsNumeric(p(0)) And IsNumeric(p(1)) And IsNumeric(p(2))) Then Exit Function
    color = RGB(CInt(Val(p(0))) And 255, CInt(Val(p(1))) And 255, CInt(Val(p(2))) And 255)
    LeerRGB = True
End Function

'Lista de opciones para los campos de tipo lista (para el combo de valores)
Public Function OpcionesCampo(ByVal tipo As String) As Variant
    Select Case UCase$(tipo)
        Case "B": OpcionesCampo = Array("Sí", "No")
        Case "F": OpcionesCampo = ListaEstilos("FUENTE")
        Case "L": OpcionesCampo = ListaEstilos("LT")
        Case "H": OpcionesCampo = ListaEstilos("HATCH")
        Case "W": OpcionesCampo = Array("-2", "-1", "0", "13", "18", "25", "35", "50", "70", "100")
        Case Else: OpcionesCampo = Array()
    End Select
End Function

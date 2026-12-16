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
'   Ing. Ronald Octavio Muro Sandoval - CIP 292149 - BIM_ROMS (c) 2026
'=====================================================================================
Option Explicit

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
End Enum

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
            s.SectorHatch = False
            s.TextoACI = 7: s.DecSeg = 2
    End Select
    EstiloAngulo = s
End Function

'=====================================================================================
'  B. Etiquetado de tramos
'=====================================================================================
Public Function EstiloTramo(ByVal id As Long) As TEstiloTramo
    Dim s As TEstiloTramo
    s.TextoACI = 3: s.AltMM = 2.5: s.Fuente = "Arial": s.SeparacionMM = 1#
    s.LineaACI = 4: s.DecDist = 2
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
    EstiloTramo = s
End Function

'=====================================================================================
'  C. Etiquetas de vértice y MLEADER
'=====================================================================================
Public Function EstiloVertice(ByVal id As Long) As TEstiloVertice
    Dim s As TEstiloVertice
    s.EtiqACI = 2: s.AltMM = 3.5: s.Fuente = "Arial Black"
    s.NodoACI = 1: s.NodoRadioMM = 0.8: s.DesplazMM = 4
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
    Select Case clave
        Case "VERT": EncabezadoColumna = "VÉRTICE"
        Case "LADO": EncabezadoColumna = "LADO"
        Case "DIST": EncabezadoColumna = "DISTANCIA (m)"
        Case "ANG": EncabezadoColumna = "ÁNG. INTERNO"
        Case "RUMBO": EncabezadoColumna = "RUMBO"
        Case "AZ": EncabezadoColumna = "AZIMUT"
        Case "E": EncabezadoColumna = "ESTE (X)"
        Case "N": EncabezadoColumna = "NORTE (Y)"
        Case "Z": EncabezadoColumna = "COTA (Z)"
        Case "H": EncabezadoColumna = "ALTURA (H)"
        Case "COL": EncabezadoColumna = "COLINDANTE"
        Case "DINC": EncabezadoColumna = "DIST. INCL. (m)"
        Case "PEND": EncabezadoColumna = "PENDIENTE (%)"
        Case "PENDMIL": EncabezadoColumna = "PENDIENTE (" & Chr$(137) & ")"
        Case "LAT": EncabezadoColumna = "LATITUD"
        Case "LON": EncabezadoColumna = "LONGITUD"
        Case "K": EncabezadoColumna = "FACTOR ESCALA"
        Case "OBS": EncabezadoColumna = "PRECISIÓN / OBS."
        Case "TRAMO": EncabezadoColumna = "TRAMO"
        Case "VINIFIN": EncabezadoColumna = "INICIO - FIN"
        Case "DN": EncabezadoColumna = "DIÁMETRO / MATERIAL"
        Case "COTAT": EncabezadoColumna = "COTA TERRENO"
        Case "COTAF": EncabezadoColumna = "COTA FONDO"
        Case "LONG": EncabezadoColumna = "LONGITUD / ARCO (m)"
        Case "RADIO": EncabezadoColumna = "RADIO (m)"
        Case "DEFL": EncabezadoColumna = "ÁNG. / DEFLEXIÓN"
        Case Else: EncabezadoColumna = clave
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
        Case "CMP": n = 3
        Case "FMT": n = 4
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
            Case "CMP": r(i - 1) = Choose(i, "Bowditch (brújula)", "Tránsito", "Crandall")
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

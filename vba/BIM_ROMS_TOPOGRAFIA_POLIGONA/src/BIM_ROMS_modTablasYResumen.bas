Attribute VB_Name = "BIM_ROMS_modTablasYResumen"
'=====================================================================================
'   BIM_ROMS_TOPOGRAFIA_POLIGONA  -  modTablasYResumen
'   - 6 modelos de resumen dentro de la poligonal (en el centroide)
'   - 6 modelos de cuadro de construcción como tabla de AutoCAD (AcadTable)
'   - ValorCelda / FilasCuadro: una sola fuente de datos para CAD, CSV y Word
'   Ing. Ronald Octavio Muro Sandoval - CIP 292149 - BIM_ROMS (c) 2026
'=====================================================================================
Option Explicit

'=====================================================================================
'  Macros (VBARUN)
'=====================================================================================
Public Sub POL_RESUMEN()
    Dim col As Collection, i As Long, P As TPoligonal, Q As TPoligonal
    If Not LicenciaOK() Then Exit Sub
    Set col = SeleccionarPolilineas("Seleccione las poligonales para el resumen")
    For i = 1 To col.Count
        P = Q
        If LeerPoligonal(col(i), P) Then InsertarResumen P: gUltimaPoligonal = P.Handle
    Next i
End Sub

Public Sub POL_CUADRO()
    Dim col As Collection, P As TPoligonal
    If Not LicenciaOK() Then Exit Sub
    Set col = SeleccionarPolilineas("Seleccione UNA poligonal para el cuadro")
    If col.Count = 0 Then Exit Sub
    If LeerPoligonal(col(1), P) Then
        gUltimaPoligonal = P.Handle
        InsertarCuadro P
    End If
End Sub

'=====================================================================================
'  Datos de celda (compartidos por el cuadro CAD, el CSV y Word)
'   fila = vértice i (o tramo i en el modelo de redes). simb: "%%d" o Chr(176)
'=====================================================================================
Public Function FilasModelo(P As TPoligonal, ByVal modelo As Long) As Long
    Dim c As Variant
    c = ColumnasModelo(modelo)
    If c(0) = "TRAMO" Then FilasModelo = P.NumL Else FilasModelo = P.NumV
End Function

Public Function ValorCelda(ByVal clave As String, P As TPoligonal, ByVal i As Long, _
                           Optional ByVal simb As String = "%%d") As String
    Dim k As Long, ds As Integer, lat As Double, lon As Double, kf As Double, tieneLado As Boolean
    ds = DecSegEfectivo(EstiloAngulo(gCfg.EstAng).DecSeg)
    k = i                                         ' lado que sale del vértice i
    tieneLado = (k >= 1 And k <= P.NumL)
    Select Case clave
        Case "VERT": ValorCelda = P.V(i).Nombre
        Case "E": ValorCelda = FmtMiles(P.V(i).E, 3)
        Case "N": ValorCelda = FmtMiles(P.V(i).N, 3)
        Case "Z", "H", "COTAT": ValorCelda = Fmt(P.V(i).Z, 3)
        Case "COTAF": ValorCelda = Fmt(P.V(i).Z - gCfg.ProfZanja, 3)
        Case "COL": ValorCelda = P.V(i).Colindante
        Case "OBS": ValorCelda = IIf(Len(P.V(i).Obs) > 0, P.V(i).Obs, "Fija / ±0.010 m")
        Case "DN": ValorCelda = gCfg.InfoTramo
        Case "ANG"
            If P.V(i).AngInt > 0 Then ValorCelda = DMS(P.V(i).AngInt, ds, simb)
        Case "DEFL"
            If P.V(i).AngInt > 0 Then
                If P.Cerrada Then
                    ValorCelda = DMS(P.V(i).AngInt, ds, simb)
                Else
                    ValorCelda = DMS(Abs(P.V(i).Deflexion), ds, simb) & IIf(P.V(i).Deflexion >= 0, " I", " D")
                End If
            End If
        Case "LAT", "LON", "K"
            UTMaGeo P.V(i).E, P.V(i).N, gCfg.ZonaUTM, gCfg.Sur, lat, lon, kf
            If clave = "LAT" Then
                ValorCelda = GeoTexto(lat, True, simb)
            ElseIf clave = "LON" Then
                ValorCelda = GeoTexto(lon, False, simb)
            Else
                ValorCelda = Fmt(kf, 8)
            End If
        Case Else
            If Not tieneLado Then Exit Function
            Select Case clave
                Case "LADO", "VINIFIN": ValorCelda = P.V(P.L(k).I).Nombre & " - " & P.V(P.L(k).J).Nombre
                Case "TRAMO": ValorCelda = "T-" & Format$(k, "00")
                Case "DIST": ValorCelda = Fmt(P.L(k).Dist, 3)
                Case "LONG": ValorCelda = Fmt(P.L(k).Longitud, 3)
                Case "DINC": ValorCelda = Fmt(P.L(k).DistInc, 3)
                Case "PEND": ValorCelda = Fmt(P.L(k).Pend, 2)
                Case "PENDMIL": ValorCelda = Fmt(P.L(k).Pend * 10#, 1)
                Case "AZ": ValorCelda = DMS(P.L(k).Az, ds, simb)
                Case "RUMBO": ValorCelda = Rumbo(P.L(k).Az, ds, simb)
                Case "RADIO": If P.L(k).Radio > 0 Then ValorCelda = Fmt(P.L(k).Radio, 3) Else ValorCelda = "-"
            End Select
    End Select
End Function

'Matriz de textos (fila 0 = encabezados) para el modelo elegido
Public Function FilasCuadro(P As TPoligonal, ByVal modelo As Long, Optional ByVal simb As String = "%%d") As Variant
    Dim c As Variant, nf As Long, nc As Long, r As Long, j As Long, M() As String
    AsegurarConfig
    c = ColumnasModelo(modelo)
    nc = UBound(c) + 1
    nf = FilasModelo(P, modelo)
    ReDim M(0 To nf, 0 To nc - 1)
    For j = 0 To nc - 1
        M(0, j) = EncabezadoColumna(c(j))
    Next j
    For r = 1 To nf
        For j = 0 To nc - 1
            M(r, j) = ValorCelda(c(j), P, r, simb)
        Next j
    Next r
    FilasCuadro = M
End Function

'=====================================================================================
'  3. Cuadro de construcción como AcadTable
'=====================================================================================
Public Sub InsertarCuadro(P As TPoligonal, Optional ByVal punto As Variant)
    Dim es As TEstiloTabla, M As Variant, nf As Long, nc As Long, r As Long, j As Long
    Dim tb As AcadTable, hTxt As Double, hFila As Double, x As Double, y As Double, total As String
    Dim cEnc As AcadAcCmColor, cCebra As AcadAcCmColor, cBlanco As AcadAcCmColor, cTit As AcadAcCmColor, cTxt As AcadAcCmColor
    Dim c As Variant, est As String

    AsegurarConfig
    CrearCapasBase
    es = EstiloTabla(gCfg.EstTabla)
    M = FilasCuadro(P, gCfg.EstTabla)
    c = ColumnasModelo(gCfg.EstTabla)
    nf = UBound(M, 1) + 1                       ' encabezado + datos
    nc = UBound(M, 2) + 1
    hTxt = MM(es.AltMM)
    hFila = hTxt * 2.2
    est = EstiloDeFuente(es.Fuente)

    If IsMissing(punto) Then
        On Error Resume Next
        punto = ThisDrawing.Utility.GetPoint(, vbLf & "Punto superior izquierdo del cuadro: ")
        If Err.Number <> 0 Then Msg "Cuadro cancelado.": Exit Sub
        On Error GoTo 0
    End If

    BorrarAnotaciones P.Handle, "TAB"
    ' filas: título + encabezado + datos + totales
    Set tb = ThisDrawing.ModelSpace.AddTable(punto, nf + 2, nc, hFila, MM(20))
    tb.Layer = CAPA_CUADRO
    tb.RegenerateTableSuppressed = True
    On Error Resume Next
    tb.MergeCells 0, 0, 0, nc - 1
    On Error GoTo 0

    Set cEnc = NuevoColor(es.EncabezadoRGB)
    Set cCebra = NuevoColor(es.CebraRGB)
    Set cBlanco = NuevoColor(RGB(255, 255, 255))
    Set cTit = ColorACI(es.TituloACI)
    Set cTxt = ColorACI(es.CuerpoACI)

    For j = 0 To nc - 1
        tb.SetColumnWidth j, MM(AnchoColumnaMM(c(j)))
    Next j

    ' Título
    PonerCelda tb, 0, 0, es.Titulo & " - " & P.Nombre, hTxt * 1.3, est, cTit, Nothing
    ' Encabezados y datos
    For r = 0 To nf - 1
        For j = 0 To nc - 1
            If r = 0 Then
                PonerCelda tb, 1, j, M(0, j), hTxt, est, ColorACI(es.EncabezadoTxtACI), cEnc
            ElseIf es.Cebra And (r Mod 2 = 0) Then
                PonerCelda tb, r + 1, j, M(r, j), hTxt, est, cTxt, cCebra
            Else
                PonerCelda tb, r + 1, j, M(r, j), hTxt, est, cTxt, Nothing
            End If
        Next j
    Next r
    ' Totales
    total = "ÁREA = " & FmtMiles(P.Area, 3) & " m²  |  " & Fmt(P.Area / 10000#, 4) & " ha  |  PERÍMETRO = " & FmtMiles(P.Perimetro, 3) & " m"
    If Not P.Cerrada Then total = "LONGITUD TOTAL = " & FmtMiles(P.Perimetro, 3) & " m"
    On Error Resume Next
    tb.MergeCells nf + 1, nf + 1, 0, nc - 1
    On Error GoTo 0
    PonerCelda tb, nf + 1, 0, total, hTxt, est, ColorACI(es.TituloACI), Nothing
    For r = 0 To nf + 1
        tb.SetRowHeight r, hFila
    Next r
    tb.RegenerateTableSuppressed = False
    Etiquetar tb, P.Handle, "TAB"
    Msg "Cuadro '" & es.Nombre & "' insertado (" & nf - 1 & " filas)."
End Sub

Private Sub PonerCelda(tb As AcadTable, ByVal r As Long, ByVal c As Long, ByVal s As String, ByVal h As Double, _
                       ByVal estilo As String, ByVal colorTxt As AcadAcCmColor, ByVal fondo As AcadAcCmColor)
    On Error Resume Next
    tb.SetText r, c, s
    tb.SetCellTextHeight r, c, h
    tb.SetCellTextStyle r, c, estilo
    tb.SetCellAlignment r, c, acMiddleCenter
    If Not colorTxt Is Nothing Then tb.SetCellContentColor r, c, colorTxt
    If Not fondo Is Nothing Then
        tb.SetCellBackgroundColorNone r, c, False
        tb.SetCellBackgroundColor r, c, fondo
    End If
End Sub

'=====================================================================================
'  2. Resumen dentro de la poligonal (6 modelos)
'=====================================================================================
Public Sub InsertarResumen(P As TPoligonal, Optional ByVal punto As Variant)
    Dim es As TEstiloResumen, x As Double, y As Double
    AsegurarConfig
    CrearCapasBase
    CrearEstilosTexto
    es = EstiloResumen(gCfg.EstResumen)
    If IsMissing(punto) Then
        x = P.CE: y = P.CN
    Else
        x = punto(0): y = punto(1)
    End If
    BorrarAnotaciones P.Handle, "RES"
    Select Case gCfg.EstResumen
        Case rsCorporativo: ResumenCorporativo P, es, x, y
        Case rsTarjetaKPI: ResumenKPI P, es, x, y
        Case rsSelloCatastral: ResumenSello P, es, x, y
        Case rsTablaCebra: ResumenTablaCebra P, es, x, y
        Case rsEjecutivo: ResumenEjecutivo P, es, x, y
        Case Else: ResumenMinimalista P, es, x, y
    End Select
End Sub

'--- textos de área, perímetro y hectáreas (iguales en todos los modelos) -------------
Private Function TxArea(P As TPoligonal) As String
    TxArea = FmtMiles(P.Area, 3) & " m²"
End Function
Private Function TxHa(P As TPoligonal) As String
    TxHa = Fmt(P.Area / 10000#, 4) & " ha"
End Function
Private Function TxPer(P As TPoligonal) As String
    TxPer = FmtMiles(P.Perimetro, 3) & " m"
End Function

'1. Minimalista técnico: 3 líneas
Private Sub ResumenMinimalista(P As TPoligonal, es As TEstiloResumen, ByVal x As Double, ByVal y As Double)
    Dim h As Double
    h = MM(es.AltMM)
    Txt "ÁREA: " & TxArea(P), x, y + h * 1.6, h, es.Fuente, es.TextoACI, acAlignmentMiddleCenter, P.Handle
    Txt "PERÍMETRO: " & TxPer(P), x, y, h, es.Fuente, es.TextoACI, acAlignmentMiddleCenter, P.Handle
    Txt "ÁREA (ha): " & TxHa(P), x, y - h * 1.6, h, es.Fuente, es.TextoACI, acAlignmentMiddleCenter, P.Handle
End Sub

'2. Recuadro corporativo BIM_ROMS: doble borde, título sombreado y 3 filas
Private Sub ResumenCorporativo(P As TPoligonal, es As TEstiloResumen, ByVal x As Double, ByVal y As Double)
    Dim h As Double, w As Double, fh As Double, x1 As Double, y1 As Double, x2 As Double, y2 As Double, i As Long
    Dim et As Variant, va As Variant
    h = MM(es.AltMM): w = MM(64): fh = h * 2.4
    x1 = x - w / 2: x2 = x + w / 2
    y2 = y + fh * 2: y1 = y - fh * 2
    Rectangulo x1, y1, x2, y2, es.MarcoACI, P.Handle
    Rectangulo x1 - MM(1), y1 - MM(1), x2 + MM(1), y2 + MM(1), es.MarcoACI, P.Handle
    Relleno x1, y2 - fh, x2, y2, es.FondoRGB, es.FondoTransp, P.Handle
    Txt es.Titulo, x, y2 - fh / 2, h * 0.9, "Arial Black", es.TituloACI, acAlignmentMiddleCenter, P.Handle
    et = Array("ÁREA", "PERÍMETRO", "HECTÁREAS")
    va = Array(TxArea(P), TxPer(P), TxHa(P))
    For i = 0 To 2
        Linea x1, y2 - fh * (i + 1), x2, y2 - fh * (i + 1), es.MarcoACI, P.Handle
        Txt et(i), x1 + MM(2), y2 - fh * (i + 1.5), h, es.Fuente, 2, acAlignmentMiddleLeft, P.Handle
        Txt va(i), x2 - MM(2), y2 - fh * (i + 1.5), h, es.FuenteValor, 7, acAlignmentMiddleRight, P.Handle
    Next i
    Linea x - MM(4), y1, x - MM(4), y2 - fh, es.MarcoACI, P.Handle
    Txt BR_EMPRESA, x2, y1 - MM(3), h * 0.5, "Arial", 8, acAlignmentMiddleRight, P.Handle
End Sub

'3. Tarjetas KPI apiladas: prefijo A / P / HA, valor grande y unidad pequeña
Private Sub ResumenKPI(P As TPoligonal, es As TEstiloResumen, ByVal x As Double, ByVal y As Double)
    Dim h As Double, w As Double, ch As Double, gap As Double, i As Long, yc As Double
    Dim pre As Variant, va As Variant, un As Variant
    h = MM(es.AltMM): w = MM(46): ch = h * 4: gap = h * 0.6
    pre = Array("A", "P", "HA")
    va = Array(FmtMiles(P.Area, 3), FmtMiles(P.Perimetro, 3), Fmt(P.Area / 10000#, 4))
    un = Array("ÁREA (m²)", "PERÍMETRO (m)", "SUPERFICIE (ha)")
    For i = 0 To 2
        yc = y + (1 - i) * (ch + gap)
        Relleno x - w / 2, yc - ch / 2, x + w / 2, yc + ch / 2, es.FondoRGB, es.FondoTransp, P.Handle
        Relleno x - w / 2, yc - ch / 2, x - w / 2 + MM(9), yc + ch / 2, es.AcentoRGB, 0, P.Handle
        Rectangulo x - w / 2, yc - ch / 2, x + w / 2, yc + ch / 2, 8, P.Handle
        Txt pre(i), x - w / 2 + MM(4.5), yc, h * 1.3, "Arial Black", 7, acAlignmentMiddleCenter, P.Handle
        Txt va(i), x - w / 2 + MM(11), yc + h * 0.55, h * 1.4, "Arial Black", 2, acAlignmentMiddleLeft, P.Handle
        Txt un(i), x - w / 2 + MM(11), yc - h * 1.1, h * 0.6, "Arial", 7, acAlignmentMiddleLeft, P.Handle
    Next i
End Sub

'4. Sello catastral circular: anillo con área arriba, perímetro abajo y lote al centro
Private Sub ResumenSello(P As TPoligonal, es As TEstiloResumen, ByVal x As Double, ByVal y As Double)
    Dim h As Double, R As Double, ci As AcadCircle
    h = MM(es.AltMM): R = MM(22)
    Set ci = ThisDrawing.ModelSpace.AddCircle(Pt(x, y), R)
    Prep ci, CAPA_RESUMEN, es.MarcoACI, P.Handle
    Set ci = ThisDrawing.ModelSpace.AddCircle(Pt(x, y), R * 0.97)
    Prep ci, CAPA_RESUMEN, es.MarcoACI, P.Handle
    Set ci = ThisDrawing.ModelSpace.AddCircle(Pt(x, y), R * 0.62)
    Prep ci, CAPA_RESUMEN, es.MarcoACI, P.Handle
    Txt "ÁREA " & TxArea(P), x, y + R * 0.8, h * 0.85, "Arial Black", es.TextoACI, acAlignmentMiddleCenter, P.Handle
    Txt "PERÍMETRO " & TxPer(P), x, y - R * 0.8, h * 0.85, "Arial Black", es.TextoACI, acAlignmentMiddleCenter, P.Handle
    Txt P.Nombre, x, y + h * 0.7, h * 1.1, "Arial Black", es.TituloACI, acAlignmentMiddleCenter, P.Handle
    Txt TxHa(P), x, y - h * 0.9, h * 0.9, "Arial", 7, acAlignmentMiddleCenter, P.Handle
    Txt "* " & BR_EMPRESA & " *", x, y - R * 0.45, h * 0.5, "Arial", 8, acAlignmentMiddleCenter, P.Handle
End Sub

'5. Tabla compacta de 2 columnas con efecto cebra
Private Sub ResumenTablaCebra(P As TPoligonal, es As TEstiloResumen, ByVal x As Double, ByVal y As Double)
    Dim tb As AcadTable, h As Double, filas As Variant, i As Long, cz As AcadAcCmColor, ct As AcadAcCmColor, cv As AcadAcCmColor
    Dim est As String, w1 As Double, w2 As Double
    h = MM(es.AltMM): w1 = MM(28): w2 = MM(30)
    filas = Array("CONCEPTO", "VALOR", "Área", TxArea(P), "Área", TxHa(P), "Perímetro", TxPer(P), "N° de vértices", CStr(P.NumV))
    Set tb = ThisDrawing.ModelSpace.AddTable(Pt(x - (w1 + w2) / 2, y + h * 6.5), 6, 2, h * 2.1, w1)
    tb.Layer = CAPA_RESUMEN
    tb.RegenerateTableSuppressed = True
    On Error Resume Next
    tb.MergeCells 0, 0, 0, 1
    On Error GoTo 0
    tb.SetColumnWidth 0, w1: tb.SetColumnWidth 1, w2
    est = EstiloDeFuente(es.Fuente)
    Set cz = NuevoColor(es.FondoRGB)
    Set ct = ColorACI(es.TituloACI)
    Set cv = ColorACI(2)
    PonerCelda tb, 0, 0, es.Titulo, h * 1.1, EstiloDeFuente("Arial Black"), ct, NuevoColor(RGB(30, 41, 59))
    For i = 0 To 4
        If i = 0 Then
            PonerCelda tb, 1, 0, filas(0), h, est, ct, NuevoColor(RGB(71, 85, 105))
            PonerCelda tb, 1, 1, filas(1), h, est, ct, NuevoColor(RGB(71, 85, 105))
        Else
            PonerCelda tb, i + 1, 0, filas(i * 2), h, est, ColorACI(es.TextoACI), IIf(i Mod 2 = 0, cz, Nothing)
            PonerCelda tb, i + 1, 1, filas(i * 2 + 1), h, est, cv, IIf(i Mod 2 = 0, cz, Nothing)
        End If
    Next i
    tb.RegenerateTableSuppressed = False
    Etiquetar tb, P.Handle, "RES"
End Sub

'6. Ejecutivo: nombre, áreas, perímetro, centroide, cota media y vértices
Private Sub ResumenEjecutivo(P As TPoligonal, es As TEstiloResumen, ByVal x As Double, ByVal y As Double)
    Dim h As Double, w As Double, fh As Double, x1 As Double, x2 As Double, y2 As Double, i As Long
    Dim et As Variant, va As Variant, n As Long
    h = MM(es.AltMM): w = MM(70): fh = h * 2
    et = Array("POLÍGONO", "ÁREA", "ÁREA", "PERÍMETRO", "CENTROIDE E", "CENTROIDE N", "COTA PROMEDIO Z", "N° VÉRTICES")
    va = Array(P.Nombre, TxArea(P), TxHa(P), TxPer(P), FmtMiles(P.CE, 3), FmtMiles(P.CN, 3), Fmt(P.ZProm, 3) & " m", CStr(P.NumV))
    n = UBound(et) + 1
    x1 = x - w / 2: x2 = x + w / 2
    y2 = y + (n + 1) * fh / 2
    Relleno x1, y2 - (n + 1) * fh, x2, y2, es.FondoRGB, es.FondoTransp, P.Handle
    Relleno x1, y2 - fh, x2, y2, es.AcentoRGB, 0, P.Handle
    Rectangulo x1, y2 - (n + 1) * fh, x2, y2, 8, P.Handle
    Txt es.Titulo, x, y2 - fh / 2, h, "Arial Black", 250, acAlignmentMiddleCenter, P.Handle
    For i = 0 To n - 1
        Txt et(i), x1 + MM(2), y2 - fh * (i + 1.5), h * 0.85, "Arial", 8, acAlignmentMiddleLeft, P.Handle
        Txt va(i), x2 - MM(2), y2 - fh * (i + 1.5), h, "Arial Black", IIf(i = 0, es.TituloACI, es.TextoACI), acAlignmentMiddleRight, P.Handle
        If i > 0 Then Linea x1 + MM(2), y2 - fh * (i + 1), x2 - MM(2), y2 - fh * (i + 1), 8, P.Handle
    Next i
End Sub

'=====================================================================================
'  Primitivas de dibujo del resumen (capa BR-POL-RESUMEN, componente "RES")
'=====================================================================================
Public Function Txt(ByVal s As String, ByVal x As Double, ByVal y As Double, ByVal h As Double, _
                    ByVal fuente As String, ByVal aci As Long, ByVal alin As AcAlignment, _
                    ByVal handlePol As String, Optional ByVal capaTxt As String = "BR-POL-RESUMEN", _
                    Optional ByVal componente As String = "RES", Optional ByVal espacio As Object) As AcadText
    Dim t As AcadText
    If espacio Is Nothing Then Set espacio = ThisDrawing.ModelSpace
    Set t = espacio.AddText(s, Pt(x, y), h)
    t.StyleName = EstiloDeFuente(fuente)
    If alin <> acAlignmentLeft Then
        t.Alignment = alin
        t.TextAlignmentPoint = Pt(x, y)
    End If
    t.Layer = capaTxt
    t.color = aci
    If Len(handlePol) > 0 Then Etiquetar t, handlePol, componente
    Set Txt = t
End Function

Public Function Rectangulo(ByVal x1 As Double, ByVal y1 As Double, ByVal x2 As Double, ByVal y2 As Double, _
                           ByVal aci As Long, ByVal handlePol As String, Optional ByVal capaR As String = "BR-POL-RESUMEN", _
                           Optional ByVal componente As String = "RES", Optional ByVal espacio As Object) As AcadLWPolyline
    Dim c(0 To 7) As Double, pl As AcadLWPolyline
    If espacio Is Nothing Then Set espacio = ThisDrawing.ModelSpace
    c(0) = x1: c(1) = y1: c(2) = x2: c(3) = y1: c(4) = x2: c(5) = y2: c(6) = x1: c(7) = y2
    Set pl = espacio.AddLightWeightPolyline(c)
    pl.Closed = True
    pl.Layer = capaR
    pl.color = aci
    If Len(handlePol) > 0 Then Etiquetar pl, handlePol, componente
    Set Rectangulo = pl
End Function

Public Function Linea(ByVal x1 As Double, ByVal y1 As Double, ByVal x2 As Double, ByVal y2 As Double, _
                      ByVal aci As Long, ByVal handlePol As String, Optional ByVal capaL As String = "BR-POL-RESUMEN", _
                      Optional ByVal componente As String = "RES", Optional ByVal espacio As Object) As AcadLine
    Dim l As AcadLine
    If espacio Is Nothing Then Set espacio = ThisDrawing.ModelSpace
    Set l = espacio.AddLine(Pt(x1, y1), Pt(x2, y2))
    l.Layer = capaL
    l.color = aci
    If Len(handlePol) > 0 Then Etiquetar l, handlePol, componente
    Set Linea = l
End Function

'Rectángulo sombreado SOLID con color RGB y transparencia
Public Function Relleno(ByVal x1 As Double, ByVal y1 As Double, ByVal x2 As Double, ByVal y2 As Double, _
                        ByVal rgbColor As Long, ByVal transp As Long, ByVal handlePol As String, _
                        Optional ByVal capaR As String = "BR-POL-RESUMEN", Optional ByVal componente As String = "RES", _
                        Optional ByVal espacio As Object) As AcadHatch
    Dim pl As AcadLWPolyline, lazo(0 To 0) As AcadEntity, h As AcadHatch
    If rgbColor < 0 Then Exit Function
    If espacio Is Nothing Then Set espacio = ThisDrawing.ModelSpace
    Set pl = Rectangulo(x1, y1, x2, y2, 7, "", capaR, componente, espacio)
    On Error Resume Next
    Set lazo(0) = pl
    Set h = espacio.AddHatch(acHatchPatternTypePreDefined, "SOLID", False)
    h.AppendOuterLoop lazo
    h.Evaluate
    h.Layer = capaR
    ColorRGB h, rgbColor
    Transparencia h, transp
    ' el sombreado queda debajo de los textos
    h.Update
    pl.Delete
    If Len(handlePol) > 0 Then Etiquetar h, handlePol, componente
    Set Relleno = h
End Function

Private Sub Prep(ByVal ent As AcadEntity, ByVal capaE As String, ByVal aci As Long, ByVal handlePol As String)
    ent.Layer = capaE
    ent.color = aci
    Etiquetar ent, handlePol, "RES"
End Sub

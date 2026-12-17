Attribute VB_Name = "BIM_ROMS_modExportExcel"
'=====================================================================================
'   BIM_ROMS_TOPOGRAFIA_POLIGONA  -  modExportExcel
'   Libro de Excel con FÓRMULAS VIVAS (no solo valores), 4 temas visuales y los
'   6 modelos de cuadro. Hojas:
'     Resumen               KPIs enlazados, datos del proyecto y gráfico XY de la poligonal
'     Cuadro Construcción   modelo elegido; distancias, azimuts, rumbos y ángulos por fórmula
'     Cálculo Compensación  Bowditch / Tránsito / Crandall (lista desplegable), error y 1:X
'     PNEZD                 coordenadas (fuente de datos): al editarlas, todo se recalcula
'   Exportación CSV del cuadro elegido.
'   Excel por enlace tardío (no requiere referencia).  BIM_ROMS (c) 2026
'=====================================================================================
Option Explicit

' Constantes de Excel (enlace tardío)
Private Const xlCenter As Long = -4108
Private Const xlLeft As Long = -4131
Private Const xlRight As Long = -4152
Private Const xlContinuous As Long = 1
Private Const xlThin As Long = 2
Private Const xlMedium As Long = -4138
Private Const xlXYScatterLines As Long = 74
Private Const xlValidateList As Long = 3
Private Const xlValidAlertStop As Long = 1
Private Const xlBetween As Long = 1
Private Const xlOpenXMLWorkbook As Long = 51
Private Const xlMarkerStyleCircle As Long = 8

Private Const HOJA_RES As String = "Resumen"
Private Const HOJA_CUA As String = "Cuadro Construcción"
Private Const HOJA_CMP As String = "Cálculo Compensación"
Private Const HOJA_PNE As String = "PNEZD"

Private T As TTemaExcel

'=====================================================================================
'  Macros (VBARUN)
'=====================================================================================
Public Sub POL_EXCEL()
    Dim P As TPoligonal
    If Not ObtenerPoligonal(P) Then Exit Sub
    ExportarExcel P
End Sub

Public Sub POL_CSV()
    Dim P As TPoligonal
    If Not ObtenerPoligonal(P) Then Exit Sub
    ExportarCSV P
End Sub

Public Function ObtenerPoligonal(P As TPoligonal) As Boolean
    Dim col As Collection
    If Not LicenciaOK() Then Exit Function
    AsegurarConfig
    If PoligonalPorHandle("", P) Then ObtenerPoligonal = True: Exit Function
    Set col = SeleccionarPolilineas("Seleccione la poligonal")
    If col.Count = 0 Then Exit Function
    If LeerPoligonal(col(1), P) Then
        gUltimaPoligonal = P.Handle
        ObtenerPoligonal = True
    End If
End Function

'=====================================================================================
'  CSV del modelo de cuadro elegido (separador ;)
'=====================================================================================
Public Function ExportarCSV(P As TPoligonal) As String
    Dim M As Variant, r As Long, c As Long, f As Integer, ruta As String, linea As String
    AsegurarConfig
    M = FilasCuadro(P, gCfg.EstTabla, Chr$(176))
    ruta = NombreBase("Cuadro_M" & gCfg.EstTabla) & ".csv"
    f = FreeFile
    Open ruta For Output As #f
    Print #f, "# " & BR_APP & " - " & EstiloTabla(gCfg.EstTabla).Nombre & " - " & P.Nombre
    For r = 0 To UBound(M, 1)
        linea = ""
        For c = 0 To UBound(M, 2)
            linea = linea & IIf(c > 0, ";", "") & """" & Replace(M(r, c), """", """""") & """"
        Next c
        Print #f, linea
    Next r
    Print #f, """ÁREA (m²)"";""" & Fmt(P.Area, 3) & """;""ÁREA (ha)"";""" & Fmt(P.Area / 10000#, 4) & """;""PERÍMETRO (m)"";""" & Fmt(P.Perimetro, 3) & """"
    Close #f
    Msg "CSV guardado: " & ruta
    ExportarCSV = ruta
End Function

'=====================================================================================
'  Libro de Excel completo
'=====================================================================================
Public Function ExportarExcel(P As TPoligonal) As String
    Dim xl As Object, wb As Object, wsR As Object, wsC As Object, wsK As Object, wsP As Object, ruta As String
    AsegurarConfig
    T = TemaExcel(gCfg.TemaExcel)
    On Error Resume Next
    Set xl = CreateObject("Excel.Application")
    On Error GoTo ErrH
    If xl Is Nothing Then MsgBox "No se pudo abrir Microsoft Excel.", vbExclamation, BR_EMPRESA: Exit Function
    xl.ScreenUpdating = False
    Set wb = xl.Workbooks.Add
    Do While wb.Worksheets.Count < 4
        wb.Worksheets.Add After:=wb.Worksheets(wb.Worksheets.Count)
    Loop
    Set wsR = wb.Worksheets(1): wsR.Name = HOJA_RES
    Set wsC = wb.Worksheets(2): wsC.Name = HOJA_CUA
    Set wsK = wb.Worksheets(3): wsK.Name = HOJA_CMP
    Set wsP = wb.Worksheets(4): wsP.Name = HOJA_PNE

    HojaPNEZD wsP, P
    HojaCuadro wsC, P
    HojaCompensacion wsK, P
    HojaResumen wsR, wsP, P

    wsR.Activate
    ruta = NombreBase("Poligonal") & ".xlsx"
    wb.SaveAs ruta, xlOpenXMLWorkbook
    xl.ScreenUpdating = True
    xl.Visible = True
    Msg "Excel guardado (" & T.Nombre & ", " & EstiloTabla(gCfg.EstTabla).Nombre & "): " & ruta
    ExportarExcel = ruta
    Exit Function
ErrH:
    MsgBox "Error al exportar a Excel: " & Err.Description, vbExclamation, BR_EMPRESA
    If Not xl Is Nothing Then xl.ScreenUpdating = True: xl.Visible = True
End Function

'=====================================================================================
'  Hoja PNEZD (fuente de datos y parámetros)
'   A PUNTO | B NORTE | C ESTE | D COTA | E DESCRIPCIÓN | F prod. cruzado | G distancia
'   H, I: puntos del gráfico (cerrado)  |  K-L parámetros
'=====================================================================================
Private Sub HojaPNEZD(ws As Object, P As TPoligonal)
    Dim i As Long, r As Long, q As Long, n As Long, ult As Long, aSeg As Double
    n = P.NumV: ult = n + 1
    PrepararHoja ws
    EncabezadoFila ws, 1, Array("PUNTO", "NORTE", "ESTE", "COTA", "DESCRIPCIÓN", "PROD. CRUZADO", "DIST. AL SIG.", "GRÁF. E", "GRÁF. N")
    For i = 1 To n
        r = i + 1
        q = FilaSiguiente(P, i)
        ws.Cells(r, 1).Value = P.V(i).Nombre
        ws.Cells(r, 2).Value = P.V(i).N
        ws.Cells(r, 3).Value = P.V(i).E
        ws.Cells(r, 4).Value = P.V(i).Z
        ws.Cells(r, 5).Value = IIf(Len(P.V(i).Colindante) > 0, P.V(i).Colindante, "VERTICE")
        If q > 0 Then
            ' producto cruzado en coordenadas locales (respecto del 1er vértice) para conservar precisión
            ws.Cells(r, 6).Formula = "=(C" & r & "-$C$2)*(B" & q & "-$B$2)-(C" & q & "-$C$2)*(B" & r & "-$B$2)"
            ws.Cells(r, 7).Formula = "=SQRT((C" & q & "-C" & r & ")^2+(B" & q & "-B" & r & ")^2)"
        End If
        ws.Cells(r, 8).Formula = "=C" & r
        ws.Cells(r, 9).Formula = "=B" & r
    Next i
    If P.Cerrada Then
        ws.Cells(ult + 1, 8).Formula = "=C2"
        ws.Cells(ult + 1, 9).Formula = "=B2"
    End If
    FormatoTabla ws, 1, 1, ult, 9
    ws.Range("B2:C" & ult).NumberFormat = "#,##0.000"
    ws.Range("D2:D" & ult).NumberFormat = "0.000"
    ws.Range("F2:G" & ult + 1).NumberFormat = "0.000"
    ws.Range("H2:I" & ult + 1).NumberFormat = "0.000"
    ws.Range("F:I").Font.Color = RGB(128, 128, 128)

    ' Parámetros (los usan las demás hojas)
    For i = 1 To P.NumL
        If P.L(i).Radio > 0 Then aSeg = aSeg + Sgn(P.L(i).Bulge) * P.L(i).Radio ^ 2 / 2# * (Rad(P.L(i).Delta) - Sin(Rad(P.L(i).Delta)))
    Next i
    ws.Range("K1").Value = "PARÁMETROS"
    ws.Range("K2").Value = "Sentido (+1 antihorario / -1 horario)"
    ws.Range("L2").Formula = "=IF(SUM(F2:F" & ult & ")>=0,1,-1)"
    ws.Range("K3").Value = "Área (m²)"
    If P.Cerrada Then
        ws.Range("L3").Formula = "=ABS(SUM(F2:F" & ult & ")/2" & IIf(aSeg <> 0, "+(" & Replace(CStr(aSeg), ",", ".") & ")", "") & ")"
    Else
        ws.Range("L3").Value = 0
    End If
    ws.Range("K4").Value = "Perímetro / longitud (m)"
    If P.TieneCurvas Then
        ws.Range("L4").Value = P.Perimetro
        ws.Range("K4").Value = "Perímetro (m, con arcos)"
    Else
        ws.Range("L4").Formula = "=SUM(G2:G" & ult & ")"
    End If
    ws.Range("K5").Value = "Profundidad de zanja (m)"
    ws.Range("L5").Value = gCfg.ProfZanja
    ws.Range("K6").Value = "N° de vértices"
    ws.Range("L6").Formula = "=COUNTA(A2:A" & ult & ")"
    ws.Range("K7").Value = "Zona UTM / hemisferio"
    ws.Range("L7").Value = gCfg.ZonaUTM & IIf(gCfg.Sur, " S", " N")
    EncabezadoCelda ws.Range("K1:L1")
    FormatoTabla ws, 1, 11, 7, 12
    ws.Range("L3:L5").NumberFormat = "#,##0.000"
    ws.Columns("A:L").AutoFit
End Sub

Private Function FilaSiguiente(P As TPoligonal, ByVal i As Long) As Long
    Dim j As Long
    j = VerticeSiguiente(P, i)
    If j > 0 Then FilaSiguiente = j + 1
End Function

Private Function FilaAnterior(P As TPoligonal, ByVal i As Long) As Long
    Dim j As Long
    j = VerticeAnterior(P, i)
    If j > 0 Then FilaAnterior = j + 1
End Function

'=====================================================================================
'  Hoja Cuadro Construcción (modelo elegido, con fórmulas)
'=====================================================================================
Private Sub HojaCuadro(ws As Object, P As TPoligonal)
    Dim es As TEstiloTabla, c As Variant, nc As Long, nf As Long, i As Long, j As Long
    Dim fila As Long, r As Long, q As Long, colAz As Long, colAng As Long, f0 As Long, ds As Integer
    Dim letAz As String, letAng As String, prev As Long, lat As Double, lon As Double, kf As Double

    es = EstiloTabla(gCfg.EstTabla)
    c = ColumnasModelo(gCfg.EstTabla)
    nc = UBound(c) + 1
    nf = FilasModelo(P, gCfg.EstTabla)
    ds = DecSegEfectivo(EstiloAngulo(gCfg.EstAng).DecSeg)
    PrepararHoja ws
    f0 = 5                                         ' primera fila de datos
    colAz = nc + 2: colAng = nc + 3                ' columnas auxiliares (ocultas)
    letAz = LetraCol(colAz): letAng = LetraCol(colAng)

    Titulo ws, 1, nc, es.Titulo & " - " & P.Nombre
    ws.Cells(2, 1).Value = gCfg.Proyecto & "   |   " & es.Nombre & "   |   Zona UTM " & gCfg.ZonaUTM & IIf(gCfg.Sur, " Sur", " Norte") & " - WGS84"
    ws.Cells(2, 1).Font.Italic = True
    For j = 0 To nc - 1
        ws.Cells(4, j + 1).Value = EncabezadoColumna(c(j))
    Next j
    ws.Cells(4, colAz).Value = "AZ (dec)"
    ws.Cells(4, colAng).Value = "ÁNG (dec)"
    EncabezadoCelda ws.Range(ws.Cells(4, 1), ws.Cells(4, nc))

    For i = 1 To nf
        fila = f0 + i - 1
        r = i + 1                                  ' fila de PNEZD del vértice i
        q = FilaSiguiente(P, i)
        prev = VerticeAnterior(P, i)
        ' auxiliares: azimut del lado i y ángulo interno del vértice i
        If q > 0 Then ws.Cells(fila, colAz).Formula = "=MOD(DEGREES(ATAN2(PNEZD!B" & q & "-PNEZD!B" & r & ",PNEZD!C" & q & "-PNEZD!C" & r & ")),360)"
        If q > 0 And prev > 0 Then
            ws.Cells(fila, colAng).Formula = "=IF(PNEZD!$L$2>=0,MOD(" & letAz & fila & "-MOD(" & letAz & (f0 + prev - 1) & "+180,360),360)," & _
                                             "MOD(MOD(" & letAz & (f0 + prev - 1) & "+180,360)-" & letAz & fila & ",360))"
        End If
        For j = 0 To nc - 1
            Select Case c(j)
                Case "VERT": ws.Cells(fila, j + 1).Formula = "=PNEZD!A" & r
                Case "E": ws.Cells(fila, j + 1).Formula = "=PNEZD!C" & r: ws.Cells(fila, j + 1).NumberFormat = "#,##0.000"
                Case "N": ws.Cells(fila, j + 1).Formula = "=PNEZD!B" & r: ws.Cells(fila, j + 1).NumberFormat = "#,##0.000"
                Case "Z", "H", "COTAT": ws.Cells(fila, j + 1).Formula = "=PNEZD!D" & r: ws.Cells(fila, j + 1).NumberFormat = "0.000"
                Case "COTAF": ws.Cells(fila, j + 1).Formula = "=PNEZD!D" & r & "-PNEZD!$L$5": ws.Cells(fila, j + 1).NumberFormat = "0.000"
                Case "COL": ws.Cells(fila, j + 1).Value = P.V(i).Colindante
                Case "OBS": ws.Cells(fila, j + 1).Value = IIf(Len(P.V(i).Obs) > 0, P.V(i).Obs, "Fija / ±0.010 m")
                Case "DN": ws.Cells(fila, j + 1).Value = gCfg.InfoTramo
                Case "LAT", "LON", "K"
                    UTMaGeo P.V(i).E, P.V(i).N, gCfg.ZonaUTM, gCfg.Sur, lat, lon, kf
                    If c(j) = "LAT" Then
                        ws.Cells(fila, j + 1).Value = GeoTexto(lat, True, Chr$(176))
                    ElseIf c(j) = "LON" Then
                        ws.Cells(fila, j + 1).Value = GeoTexto(lon, False, Chr$(176))
                    Else
                        ws.Cells(fila, j + 1).Value = kf: ws.Cells(fila, j + 1).NumberFormat = "0.00000000"
                    End If
                Case "ANG", "DEFL"
                    If q > 0 And prev > 0 Then ws.Cells(fila, j + 1).Formula = "=" & FormulaDMS(letAng & fila, ds)
                Case "TRAMO": ws.Cells(fila, j + 1).Value = "T-" & Format$(i, "00")
                Case "LADO", "VINIFIN"
                    If q > 0 Then ws.Cells(fila, j + 1).Formula = "=PNEZD!A" & r & "&"" - ""&PNEZD!A" & q
                Case "DIST"
                    If q > 0 Then ws.Cells(fila, j + 1).Formula = "=SQRT((PNEZD!C" & q & "-PNEZD!C" & r & ")^2+(PNEZD!B" & q & "-PNEZD!B" & r & ")^2)": ws.Cells(fila, j + 1).NumberFormat = "0.000"
                Case "LONG"
                    If q > 0 Then
                        If P.L(i).Radio > 0 Then
                            ws.Cells(fila, j + 1).Value = P.L(i).Longitud
                        Else
                            ws.Cells(fila, j + 1).Formula = "=SQRT((PNEZD!C" & q & "-PNEZD!C" & r & ")^2+(PNEZD!B" & q & "-PNEZD!B" & r & ")^2)"
                        End If
                        ws.Cells(fila, j + 1).NumberFormat = "0.000"
                    End If
                Case "RADIO"
                    If i <= P.NumL Then
                        If P.L(i).Radio > 0 Then ws.Cells(fila, j + 1).Value = P.L(i).Radio: ws.Cells(fila, j + 1).NumberFormat = "0.000" Else ws.Cells(fila, j + 1).Value = "-"
                    End If
                Case "DINC"
                    If q > 0 Then ws.Cells(fila, j + 1).Formula = "=SQRT((PNEZD!C" & q & "-PNEZD!C" & r & ")^2+(PNEZD!B" & q & "-PNEZD!B" & r & ")^2+(PNEZD!D" & q & "-PNEZD!D" & r & ")^2)": ws.Cells(fila, j + 1).NumberFormat = "0.000"
                Case "PEND", "PENDMIL"
                    If q > 0 Then
                        ws.Cells(fila, j + 1).Formula = "=IFERROR((PNEZD!D" & q & "-PNEZD!D" & r & ")/SQRT((PNEZD!C" & q & "-PNEZD!C" & r & ")^2+(PNEZD!B" & q & "-PNEZD!B" & r & ")^2)*" & IIf(c(j) = "PEND", "100", "1000") & ",0)"
                        ws.Cells(fila, j + 1).NumberFormat = IIf(c(j) = "PEND", "0.00", "0.0")
                    End If
                Case "AZ"
                    If q > 0 Then ws.Cells(fila, j + 1).Formula = "=" & FormulaDMS(letAz & fila, ds)
                Case "RUMBO"
                    If q > 0 Then ws.Cells(fila, j + 1).Formula = "=" & FormulaRumbo(letAz & fila, ds)
            End Select
        Next j
    Next i

    ' Totales (enlazados a PNEZD)
    fila = f0 + nf
    ws.Cells(fila, 1).Value = "TOTALES"
    ws.Range(ws.Cells(fila, 2), ws.Cells(fila, nc)).Merge
    If P.Cerrada Then
        ws.Cells(fila, 2).Formula = "=""ÁREA = ""&FIXED(PNEZD!L3,3)&"" m²   |   ""&FIXED(PNEZD!L3/10000,4)&"" ha   |   PERÍMETRO = ""&FIXED(PNEZD!L4,3)&"" m"""
    Else
        ws.Cells(fila, 2).Formula = "=""LONGITUD TOTAL = ""&FIXED(PNEZD!L4,3)&"" m"""
    End If
    FormatoTabla ws, 4, 1, fila, nc
    ws.Range(ws.Cells(fila, 1), ws.Cells(fila, nc)).Interior.Color = T.TotalRGB
    ws.Range(ws.Cells(fila, 1), ws.Cells(fila, nc)).Font.Bold = True
    ws.Range(ws.Cells(f0, colAz), ws.Cells(fila, colAng)).NumberFormat = "0.000000"
    For j = 0 To nc - 1
        ws.Columns(j + 1).ColumnWidth = AnchoColumnaMM(c(j)) * 0.6
    Next j
    ws.Range(ws.Cells(1, colAz), ws.Cells(1, colAng)).EntireColumn.Hidden = True
    ws.Range(ws.Cells(f0, 1), ws.Cells(fila, nc)).HorizontalAlignment = xlCenter
    On Error Resume Next
    ws.Activate
    ws.Range("A5").Select
    ws.Parent.Windows(1).FreezePanes = True
End Sub

'Fórmula Excel que convierte grados decimales (expr) a G°M'S"
Public Function FormulaDMS(ByVal expr As String, ByVal decSeg As Integer) As String
    Dim S As String
    S = "ROUND((" & expr & ")*3600," & decSeg & ")"
    FormulaDMS = "INT(" & S & "/3600)&""" & Chr$(176) & """&TEXT(INT(MOD(" & S & ",3600)/60),""00"")&""'""&" & _
                 "IF(MOD(" & S & ",60)<10,""0"","""")&FIXED(MOD(" & S & ",60)," & decSeg & ",TRUE)&"""""""""
End Function

'Fórmula de rumbo a partir del azimut decimal
Public Function FormulaRumbo(ByVal az As String, ByVal decSeg As Integer) As String
    FormulaRumbo = "IF(" & az & "<=90,""N ""&" & FormulaDMS(az, decSeg) & "&"" E""," & _
                   "IF(" & az & "<=180,""S ""&" & FormulaDMS("180-" & az, decSeg) & "&"" E""," & _
                   "IF(" & az & "<=270,""S ""&" & FormulaDMS(az & "-180", decSeg) & "&"" W""," & _
                   """N ""&" & FormulaDMS("360-" & az, decSeg) & "&"" W"")))"
End Function

'=====================================================================================
'  Hoja Cálculo Compensación (fórmulas; método con lista desplegable)
'=====================================================================================
Private Sub HojaCompensacion(ws As Object, P As TPoligonal)
    Dim n As Long, i As Long, f As Long, f0 As Long, f1 As Long, ds As Integer, rg As String, met As String
    Dim RMC As TCompensacion
    PrepararHoja ws
    Titulo ws, 1, 17, "CÁLCULO DE COMPENSACIÓN DE POLIGONAL - " & P.Nombre
    If Not P.Cerrada Or P.NumV < 3 Then
        ws.Range("A3").Value = "La compensación se aplica solo a poligonales cerradas."
        Exit Sub
    End If
    n = P.NumV
    ds = DecSegEfectivo(EstiloAngulo(gCfg.EstAng).DecSeg)
    f0 = 14: f1 = f0 + n - 1

    ' Lista de métodos (columna V, oculta)
    ws.Range("V2").Value = "Bowditch": ws.Range("V3").Value = "Tránsito": ws.Range("V4").Value = "Crandall"
    ws.Range("V5").Value = "Mínimos cuadrados"
    ws.Columns("V").Hidden = True

    ws.Range("A3").Value = "Método de compensación"
    ws.Range("C3").Value = Choose(IIf(gCfg.MetodoComp < 1 Or gCfg.MetodoComp > N_METODO, 1, gCfg.MetodoComp), _
                                  "Bowditch", "Tránsito", "Crandall", "Mínimos cuadrados")
    With ws.Range("C3").Validation
        .Delete
        .Add Type:=xlValidateList, AlertStyle:=xlValidAlertStop, Operator:=xlBetween, Formula1:="=$V$2:$V$5"
    End With
    ws.Range("C3").Interior.Color = RGB(254, 249, 195)
    ws.Range("D3").Value = "<- elija el método: la hoja se recalcula"

    ws.Range("A4").Value = "Suma de ángulos medidos": ws.Range("C4").Formula = "=SUM(C" & f0 & ":C" & f1 & ")"
    ws.Range("A5").Value = "Suma teórica (n-2)·180°": ws.Range("C5").Formula = "=(" & n & "-2)*180"
    ws.Range("A6").Value = "Error angular (segundos)": ws.Range("C6").Formula = "=(C4-C5)*3600"
    ws.Range("A7").Value = "Error en E (m)": ws.Range("C7").Formula = "=SUM(J" & f0 & ":J" & f1 & ")"
    ws.Range("A8").Value = "Error en N (m)": ws.Range("C8").Formula = "=SUM(K" & f0 & ":K" & f1 & ")"
    ws.Range("A9").Value = "Error lineal de cierre (m)": ws.Range("C9").Formula = "=SQRT(C7^2+C8^2)"
    ws.Range("A10").Value = "Perímetro (m)": ws.Range("C10").Formula = "=SUM(G" & f0 & ":G" & f1 & ")"
    ws.Range("A11").Value = "Precisión": ws.Range("C11").Formula = "=IF(C9<0.0000001,""Cierre exacto"",""1 : ""&FIXED(C10/C9,0))"
    ws.Range("C4:C5").NumberFormat = "0.000000"
    ws.Range("C6").NumberFormat = "0.00"
    ws.Range("C7:C10").NumberFormat = "0.0000"

    ' Parámetros de Crandall y del cálculo
    ws.Range("E4").Value = "Suma dE·dN/L": ws.Range("F4").Formula = "=SUM(R" & f0 & ":R" & f1 & ")"
    ws.Range("E5").Value = "Suma dE²/L": ws.Range("F5").Formula = "=SUM(S" & f0 & ":S" & f1 & ")"
    ws.Range("E6").Value = "Suma dN²/L": ws.Range("F6").Formula = "=SUM(T" & f0 & ":T" & f1 & ")"
    ws.Range("E7").Value = "Crandall A": ws.Range("F7").Formula = "=IFERROR((-C7*F4+F5*C8)/(F4^2-F5*F6),0)"
    ws.Range("E8").Value = "Crandall B": ws.Range("F8").Formula = "=IFERROR((-C8*F4+F6*C7)/(F4^2-F5*F6),0)"
    ws.Range("E9").Value = "Sentido (+1/-1)": ws.Range("F9").Formula = "=PNEZD!$L$2"
    ws.Range("E10").Value = "Azimut inicial (dec)": ws.Range("F10").Value = P.L(1).Az
    ws.Range("E11").Value = "Método (n°)": ws.Range("F11").Formula = "=MATCH(C3,$V$2:$V$5,0)"
    ws.Range("F10").Interior.Color = RGB(254, 249, 195)
    FormatoTabla ws, 3, 1, 11, 3
    FormatoTabla ws, 4, 5, 11, 6

    EncabezadoFila ws, f0 - 1, Array("VÉRTICE", "ÁNG. MEDIDO", "ÁNG. MEDIDO (dec)", "CORR. (seg)", "ÁNG. COMP. (dec)", _
                                    "LADO", "DISTANCIA", "AZIMUT (dec)", "AZIMUT", "dE", "dN", "CORR. E", "CORR. N", _
                                    "dE COMP.", "dN COMP.", "ESTE COMP.", "NORTE COMP.", "dE·dN/L", "dE²/L", "dN²/L")
    ' Mínimos cuadrados: el ajuste se calcula en AutoCAD; sus correcciones van en W y X (ocultas)
    RMC = Compensar(P, cmpMinCuadrados)
    ws.Range("W13").Value = "MC corr. ang. (seg)": ws.Range("X13").Value = "MC corr. dist. (m)"
    ws.Columns("W:X").Hidden = True
    For i = 1 To n
        f = f0 + i - 1
        ws.Cells(f, 23).Value = RMC.VAng(i)
        ws.Cells(f, 24).Value = RMC.DistComp(i) - RMC.Dist(i)
        ws.Cells(f, 1).Formula = "=PNEZD!A" & (i + 1)
        ws.Cells(f, 3).Value = P.V(i).AngInt                              ' medido (editable)
        ws.Cells(f, 2).Formula = "=" & FormulaDMS("C" & f, ds)
        ws.Cells(f, 4).Formula = "=IF($F$11=4,W" & f & ",-$C$6/" & n & ")"
        ws.Cells(f, 5).Formula = "=C" & f & "+D" & f & "/3600"
        ws.Cells(f, 6).Formula = "=PNEZD!A" & (i + 1) & "&""-""&PNEZD!A" & FilaSiguiente(P, i)
        ws.Cells(f, 7).Value = P.L(i).Dist                                ' medida (editable)
        If i = 1 Then
            ws.Cells(f, 8).Formula = "=$F$10"
        Else
            ws.Cells(f, 8).Formula = "=MOD(H" & (f - 1) & "+180+$F$9*E" & f & ",360)"
        End If
        ws.Cells(f, 9).Formula = "=" & FormulaDMS("H" & f, ds)
        ws.Cells(f, 10).Formula = "=G" & f & "*SIN(RADIANS(H" & f & "))"
        ws.Cells(f, 11).Formula = "=G" & f & "*COS(RADIANS(H" & f & "))"
        rg = "$J$" & f0 & ":$J$" & f1
        ws.Cells(f, 12).Formula = "=CHOOSE($F$11,-$C$7*G" & f & "/$C$10,IFERROR(-$C$7*ABS(J" & f & ")/SUMPRODUCT(ABS(" & rg & ")),0)," & _
                                  "IFERROR($F$7*J" & f & "*K" & f & "/G" & f & "+$F$8*J" & f & "^2/G" & f & ",0)," & _
                                  "X" & f & "*SIN(RADIANS(H" & f & ")))"
        rg = "$K$" & f0 & ":$K$" & f1
        ws.Cells(f, 13).Formula = "=CHOOSE($F$11,-$C$8*G" & f & "/$C$10,IFERROR(-$C$8*ABS(K" & f & ")/SUMPRODUCT(ABS(" & rg & ")),0)," & _
                                  "IFERROR($F$7*K" & f & "^2/G" & f & "+$F$8*J" & f & "*K" & f & "/G" & f & ",0)," & _
                                  "X" & f & "*COS(RADIANS(H" & f & ")))"
        ws.Cells(f, 14).Formula = "=J" & f & "+L" & f
        ws.Cells(f, 15).Formula = "=K" & f & "+M" & f
        If i = 1 Then
            ws.Cells(f, 16).Formula = "=PNEZD!C2"
            ws.Cells(f, 17).Formula = "=PNEZD!B2"
        Else
            ws.Cells(f, 16).Formula = "=P" & (f - 1) & "+N" & (f - 1)
            ws.Cells(f, 17).Formula = "=Q" & (f - 1) & "+O" & (f - 1)
        End If
        ws.Cells(f, 18).Formula = "=IFERROR(J" & f & "*K" & f & "/G" & f & ",0)"
        ws.Cells(f, 19).Formula = "=IFERROR(J" & f & "^2/G" & f & ",0)"
        ws.Cells(f, 20).Formula = "=IFERROR(K" & f & "^2/G" & f & ",0)"
    Next i
    ' Fila de control: sumas de las proyecciones compensadas (deben ser 0)
    f = f1 + 1
    ws.Cells(f, 1).Value = "SUMAS"
    ws.Cells(f, 7).Formula = "=SUM(G" & f0 & ":G" & f1 & ")"
    ws.Cells(f, 10).Formula = "=SUM(J" & f0 & ":J" & f1 & ")"
    ws.Cells(f, 11).Formula = "=SUM(K" & f0 & ":K" & f1 & ")"
    ws.Cells(f, 12).Formula = "=SUM(L" & f0 & ":L" & f1 & ")"
    ws.Cells(f, 13).Formula = "=SUM(M" & f0 & ":M" & f1 & ")"
    ws.Cells(f, 14).Formula = "=SUM(N" & f0 & ":N" & f1 & ")"
    ws.Cells(f, 15).Formula = "=SUM(O" & f0 & ":O" & f1 & ")"
    FormatoTabla ws, f0 - 1, 1, f, 20
    ws.Range(ws.Cells(f, 1), ws.Cells(f, 20)).Interior.Color = T.TotalRGB
    ws.Range(ws.Cells(f, 1), ws.Cells(f, 20)).Font.Bold = True
    ws.Range("C" & f0 & ":C" & f1 & ",E" & f0 & ":E" & f1 & ",H" & f0 & ":H" & f1).NumberFormat = "0.000000"
    ws.Range("D" & f0 & ":D" & f1).NumberFormat = "0.00"
    ws.Range("G" & f0 & ":G" & f & ",J" & f0 & ":O" & f).NumberFormat = "0.0000"
    ws.Range("P" & f0 & ":Q" & f1).NumberFormat = "#,##0.000"
    ws.Range("R" & f0 & ":T" & f1).NumberFormat = "0.000000"
    ws.Range("C" & f0 & ":C" & f1 & ",G" & f0 & ":G" & f1).Interior.Color = RGB(254, 249, 195)
    ws.Range("A" & (f + 2)).Value = "Celdas amarillas = datos medidos (editables). Ángulo corregido = medido - error/n. " & _
                                    "Bowditch: corrección proporcional a la distancia;  Tránsito: a |dE| y |dN|;  Crandall: mínimos cuadrados con ángulos fijos;  Mínimos cuadrados: ajuste con pesos de ángulos y distancias (calculado en AutoCAD)."
    ws.Range("A" & (f + 2)).Font.Italic = True
    ws.Columns("A:T").AutoFit
    ws.Columns("A").ColumnWidth = 26
End Sub

'=====================================================================================
'  Hoja Resumen (KPIs enlazados + gráfico XY)
'=====================================================================================
Private Sub HojaResumen(ws As Object, wsP As Object, P As TPoligonal)
    Dim i As Long, ult As Long, filas As Variant, ch As Object, s As Object, mx As Double, my As Double
    Dim minE As Double, maxE As Double, minN As Double, maxN As Double, span As Double, cmp As String
    PrepararHoja ws
    Titulo ws, 1, 4, BR_EMPRESA & " - RESUMEN DE POLIGONAL"
    ws.Range("A2").Value = BR_APP & " v" & BR_VERSION & "  |  " & BR_AUTOR & " - " & BR_CIP & "  |  " & BR_TEL & "  |  " & BR_CORREO
    ws.Range("A2").Font.Size = 8
    ult = P.NumV + 1
    cmp = "'" & HOJA_CMP & "'!"
    filas = Array( _
        Array("Proyecto", gCfg.Proyecto), _
        Array("Propietario", gCfg.Propietario), _
        Array("Ubicación", gCfg.Ubicacion & " " & gCfg.Distrito & " " & gCfg.Provincia & " " & gCfg.Departamento), _
        Array("Polígono", P.Nombre), _
        Array("Área (m²)", "=PNEZD!L3"), _
        Array("Área (ha)", "=PNEZD!L3/10000"), _
        Array("Perímetro (m)", "=PNEZD!L4"), _
        Array("N° de vértices", "=PNEZD!L6"), _
        Array("Centroide E", P.CE), _
        Array("Centroide N", P.CN), _
        Array("Cota promedio Z", "=AVERAGE(PNEZD!D2:D" & ult & ")"), _
        Array("Sentido", "=IF(PNEZD!L2>0,""Antihorario"",""Horario"")"), _
        Array("Error lineal de cierre (m)", "=IFERROR(" & cmp & "C9,""-"")"), _
        Array("Precisión", "=IFERROR(" & cmp & "C11,""-"")"), _
        Array("Método de compensación", "=IFERROR(" & cmp & "C3,""-"")"), _
        Array("Modelo de cuadro", EstiloTabla(gCfg.EstTabla).Nombre), _
        Array("Profesional", gCfg.Profesional), _
        Array("Fecha", Format$(Date, "dd/mm/yyyy")))
    EncabezadoFila ws, 4, Array("CONCEPTO", "VALOR")
    For i = 0 To UBound(filas)
        ws.Cells(5 + i, 1).Value = filas(i)(0)
        If VarType(filas(i)(1)) = vbString Then
            If Left$(filas(i)(1), 1) = "=" Then ws.Cells(5 + i, 2).Formula = filas(i)(1) Else ws.Cells(5 + i, 2).Value = filas(i)(1)
        Else
            ws.Cells(5 + i, 2).Value = filas(i)(1)
        End If
    Next i
    FormatoTabla ws, 4, 1, 5 + UBound(filas), 2
    ws.Range("B9").NumberFormat = "#,##0.000"
    ws.Range("B10").NumberFormat = "0.0000"
    ws.Range("B11").NumberFormat = "#,##0.000"
    ws.Range("B13:B14").NumberFormat = "#,##0.000"
    ws.Range("B15").NumberFormat = "0.000"
    ws.Range("B17").NumberFormat = "0.0000"
    ws.Range("A9:B11").Font.Bold = True
    ws.Range("B9:B11").Font.Size = 13
    ws.Columns("A").ColumnWidth = 28
    ws.Columns("B").ColumnWidth = 42
    ws.Range("B5:B" & 5 + UBound(filas)).HorizontalAlignment = xlLeft

    ' Gráfico XY de la poligonal (columnas H e I de PNEZD), escala igual en ambos ejes
    minE = 1E+99: maxE = -1E+99: minN = 1E+99: maxN = -1E+99
    For i = 1 To P.NumV
        If P.V(i).E < minE Then minE = P.V(i).E
        If P.V(i).E > maxE Then maxE = P.V(i).E
        If P.V(i).N < minN Then minN = P.V(i).N
        If P.V(i).N > maxN Then maxN = P.V(i).N
    Next i
    span = IIf(maxE - minE > maxN - minN, maxE - minE, maxN - minN) * 1.15
    If span <= 0 Then span = 10
    mx = (minE + maxE) / 2: my = (minN + maxN) / 2
    On Error Resume Next
    Set ch = ws.ChartObjects.Add(ws.Range("D4").Left, ws.Range("D4").Top, 430, 430).Chart
    ch.ChartType = xlXYScatterLines
    Do While ch.SeriesCollection.Count > 0
        ch.SeriesCollection(1).Delete
    Loop
    Set s = ch.SeriesCollection.NewSeries
    s.Name = P.Nombre
    s.XValues = wsP.Range("H2:H" & IIf(P.Cerrada, ult + 1, ult))
    s.Values = wsP.Range("I2:I" & IIf(P.Cerrada, ult + 1, ult))
    s.MarkerStyle = xlMarkerStyleCircle
    s.MarkerSize = 6
    s.Format.Line.ForeColor.RGB = T.SerieRGB
    s.Format.Line.Weight = 2
    s.MarkerBackgroundColor = RGB(220, 38, 38)
    s.MarkerForegroundColor = RGB(220, 38, 38)
    For i = 1 To P.NumV
        s.Points(i).HasDataLabel = True
        s.Points(i).DataLabel.Text = P.V(i).Nombre
    Next i
    ch.HasTitle = True
    ch.ChartTitle.Text = "Poligonal " & P.Nombre & " (UTM " & gCfg.ZonaUTM & IIf(gCfg.Sur, "S", "N") & ")"
    ch.HasLegend = False
    ch.Axes(1).MinimumScale = mx - span / 2: ch.Axes(1).MaximumScale = mx + span / 2
    ch.Axes(2).MinimumScale = my - span / 2: ch.Axes(2).MaximumScale = my + span / 2
    ch.Axes(1).TickLabels.NumberFormat = "#,##0"
    ch.Axes(2).TickLabels.NumberFormat = "#,##0"
    If T.FondoHojaRGB >= 0 Then
        ch.ChartArea.Format.Fill.ForeColor.RGB = T.FondoHojaRGB
        ch.PlotArea.Format.Fill.ForeColor.RGB = T.Banda2RGB
        ch.ChartTitle.Format.TextFrame2.TextRange.Font.Fill.ForeColor.RGB = T.TxtRGB
    End If
    On Error GoTo 0
End Sub

'=====================================================================================
'  Formato según el tema
'=====================================================================================
Private Sub PrepararHoja(ws As Object)
    ws.Cells.Font.Name = T.Fuente
    ws.Cells.Font.Size = 10
    ws.Cells.Font.Color = T.TxtRGB
    If T.FondoHojaRGB >= 0 Then ws.Range("A1:Z200").Interior.Color = T.FondoHojaRGB
    On Error Resume Next
    ws.Parent.Windows(1).DisplayGridlines = (T.FondoHojaRGB < 0)
End Sub

Private Sub Titulo(ws As Object, ByVal fila As Long, ByVal nc As Long, ByVal texto As String)
    With ws.Range(ws.Cells(fila, 1), ws.Cells(fila, IIf(nc < 2, 2, nc)))
        .Merge
        .Value = texto
        .Interior.Color = T.TituloRGB
        .Font.Color = T.TituloTxtRGB
        .Font.Bold = True
        .Font.Size = 14
        .HorizontalAlignment = xlCenter
        .RowHeight = 26
    End With
End Sub

Private Sub EncabezadoFila(ws As Object, ByVal fila As Long, ByVal textos As Variant)
    Dim j As Long
    For j = 0 To UBound(textos)
        ws.Cells(fila, j + 1).Value = textos(j)
    Next j
    EncabezadoCelda ws.Range(ws.Cells(fila, 1), ws.Cells(fila, UBound(textos) + 1))
End Sub

Private Sub EncabezadoCelda(rg As Object)
    rg.Interior.Color = T.EncRGB
    rg.Font.Color = T.EncTxtRGB
    rg.Font.Bold = True
    rg.HorizontalAlignment = xlCenter
    rg.WrapText = True
End Sub

'Bordes y bandas (cebra) del rango de datos
Private Sub FormatoTabla(ws As Object, ByVal fEnc As Long, ByVal c1 As Long, ByVal fFin As Long, ByVal c2 As Long)
    Dim f As Long, rg As Object
    For f = fEnc + 1 To fFin
        ws.Range(ws.Cells(f, c1), ws.Cells(f, c2)).Interior.Color = IIf((f - fEnc) Mod 2 = 0, T.Banda2RGB, T.Banda1RGB)
    Next f
    Set rg = ws.Range(ws.Cells(fEnc, c1), ws.Cells(fFin, c2))
    rg.Borders.LineStyle = xlContinuous
    rg.Borders.Weight = xlThin
    rg.Borders.Color = T.BordeRGB
    rg.BorderAround xlContinuous, xlMedium, , T.BordeRGB
End Sub

Private Function LetraCol(ByVal n As Long) As String
    Dim s As String
    Do While n > 0
        s = Chr$(65 + (n - 1) Mod 26) & s
        n = (n - 1) \ 26
    Loop
    LetraCol = s
End Function

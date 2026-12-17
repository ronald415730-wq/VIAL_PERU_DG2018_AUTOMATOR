Attribute VB_Name = "BIM_ROMS_modMemoriasWord"
'=====================================================================================
'   BIM_ROMS_TOPOGRAFIA_POLIGONA  -  modMemoriasWord
'   Documentos de Word (enlace tardío, estilos integrados independientes del idioma):
'     Memorias: 1 Catastral/titulación (SUNARP)  2 Lotización/habilitación urbana
'               3 Levantamiento topográfico y control GNSS  4 Saneamiento / viales
'     Informes: 1 Cierre y compensación (Bowditch / Tránsito / Crandall)
'               2 Control de calidad de campo   3 Resumen gerencial de 1 página
'   Si Word no está instalado se genera un .txt con el mismo contenido.
'   Ing. Ronald Octavio Muro Sandoval - CIP 292149 - BIM_ROMS (c) 2026
'=====================================================================================
Option Explicit

Private Const wdStyleNormal As Long = -1
Private Const wdStyleHeading1 As Long = -2
Private Const wdStyleHeading2 As Long = -3
Private Const wdStyleTitle As Long = -63
Private Const wdAlignParagraphCenter As Long = 1
Private Const wdAlignParagraphJustify As Long = 3
Private Const wdFormatDocumentDefault As Long = 16
Private Const wdLineStyleSingle As Long = 1

Private mDoc As Object            ' documento de Word (o Nothing = modo texto)
Private mTxt As String            ' respaldo en texto plano
Private G As String               ' símbolo de grado

'=====================================================================================
'  Macros (VBARUN)
'=====================================================================================
Public Sub POL_MEMORIA()
    Dim P As TPoligonal
    If Not ObtenerPoligonal(P) Then Exit Sub
    GenerarMemoria P
End Sub

Public Sub POL_INFORME()
    Dim P As TPoligonal
    If Not ObtenerPoligonal(P) Then Exit Sub
    GenerarInforme P
End Sub

'=====================================================================================
'  Memorias descriptivas
'=====================================================================================
Public Function GenerarMemoria(P As TPoligonal) As String
    Dim tipo As Long, titulo As String
    AsegurarConfig
    tipo = gCfg.EstMemoria
    titulo = "MEMORIA DESCRIPTIVA"
    Iniciar
    Encabezado titulo, Mid$(NombreMemoria(tipo), 5)

    H1 "1. GENERALIDADES"
    Select Case tipo
        Case memLotizacion
            Par "La presente memoria describe el terreno materia de la habilitación urbana / lotización " & _
                "del proyecto " & gCfg.Proyecto & ", de propiedad de " & Vacio(gCfg.Propietario) & ", con fines de " & _
                "aprobación ante la municipalidad correspondiente."
        Case memLevantamientoGnss
            Par "La presente memoria describe los trabajos de levantamiento topográfico y de control geodésico " & _
                "con receptores GNSS ejecutados para el proyecto " & gCfg.Proyecto & "."
        Case memSaneamientoVial
            Par "La presente memoria describe el trazo y las características geométricas de los tramos del proyecto " & _
                gCfg.Proyecto & " (redes de saneamiento / vías), obtenidos del levantamiento topográfico."
        Case Else
            Par "La presente memoria describe el predio " & P.Nombre & ", de propiedad de " & Vacio(gCfg.Propietario) & _
                ", con fines de inscripción, independización o rectificación de áreas, linderos y medidas perimétricas " & _
                "ante la Superintendencia Nacional de los Registros Públicos (SUNARP)."
    End Select

    H1 "2. UBICACIÓN"
    Par "Dirección / sector: " & Vacio(gCfg.Ubicacion)
    Par "Distrito: " & Vacio(gCfg.Distrito) & "     Provincia: " & Vacio(gCfg.Provincia) & "     Departamento: " & Vacio(gCfg.Departamento)
    Par "Sistema de referencia: WGS84, proyección UTM zona " & gCfg.ZonaUTM & IIf(gCfg.Sur, " Sur", " Norte") & "."

    Select Case tipo
        Case memLotizacion
            H1 "3. DESCRIPCIÓN DEL TERRENO Y ÁREA BRUTA"
            Par "El terreno tiene forma poligonal de " & P.NumV & " vértices, con un área bruta de " & TxArea(P) & _
                " y un perímetro de " & FmtMiles(P.Perimetro, 3) & " m."
            H1 "4. LINDEROS Y MEDIDAS PERIMÉTRICAS"
            Linderos P
            H1 "5. CUADRO GENERAL DE ÁREAS"
            Tabla Matriz2(Array("CONCEPTO", "ÁREA (m²)", "%"), _
                          Array("Área bruta", FmtMiles(P.Area, 3), "100.00"), _
                          Array("Área útil (lotes)", "________", "____"), _
                          Array("Área de vías", "________", "____"), _
                          Array("Aportes reglamentarios", "________", "____"))
            H1 "6. CUADRO DE DATOS TÉCNICOS"
            Tabla FilasCuadro(P, tbCatastralSunarp, G)
        Case memLevantamientoGnss
            H1 "3. METODOLOGÍA"
            Par "Se establecieron puntos de control con receptores GNSS en modo estático / RTK, enlazados a la red " & _
                "geodésica nacional, y se levantó el área con estación total y GNSS RTK. La poligonal de apoyo se " & _
                "verificó por cierre angular y lineal."
            H1 "4. EQUIPOS"
            Par "Receptores GNSS: ____________.   Estación total: ____________.   Colectora y software: ____________."
            H1 "5. CUADRO GEODÉSICO DE VÉRTICES"
            Tabla FilasCuadro(P, tbGeodesicoGnss, G)
            H1 "6. CONTROL DE CIERRE"
            ParrafoCierre P
        Case memSaneamientoVial
            H1 "3. DESCRIPCIÓN DEL TRAZO"
            Par "El trazo tiene " & P.NumL & " tramos con una longitud total de " & FmtMiles(P.Perimetro, 3) & " m. " & _
                "Material / diámetro de referencia: " & gCfg.InfoTramo & ". Profundidad de referencia de zanja: " & Fmt(gCfg.ProfZanja, 2) & " m."
            H1 "4. CUADRO DE TRAMOS"
            Tabla FilasCuadro(P, tbSaneamiento, G)
            H1 "5. CUADRO DE VÉRTICES (3D)"
            Tabla FilasCuadro(P, tbTopografico3D, G)
        Case Else
            H1 "3. LINDEROS Y MEDIDAS PERIMÉTRICAS"
            Linderos P
            H1 "4. ÁREA Y PERÍMETRO"
            Par "Área: " & TxArea(P) & " (" & Fmt(P.Area / 10000#, 4) & " ha).   Perímetro: " & FmtMiles(P.Perimetro, 3) & " m."
            H1 "5. CUADRO DE DATOS TÉCNICOS"
            Tabla FilasCuadro(P, tbCatastralSunarp, G)
    End Select

    Firma
    GenerarMemoria = Guardar("Memoria_" & tipo)
End Function

'=====================================================================================
'  Informes técnicos
'=====================================================================================
Public Function GenerarInforme(P As TPoligonal) As String
    Dim R As TCompensacion, tipo As Long, tolAng As Double, i As Long, M() As String, ok As Boolean
    AsegurarConfig
    tipo = gCfg.EstInforme
    R = Compensar(P, gCfg.MetodoComp)
    Iniciar
    Encabezado "INFORME TÉCNICO", Mid$(NombreInforme(tipo), 5)

    Select Case tipo
        Case infControlCalidad
            tolAng = 15# * Sqr(P.NumV)                  ' tolerancia angular (segundos) = 15"·raíz(n)
            H1 "1. OBJETO"
            Par "Verificar la calidad de los datos de campo de la poligonal " & P.Nombre & " frente a las tolerancias del proyecto."
            H1 "2. VERIFICACIONES"
            ok = (Abs(R.ErrAng * 3600#) <= tolAng)
            Tabla Matriz2(Array("CONTROL", "OBTENIDO", "TOLERANCIA", "RESULTADO"), _
                Array("Cierre angular", Fmt(R.ErrAng * 3600#, 2) & """", Fmt(tolAng, 1) & """ (15""·raíz n)", IIf(ok, "CONFORME", "OBSERVADO")), _
                Array("Precisión lineal", TextoPrecision(R.Precision), "1 : 10,000", IIf(R.Precision = 0 Or R.Precision >= 10000, "CONFORME", "OBSERVADO")), _
                Array("Error lineal", Fmt(R.ErrLineal, 4) & " m", "-", "-"), _
                Array("Vértices", CStr(P.NumV), "mín. 3", IIf(P.NumV >= 3, "CONFORME", "OBSERVADO")), _
                Array("Poligonal cerrada", IIf(P.Cerrada, "Sí", "No"), "Sí", IIf(P.Cerrada, "CONFORME", "OBSERVADO")))
            H1 "3. LADOS Y DESNIVELES"
            Tabla FilasCuadro(P, tbTopografico3D, G)
            H1 "4. CONCLUSIÓN"
            Par IIf(ok And (R.Precision = 0 Or R.Precision >= 10000), _
                "Los datos de campo cumplen las tolerancias establecidas y pueden usarse para el cálculo definitivo.", _
                "Se recomienda revisar las observaciones de campo antes del cálculo definitivo.")
        Case infResumenEjecutivo
            H1 "RESUMEN"
            Tabla Matriz2(Array("INDICADOR", "VALOR"), _
                Array("Polígono", P.Nombre), Array("Área", TxArea(P)), Array("Área (ha)", Fmt(P.Area / 10000#, 4) & " ha"), _
                Array("Perímetro", FmtMiles(P.Perimetro, 3) & " m"), Array("Vértices", CStr(P.NumV)), _
                Array("Centroide (E, N)", FmtMiles(P.CE, 3) & " ; " & FmtMiles(P.CN, 3)), _
                Array("Cota promedio", Fmt(P.ZProm, 3) & " m"), _
                Array("Precisión de cierre", TextoPrecision(R.Precision)), _
                Array("Método de compensación", NombreMetodo(gCfg.MetodoComp)))
            H1 "CONCLUSIÓN"
            Par "La poligonal " & P.Nombre & " encierra " & TxArea(P) & " (" & Fmt(P.Area / 10000#, 4) & " ha) con un perímetro de " & _
                FmtMiles(P.Perimetro, 3) & " m. Precisión de cierre " & TextoPrecision(R.Precision) & "."
        Case Else
            H1 "1. DATOS DE LA POLIGONAL"
            Par "Poligonal " & P.Nombre & " de " & P.NumV & " vértices, recorrida en sentido " & IIf(P.Sentido > 0, "antihorario", "horario") & "."
            H1 "2. CIERRE ANGULAR"
            Par "Suma de ángulos medidos: " & DMS(R.SumaAng, 2, G) & ".   Suma teórica (n-2)·180" & G & ": " & DMS(R.SumaTeorica, 0, G) & "."
            Par "Error angular: " & Fmt(R.ErrAng * 3600#, 2) & """, repartido en partes iguales (" & Fmt(-R.ErrAng * 3600# / P.NumV, 2) & """ por vértice)."
            H1 "3. CIERRE LINEAL Y PRECISIÓN"
            ParrafoCierre P
            H1 "4. COMPENSACIÓN - MÉTODO " & UCase$(NombreMetodo(gCfg.MetodoComp))
            ReDim M(0 To R.NumL, 0 To 7)
            M(0, 0) = "VÉRTICE": M(0, 1) = "ÁNG. COMP.": M(0, 2) = "AZIMUT": M(0, 3) = "DISTANCIA"
            M(0, 4) = "CORR. E": M(0, 5) = "CORR. N": M(0, 6) = "ESTE COMP.": M(0, 7) = "NORTE COMP."
            For i = 1 To R.NumL
                M(i, 0) = P.V(i).Nombre
                M(i, 1) = DMS(R.AngComp(i), 2, G)
                M(i, 2) = DMS(R.Az(i), 2, G)
                M(i, 3) = Fmt(R.Dist(i), 3)
                M(i, 4) = Fmt(R.CorrE(i), 4)
                M(i, 5) = Fmt(R.CorrN(i), 4)
                M(i, 6) = FmtMiles(R.EComp(i), 3)
                M(i, 7) = FmtMiles(R.NComp(i), 3)
            Next i
            If R.NumL > 0 And P.Cerrada Then Tabla M
            H1 "5. MÉTODO"
            Select Case gCfg.MetodoComp
                Case cmpTransito: Par "Tránsito: las correcciones en E y N son proporcionales a las proyecciones |dE| y |dN| de cada lado."
                Case cmpCrandall: Par "Crandall: con los ángulos ya compensados fijos, las distancias se ajustan por mínimos cuadrados."
                Case cmpMinCuadrados: Par "Mínimos cuadrados: ángulos y distancias se ajustan a la vez con pesos según la precisión del equipo (" & _
                                          Fmt(gSigmaAngSeg, 0) & " seg, " & Fmt(gSigmaDistMM, 0) & " mm + " & Fmt(gSigmaDistPPM, 0) & _
                                          " ppm), cumpliendo exactamente las tres condiciones de cierre."
                Case Else: Par "Bowditch (regla de la brújula): las correcciones en E y N son proporcionales a la longitud de cada lado."
            End Select
    End Select

    Firma
    GenerarInforme = Guardar("Informe_" & tipo)
End Function

'=====================================================================================
'  Linderos agrupados por orientación (Norte, Este, Sur, Oeste)
'=====================================================================================
Private Sub Linderos(P As TPoligonal)
    Dim k As Long, dirExt As Double, lado As Long, txt(1 To 4) As String, n(1 To 4) As Long, nombres As Variant
    nombres = Array("", "Por el Norte", "Por el Este", "Por el Sur", "Por el Oeste")
    For k = 1 To P.NumL
        ' normal exterior: a la derecha del avance si es antihoraria, a la izquierda si es horaria
        dirExt = Mod360(P.L(k).Az + 90# * P.Sentido)
        If dirExt >= 315 Or dirExt < 45 Then
            lado = 1
        ElseIf dirExt < 135 Then
            lado = 2
        ElseIf dirExt < 225 Then
            lado = 3
        Else
            lado = 4
        End If
        n(lado) = n(lado) + 1
        txt(lado) = txt(lado) & IIf(Len(txt(lado)) > 0, "; ", "") & "tramo " & P.V(P.L(k).I).Nombre & "-" & P.V(P.L(k).J).Nombre & _
                    " de " & Fmt(P.L(k).Longitud, 3) & " m"
    Next k
    For lado = 1 To 4
        If n(lado) > 0 Then
            Par nombres(lado) & ": colinda con ____________________, en línea " & IIf(n(lado) = 1, "recta de un tramo", "quebrada de " & n(lado) & " tramos") & _
                ": " & txt(lado) & "."
        End If
    Next lado
End Sub

Private Sub ParrafoCierre(P As TPoligonal)
    Dim R As TCompensacion
    R = Compensar(P, gCfg.MetodoComp)
    If Not P.Cerrada Then Par "Poligonal abierta: no se calcula cierre.": Exit Sub
    Par "Error en E: " & Fmt(R.ErrE, 4) & " m;  error en N: " & Fmt(R.ErrN, 4) & " m;  error lineal: " & Fmt(R.ErrLineal, 4) & " m;  " & _
        "perímetro: " & FmtMiles(R.Perimetro, 3) & " m;  precisión: " & TextoPrecision(R.Precision) & "."
End Sub

Private Function TxArea(P As TPoligonal) As String
    TxArea = FmtMiles(P.Area, 3) & " m²"
End Function

Private Function Vacio(ByVal s As String) As String
    If Len(Trim$(s)) = 0 Then Vacio = "____________________" Else Vacio = s
End Function

'Convierte filas (Array de Array) en matriz 2D de textos
Private Function Matriz2(ParamArray filas() As Variant) As Variant
    Dim r As Long, c As Long, nc As Long, M() As String
    nc = UBound(filas(0)) + 1
    ReDim M(0 To UBound(filas), 0 To nc - 1)
    For r = 0 To UBound(filas)
        For c = 0 To nc - 1
            M(r, c) = filas(r)(c)
        Next c
    Next r
    Matriz2 = M
End Function

'=====================================================================================
'  Escritura (Word o texto)
'=====================================================================================
Private Sub Iniciar()
    Dim wd As Object
    G = Chr$(176)
    mTxt = ""
    Set mDoc = Nothing
    On Error Resume Next
    Set wd = CreateObject("Word.Application")
    If Not wd Is Nothing Then
        Set mDoc = wd.Documents.Add
        mDoc.PageSetup.TopMargin = 72: mDoc.PageSetup.BottomMargin = 60
        mDoc.PageSetup.LeftMargin = 80: mDoc.PageSetup.RightMargin = 60
        mDoc.Styles(wdStyleNormal).Font.Name = "Arial"
        mDoc.Styles(wdStyleNormal).Font.Size = 10
        mDoc.Sections(1).Footers(1).Range.Text = BR_EMPRESA & "  |  " & BR_AUTOR & " - " & BR_CIP & "  |  Tel. " & BR_TEL & "  |  " & BR_CORREO
        mDoc.Sections(1).Footers(1).Range.Font.Size = 7
        mDoc.Sections(1).Footers(1).Range.ParagraphFormat.Alignment = wdAlignParagraphCenter
    End If
End Sub

Private Sub Agregar(ByVal texto As String, ByVal estilo As Long, Optional ByVal centrado As Boolean = False)
    Dim rg As Object
    mTxt = mTxt & texto & vbCrLf
    If estilo = wdStyleHeading1 Then mTxt = mTxt & String$(Len(texto), "-") & vbCrLf
    If mDoc Is Nothing Then Exit Sub
    Set rg = mDoc.Content
    rg.InsertParagraphAfter
    Set rg = mDoc.Paragraphs(mDoc.Paragraphs.Count).Range
    rg.Text = texto
    rg.Style = mDoc.Styles(estilo)
    If centrado Then
        rg.ParagraphFormat.Alignment = wdAlignParagraphCenter
    ElseIf estilo = wdStyleNormal Then
        rg.ParagraphFormat.Alignment = wdAlignParagraphJustify
    End If
End Sub

Private Sub Encabezado(ByVal titulo As String, ByVal subtitulo As String)
    Agregar titulo, wdStyleTitle, True
    Agregar subtitulo, wdStyleHeading2, True
    Agregar "Proyecto: " & gCfg.Proyecto, wdStyleNormal, True
    Agregar "Fecha: " & Format$(Date, "dd/mm/yyyy"), wdStyleNormal, True
End Sub

Private Sub H1(ByVal texto As String)
    Agregar texto, wdStyleHeading1
End Sub

Private Sub Par(ByVal texto As String)
    Agregar texto, wdStyleNormal
End Sub

Private Sub Tabla(ByVal M As Variant)
    Dim nf As Long, nc As Long, r As Long, c As Long, tb As Object, rg As Object, linea As String
    nf = UBound(M, 1) + 1: nc = UBound(M, 2) + 1
    For r = 0 To nf - 1
        linea = ""
        For c = 0 To nc - 1
            linea = linea & IIf(c > 0, " | ", "") & M(r, c)
        Next c
        mTxt = mTxt & linea & vbCrLf
    Next r
    If mDoc Is Nothing Then Exit Sub
    mDoc.Content.InsertParagraphAfter
    Set rg = mDoc.Paragraphs(mDoc.Paragraphs.Count).Range
    Set tb = mDoc.Tables.Add(rg, nf, nc)
    tb.Borders.Enable = True
    tb.Range.Font.Size = IIf(nc > 6, 7, 8.5)
    For r = 0 To nf - 1
        For c = 0 To nc - 1
            tb.Cell(r + 1, c + 1).Range.Text = M(r, c)
        Next c
    Next r
    tb.Rows(1).Range.Font.Bold = True
    tb.Rows(1).Shading.BackgroundPatternColor = RGB(0, 84, 166)
    tb.Rows(1).Range.Font.Color = RGB(255, 255, 255)
    tb.Rows(1).HeadingFormat = True
    For r = 2 To nf
        If r Mod 2 = 1 Then tb.Rows(r).Shading.BackgroundPatternColor = RGB(219, 234, 254)
    Next r
    tb.Range.ParagraphFormat.Alignment = wdAlignParagraphCenter
    tb.AutoFitBehavior 2                   ' ajustar a la ventana
End Sub

Private Sub Firma()
    Agregar "", wdStyleNormal
    Agregar "", wdStyleNormal
    Agregar "_________________________________", wdStyleNormal, True
    Agregar gCfg.Profesional, wdStyleNormal, True
    Agregar BR_EMPRESA & "  -  Tel. " & BR_TEL & "  -  " & BR_CORREO, wdStyleNormal, True
End Sub

Private Function Guardar(ByVal tipo As String) As String
    Dim ruta As String, f As Integer
    On Error GoTo Texto
    If Not mDoc Is Nothing Then
        ruta = NombreBase(tipo) & ".docx"
        mDoc.SaveAs2 ruta, wdFormatDocumentDefault
        mDoc.Application.Visible = True
        Msg "Documento de Word guardado: " & ruta
        Guardar = ruta
        Exit Function
    End If
Texto:
    ruta = NombreBase(tipo) & ".txt"
    f = FreeFile
    Open ruta For Output As #f
    Print #f, mTxt
    Close #f
    Msg "Word no disponible: se guardó el texto en " & ruta
    Guardar = ruta
End Function

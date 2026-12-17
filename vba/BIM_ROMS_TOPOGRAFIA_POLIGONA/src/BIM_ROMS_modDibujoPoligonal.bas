Attribute VB_Name = "BIM_ROMS_modDibujoPoligonal"
'=====================================================================================
'   BIM_ROMS_TOPOGRAFIA_POLIGONA  -  modDibujoPoligonal
'   Dibuja en el modelo, con el estilo elegido y sin duplicar código:
'     - nodo del vértice (relleno, traslúcido o discontinuo)
'     - ángulo interno: sector sombreado + cota angular de AutoCAD (arco y flechas)
'     - etiqueta del vértice: texto simple o MLEADER (caja / coordenadas)
'     - etiqueta del tramo: una o dos líneas alineadas al lado ({L} {AZ} {TRAMO} {INFO}...)
'   Todo queda marcado con XData (componente "DIB"): al volver a ejecutar sobre la
'   misma polilínea se reemplaza, lo que permite la vista previa en tiempo real.
'   Ing. Ronald Octavio Muro Sandoval - CIP 292149 - BIM_ROMS (c) 2026
'=====================================================================================
Option Explicit

'=====================================================================================
'  Macros (VBARUN)
'=====================================================================================
'Selecciona poligonales y dibuja todo con los estilos actuales
Public Sub POL_DIBUJAR()
    Dim col As Collection, i As Long, P As TPoligonal, n As Long
    If Not LicenciaOK() Then Exit Sub
    AsegurarConfig
    Set col = SeleccionarPolilineas()
    For i = 1 To col.Count
        Dim Q As TPoligonal
        P = Q                                   ' limpia la estructura
        If col.Count > 1 Then P.Nombre = gCfg.NombrePol & " - " & Format$(i, "00")
        If LeerPoligonal(col(i), P) Then
            DibujarPoligonal P
            If gCfg.DibResumen Then InsertarResumen P
            gUltimaPoligonal = P.Handle
            n = n + 1
        End If
    Next i
    Msg n & " poligonal(es) dibujada(s)."
End Sub

'Vuelve a aplicar los estilos actuales a la última poligonal (vista previa)
Public Sub POL_REAPLICAR()
    Dim P As TPoligonal
    AsegurarConfig
    If Not PoligonalPorHandle("", P) Then Msg "No hay una poligonal reciente. Use primero Dibujar.": Exit Sub
    DibujarPoligonal P
    If gCfg.DibResumen Then InsertarResumen P
End Sub

'Borra todas las anotaciones BIM_ROMS de las poligonales seleccionadas
Public Sub POL_BORRAR()
    Dim col As Collection, i As Long, n As Long
    Set col = SeleccionarPolilineas("Seleccione las poligonales cuyas anotaciones desea borrar")
    For i = 1 To col.Count
        n = n + BorrarAnotaciones(col(i).Handle)
    Next i
    ThisDrawing.Regen acActiveViewport
    Msg n & " anotaciones borradas."
End Sub

'=====================================================================================
'  Dibujo completo de una poligonal
'=====================================================================================
Public Sub DibujarPoligonal(P As TPoligonal)
    Dim ea As TEstiloAngulo, et As TEstiloTramo, ev As TEstiloVertice, i As Long, ent As AcadEntity
    AsegurarConfig
    CrearCapasBase
    CrearEstilosTexto
    ea = EstiloAngulo(gCfg.EstAng)
    et = EstiloTramo(gCfg.EstTramo)
    ev = EstiloVertice(gCfg.EstVert)

    BorrarAnotaciones P.Handle, "DIB"

    ' Color de la polilínea según el estilo de tramo (línea cyan)
    If gCfg.ColorearPolilinea And et.LineaACI > 0 Then
        On Error Resume Next
        Set ent = ThisDrawing.HandleToObject(P.Handle)
        ent.color = et.LineaACI
        If Len(et.LineaTipo) > 0 Then ent.Linetype = CargarTipoLinea(et.LineaTipo)
        If et.LineaGrosor > -2 Then ent.Lineweight = et.LineaGrosor
        On Error GoTo 0
    End If

    For i = 1 To P.NumV
        If gCfg.DibAng And P.V(i).AngInt > 0 Then DibujarAngulo P, i, ea
        If ea.VerNodo And ev.VerNodo Then DibujarNodo P, i, ea, ev
        If gCfg.DibVert And ev.VerEtiqueta Then DibujarEtiquetaVertice P, i, ev, ea
    Next i
    If gCfg.DibTramo Then
        For i = 1 To P.NumL
            DibujarTramo P, i, et
        Next i
    End If
    ThisDrawing.Regen acActiveViewport
End Sub

'=====================================================================================
'  A. Ángulo interno: sector sombreado + cota angular
'=====================================================================================
Private Sub DibujarAngulo(P As TPoligonal, ByVal i As Long, ea As TEstiloAngulo)
    Dim x As Double, y As Double, r As Double, a1 As Double, a2 As Double, bis As Double
    Dim h As AcadHatch, d As AcadDim3PointAngular, lmin As Double, k As Long, hTxt As Double
    x = P.V(i).E: y = P.V(i).N
    SectorInterno P, i, a1, a2, bis

    ' Radio del arco: el del estilo, sin pasar del 35 % del lado más corto
    r = MM(ea.ArcoRadioMM)
    lmin = 1E+99
    For k = 1 To P.NumL
        If P.L(k).I = i Or P.L(k).J = i Then If P.L(k).Dist < lmin Then lmin = P.L(k).Dist
    Next k
    If lmin < 1E+98 And r > 0.35 * lmin Then r = 0.35 * lmin

    ' Sector sombreado
    If ea.SectorHatch And ea.VerSector Then
        Set h = SombrearSector(x, y, r, a1, a2, ea.SectorPatron, ea.SectorEscala)
        If Not h Is Nothing Then
            h.Layer = CAPA_ANG_HATCH
            ColorRGB h, ea.SectorRGB
            Transparencia h, ea.SectorTransp
            Etiquetar h, P.Handle, "DIB"
        End If
    End If

    ' Cota angular de AutoCAD (arco + flechas) con el texto en G°M'S"
    hTxt = MM(ea.TextoAltMM)
    If Not ea.VerArco And Not ea.VerTexto Then Exit Sub
    On Error Resume Next
    Set d = ThisDrawing.ModelSpace.AddDimAngular(Pt(x, y), Polar(x, y, a1, r), Polar(x, y, a2, r), Polar(x, y, bis, r))
    If d Is Nothing Then Exit Sub
    With d
        .Layer = CAPA_ANG
        .TextStyle = EstiloDeFuente(ea.TextoFuente)
        .TextHeight = hTxt
        .TextGap = hTxt * 0.2
        .ArrowheadSize = MM(ea.FlechaMM)
        If ea.Flechas Then
            .Arrowhead1Type = acArrowDefault
            .Arrowhead2Type = acArrowDefault
        Else
            .Arrowhead1Type = acArrowNone
            .Arrowhead2Type = acArrowNone
        End If
        .ExtLine1Suppress = True
        .ExtLine2Suppress = True
        .DimensionLineColor = ea.ArcoACI
        .ExtensionLineColor = ea.ArcoACI
        .TextColor = ea.TextoACI
        If ea.VerTexto Then
            .TextOverride = ea.Prefijo & DMS(P.V(i).AngInt, DecSegEfectivo(ea.DecSeg)) & ea.Sufijo
        Else
            .TextOverride = " "
        End If
        If Not ea.VerArco Then
            .DimLine1Suppress = True
            .DimLine2Suppress = True
            .Arrowhead1Type = acArrowNone
            .Arrowhead2Type = acArrowNone
        End If
        If ea.ArcoGrosor >= -1 Then .DimensionLineWeight = ea.ArcoGrosor
        If Len(ea.ArcoTipoLinea) > 0 And UCase$(ea.ArcoTipoLinea) <> "CONTINUOUS" Then
            .DimensionLinetype = CargarTipoLinea(ea.ArcoTipoLinea)
        End If
        .TextInside = True
        .TextMovement = acMoveTextNoLeader
        .TextPosition = Polar(x, y, bis, r + hTxt * 1.6)
        .Update
    End With
    Etiquetar d, P.Handle, "DIB"
    On Error GoTo 0
End Sub

'Sector circular sombreado (SOLID) entre a1 y a2 en sentido antihorario
Private Function SombrearSector(ByVal x As Double, ByVal y As Double, ByVal r As Double, _
                                ByVal a1 As Double, ByVal a2 As Double, _
                                ByVal patron As String, ByVal escala As Double) As AcadHatch
    Dim arco As AcadArc, l1 As AcadLine, l2 As AcadLine, lazo(0 To 2) As AcadEntity, h As AcadHatch
    On Error Resume Next
    Set arco = ThisDrawing.ModelSpace.AddArc(Pt(x, y), r, a1, a2)
    Set l1 = ThisDrawing.ModelSpace.AddLine(Pt(x, y), arco.StartPoint)
    Set l2 = ThisDrawing.ModelSpace.AddLine(arco.EndPoint, Pt(x, y))
    Set lazo(0) = l1: Set lazo(1) = arco: Set lazo(2) = l2
    If Len(patron) = 0 Then patron = "SOLID"
    Set h = ThisDrawing.ModelSpace.AddHatch(acHatchPatternTypePreDefined, patron, False)
    If h Is Nothing Then Set h = ThisDrawing.ModelSpace.AddHatch(acHatchPatternTypePreDefined, "SOLID", False)
    Err.Clear
    If UCase$(patron) <> "SOLID" Then
        If escala <= 0 Then escala = 1
        h.PatternScale = escala * r / 2#          ' el patrón se adapta al tamaño del sector
    End If
    h.AppendOuterLoop lazo
    h.Evaluate
    If Err.Number <> 0 Then
        If Not h Is Nothing Then h.Delete
        Set h = Nothing
    End If
    Set SombrearSector = h
    ' Se borran los bordes auxiliares: el sombreado no es asociativo
    If Not arco Is Nothing Then arco.Delete
    If Not l1 Is Nothing Then l1.Delete
    If Not l2 Is Nothing Then l2.Delete
End Function

'=====================================================================================
'  Nodo del vértice
'=====================================================================================
Private Sub DibujarNodo(P As TPoligonal, ByVal i As Long, ea As TEstiloAngulo, ev As TEstiloVertice)
    Dim c As AcadCircle, h As AcadHatch, lazo(0 To 0) As AcadEntity, x As Double, y As Double
    x = P.V(i).E: y = P.V(i).N
    If ev.NodoDiscontinuo Then
        ' Estilo P1: círculo discontinuo rojo sin relleno
        Set c = ThisDrawing.ModelSpace.AddCircle(Pt(x, y), MM(ev.NodoRadioMM))
        c.Layer = CAPA_NODO
        c.color = ev.NodoACI
        c.Linetype = CargarTipoLinea(IIf(Len(ev.NodoTipoLinea) > 0, ev.NodoTipoLinea, "DASHED"))
        c.LinetypeScale = MM(ev.NodoRadioMM) / 4#
        Etiquetar c, P.Handle, "DIB"
        Exit Sub
    End If
    Set c = ThisDrawing.ModelSpace.AddCircle(Pt(x, y), MM(ea.NodoRadioMM))
    c.Layer = CAPA_NODO
    ColorRGB c, ea.NodoRGB
    Etiquetar c, P.Handle, "DIB"
    If ea.NodoRelleno Then
        On Error Resume Next
        Set lazo(0) = c
        Set h = ThisDrawing.ModelSpace.AddHatch(acHatchPatternTypePreDefined, "SOLID", False)
        h.AppendOuterLoop lazo
        h.Evaluate
        h.Layer = CAPA_NODO
        ColorRGB h, ea.NodoRGB
        Transparencia h, ea.NodoTransp
        Etiquetar h, P.Handle, "DIB"
        On Error GoTo 0
    End If
End Sub

'=====================================================================================
'  C. Etiqueta del vértice
'=====================================================================================
Private Sub DibujarEtiquetaVertice(P As TPoligonal, ByVal i As Long, ev As TEstiloVertice, ea As TEstiloAngulo)
    Dim x As Double, y As Double, dirFuera As Double, a1 As Double, a2 As Double, bis As Double
    Dim txt As AcadText, ml As AcadMLeader, pts(0 To 5) As Double, hTxt As Double, cont As String
    Dim lx As Double, ly As Double, aci As Long
    a1 = 0: a2 = 0: bis = 0

    x = P.V(i).E: y = P.V(i).N
    dirFuera = DireccionExterior(P, i)
    hTxt = MM(ev.AltMM)

    Select Case ev.Tipo
        Case vtMLeaderCaja, vtMLeaderCoord
            lx = x + MM(ev.DesplazMM) * Cos(dirFuera)
            ly = y + MM(ev.DesplazMM) * Sin(dirFuera)
            pts(0) = x: pts(1) = y: pts(2) = 0
            pts(3) = lx: pts(4) = ly: pts(5) = 0
            If ev.Tipo = vtMLeaderCaja Then
                cont = "{\C" & ev.EtiqACI & ";" & P.V(i).Nombre & ev.Sufijo & "}"
            Else
                cont = "{\C" & ev.EtiqACI & ";" & IIf(ev.Subrayado, "\L", "") & _
                       ev.TxtVertice & P.V(i).Nombre & ev.Sufijo & "\P" & _
                       ev.TxtNorte & Fmt(P.V(i).N, 3) & "\P" & _
                       ev.TxtEste & Fmt(P.V(i).E, 3) & _
                       IIf(ev.VerCota, "\P" & ev.TxtCota & Fmt(P.V(i).Z, 3), "") & IIf(ev.Subrayado, "\l", "") & "}"
            End If
            On Error Resume Next
            Set ml = ThisDrawing.ModelSpace.AddMLeader(pts, 0)
            If Not ml Is Nothing Then
                ml.Layer = CAPA_LEADER
                ml.ContentType = acMTextContent
                ml.TextStyleName = EstiloDeFuente(ev.Fuente)
                ml.TextHeight = hTxt
                ml.TextString = cont
                ml.ArrowheadType = acArrowDotSmall
                ml.ArrowheadSize = MM(1.2)
                ml.DoglegLength = MM(2)
                ml.LandingGap = MM(0.8)
                ml.TextFrameDisplay = ev.Marco
                ml.LeaderLineColor = ColorACI(ev.LeaderACI)
                ml.color = ev.LeaderACI
                If Cos(dirFuera) < 0 Then ml.TextJustify = acAttachmentPointTopRight Else ml.TextJustify = acAttachmentPointTopLeft
                Etiquetar ml, P.Handle, "DIB"
                Exit Sub
            End If
            On Error GoTo 0
            ' Si MLEADER no está disponible, se usa texto simple
    End Select

    ' Texto simple (estilo 1 y estilo 4 "P1")
    aci = ev.EtiqACI
    Set txt = ThisDrawing.ModelSpace.AddText(P.V(i).Nombre & ev.Sufijo, Pt(x, y), hTxt)
    txt.StyleName = EstiloDeFuente(ev.Fuente)
    txt.Alignment = acAlignmentMiddleCenter
    txt.TextAlignmentPoint = Polar(x, y, dirFuera, MM(ev.DesplazMM) * 0.6 + hTxt * 0.9)
    txt.Layer = CAPA_ETIQ
    txt.color = aci
    Etiquetar txt, P.Handle, "DIB"
End Sub

'Dirección (radianes) hacia afuera de la poligonal en el vértice i
Public Function DireccionExterior(P As TPoligonal, ByVal i As Long) As Double
    Dim a1 As Double, a2 As Double, bis As Double, k As Long
    If VerticeAnterior(P, i) > 0 And VerticeSiguiente(P, i) > 0 Then
        SectorInterno P, i, a1, a2, bis
        DireccionExterior = Norm2Pi(bis + BR_PI)
    Else
        ' extremo de una poligonal abierta: perpendicular al lado
        If i = 1 Then k = 1 Else k = P.NumL
        DireccionExterior = Atan2(P.V(P.L(k).J).N - P.V(P.L(k).I).N, P.V(P.L(k).J).E - P.V(P.L(k).I).E) + BR_PI / 2#
    End If
End Function

'Color ACI como objeto AcadAcCmColor (para MLEADER y tablas)
Public Function ColorACI(ByVal aci As Long) As AcadAcCmColor
    Dim c As AcadAcCmColor
    Set c = NuevoColor(RGB(255, 255, 255))
    On Error Resume Next
    c.ColorIndex = aci
    Set ColorACI = c
End Function

'=====================================================================================
'  B. Etiqueta del tramo (una o dos líneas alineadas)
'=====================================================================================
Private Sub DibujarTramo(P As TPoligonal, ByVal k As Long, et As TEstiloTramo)
    Dim xm As Double, ym As Double, ang As Double, rot As Double, hTxt As Double, sep As Double
    Dim t1 As String, t2 As String
    PuntoMedioLado P, k, xm, ym, ang
    rot = AnguloLegible(ang)
    hTxt = MM(et.AltMM)
    sep = MM(et.SeparacionMM) + hTxt / 2#
    t1 = TextoTramo(et.Linea1, P, k, et)
    t2 = TextoTramo(et.Linea2, P, k, et)
    If Len(t1) > 0 Then t1 = et.Prefijo & t1
    If Len(t2) > 0 Then
        t2 = t2 & et.Sufijo
    ElseIf Len(t1) > 0 Then
        t1 = t1 & et.Sufijo
    End If
    If Len(t1) > 0 Then TextoAlineado t1, xm, ym, rot, sep, hTxt, et, P.Handle
    If Len(t2) > 0 Then TextoAlineado t2, xm, ym, rot, -sep, hTxt, et, P.Handle
End Sub

Private Sub TextoAlineado(ByVal s As String, ByVal xm As Double, ByVal ym As Double, ByVal rot As Double, _
                          ByVal desplaz As Double, ByVal hTxt As Double, et As TEstiloTramo, ByVal handlePol As String)
    Dim t As AcadText
    Set t = ThisDrawing.ModelSpace.AddText(s, Pt(xm, ym), hTxt)
    t.StyleName = EstiloDeFuente(et.Fuente)
    t.Alignment = acAlignmentMiddleCenter
    t.TextAlignmentPoint = Polar(xm, ym, rot + BR_PI / 2#, desplaz)
    t.Rotation = rot
    t.Layer = CAPA_TRAMO
    t.color = et.TextoACI
    Etiquetar t, handlePol, "DIB"
End Sub

'Reemplaza los campos de la plantilla del tramo
Public Function TextoTramo(ByVal plantilla As String, P As TPoligonal, ByVal k As Long, et As TEstiloTramo) As String
    Dim s As String
    If Len(plantilla) = 0 Then Exit Function
    s = plantilla
    s = Replace(s, "{L}", Fmt(P.L(k).Longitud, et.DecDist))
    s = Replace(s, "{DINC}", Fmt(P.L(k).DistInc, et.DecDist))
    s = Replace(s, "{AZ}", DMS(P.L(k).Az, DecSegEfectivo(0)))
    s = Replace(s, "{RUMBO}", Rumbo(P.L(k).Az, DecSegEfectivo(0)))
    s = Replace(s, "{TRAMO}", P.V(P.L(k).I).Nombre & "-" & P.V(P.L(k).J).Nombre)
    s = Replace(s, "{INFO}", gCfg.InfoTramo)
    s = Replace(s, "{PEND}", Fmt(P.L(k).Pend, 2) & "%")
    TextoTramo = s
End Function

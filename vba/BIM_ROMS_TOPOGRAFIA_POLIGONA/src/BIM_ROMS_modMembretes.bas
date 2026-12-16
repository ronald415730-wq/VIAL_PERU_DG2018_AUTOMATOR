Attribute VB_Name = "BIM_ROMS_modMembretes"
'=====================================================================================
'   BIM_ROMS_TOPOGRAFIA_POLIGONA  -  modMembretes
'   Lámina ISO (A1, A2, A3, A4; horizontal o vertical) con trazador DWG To PDF.pc3,
'   marco, ventana gráfica a la escala elegida y 4 estilos de membrete:
'     1 Estándar BIM_ROMS ISO   2 Municipal / catastro   3 Expediente técnico
'     4 Minimalista moderno (barra lateral derecha)
'   Ing. Ronald Octavio Muro Sandoval - CIP 292149 - BIM_ROMS (c) 2026
'=====================================================================================
Option Explicit

Private Const TRAZADOR As String = "DWG To PDF.pc3"

Public Sub POL_LAMINA()
    Dim col As Collection, P As TPoligonal
    If Not LicenciaOK() Then Exit Sub
    AsegurarConfig
    If Not PoligonalPorHandle("", P) Then
        Set col = SeleccionarPolilineas("Seleccione la poligonal de la lámina")
        If col.Count = 0 Then Exit Sub
        If Not LeerPoligonal(col(1), P) Then Exit Sub
        gUltimaPoligonal = P.Handle
    End If
    CrearLamina P
End Sub

'Tamaño del papel (mm) según formato y orientación
Public Sub TamanoPapel(ByVal formato As Long, ByVal horizontal As Boolean, w As Double, h As Double, media As String)
    Select Case formato
        Case 1: w = 841: h = 594: media = "ISO_full_bleed_A1_(841.00_x_594.00_MM)"
        Case 2: w = 594: h = 420: media = "ISO_full_bleed_A2_(594.00_x_420.00_MM)"
        Case 4: w = 297: h = 210: media = "ISO_full_bleed_A4_(297.00_x_210.00_MM)"
        Case Else: w = 420: h = 297: media = "ISO_full_bleed_A3_(420.00_x_297.00_MM)"
    End Select
    If Not horizontal Then
        Dim t As Double
        t = w: w = h: h = t
    End If
End Sub

Public Function NombreFormato(ByVal formato As Long) As String
    NombreFormato = Choose(IIf(formato < 1 Or formato > 4, 3, formato), "A1", "A2", "A3", "A4")
End Function

'=====================================================================================
'  Lámina completa
'=====================================================================================
Public Sub CrearLamina(P As TPoligonal)
    Dim lay As AcadLayout, blk As AcadBlock, nombre As String, w As Double, h As Double, media As String
    Dim mIzq As Double, mOtro As Double, f As Double, ent As AcadEntity, i As Long
    Dim vx1 As Double, vy1 As Double, vx2 As Double, vy2 As Double, vp As AcadPViewport

    AsegurarConfig
    CrearCapasBase
    CrearEstilosTexto
    TamanoPapel gCfg.Formato, gCfg.Horizontal, w, h, media
    nombre = "BR-POL-" & NombreFormato(gCfg.Formato) & "-" & gCfg.Lamina

    ' Layout nuevo o existente (se limpia)
    On Error Resume Next
    Set lay = ThisDrawing.Layouts.Item(nombre)
    On Error GoTo 0
    If lay Is Nothing Then Set lay = ThisDrawing.Layouts.Add(nombre)
    ThisDrawing.ActiveLayout = lay
    Set blk = lay.Block
    For i = blk.Count - 1 To 0 Step -1
        Set ent = blk.Item(i)
        On Error Resume Next
        ent.Delete
        On Error GoTo 0
    Next i

    ' Configuración de página: DWG To PDF, papel ISO, escala 1:1 en mm
    On Error Resume Next
    lay.ConfigName = TRAZADOR
    lay.RefreshPlotDeviceInfo
    lay.CanonicalMediaName = media
    lay.PaperUnits = acMillimeters
    lay.PlotRotation = IIf(gCfg.Horizontal, ac0degrees, ac90degrees)
    lay.PlotType = acLayout
    lay.StandardScale = ac1_1
    lay.CenterPlot = False
    lay.StyleSheet = "monochrome.ctb"
    If Err.Number <> 0 Then Msg "Aviso: revise la configuración de página de " & nombre & " (" & Err.Description & ")."
    Err.Clear
    On Error GoTo 0

    ' Márgenes ISO 5457 (izquierdo para archivar)
    Select Case gCfg.Formato
        Case 1, 2: mIzq = 20: mOtro = 10: f = 1
        Case 3: mIzq = 20: mOtro = 7: f = 0.72
        Case Else: mIzq = 15: mOtro = 5: f = 0.55
    End Select
    Rectangulo 0, 0, w, h, 8, "", CAPA_MEMBRETE, "", blk
    Rectangulo mIzq, mOtro, w - mOtro, h - mOtro, 7, "", CAPA_MEMBRETE, "", blk
    Rectangulo mIzq + 1, mOtro + 1, w - mOtro - 1, h - mOtro - 1, 7, "", CAPA_MEMBRETE, "", blk

    ' Membrete según estilo: devuelve el área libre para la ventana gráfica
    vx1 = mIzq + 3: vy1 = mOtro + 3: vx2 = w - mOtro - 3: vy2 = h - mOtro - 3
    Select Case gCfg.EstMembrete
        Case mbMunicipalCatastro: MembreteMunicipal P, blk, mIzq, mOtro, w, h, f, vx2
        Case mbExpedienteTecnico: MembreteExpediente P, blk, mIzq, mOtro, w, h, f, vy1
        Case mbMinimalistaModerno: MembreteMinimalista P, blk, mIzq, mOtro, w, h, f, vx2
        Case Else: MembreteISO P, blk, mIzq, mOtro, w, h, f, vy1
    End Select

    ' Ventana gráfica centrada en la poligonal a la escala 1:Escala
    On Error Resume Next
    ThisDrawing.ActiveSpace = acPaperSpace
    Set vp = ThisDrawing.PaperSpace.AddPViewport(Pt((vx1 + vx2) / 2, (vy1 + vy2) / 2), vx2 - vx1, vy2 - vy1)
    If Not vp Is Nothing Then
        vp.Layer = CAPA_VIEWPORT
        vp.Display True
        ThisDrawing.MSpace = True
        ThisDrawing.ActivePViewport = vp
        ThisDrawing.Application.ZoomCenter Pt(P.CE, P.CN), (vy2 - vy1) * gCfg.Escala / 1000#
        vp.CustomScale = 1000# / gCfg.Escala
        ThisDrawing.MSpace = False
        vp.DisplayLocked = True
    End If
    On Error GoTo 0
    ThisDrawing.Regen acAllViewports
    Msg "Lámina " & nombre & " creada (" & NombreFormato(gCfg.Formato) & IIf(gCfg.Horizontal, " horizontal", " vertical") & _
        ", escala 1:" & gCfg.Escala & ", " & TRAZADOR & ")."
End Sub

'--- celda de membrete: rótulo pequeño arriba y valor debajo ------------------------
Private Sub Campo(blk As AcadBlock, ByVal rotulo As String, ByVal valor As String, ByVal x As Double, ByVal y As Double, _
                  ByVal w As Double, ByVal hCelda As Double, ByVal f As Double, Optional ByVal aciValor As Long = 7, _
                  Optional ByVal grande As Boolean = False)
    Rectangulo x, y, x + w, y + hCelda, 7, "", CAPA_MEMBRETE, "", blk
    Txt rotulo, x + 1.2 * f, y + hCelda - 2.2 * f, 1.6 * f, "Arial", 8, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt Recortar(valor, Int(w / (IIf(grande, 3.2, 2.1) * f))), x + 1.2 * f, y + (hCelda - 2.5 * f) / 2, _
        IIf(grande, 3.2, 2.2) * f, IIf(grande, "Arial Black", "Arial"), aciValor, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
End Sub

Private Function Recortar(ByVal s As String, ByVal maxCar As Long) As String
    If maxCar < 4 Then maxCar = 4
    If Len(s) > maxCar Then Recortar = Left$(s, maxCar - 1) & "." Else Recortar = s
End Function

Private Function Ubicacion() As String
    Dim s As String
    s = gCfg.Ubicacion
    If Len(gCfg.Distrito) > 0 Then s = s & IIf(Len(s) > 0, " - ", "") & "DIST. " & gCfg.Distrito
    If Len(gCfg.Provincia) > 0 Then s = s & " - PROV. " & gCfg.Provincia
    If Len(gCfg.Departamento) > 0 Then s = s & " - DPTO. " & gCfg.Departamento
    Ubicacion = s
End Function

'=====================================================================================
'  1. Estándar BIM_ROMS ISO (bloque inferior derecho)
'=====================================================================================
Private Sub MembreteISO(P As TPoligonal, blk As AcadBlock, ByVal mIzq As Double, ByVal mOtro As Double, _
                        ByVal w As Double, ByVal h As Double, ByVal f As Double, vy1 As Double)
    Dim bw As Double, bh As Double, x0 As Double, y0 As Double, fila As Double
    bw = 180 * f: bh = 62 * f: fila = bh / 6
    x0 = w - mOtro - 1 - bw: y0 = mOtro + 1
    Relleno x0, y0 + bh - fila, x0 + bw, y0 + bh, RGB(0, 84, 166), 0, "", CAPA_MEMBRETE, "", blk
    Rectangulo x0, y0, x0 + bw, y0 + bh, 7, "", CAPA_MEMBRETE, "", blk
    Txt BR_EMPRESA & "  |  TOPOGRAFÍA Y GEODESIA", x0 + bw / 2, y0 + bh - fila / 2, 3.2 * f, "Arial Black", 7, acAlignmentMiddleCenter, "", CAPA_MEMBRETE, "", blk
    Campo blk, "PROYECTO", gCfg.Proyecto, x0, y0 + fila * 4, bw, fila, f, 2, True
    Campo blk, "PROPIETARIO", gCfg.Propietario, x0, y0 + fila * 3, bw * 0.6, fila, f
    Campo blk, "POLÍGONO", P.Nombre & "  -  " & Fmt(P.Area, 3) & " m²", x0 + bw * 0.6, y0 + fila * 3, bw * 0.4, fila, f
    Campo blk, "UBICACIÓN", Ubicacion(), x0, y0 + fila * 2, bw, fila, f
    Campo blk, "PROFESIONAL RESPONSABLE", gCfg.Profesional, x0, y0 + fila, bw * 0.6, fila, f
    Campo blk, "REVISÓ", gCfg.Revisor, x0 + bw * 0.6, y0 + fila, bw * 0.4, fila, f
    Campo blk, "ESCALA", "1:" & gCfg.Escala, x0, y0, bw * 0.2, fila, f
    Campo blk, "FECHA", Format$(Date, "dd/mm/yyyy"), x0 + bw * 0.2, y0, bw * 0.2, fila, f
    Campo blk, "CLAVE", gCfg.Clave, x0 + bw * 0.4, y0, bw * 0.3, fila, f
    Campo blk, "LÁMINA", gCfg.Lamina, x0 + bw * 0.7, y0, bw * 0.3, fila, f, 1, True
    vy1 = y0 + bh + 3
    ' La ventana no tapa el membrete: se deja toda la franja inferior libre
End Sub

'=====================================================================================
'  2. Municipal / catastro (franja derecha con cuadro de áreas y ubicación)
'=====================================================================================
Private Sub MembreteMunicipal(P As TPoligonal, blk As AcadBlock, ByVal mIzq As Double, ByVal mOtro As Double, _
                              ByVal w As Double, ByVal h As Double, ByVal f As Double, vx2 As Double)
    Dim bw As Double, x0 As Double, y0 As Double, y1 As Double, fila As Double, alto As Double
    bw = 125 * f: x0 = w - mOtro - 1 - bw: y0 = mOtro + 1: y1 = h - mOtro - 1
    alto = y1 - y0: fila = 10 * f
    Rectangulo x0, y0, x0 + bw, y1, 7, "", CAPA_MEMBRETE, "", blk
    Relleno x0, y1 - fila * 1.6, x0 + bw, y1, RGB(127, 29, 29), 0, "", CAPA_MEMBRETE, "", blk
    Txt "MUNICIPALIDAD / CATASTRO", x0 + bw / 2, y1 - fila * 0.55, 3 * f, "Arial Black", 7, acAlignmentMiddleCenter, "", CAPA_MEMBRETE, "", blk
    Txt "PLANO PERIMÉTRICO", x0 + bw / 2, y1 - fila * 1.2, 2.4 * f, "Arial", 2, acAlignmentMiddleCenter, "", CAPA_MEMBRETE, "", blk
    ' Cuadro de áreas
    Txt "CUADRO DE ÁREAS", x0 + bw / 2, y1 - fila * 2.2, 2.6 * f, "Arial Black", 2, acAlignmentMiddleCenter, "", CAPA_MEMBRETE, "", blk
    Campo blk, "ÁREA (m²)", FmtMiles(P.Area, 3), x0, y1 - fila * 3.7, bw / 2, fila, f
    Campo blk, "ÁREA (ha)", Fmt(P.Area / 10000#, 4), x0 + bw / 2, y1 - fila * 3.7, bw / 2, fila, f
    Campo blk, "PERÍMETRO (m)", FmtMiles(P.Perimetro, 3), x0, y1 - fila * 4.7, bw / 2, fila, f
    Campo blk, "N° VÉRTICES", CStr(P.NumV), x0 + bw / 2, y1 - fila * 4.7, bw / 2, fila, f
    ' Esquema de ubicación (recuadro libre)
    Txt "ESQUEMA DE UBICACIÓN", x0 + bw / 2, y1 - fila * 5.4, 2.2 * f, "Arial Black", 7, acAlignmentMiddleCenter, "", CAPA_MEMBRETE, "", blk
    Rectangulo x0 + 3 * f, y1 - fila * 5.8 - bw * 0.7, x0 + bw - 3 * f, y1 - fila * 5.8, 8, "", CAPA_MEMBRETE, "", blk
    ' Datos y firmas al pie
    Campo blk, "PROPIETARIO", gCfg.Propietario, x0, y0 + fila * 6, bw, fila, f
    Campo blk, "UBICACIÓN", Ubicacion(), x0, y0 + fila * 5, bw, fila, f
    Campo blk, "DISTRITO / PROVINCIA / DPTO.", gCfg.Distrito & " / " & gCfg.Provincia & " / " & gCfg.Departamento, x0, y0 + fila * 4, bw, fila, f
    Campo blk, "PROFESIONAL", gCfg.Profesional, x0, y0 + fila * 3, bw, fila, f
    Campo blk, "FIRMA Y SELLO", "", x0, y0 + fila, bw, fila * 2, f
    Campo blk, "ESCALA", "1:" & gCfg.Escala, x0, y0, bw / 3, fila, f
    Campo blk, "FECHA", Format$(Date, "dd/mm/yyyy"), x0 + bw / 3, y0, bw / 3, fila, f
    Campo blk, "LÁMINA", gCfg.Lamina, x0 + bw * 2 / 3, y0, bw / 3, fila, f, 1, True
    vx2 = x0 - 3
End Sub

'=====================================================================================
'  3. Expediente técnico / obra pública (franja inferior a todo el ancho)
'=====================================================================================
Private Sub MembreteExpediente(P As TPoligonal, blk As AcadBlock, ByVal mIzq As Double, ByVal mOtro As Double, _
                               ByVal w As Double, ByVal h As Double, ByVal f As Double, vy1 As Double)
    Dim x0 As Double, y0 As Double, bw As Double, bh As Double, c As Double, fila As Double
    x0 = mIzq + 1: y0 = mOtro + 1: bw = w - mOtro - 1 - x0: bh = 42 * f: fila = bh / 3
    c = bw / 8
    Rectangulo x0, y0, x0 + bw, y0 + bh, 7, "", CAPA_MEMBRETE, "", blk
    Relleno x0, y0, x0 + c, y0 + bh, RGB(30, 41, 59), 0, "", CAPA_MEMBRETE, "", blk
    Txt BR_EMPRESA, x0 + c / 2, y0 + bh * 0.62, 4 * f, "Arial Black", 2, acAlignmentMiddleCenter, "", CAPA_MEMBRETE, "", blk
    Txt "EXPEDIENTE TÉCNICO", x0 + c / 2, y0 + bh * 0.35, 1.8 * f, "Arial", 7, acAlignmentMiddleCenter, "", CAPA_MEMBRETE, "", blk
    Campo blk, "ENTIDAD / PROYECTO", gCfg.Proyecto, x0 + c, y0 + fila * 2, c * 3, fila, f, 2, True
    Campo blk, "PLANO", "PERIMÉTRICO - " & P.Nombre, x0 + c, y0 + fila, c * 3, fila, f
    Campo blk, "UBICACIÓN", Ubicacion(), x0 + c, y0, c * 3, fila, f
    Campo blk, "PROFESIONAL RESPONSABLE", gCfg.Profesional, x0 + c * 4, y0 + fila * 2, c * 2, fila, f
    Campo blk, "FIRMA Y SELLO (CIP)", "", x0 + c * 4, y0, c * 2, fila * 2, f
    Campo blk, "REVISOR", gCfg.Revisor, x0 + c * 6, y0 + fila * 2, c, fila, f
    Campo blk, "ESCALA", "1:" & gCfg.Escala, x0 + c * 6, y0 + fila, c, fila, f
    Campo blk, "FECHA", Format$(Date, "dd/mm/yyyy"), x0 + c * 6, y0, c, fila, f
    Campo blk, "CLAVE", gCfg.Clave, x0 + c * 7, y0 + fila * 2, c, fila, f
    Campo blk, "LÁMINA N°", gCfg.Lamina, x0 + c * 7, y0, c, fila * 2, f, 1, True
    vy1 = y0 + bh + 3
End Sub

'=====================================================================================
'  4. Minimalista moderno (barra lateral derecha limpia)
'=====================================================================================
Private Sub MembreteMinimalista(P As TPoligonal, blk As AcadBlock, ByVal mIzq As Double, ByVal mOtro As Double, _
                                ByVal w As Double, ByVal h As Double, ByVal f As Double, vx2 As Double)
    Dim bw As Double, x0 As Double, y0 As Double, y1 As Double, xt As Double, yy As Double
    bw = 75 * f: x0 = w - mOtro - 1 - bw: y0 = mOtro + 1: y1 = h - mOtro - 1
    xt = x0 + 5 * f
    Linea x0, y0, x0, y1, 7, "", CAPA_MEMBRETE, "", blk
    Relleno x0, y1 - 3 * f, x0 + bw, y1, RGB(16, 185, 129), 0, "", CAPA_MEMBRETE, "", blk
    yy = y1 - 14 * f
    Txt BR_EMPRESA, xt, yy, 6 * f, "Arial Black", 7, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt "topografía · geodesia · BIM", xt, yy - 6 * f, 2 * f, "Arial", 8, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    yy = yy - 25 * f
    Txt Recortar(gCfg.Proyecto, 30), xt, yy, 3 * f, "Arial Black", 2, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt Recortar(P.Nombre, 34), xt, yy - 6 * f, 2.4 * f, "Arial", 7, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt "Área  " & FmtMiles(P.Area, 3) & " m²", xt, yy - 14 * f, 2.2 * f, "Arial", 7, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt "        " & Fmt(P.Area / 10000#, 4) & " ha", xt, yy - 18 * f, 2.2 * f, "Arial", 7, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt "Perímetro  " & FmtMiles(P.Perimetro, 3) & " m", xt, yy - 22 * f, 2.2 * f, "Arial", 7, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt Recortar(Ubicacion(), 36), xt, yy - 30 * f, 2 * f, "Arial", 8, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt Recortar(gCfg.Profesional, 36), xt, y0 + 40 * f, 2 * f, "Arial", 7, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt "Escala 1:" & gCfg.Escala & "   ·   " & Format$(Date, "dd/mm/yyyy"), xt, y0 + 33 * f, 2 * f, "Arial", 8, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt gCfg.Clave, xt, y0 + 24 * f, 2.4 * f, "Arial", 8, acAlignmentMiddleLeft, "", CAPA_MEMBRETE, "", blk
    Txt gCfg.Lamina, x0 + bw - 5 * f, y0 + 10 * f, 12 * f, "Arial Black", 3, acAlignmentMiddleRight, "", CAPA_MEMBRETE, "", blk
    vx2 = x0 - 3
End Sub

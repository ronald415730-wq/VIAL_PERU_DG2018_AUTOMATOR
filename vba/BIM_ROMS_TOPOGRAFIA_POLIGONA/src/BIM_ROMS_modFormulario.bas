Attribute VB_Name = "BIM_ROMS_modFormulario"
'=====================================================================================
'   BIM_ROMS_TOPOGRAFIA_POLIGONA  -  modFormulario (punto de entrada)
'   POLIROMS: muestra el banner de créditos y abre el formulario NO modal
'   BIM_ROMS_frmPoligonalROMS. La primera vez crea el UserForm solo, copiando el
'   bloque '| del final de este módulo (no hace falta importar un .frm/.frx).
'   Requiere en AutoCAD: Opciones > ... "Confiar en el acceso al modelo de objetos
'   de proyectos de VBA" si su instalación lo pide.
'   Ing. Ronald Octavio Muro Sandoval - CIP 292149 - Tel. 906490045
'   ronald415730@gmail.com  -  (c) 2026 BIM_ROMS. Todos los derechos reservados.
'=====================================================================================
Option Explicit

Private Const NOMBRE_MODULO As String = "BIM_ROMS_modFormulario"
Private Const NOMBRE_FORM As String = "BIM_ROMS_frmPoligonalROMS"
Private Const MARCA_INICIO As String = "'#FORM_INICIO
'|'=====================================================================================
'|'   BIM_ROMS_frmPoligonalROMS  -  código del UserForm (se instala solo con POLIROMS)
'|'   Formulario NO modal (vbModeless) con MultiPage. Los controles se crean en tiempo
'|'   de ejecución: no hace falta diseñar nada ni importar un .frx.
'|'   Ing. Ronald Octavio Muro Sandoval - CIP 292149 - BIM_ROMS (c) 2026
'|'=====================================================================================
'|Option Explicit
'|
'|Private mp As MSForms.MultiPage
'|Private lblEstado As MSForms.Label
'|Private lblVista As MSForms.Label
'|Private lblColumnas As MSForms.Label
'|Private sw(1 To 6) As MSForms.Label
'|Private mCargando As Boolean
'|
'|' Combos con evento (cambian el estilo y la vista previa)
'|Private WithEvents cboAng As MSForms.ComboBox
'|Private WithEvents cboTramo As MSForms.ComboBox
'|Private WithEvents cboVert As MSForms.ComboBox
'|Private WithEvents cboRes As MSForms.ComboBox
'|Private WithEvents cboTab As MSForms.ComboBox
'|Private WithEvents cboDecSeg As MSForms.ComboBox
'|Private cboXls As MSForms.ComboBox
'|Private cboMbt As MSForms.ComboBox
'|Private cboFmt As MSForms.ComboBox
'|Private cboMem As MSForms.ComboBox
'|Private cboInf As MSForms.ComboBox
'|Private cboCmp As MSForms.ComboBox
'|
'|Private txtNombre As MSForms.TextBox, txtPrefijo As MSForms.TextBox, txtEscala As MSForms.TextBox
'|Private txtAlt As MSForms.TextBox, txtZona As MSForms.TextBox, txtInfo As MSForms.TextBox, txtProf As MSForms.TextBox
'|Private txtProyecto As MSForms.TextBox, txtPropietario As MSForms.TextBox, txtUbicacion As MSForms.TextBox
'|Private txtDistrito As MSForms.TextBox, txtProvincia As MSForms.TextBox, txtDepto As MSForms.TextBox
'|Private txtProfesional As MSForms.TextBox, txtRevisor As MSForms.TextBox, txtClave As MSForms.TextBox
'|Private txtLamina As MSForms.TextBox, txtCarpeta As MSForms.TextBox
'|
'|Private chkSur As MSForms.CheckBox, chkAng As MSForms.CheckBox, chkTramo As MSForms.CheckBox
'|Private chkVert As MSForms.CheckBox, chkRes As MSForms.CheckBox, chkColor As MSForms.CheckBox
'|Private WithEvents chkPreview As MSForms.CheckBox
'|Private chkHoriz As MSForms.CheckBox
'|
'|Private WithEvents btnDibujar As MSForms.CommandButton
'|Private WithEvents btnReaplicar As MSForms.CommandButton
'|Private WithEvents btnBorrar As MSForms.CommandButton
'|Private WithEvents btnResumen As MSForms.CommandButton
'|Private WithEvents btnCuadro As MSForms.CommandButton
'|Private WithEvents btnLamina As MSForms.CommandButton
'|Private WithEvents btnMemoria As MSForms.CommandButton
'|Private WithEvents btnInforme As MSForms.CommandButton
'|Private WithEvents btnExcel As MSForms.CommandButton
'|Private WithEvents btnCsv As MSForms.CommandButton
'|' Pestaña Personalizar estilo
'|Private WithEvents cboPComp As MSForms.ComboBox
'|Private WithEvents cboPEst As MSForms.ComboBox
'|Private WithEvents lstCampos As MSForms.ListBox
'|Private WithEvents cboValor As MSForms.ComboBox
'|Private WithEvents btnPGuardar As MSForms.CommandButton
'|Private WithEvents btnPRestablecer As MSForms.CommandButton
'|Private WithEvents btnPTodos As MSForms.CommandButton
'|Private WithEvents btnPExportar As MSForms.CommandButton
'|Private WithEvents btnPImportar As MSForms.CommandButton
'|Private txtValor As MSForms.TextBox
'|Private lblDesc As MSForms.Label
'|Private mCampos As Variant
'|Private WithEvents btnGuardar As MSForms.CommandButton
'|Private WithEvents btnCerrar As MSForms.CommandButton
'|
'|'=====================================================================================
'|'  Construcción
'|'=====================================================================================
'|Private Sub UserForm_Initialize()
'|    Dim pg As MSForms.Page, y As Single, i As Long
'|    mCargando = True
'|    AsegurarConfig
'|    Me.Caption = BR_APP & "  v" & BR_VERSION & "  -  " & BR_EMPRESA
'|    Me.Width = 570: Me.Height = 478
'|    Me.BackColor = RGB(241, 245, 249)
'|
'|    Set mp = Me.Controls.Add("Forms.MultiPage.1", "mpPrincipal")
'|    mp.Left = 6: mp.Top = 6: mp.Width = 552: mp.Height = 392
'|    Do While mp.Pages.Count < 7
'|        mp.Pages.Add
'|    Loop
'|    mp.Pages(0).Caption = "1 Poligonal"
'|    mp.Pages(1).Caption = "2 Estilos de dibujo"
'|    mp.Pages(2).Caption = "3 Resumen y cuadros"
'|    mp.Pages(3).Caption = "4 Entregables: láminas"
'|    mp.Pages(4).Caption = "5 Entregables: documentos y Excel"
'|    mp.Pages(5).Caption = "6 Personalizar estilo"
'|    mp.Pages(6).Caption = "Acerca de"
'|
'|    '----------------------------------------------------------- 1 Poligonal
'|    Set pg = mp.Pages(0)
'|    Seccion pg, "Datos de la poligonal y del dibujo", 6
'|    Set txtNombre = Texto(pg, "Nombre de la poligonal", 26, gCfg.NombrePol)
'|    Set txtPrefijo = Texto(pg, "Prefijo de vértices (V, P, PI...)", 48, gCfg.Prefijo, 60)
'|    Set txtEscala = Texto(pg, "Escala 1:", 70, CStr(gCfg.Escala), 80)
'|    Set txtAlt = Texto(pg, "Altura de texto base (mm de papel)", 92, Fmt(gCfg.AltTxtMM, 1), 60)
'|    Set cboDecSeg = Combo(pg, "Decimales en segundos", 114, Array("Según el estilo", "0 decimales (43"")", "2 decimales (43.07"")"), IIf(gCfg.DecSeg < 0, 0, IIf(gCfg.DecSeg = 0, 1, 2)), 160)
'|    Set txtZona = Texto(pg, "Zona UTM (WGS84)", 136, CStr(gCfg.ZonaUTM), 40)
'|    Set chkSur = Check(pg, "Hemisferio sur", 320, 136, gCfg.Sur)
'|    Seccion pg, "Qué dibujar", 164
'|    Set chkAng = Check(pg, "Ángulos internos (sector y cota angular)", 12, 184, gCfg.DibAng)
'|    Set chkTramo = Check(pg, "Etiquetas de tramos", 12, 204, gCfg.DibTramo)
'|    Set chkVert = Check(pg, "Etiquetas de vértices / MLEADER", 12, 224, gCfg.DibVert)
'|    Set chkRes = Check(pg, "Resumen en el centroide", 270, 184, gCfg.DibResumen)
'|    Set chkColor = Check(pg, "Colorear la polilínea (cian)", 270, 204, gCfg.ColorearPolilinea)
'|    Set chkPreview = Check(pg, "Vista previa en el modelo al cambiar un estilo", 270, 224, gCfg.VistaPrevia)
'|    Set btnDibujar = Boton(pg, "Seleccionar y dibujar", 12, 262, 160)
'|    Set btnReaplicar = Boton(pg, "Reaplicar a la última", 180, 262, 150)
'|    Set btnBorrar = Boton(pg, "Borrar anotaciones", 338, 262, 150)
'|    Nota pg, "Seleccione polilíneas cerradas o abiertas (LW, 2D o 3D, con arcos). Al volver a dibujar la misma polilínea, " & _
'|             "las anotaciones anteriores se reemplazan.", 300
'|
'|    '----------------------------------------------------------- 2 Estilos de dibujo
'|    Set pg = mp.Pages(1)
'|    Seccion pg, "A. Ángulos internos y vértices", 6
'|    Set cboAng = Combo(pg, "Estilo de ángulo", 26, ListaEstilos("ANG"), gCfg.EstAng - 1, 300)
'|    Seccion pg, "B. Etiquetado de tramos", 52
'|    Set cboTramo = Combo(pg, "Estilo de tramo", 72, ListaEstilos("TRAMO"), gCfg.EstTramo - 1, 300)
'|    Set txtInfo = Texto(pg, "2ª línea (tubería): DN / material", 94, gCfg.InfoTramo, 200)
'|    Seccion pg, "C. Etiquetas de vértices y MLEADER", 120
'|    Set cboVert = Combo(pg, "Estilo de vértice", 140, ListaEstilos("VERT"), gCfg.EstVert - 1, 300)
'|    Seccion pg, "Vista previa lógica", 168
'|    For i = 1 To 6
'|        Set sw(i) = pg.Controls.Add("Forms.Label.1")
'|        sw(i).Left = 12 + (i - 1) * 88: sw(i).Top = 188: sw(i).Width = 82: sw(i).Height = 18
'|        sw(i).TextAlign = fmTextAlignCenter: sw(i).Font.Size = 7: sw(i).BorderStyle = fmBorderStyleSingle
'|    Next i
'|    Set lblVista = pg.Controls.Add("Forms.Label.1")
'|    lblVista.Left = 12: lblVista.Top = 212: lblVista.Width = 524: lblVista.Height = 140
'|    lblVista.BackColor = RGB(15, 23, 42): lblVista.ForeColor = RGB(226, 232, 240)
'|    lblVista.Font.Name = "Consolas": lblVista.Font.Size = 8
'|
'|    '----------------------------------------------------------- 3 Resumen y cuadros
'|    Set pg = mp.Pages(2)
'|    Seccion pg, "Resumen dentro de la poligonal (6 modelos)", 6
'|    Set cboRes = Combo(pg, "Modelo de resumen", 26, ListaEstilos("RES"), gCfg.EstResumen - 1, 300)
'|    Set btnResumen = Boton(pg, "Insertar / actualizar resumen", 180, 50, 200)
'|    Seccion pg, "Cuadro de construcción (6 modelos - CAD, Excel, CSV y Word)", 84
'|    Set cboTab = Combo(pg, "Modelo de cuadro", 104, ListaEstilos("TAB"), gCfg.EstTabla - 1, 300)
'|    Set txtProf = Texto(pg, "Profundidad de zanja (m) - modelo 5", 126, Fmt(gCfg.ProfZanja, 2), 60)
'|    Set lblColumnas = pg.Controls.Add("Forms.Label.1")
'|    lblColumnas.Left = 12: lblColumnas.Top = 152: lblColumnas.Width = 524: lblColumnas.Height = 30
'|    lblColumnas.ForeColor = RGB(0, 84, 166)
'|    Set btnCuadro = Boton(pg, "Insertar cuadro (pide el punto)", 180, 188, 200)
'|    Nota pg, "Los cuadros se dibujan como tabla de AutoCAD a la escala 1:" & gCfg.Escala & ". Modelo 4 calcula latitud, longitud y " & _
'|             "factor de escala (WGS84) con la zona UTM de la pestaña 1.", 226
'|
'|    '----------------------------------------------------------- 4 Láminas
'|    Set pg = mp.Pages(3)
'|    Seccion pg, "Formato y membrete (DWG To PDF.pc3)", 6
'|    Set cboMbt = Combo(pg, "Estilo de membrete", 26, ListaEstilos("MBT"), gCfg.EstMembrete - 1, 300)
'|    Set cboFmt = Combo(pg, "Formato ISO", 48, ListaEstilos("FMT"), gCfg.Formato - 1, 140)
'|    Set chkHoriz = Check(pg, "Horizontal", 330, 48, gCfg.Horizontal)
'|    Seccion pg, "Datos del proyecto", 74
'|    Set txtProyecto = Texto(pg, "Proyecto", 94, gCfg.Proyecto, 330)
'|    Set txtPropietario = Texto(pg, "Propietario", 116, gCfg.Propietario, 330)
'|    Set txtUbicacion = Texto(pg, "Ubicación / sector", 138, gCfg.Ubicacion, 330)
'|    Set txtDistrito = Texto(pg, "Distrito", 160, gCfg.Distrito, 120)
'|    Set txtProvincia = Texto(pg, "Provincia", 182, gCfg.Provincia, 120)
'|    Set txtDepto = Texto(pg, "Departamento", 204, gCfg.Departamento, 120)
'|    Set txtProfesional = Texto(pg, "Profesional (CIP)", 226, gCfg.Profesional, 330)
'|    Set txtRevisor = Texto(pg, "Revisor", 248, gCfg.Revisor, 200)
'|    Set txtClave = Texto(pg, "Clave / código", 270, gCfg.Clave, 120)
'|    Set txtLamina = Texto(pg, "Lámina N°", 292, gCfg.Lamina, 60)
'|    Set btnLamina = Boton(pg, "Crear lámina (layout + membrete + ventana)", 12, 322, 280)
'|
'|    '----------------------------------------------------------- 5 Documentos y Excel
'|    Set pg = mp.Pages(4)
'|    Seccion pg, "Memoria descriptiva (Word)", 6
'|    Set cboMem = Combo(pg, "Plantilla", 26, ListaEstilos("MEM"), gCfg.EstMemoria - 1, 300)
'|    Set btnMemoria = Boton(pg, "Generar memoria", 190, 50, 150)
'|    Seccion pg, "Informe técnico (Word)", 82
'|    Set cboInf = Combo(pg, "Plantilla", 102, ListaEstilos("INF"), gCfg.EstInforme - 1, 300)
'|    Set cboCmp = Combo(pg, "Método de compensación", 124, ListaEstilos("CMP"), gCfg.MetodoComp - 1, 200)
'|    Set btnInforme = Boton(pg, "Generar informe", 190, 148, 150)
'|    Seccion pg, "Libro de Excel (fórmulas vivas, gráfico XY, 4 hojas)", 180
'|    Set cboXls = Combo(pg, "Tema visual", 200, ListaEstilos("XLS"), gCfg.TemaExcel - 1, 300)
'|    Set btnExcel = Boton(pg, "Exportar a Excel", 190, 224, 150)
'|    Set btnCsv = Boton(pg, "Exportar CSV del cuadro", 350, 224, 170)
'|    Set txtCarpeta = Texto(pg, "Carpeta de salida (vacío = la del dibujo)", 262, gCfg.CarpetaSalida, 330)
'|    Nota pg, "Excel: hojas Resumen, Cuadro Construcción, Cálculo Compensación y PNEZD. Al editar coordenadas, " & _
'|             "distancias o ángulos medidos, todo se recalcula. El método de compensación se cambia con la lista de la hoja.", 290
'|
'|    '----------------------------------------------------------- 6 Personalizar estilo
'|    Set pg = mp.Pages(5)
'|    Seccion pg, "Cambie cualquier valor de un estilo: se guarda y se aplica al instante (los estilos cambiados llevan *)", 6
'|    Set cboPComp = Combo(pg, "Componente", 28, Array("Ángulos y vértices (ANG)", "Etiquetas de tramo (TRAMO)", _
'|                         "Etiquetas de vértice / MLEADER (VERT)", "Encabezados de cuadros (TAB)", "Estilos de memoria Word (WORD)"), 0, 300)
'|    Set cboPEst = Combo(pg, "Estilo", 50, ListaEstilos("ANG"), gCfg.EstAng - 1, 300)
'|    Set lstCampos = pg.Controls.Add("Forms.ListBox.1")
'|    With lstCampos
'|        .Left = 12: .Top = 74: .Width = 524: .Height = 176
'|        .ColumnCount = 2: .ColumnWidths = "300 pt;200 pt": .Font.Size = 8
'|    End With
'|    Set lblDesc = Etiqueta(pg, "Seleccione un campo de la lista.", 256)
'|    lblDesc.Width = 520: lblDesc.ForeColor = RGB(71, 85, 105)
'|    Set txtValor = Texto(pg, "Nuevo valor", 274, "", 200)
'|    Set cboValor = pg.Controls.Add("Forms.ComboBox.1")
'|    With cboValor: .Left = 390: .Top = 274: .Width = 146: .Height = 18: .Style = fmStyleDropDownList: .Visible = False: End With
'|    Nota pg, "Colores RGB: r,g,b (ej. 0,0,128).  ACI: 1 rojo, 2 amarillo, 3 verde, 4 cian, 5 azul, 6 magenta, 7 blanco.  " & _
'|             "Grosor en centésimas de mm (-1 por capa).", 296
'|    Set btnPGuardar = Boton(pg, "Guardar campo", 12, 324, 100)
'|    Set btnPRestablecer = Boton(pg, "Restablecer estilo", 116, 324, 110)
'|    Set btnPTodos = Boton(pg, "Restablecer todos", 230, 324, 104)
'|    Set btnPExportar = Boton(pg, "Exportar estilos", 338, 324, 96)
'|    Set btnPImportar = Boton(pg, "Importar estilos", 438, 324, 98)
'|    LlenarCampos
'|
'|    '----------------------------------------------------------- Acerca de
'|    Set pg = mp.Pages(6)
'|    Nota pg, BR_APP & "  v" & BR_VERSION & vbCrLf & vbCrLf & _
'|             "Autor: " & BR_AUTOR & vbCrLf & BR_CIP & vbCrLf & "Tel.: " & BR_TEL & vbCrLf & BR_CORREO & vbCrLf & vbCrLf & _
'|             "(c) " & BR_ANIO & " " & BR_EMPRESA & ". Todos los derechos reservados." & vbCrLf & vbCrLf & _
'|             "Comandos: POLIROMS (este formulario), POL_DIBUJAR, POL_REAPLICAR, POL_BORRAR, POL_RESUMEN, POL_CUADRO, " & _
'|             "POL_LAMINA, POL_EXCEL, POL_CSV, POL_MEMORIA, POL_INFORME  (-VBARUN <macro>).", 12
'|
'|    '----------------------------------------------------------- Pie
'|    Set btnGuardar = Me.Controls.Add("Forms.CommandButton.1")
'|    With btnGuardar: .Caption = "Guardar opciones": .Left = 300: .Top = 404: .Width = 120: .Height = 24: End With
'|    Set btnCerrar = Me.Controls.Add("Forms.CommandButton.1")
'|    With btnCerrar: .Caption = "Cerrar": .Left = 428: .Top = 404: .Width = 120: .Height = 24: End With
'|    Set lblEstado = Me.Controls.Add("Forms.Label.1")
'|    With lblEstado: .Left = 8: .Top = 408: .Width = 286: .Height = 30: .Font.Size = 8: .ForeColor = RGB(51, 65, 85): End With
'|    lblEstado.Caption = BR_EMPRESA & " - " & BR_AUTOR
'|
'|    mCargando = False
'|    ActualizarVista
'|End Sub
'|
'|'=====================================================================================
'|'  Fábricas de controles
'|'=====================================================================================
'|Private Sub Seccion(pg As MSForms.Page, ByVal texto As String, ByVal y As Single)
'|    Dim l As MSForms.Label
'|    Set l = pg.Controls.Add("Forms.Label.1")
'|    l.Caption = texto: l.Left = 6: l.Top = y: l.Width = 530: l.Height = 16
'|    l.Font.Bold = True: l.ForeColor = RGB(255, 255, 255): l.BackColor = RGB(0, 84, 166)
'|End Sub
'|
'|Private Sub Nota(pg As MSForms.Page, ByVal texto As String, ByVal y As Single)
'|    Dim l As MSForms.Label
'|    Set l = pg.Controls.Add("Forms.Label.1")
'|    l.Caption = texto: l.Left = 12: l.Top = y: l.Width = 520: l.Height = 330 - y + 40
'|    l.WordWrap = True: l.Font.Size = 8: l.ForeColor = RGB(71, 85, 105)
'|End Sub
'|
'|Private Function Etiqueta(pg As MSForms.Page, ByVal texto As String, ByVal y As Single) As MSForms.Label
'|    Dim l As MSForms.Label
'|    Set l = pg.Controls.Add("Forms.Label.1")
'|    l.Caption = texto: l.Left = 12: l.Top = y + 2: l.Width = 168: l.Height = 14
'|    Set Etiqueta = l
'|End Function
'|
'|Private Function Texto(pg As MSForms.Page, ByVal rotulo As String, ByVal y As Single, ByVal valor As String, _
'|                       Optional ByVal ancho As Single = 200) As MSForms.TextBox
'|    Dim t As MSForms.TextBox
'|    Etiqueta pg, rotulo, y
'|    Set t = pg.Controls.Add("Forms.TextBox.1")
'|    t.Left = 184: t.Top = y: t.Width = ancho: t.Height = 18: t.Text = valor
'|    Set Texto = t
'|End Function
'|
'|Private Function Combo(pg As MSForms.Page, ByVal rotulo As String, ByVal y As Single, ByVal lista As Variant, _
'|                       ByVal indice As Long, Optional ByVal ancho As Single = 300) As MSForms.ComboBox
'|    Dim c As MSForms.ComboBox, i As Long
'|    Etiqueta pg, rotulo, y
'|    Set c = pg.Controls.Add("Forms.ComboBox.1")
'|    c.Left = 184: c.Top = y: c.Width = ancho: c.Height = 18: c.Style = fmStyleDropDownList
'|    For i = LBound(lista) To UBound(lista)
'|        c.AddItem lista(i)
'|    Next i
'|    If indice < 0 Or indice >= c.ListCount Then indice = 0
'|    If c.ListCount > 0 Then c.ListIndex = indice
'|    Set Combo = c
'|End Function
'|
'|Private Function Check(pg As MSForms.Page, ByVal texto As String, ByVal x As Single, ByVal y As Single, ByVal valor As Boolean) As MSForms.CheckBox
'|    Dim c As MSForms.CheckBox
'|    Set c = pg.Controls.Add("Forms.CheckBox.1")
'|    c.Caption = texto: c.Left = x: c.Top = y: c.Width = 260: c.Height = 18: c.Value = valor
'|    Set Check = c
'|End Function
'|
'|Private Function Boton(pg As MSForms.Page, ByVal texto As String, ByVal x As Single, ByVal y As Single, ByVal ancho As Single) As MSForms.CommandButton
'|    Dim b As MSForms.CommandButton
'|    Set b = pg.Controls.Add("Forms.CommandButton.1")
'|    b.Caption = texto: b.Left = x: b.Top = y: b.Width = ancho: b.Height = 26
'|    b.BackColor = RGB(0, 84, 166): b.ForeColor = RGB(255, 255, 255): b.Font.Bold = True
'|    Set Boton = b
'|End Function
'|
'|'=====================================================================================
'|'  Controles -> configuración
'|'=====================================================================================
'|Private Sub LeerControles()
'|    With gCfg
'|        .NombrePol = txtNombre.Text
'|        .Prefijo = txtPrefijo.Text
'|        .Escala = Val(txtEscala.Text): If .Escala <= 0 Then .Escala = 1000
'|        .AltTxtMM = Val(Replace(txtAlt.Text, ",", ".")): If .AltTxtMM <= 0 Then .AltTxtMM = 2.5
'|        .DecSeg = Choose(cboDecSeg.ListIndex + 1, -1, 0, 2)
'|        .ZonaUTM = CInt(Val(txtZona.Text))
'|        .Sur = chkSur.Value
'|        .DibAng = chkAng.Value: .DibTramo = chkTramo.Value: .DibVert = chkVert.Value
'|        .DibResumen = chkRes.Value: .ColorearPolilinea = chkColor.Value: .VistaPrevia = chkPreview.Value
'|        .EstAng = cboAng.ListIndex + 1
'|        .EstTramo = cboTramo.ListIndex + 1
'|        .EstVert = cboVert.ListIndex + 1
'|        .InfoTramo = txtInfo.Text
'|        .EstResumen = cboRes.ListIndex + 1
'|        .EstTabla = cboTab.ListIndex + 1
'|        .ProfZanja = Val(Replace(txtProf.Text, ",", "."))
'|        .EstMembrete = cboMbt.ListIndex + 1
'|        .Formato = cboFmt.ListIndex + 1
'|        .Horizontal = chkHoriz.Value
'|        .Proyecto = txtProyecto.Text: .Propietario = txtPropietario.Text: .Ubicacion = txtUbicacion.Text
'|        .Distrito = txtDistrito.Text: .Provincia = txtProvincia.Text: .Departamento = txtDepto.Text
'|        .Profesional = txtProfesional.Text: .Revisor = txtRevisor.Text: .Clave = txtClave.Text: .Lamina = txtLamina.Text
'|        .EstMemoria = cboMem.ListIndex + 1
'|        .EstInforme = cboInf.ListIndex + 1
'|        .MetodoComp = cboCmp.ListIndex + 1
'|        .TemaExcel = cboXls.ListIndex + 1
'|        .CarpetaSalida = txtCarpeta.Text
'|    End With
'|End Sub
'|
'|'Vista previa lógica: texto descriptivo + muestras de color del estilo
'|Private Sub ActualizarVista()
'|    Dim a As TEstiloAngulo, t As TEstiloTramo, v As TEstiloVertice
'|    If mCargando Then Exit Sub
'|    LeerControles
'|    a = EstiloAngulo(gCfg.EstAng): t = EstiloTramo(gCfg.EstTramo): v = EstiloVertice(gCfg.EstVert)
'|    Muestra 1, "Nodo", a.NodoRGB, RGB(255, 255, 255)
'|    If a.SectorHatch Then Muestra 2, "Sector", a.SectorRGB, RGB(255, 255, 255) Else Muestra 2, "Sin sombra", RGB(0, 0, 0), RGB(200, 200, 200)
'|    Muestra 3, "Arco", RGB(0, 0, 0), RGBDeACI(a.ArcoACI)
'|    Muestra 4, DMS(94.578631, DecSegEfectivo(a.DecSeg), Chr$(176)), RGB(0, 0, 0), RGBDeACI(a.TextoACI)
'|    Muestra 5, "L=28.57m", RGB(0, 0, 0), RGBDeACI(t.TextoACI)
'|    Muestra 6, IIf(Len(v.Prefijo) > 0, v.Prefijo, gCfg.Prefijo) & "1", RGB(0, 0, 0), RGBDeACI(v.EtiqACI)
'|    lblVista.Caption = DescribirEstilos()
'|    lblColumnas.Caption = "Columnas: " & Replace(EstiloTabla(gCfg.EstTabla).Claves, ",", "  |  ")
'|End Sub
'|
'|Private Sub Muestra(ByVal i As Long, ByVal texto As String, ByVal fondo As Long, ByVal letra As Long)
'|    sw(i).Caption = texto: sw(i).BackColor = fondo: sw(i).ForeColor = letra
'|End Sub
'|
'|Private Sub CambioDeEstilo()
'|    If mCargando Then Exit Sub
'|    ActualizarVista
'|    If chkPreview.Value And Len(gUltimaPoligonal) > 0 Then
'|        On Error Resume Next
'|        POL_REAPLICAR
'|        Estado "Vista previa aplicada a la última poligonal."
'|    End If
'|End Sub
'|
'|Private Sub cboAng_Change(): CambioDeEstilo: End Sub
'|Private Sub cboTramo_Change(): CambioDeEstilo: End Sub
'|Private Sub cboVert_Change(): CambioDeEstilo: End Sub
'|Private Sub cboRes_Change(): CambioDeEstilo: End Sub
'|Private Sub cboTab_Change(): ActualizarVista: End Sub
'|Private Sub cboDecSeg_Change(): CambioDeEstilo: End Sub
'|Private Sub chkPreview_Click(): ActualizarVista: End Sub
'|
'|'=====================================================================================
'|'  Acciones (el formulario se oculta mientras se selecciona en pantalla)
'|'=====================================================================================
'|Private Sub Ejecutar(ByVal accion As String)
'|    LeerControles
'|    GuardarConfig
'|    Me.Hide
'|    On Error GoTo ErrH
'|    Select Case accion
'|        Case "DIBUJAR": POL_DIBUJAR
'|        Case "REAPLICAR": POL_REAPLICAR
'|        Case "BORRAR": POL_BORRAR
'|        Case "RESUMEN": POL_RESUMEN
'|        Case "CUADRO": POL_CUADRO
'|        Case "LAMINA": POL_LAMINA
'|        Case "MEMORIA": POL_MEMORIA
'|        Case "INFORME": POL_INFORME
'|        Case "EXCEL": POL_EXCEL
'|        Case "CSV": POL_CSV
'|    End Select
'|    Estado gUltimoMensaje
'|    Me.Show vbModeless
'|    Exit Sub
'|ErrH:
'|    Estado "Error: " & Err.Description
'|    Me.Show vbModeless
'|End Sub
'|
'|Private Sub Estado(ByVal s As String)
'|    lblEstado.Caption = s
'|End Sub
'|
'|Private Sub btnDibujar_Click(): Ejecutar "DIBUJAR": End Sub
'|Private Sub btnReaplicar_Click(): Ejecutar "REAPLICAR": End Sub
'|Private Sub btnBorrar_Click(): Ejecutar "BORRAR": End Sub
'|Private Sub btnResumen_Click(): Ejecutar "RESUMEN": End Sub
'|Private Sub btnCuadro_Click(): Ejecutar "CUADRO": End Sub
'|Private Sub btnLamina_Click(): Ejecutar "LAMINA": End Sub
'|Private Sub btnMemoria_Click(): Ejecutar "MEMORIA": End Sub
'|Private Sub btnInforme_Click(): Ejecutar "INFORME": End Sub
'|Private Sub btnExcel_Click(): Ejecutar "EXCEL": End Sub
'|Private Sub btnCsv_Click(): Ejecutar "CSV": End Sub
'|
'|'=====================================================================================
'|'  Pestaña Personalizar estilo
'|'=====================================================================================
'|Private Function CompActual() As String
'|    CompActual = Choose(cboPComp.ListIndex + 1, "ANG", "TRAMO", "VERT", "TAB", "WORD")
'|End Function
'|
'|Private Function IdActual() As Long
'|    If CompActual() = "TAB" Then IdActual = 0 Else IdActual = cboPEst.ListIndex + 1
'|End Function
'|
'|Private Sub LlenarEstilosP()
'|    Dim lista As Variant, i As Long
'|    cboPEst.Clear
'|    Select Case CompActual()
'|        Case "ANG": lista = ListaEstilos("ANG")
'|        Case "TRAMO": lista = ListaEstilos("TRAMO")
'|        Case "VERT": lista = ListaEstilos("VERT")
'|        Case "WORD": lista = ListaEstilos("WORD")
'|        Case Else: lista = Array("Todos los cuadros")
'|    End Select
'|    For i = LBound(lista) To UBound(lista)
'|        cboPEst.AddItem lista(i)
'|    Next i
'|    If cboPEst.ListCount > 0 Then cboPEst.ListIndex = 0
'|End Sub
'|
'|Private Sub LlenarCampos()
'|    Dim i As Long, partes() As String, sel As Long
'|    If cboPEst Is Nothing Or lstCampos Is Nothing Then Exit Sub
'|    sel = lstCampos.ListIndex
'|    mCampos = CamposEstilo(CompActual())
'|    lstCampos.Clear
'|    For i = LBound(mCampos) To UBound(mCampos)
'|        partes = Split(mCampos(i), "|")
'|        lstCampos.AddItem partes(2)
'|        lstCampos.List(lstCampos.ListCount - 1, 1) = ValorCampo(CompActual(), IdActual(), partes(0))
'|    Next i
'|    If sel >= 0 And sel < lstCampos.ListCount Then lstCampos.ListIndex = sel
'|End Sub
'|
'|Private Sub cboPComp_Change()
'|    If mCargando Then Exit Sub
'|    LlenarEstilosP
'|    LlenarCampos
'|End Sub
'|
'|Private Sub cboPEst_Change()
'|    If mCargando Then Exit Sub
'|    LlenarCampos
'|End Sub
'|
'|Private Sub lstCampos_Click()
'|    Dim partes() As String, ops As Variant, i As Long, v As String
'|    If lstCampos.ListIndex < 0 Then Exit Sub
'|    partes = Split(mCampos(lstCampos.ListIndex), "|")
'|    v = lstCampos.List(lstCampos.ListIndex, 1)
'|    lblDesc.Caption = partes(2) & "   [" & partes(0) & "]"
'|    txtValor.Text = v
'|    ops = OpcionesCampo(partes(1))
'|    cboValor.Clear
'|    If UBound(ops) >= 0 Then
'|        For i = LBound(ops) To UBound(ops)
'|            cboValor.AddItem ops(i)
'|            If ops(i) = v Then cboValor.ListIndex = cboValor.ListCount - 1
'|        Next i
'|        cboValor.Visible = True
'|    Else
'|        cboValor.Visible = False
'|    End If
'|End Sub
'|
'|Private Sub cboValor_Change()
'|    If cboValor.ListIndex >= 0 Then txtValor.Text = cboValor.Text
'|End Sub
'|
'|Private Sub btnPGuardar_Click()
'|    Dim partes() As String
'|    If lstCampos.ListIndex < 0 Then Estado "Elija un campo de la lista.": Exit Sub
'|    partes = Split(mCampos(lstCampos.ListIndex), "|")
'|    If GuardarCampoTexto(CompActual(), IdActual(), partes(0), partes(1), txtValor.Text) Then
'|        Estado "Guardado: " & partes(2) & " = " & txtValor.Text
'|        RefrescarTrasCambio
'|    Else
'|        Estado "Valor no válido para " & partes(2) & "."
'|    End If
'|End Sub
'|
'|Private Sub btnPRestablecer_Click()
'|    RestablecerEstilo CompActual(), IdActual()
'|    Estado "Estilo restablecido a los valores de fábrica."
'|    RefrescarTrasCambio
'|End Sub
'|
'|Private Sub btnPTodos_Click()
'|    If MsgBox("¿Restablecer TODOS los estilos personalizados?", vbYesNo + vbQuestion, BR_APP) <> vbYes Then Exit Sub
'|    RestablecerTodosLosEstilos
'|    Estado "Todos los estilos volvieron a los valores de fábrica."
'|    RefrescarTrasCambio
'|End Sub
'|
'|Private Function ArchivoEstilos() As String
'|    ArchivoEstilos = InputBox("Archivo de estilos:", BR_APP, AsegurarBiblioteca() & "\Estilos\estilos_personalizados.txt")
'|End Function
'|
'|Private Sub btnPExportar_Click()
'|    Dim f As String
'|    f = ArchivoEstilos(): If Len(f) = 0 Then Exit Sub
'|    On Error GoTo ErrH
'|    Estado ExportarEstilos(f) & " valores exportados a " & f
'|    Exit Sub
'|ErrH:
'|    Estado "No se pudo exportar: " & Err.Description
'|End Sub
'|
'|Private Sub btnPImportar_Click()
'|    Dim f As String
'|    f = ArchivoEstilos(): If Len(f) = 0 Then Exit Sub
'|    On Error GoTo ErrH
'|    Estado ImportarEstilos(f) & " valores importados."
'|    RefrescarTrasCambio
'|    Exit Sub
'|ErrH:
'|    Estado "No se pudo importar: " & Err.Description
'|End Sub
'|
'|'Actualiza listas, muestras y (si la vista previa está activa) la última poligonal
'|Private Sub RefrescarTrasCambio()
'|    Dim iA As Long, iT As Long, iV As Long, iP As Long
'|    mCargando = True
'|    iA = cboAng.ListIndex: iT = cboTramo.ListIndex: iV = cboVert.ListIndex: iP = cboPEst.ListIndex
'|    RellenarCombo cboAng, ListaEstilos("ANG"), iA
'|    RellenarCombo cboTramo, ListaEstilos("TRAMO"), iT
'|    RellenarCombo cboVert, ListaEstilos("VERT"), iV
'|    LlenarEstilosP
'|    If iP >= 0 And iP < cboPEst.ListCount Then cboPEst.ListIndex = iP
'|    mCargando = False
'|    LlenarCampos
'|    CambioDeEstilo
'|End Sub
'|
'|Private Sub RellenarCombo(c As MSForms.ComboBox, ByVal lista As Variant, ByVal indice As Long)
'|    Dim i As Long
'|    c.Clear
'|    For i = LBound(lista) To UBound(lista)
'|        c.AddItem lista(i)
'|    Next i
'|    If indice >= 0 And indice < c.ListCount Then c.ListIndex = indice
'|End Sub
'|
'|Private Sub btnGuardar_Click()
'|    LeerControles
'|    GuardarConfig
'|    Estado "Opciones guardadas."
'|End Sub
'|
'|Private Sub btnCerrar_Click()
'|    LeerControles
'|    GuardarConfig
'|    Unload Me
'|End Sub
'#FORM_FIN

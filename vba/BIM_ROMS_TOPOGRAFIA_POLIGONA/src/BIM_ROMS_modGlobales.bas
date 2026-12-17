Attribute VB_Name = "BIM_ROMS_modGlobales"
'=====================================================================================
'   BIM_ROMS_TOPOGRAFIA_POLIGONA  -  modGlobales
'   Constantes, tipos de datos, configuración, capas, estilos de texto, colores,
'   formatos numéricos (DMS, rumbo) y etiquetado XData de las anotaciones.
'
'   Autor : Ing. Ronald Octavio Muro Sandoval - CIP 292149
'   Tel.  : 906490045  |  ronald415730@gmail.com
'   (c) 2026 BIM_ROMS. Todos los derechos reservados.
'=====================================================================================
Option Explicit

'------------------------------ Licencia (opcional) ---------------------------------
' Ponga 1 si el proyecto incluye el módulo 00_Licencia\BIM_ROMS_Licencia.bas y ajuste
' en LicenciaOK el nombre de su función de validación. Nunca escriba la clave aquí.
#Const CON_LICENCIA = 0

'------------------------------ Firma ----------------------------------------------
Public Const BR_EMPRESA As String = "BIM_ROMS"
Public Const BR_APP As String = "BIM_ROMS_TOPOGRAFIA_POLIGONA"
Public Const BR_AUTOR As String = "Ing. Ronald Octavio Muro Sandoval"
Public Const BR_CIP As String = "CIP 292149"
Public Const BR_TEL As String = "906490045"
Public Const BR_CORREO As String = "ronald415730@gmail.com"
Public Const BR_VERSION As String = "2.0.0"
Public Const BR_ANIO As String = "2026"

'------------------------------ Constantes -----------------------------------------
Public Const BR_XDATA As String = "BIM_ROMS_POL"        ' aplicación registrada para XData
Public Const BR_PI As Double = 3.14159265358979
Public Const REG_SECCION As String = "POLIGONA"         ' HKCU\Software\VB and VBA Program Settings\BIM_ROMS\POLIGONA

' Capas (una por componente). El color de cada entidad lo pone el estilo elegido.
Public Const CAPA_NODO As String = "BR-POL-VERTICE"
Public Const CAPA_ETIQ As String = "BR-POL-VERTICE-TXT"
Public Const CAPA_ANG As String = "BR-POL-ANGULO"
Public Const CAPA_ANG_HATCH As String = "BR-POL-ANGULO-SOMBRA"
Public Const CAPA_TRAMO As String = "BR-POL-TRAMO-TXT"
Public Const CAPA_LEADER As String = "BR-POL-DIRECTRIZ"
Public Const CAPA_RESUMEN As String = "BR-POL-RESUMEN"
Public Const CAPA_CUADRO As String = "BR-POL-CUADRO"
Public Const CAPA_MEMBRETE As String = "BR-POL-MEMBRETE"
Public Const CAPA_VIEWPORT As String = "BR-POL-VIEWPORT"

' Estilos de texto
Public Const TXT_ROMANS As String = "BR_ROMANS"
Public Const TXT_ARIAL As String = "BR_ARIAL"
Public Const TXT_ARIAL_BLACK As String = "BR_ARIAL_BLACK"

'------------------------------ Tipos de datos -------------------------------------
Public Type TVertice
    Nombre As String
    E As Double
    N As Double
    Z As Double
    AngInt As Double          ' ángulo interno (grados decimales)
    Deflexion As Double       ' 180 - ángulo (con signo), útil en ejes y curvas
    Colindante As String
    Obs As String
End Type

Public Type TLado
    I As Long                 ' vértice inicial (1..NumV)
    J As Long                 ' vértice final
    Dist As Double            ' distancia horizontal (cuerda)
    DistInc As Double         ' distancia inclinada
    Az As Double              ' azimut (grados decimales)
    DZ As Double              ' desnivel
    Pend As Double            ' pendiente (%)
    Bulge As Double           ' bulge de la polilínea (0 = recta)
    Radio As Double
    Delta As Double           ' ángulo central de la curva (grados)
    Longitud As Double        ' longitud real (arco o recta)
End Type

Public Type TPoligonal
    Handle As String
    Nombre As String
    NumV As Long
    NumL As Long
    V() As TVertice           ' 1..NumV
    L() As TLado              ' 1..NumL
    Cerrada As Boolean
    Area As Double            ' m²
    Perimetro As Double       ' m (longitud real)
    CE As Double              ' centroide Este
    CN As Double              ' centroide Norte
    ZProm As Double
    Sentido As Integer        ' 1 = antihorario, -1 = horario
    TieneCurvas As Boolean
End Type

Public Type TConfig
    Escala As Double          ' 1:Escala (500, 1000, 2000...)
    AltTxtMM As Double        ' altura base del texto en el papel (mm)
    DecSeg As Integer         ' -1 = según estilo, 0 o 2 decimales en segundos
    Prefijo As String         ' V, P, PI...
    NombrePol As String
    ZonaUTM As Integer
    Sur As Boolean
    EstAng As Long
    EstTramo As Long
    EstVert As Long
    EstResumen As Long
    EstTabla As Long
    EstMembrete As Long
    EstMemoria As Long
    EstInforme As Long
    TemaExcel As Long
    Formato As Long           ' 1=A1 2=A2 3=A3 4=A4
    Horizontal As Boolean
    MetodoComp As Long
    InfoTramo As String       ' 2da línea del estilo tubería (DN 200mm - PVC)
    ProfZanja As Double       ' cota de fondo = cota terreno - profundidad
    DibAng As Boolean
    DibTramo As Boolean
    DibVert As Boolean
    DibResumen As Boolean
    ColorearPolilinea As Boolean
    VistaPrevia As Boolean
    Proyecto As String
    Propietario As String
    Ubicacion As String
    Distrito As String
    Provincia As String
    Departamento As String
    Profesional As String
    Revisor As String
    Clave As String
    Lamina As String
    CarpetaSalida As String
End Type

Public gCfg As TConfig
Public gUltimaPoligonal As String     ' handle de la última poligonal procesada
Public gUltimoMensaje As String
Private mCfgCargada As Boolean

'=====================================================================================
'  Licencia
'=====================================================================================
Public Function LicenciaOK() As Boolean
#If CON_LICENCIA = 1 Then
    LicenciaOK = BIM_ROMS_Licencia.LicenciaValida()
#Else
    LicenciaOK = True
#End If
End Function

'=====================================================================================
'  Configuración (registro de Windows)
'=====================================================================================
Public Sub CargarConfig()
    With gCfg
        .Escala = Val(GetSetting(BR_EMPRESA, REG_SECCION, "Escala", "1000"))
        .AltTxtMM = Val(GetSetting(BR_EMPRESA, REG_SECCION, "AltTxtMM", "2.5"))
        .DecSeg = CInt(Val(GetSetting(BR_EMPRESA, REG_SECCION, "DecSeg", "-1")))
        .Prefijo = GetSetting(BR_EMPRESA, REG_SECCION, "Prefijo", "V")
        .NombrePol = GetSetting(BR_EMPRESA, REG_SECCION, "NombrePol", "POLIGONAL 01")
        .ZonaUTM = CInt(Val(GetSetting(BR_EMPRESA, REG_SECCION, "ZonaUTM", "18")))
        .Sur = (GetSetting(BR_EMPRESA, REG_SECCION, "Sur", "1") = "1")
        .EstAng = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "EstAng", "1")))
        .EstTramo = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "EstTramo", "2")))
        .EstVert = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "EstVert", "1")))
        .EstResumen = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "EstResumen", "2")))
        .EstTabla = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "EstTabla", "1")))
        .EstMembrete = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "EstMembrete", "1")))
        .EstMemoria = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "EstMemoria", "1")))
        .EstInforme = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "EstInforme", "1")))
        .TemaExcel = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "TemaExcel", "1")))
        .Formato = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "Formato", "3")))
        .Horizontal = (GetSetting(BR_EMPRESA, REG_SECCION, "Horizontal", "1") = "1")
        .MetodoComp = CLng(Val(GetSetting(BR_EMPRESA, REG_SECCION, "MetodoComp", "1")))
        .InfoTramo = GetSetting(BR_EMPRESA, REG_SECCION, "InfoTramo", "DN 200mm - PVC")
        .ProfZanja = Val(GetSetting(BR_EMPRESA, REG_SECCION, "ProfZanja", "1.20"))
        .DibAng = (GetSetting(BR_EMPRESA, REG_SECCION, "DibAng", "1") = "1")
        .DibTramo = (GetSetting(BR_EMPRESA, REG_SECCION, "DibTramo", "1") = "1")
        .DibVert = (GetSetting(BR_EMPRESA, REG_SECCION, "DibVert", "1") = "1")
        .DibResumen = (GetSetting(BR_EMPRESA, REG_SECCION, "DibResumen", "1") = "1")
        .ColorearPolilinea = (GetSetting(BR_EMPRESA, REG_SECCION, "ColorearPolilinea", "1") = "1")
        .VistaPrevia = (GetSetting(BR_EMPRESA, REG_SECCION, "VistaPrevia", "0") = "1")
        .Proyecto = GetSetting(BR_EMPRESA, REG_SECCION, "Proyecto", "LEVANTAMIENTO TOPOGRÁFICO")
        .Propietario = GetSetting(BR_EMPRESA, REG_SECCION, "Propietario", "")
        .Ubicacion = GetSetting(BR_EMPRESA, REG_SECCION, "Ubicacion", "")
        .Distrito = GetSetting(BR_EMPRESA, REG_SECCION, "Distrito", "")
        .Provincia = GetSetting(BR_EMPRESA, REG_SECCION, "Provincia", "")
        .Departamento = GetSetting(BR_EMPRESA, REG_SECCION, "Departamento", "")
        .Profesional = GetSetting(BR_EMPRESA, REG_SECCION, "Profesional", BR_AUTOR & " - " & BR_CIP)
        .Revisor = GetSetting(BR_EMPRESA, REG_SECCION, "Revisor", "")
        .Clave = GetSetting(BR_EMPRESA, REG_SECCION, "Clave", "PT-01")
        .Lamina = GetSetting(BR_EMPRESA, REG_SECCION, "Lamina", "01")
        .CarpetaSalida = GetSetting(BR_EMPRESA, REG_SECCION, "CarpetaSalida", "")
        If .Escala <= 0 Then .Escala = 1000
        If .AltTxtMM <= 0 Then .AltTxtMM = 2.5
        If .ZonaUTM < 1 Or .ZonaUTM > 60 Then .ZonaUTM = 18
    End With
    mCfgCargada = True
End Sub

Public Sub GuardarConfig()
    With gCfg
        SaveSetting BR_EMPRESA, REG_SECCION, "Escala", CStr(.Escala)
        SaveSetting BR_EMPRESA, REG_SECCION, "AltTxtMM", Replace(CStr(.AltTxtMM), ",", ".")
        SaveSetting BR_EMPRESA, REG_SECCION, "DecSeg", CStr(.DecSeg)
        SaveSetting BR_EMPRESA, REG_SECCION, "Prefijo", .Prefijo
        SaveSetting BR_EMPRESA, REG_SECCION, "NombrePol", .NombrePol
        SaveSetting BR_EMPRESA, REG_SECCION, "ZonaUTM", CStr(.ZonaUTM)
        SaveSetting BR_EMPRESA, REG_SECCION, "Sur", IIf(.Sur, "1", "0")
        SaveSetting BR_EMPRESA, REG_SECCION, "EstAng", CStr(.EstAng)
        SaveSetting BR_EMPRESA, REG_SECCION, "EstTramo", CStr(.EstTramo)
        SaveSetting BR_EMPRESA, REG_SECCION, "EstVert", CStr(.EstVert)
        SaveSetting BR_EMPRESA, REG_SECCION, "EstResumen", CStr(.EstResumen)
        SaveSetting BR_EMPRESA, REG_SECCION, "EstTabla", CStr(.EstTabla)
        SaveSetting BR_EMPRESA, REG_SECCION, "EstMembrete", CStr(.EstMembrete)
        SaveSetting BR_EMPRESA, REG_SECCION, "EstMemoria", CStr(.EstMemoria)
        SaveSetting BR_EMPRESA, REG_SECCION, "EstInforme", CStr(.EstInforme)
        SaveSetting BR_EMPRESA, REG_SECCION, "TemaExcel", CStr(.TemaExcel)
        SaveSetting BR_EMPRESA, REG_SECCION, "Formato", CStr(.Formato)
        SaveSetting BR_EMPRESA, REG_SECCION, "Horizontal", IIf(.Horizontal, "1", "0")
        SaveSetting BR_EMPRESA, REG_SECCION, "MetodoComp", CStr(.MetodoComp)
        SaveSetting BR_EMPRESA, REG_SECCION, "InfoTramo", .InfoTramo
        SaveSetting BR_EMPRESA, REG_SECCION, "ProfZanja", Replace(CStr(.ProfZanja), ",", ".")
        SaveSetting BR_EMPRESA, REG_SECCION, "DibAng", IIf(.DibAng, "1", "0")
        SaveSetting BR_EMPRESA, REG_SECCION, "DibTramo", IIf(.DibTramo, "1", "0")
        SaveSetting BR_EMPRESA, REG_SECCION, "DibVert", IIf(.DibVert, "1", "0")
        SaveSetting BR_EMPRESA, REG_SECCION, "DibResumen", IIf(.DibResumen, "1", "0")
        SaveSetting BR_EMPRESA, REG_SECCION, "ColorearPolilinea", IIf(.ColorearPolilinea, "1", "0")
        SaveSetting BR_EMPRESA, REG_SECCION, "VistaPrevia", IIf(.VistaPrevia, "1", "0")
        SaveSetting BR_EMPRESA, REG_SECCION, "Proyecto", .Proyecto
        SaveSetting BR_EMPRESA, REG_SECCION, "Propietario", .Propietario
        SaveSetting BR_EMPRESA, REG_SECCION, "Ubicacion", .Ubicacion
        SaveSetting BR_EMPRESA, REG_SECCION, "Distrito", .Distrito
        SaveSetting BR_EMPRESA, REG_SECCION, "Provincia", .Provincia
        SaveSetting BR_EMPRESA, REG_SECCION, "Departamento", .Departamento
        SaveSetting BR_EMPRESA, REG_SECCION, "Profesional", .Profesional
        SaveSetting BR_EMPRESA, REG_SECCION, "Revisor", .Revisor
        SaveSetting BR_EMPRESA, REG_SECCION, "Clave", .Clave
        SaveSetting BR_EMPRESA, REG_SECCION, "Lamina", .Lamina
        SaveSetting BR_EMPRESA, REG_SECCION, "CarpetaSalida", .CarpetaSalida
    End With
End Sub

Public Sub AsegurarConfig()
    If Not mCfgCargada Then CargarConfig
End Sub

'=====================================================================================
'  Mensajes
'=====================================================================================
Public Sub Msg(ByVal texto As String)
    gUltimoMensaje = texto
    On Error Resume Next
    ThisDrawing.Utility.Prompt vbLf & "[" & BR_EMPRESA & "] " & texto
End Sub

Public Sub Banner()
    Msg "======================================================================"
    Msg BR_APP & "  v" & BR_VERSION
    Msg BR_AUTOR & " - " & BR_CIP & "  |  Tel. " & BR_TEL & "  |  " & BR_CORREO
    Msg "(c) " & BR_ANIO & " " & BR_EMPRESA & ". Todos los derechos reservados."
    Msg "======================================================================"
End Sub

'=====================================================================================
'  Puntos y escala
'=====================================================================================
Public Function Pt(ByVal x As Double, ByVal y As Double, Optional ByVal z As Double = 0#) As Variant
    Dim p(0 To 2) As Double
    p(0) = x: p(1) = y: p(2) = z
    Pt = p
End Function

Public Function Polar(ByVal x As Double, ByVal y As Double, ByVal ang As Double, ByVal dist As Double) As Variant
    Polar = Pt(x + dist * Cos(ang), y + dist * Sin(ang))
End Function

'Convierte milímetros de papel a unidades del modelo (metros) según la escala
Public Function MM(ByVal milimetros As Double) As Double
    AsegurarConfig
    MM = milimetros * gCfg.Escala / 1000#
End Function

Public Function Atan2(ByVal y As Double, ByVal x As Double) As Double
    If x > 0 Then
        Atan2 = Atn(y / x)
    ElseIf x < 0 Then
        If y >= 0 Then Atan2 = Atn(y / x) + BR_PI Else Atan2 = Atn(y / x) - BR_PI
    Else
        If y > 0 Then
            Atan2 = BR_PI / 2
        ElseIf y < 0 Then
            Atan2 = -BR_PI / 2
        Else
            Atan2 = 0
        End If
    End If
End Function

Public Function Norm2Pi(ByVal a As Double) As Double
    Do While a < 0: a = a + 2 * BR_PI: Loop
    Do While a >= 2 * BR_PI: a = a - 2 * BR_PI: Loop
    Norm2Pi = a
End Function

Public Function Rad(ByVal g As Double) As Double
    Rad = g * BR_PI / 180#
End Function

Public Function Grad(ByVal r As Double) As Double
    Grad = r * 180# / BR_PI
End Function

'Ángulo de lectura para textos alineados (nunca de cabeza)
Public Function AnguloLegible(ByVal a As Double) As Double
    a = Norm2Pi(a)
    If a > BR_PI / 2 + 0.000001 And a <= 3 * BR_PI / 2 + 0.000001 Then a = a - BR_PI
    AnguloLegible = Norm2Pi(a)
End Function

'=====================================================================================
'  Formatos numéricos  (precisión: 0.000 m, 0.0000 ha)
'=====================================================================================
'Número con punto decimal fijo, independiente de la configuración regional
Public Function Fmt(ByVal v As Double, Optional ByVal dec As Integer = 3) As String
    Dim s As String
    If dec <= 0 Then
        s = Format$(v, "0")
    Else
        s = Format$(v, "0." & String$(dec, "0"))
    End If
    Fmt = Replace(s, ",", ".")
End Function

'Número con separador de miles (para coordenadas y áreas en cuadros)
Public Function FmtMiles(ByVal v As Double, Optional ByVal dec As Integer = 3) As String
    Dim s As String
    s = Format$(Abs(v), "#,##0." & String$(dec, "0"))
    ' Format usa la configuración regional: normalizamos a 1,234.567
    If InStr(Format$(1.5, "0.0"), ",") > 0 Then
        s = Replace(s, ".", "|")
        s = Replace(s, ",", ".")
        s = Replace(s, "|", ",")
    End If
    If v < 0 Then s = "-" & s
    FmtMiles = s
End Function

'Grados decimales -> G°M'S"   (gradoSimb: "%%d" para AutoCAD, Chr(176) para Excel/Word)
Public Function DMS(ByVal grados As Double, Optional ByVal decSeg As Integer = 0, _
                    Optional ByVal gradoSimb As String = "%%d") As String
    Dim neg As Boolean, ts As Double, d As Long, m As Long, s As Double, f As Double
    neg = (grados < 0)
    f = 10 ^ decSeg
    ts = Int(Abs(grados) * 3600# * f + 0.5) / f          ' segundos totales redondeados
    d = Int(ts / 3600#)
    m = Int((ts - d * 3600#) / 60#)
    s = ts - d * 3600# - m * 60#
    If s < 0 Then s = 0
    DMS = IIf(neg, "-", "") & d & gradoSimb & Format$(m, "00") & "'" & _
          IIf(decSeg > 0, Replace(Format$(s, "00." & String$(decSeg, "0")), ",", "."), Format$(s, "00")) & """"
End Function

'Azimut -> rumbo  (N 45°30'15" E)
Public Function Rumbo(ByVal az As Double, Optional ByVal decSeg As Integer = 0, _
                      Optional ByVal gradoSimb As String = "%%d") As String
    az = az - 360# * Int(az / 360#)
    If az <= 90 Then
        Rumbo = "N " & DMS(az, decSeg, gradoSimb) & " E"
    ElseIf az <= 180 Then
        Rumbo = "S " & DMS(180 - az, decSeg, gradoSimb) & " E"
    ElseIf az <= 270 Then
        Rumbo = "S " & DMS(az - 180, decSeg, gradoSimb) & " W"
    Else
        Rumbo = "N " & DMS(360 - az, decSeg, gradoSimb) & " W"
    End If
End Function

'Decimales de segundos efectivos: los del formulario o, si es -1, los del estilo
Public Function DecSegEfectivo(ByVal decEstilo As Integer) As Integer
    AsegurarConfig
    If gCfg.DecSeg < 0 Then DecSegEfectivo = decEstilo Else DecSegEfectivo = gCfg.DecSeg
End Function

'=====================================================================================
'  Capas, estilos de texto, tipos de línea y colores
'=====================================================================================
Public Function Capa(ByVal nombre As String, ByVal aci As Long, Optional ByVal imprimible As Boolean = True) As AcadLayer
    Dim c As AcadLayer
    On Error Resume Next
    Set c = ThisDrawing.Layers.Item(nombre)
    On Error GoTo 0
    If c Is Nothing Then
        Set c = ThisDrawing.Layers.Add(nombre)
        c.color = aci
    End If
    If Not imprimible Then c.Plottable = False
    Set Capa = c
End Function

Public Sub CrearCapasBase()
    Capa CAPA_NODO, 1
    Capa CAPA_ETIQ, 2
    Capa CAPA_ANG, 6
    Capa CAPA_ANG_HATCH, 5
    Capa CAPA_TRAMO, 3
    Capa CAPA_LEADER, 6
    Capa CAPA_RESUMEN, 2
    Capa CAPA_CUADRO, 7
    Capa CAPA_MEMBRETE, 7
    Capa CAPA_VIEWPORT, 8, False
End Sub

'Crea (si falta) el estilo de texto de una fuente del catálogo (ver modEstilos: 10 fuentes)
'y devuelve su nombre. Acepta el nombre de la fuente ("Arial", "ROMANS", "Segoe UI"...)
'o un estilo BIM_ROMS ya conocido (BR_ROMANS, BR_ARIAL, BR_ARIAL_BLACK).
Public Function EstiloTexto(ByVal nombre As String) As String
    Select Case nombre
        Case TXT_ROMANS: EstiloTexto = EstiloDeFuente("ROMANS")
        Case TXT_ARIAL: EstiloTexto = EstiloDeFuente("Arial")
        Case TXT_ARIAL_BLACK: EstiloTexto = EstiloDeFuente("Arial Black")
        Case Else: EstiloTexto = EstiloDeFuente(nombre)
    End Select
End Function

Public Sub CrearEstilosTexto()
    Dim i As Long
    For i = 1 To N_FUENTE
        EstiloDeFuente NombreFuente(i)
    Next i
End Sub

'Nombre del estilo de texto BIM_ROMS para una fuente; lo crea si falta
Public Function EstiloDeFuente(ByVal fuente As String) As String
    Dim nom As String, ts As AcadTextStyle, shx As String, ttf As String, w As Double
    nom = NombreEstiloTexto(fuente)
    On Error Resume Next
    Set ts = ThisDrawing.TextStyles.Item(nom)
    If ts Is Nothing Then
        Err.Clear
        Set ts = ThisDrawing.TextStyles.Add(nom)
        DatosFuente fuente, shx, ttf, w
        If Len(shx) > 0 Then
            ts.fontFile = shx
        Else
            ts.SetFont ttf, False, False, 0, 34
        End If
        ts.Width = w
    End If
    Err.Clear
    EstiloDeFuente = nom
End Function

Public Function CargarTipoLinea(ByVal nombre As String) As String
    Dim lt As AcadLineType
    On Error Resume Next
    Set lt = ThisDrawing.Linetypes.Item(nombre)
    If lt Is Nothing Then
        ThisDrawing.Linetypes.Load nombre, "acadiso.lin"
        If Err.Number <> 0 Then Err.Clear: ThisDrawing.Linetypes.Load nombre, "acad.lin"
        Set lt = ThisDrawing.Linetypes.Item(nombre)
    End If
    If lt Is Nothing Then CargarTipoLinea = "Continuous" Else CargarTipoLinea = nombre
End Function

'Objeto de color verdadero (AcadAcCmColor) con un RGB
Public Function NuevoColor(ByVal rgbColor As Long) As AcadAcCmColor
    Dim c As AcadAcCmColor, ver As String, tmp As AcadPoint
    On Error Resume Next
    ver = Left$(ThisDrawing.Application.Version, 2)
    Set c = ThisDrawing.Application.GetInterfaceObject("AutoCAD.AcCmColor." & ver)
    If c Is Nothing Then
        ' Respaldo: copia el color de una entidad temporal
        Set tmp = ThisDrawing.ModelSpace.AddPoint(Pt(0, 0))
        Set c = tmp.TrueColor
        tmp.Delete
    End If
    On Error GoTo 0
    c.SetRGB rgbColor And &HFF&, (rgbColor \ &H100&) And &HFF&, (rgbColor \ &H10000) And &HFF&
    Set NuevoColor = c
End Function

'Aplica un color RGB a cualquier entidad
Public Sub ColorRGB(ByVal ent As AcadEntity, ByVal rgbColor As Long)
    Dim c As AcadAcCmColor
    On Error Resume Next
    Set c = ent.TrueColor
    c.SetRGB rgbColor And &HFF&, (rgbColor \ &H100&) And &HFF&, (rgbColor \ &H10000) And &HFF&
    ent.TrueColor = c
End Sub

Public Sub Transparencia(ByVal ent As AcadEntity, ByVal porcentaje As Long)
    If porcentaje <= 0 Then Exit Sub
    On Error Resume Next
    ent.EntityTransparency = CStr(porcentaje)
End Sub

'=====================================================================================
'  Etiquetado XData: cada anotación guarda el handle de su poligonal y su componente
'  (DIB = dibujo de vértices/ángulos/tramos, RES = resumen, TAB = cuadro).
'=====================================================================================
Public Sub RegistrarApp()
    On Error Resume Next
    ThisDrawing.RegisteredApplications.Add BR_XDATA
End Sub

Public Sub Etiquetar(ByVal ent As AcadEntity, ByVal handlePol As String, ByVal componente As String)
    Dim t(0 To 2) As Integer, d(0 To 2) As Variant
    RegistrarApp
    t(0) = 1001: d(0) = BR_XDATA
    t(1) = 1000: d(1) = handlePol
    t(2) = 1000: d(2) = componente
    On Error Resume Next
    ent.SetXData t, d
End Sub

'Borra las anotaciones de una poligonal. componente vacío = todas.
Public Function BorrarAnotaciones(ByVal handlePol As String, Optional ByVal componente As String = "") As Long
    Dim ss As AcadSelectionSet, ft(0) As Integer, fd(0) As Variant
    Dim ent As AcadEntity, xt As Variant, xd As Variant, i As Long, lista As Collection
    Set ss = NuevoSS("BR_POL_BORRAR")
    ft(0) = 1001: fd(0) = BR_XDATA
    ss.Select acSelectionSetAll, , , ft, fd
    Set lista = New Collection
    For Each ent In ss
        ent.GetXData BR_XDATA, xt, xd
        If Not IsEmpty(xd) Then
            If UBound(xd) >= 2 Then
                If xd(1) = handlePol And (componente = "" Or xd(2) = componente) Then lista.Add ent
            End If
        End If
    Next ent
    ss.Delete
    On Error Resume Next
    For i = 1 To lista.Count
        lista(i).Delete
    Next i
    BorrarAnotaciones = lista.Count
End Function

Public Function NuevoSS(ByVal nombre As String) As AcadSelectionSet
    On Error Resume Next
    ThisDrawing.SelectionSets.Item(nombre).Delete
    On Error GoTo 0
    Set NuevoSS = ThisDrawing.SelectionSets.Add(nombre)
End Function

'Carpeta de salida: la configurada, la del dibujo o Documentos\BIM_ROMS
Public Function CarpetaSalida() As String
    Dim c As String
    AsegurarConfig
    c = gCfg.CarpetaSalida
    If Len(c) = 0 Then c = ThisDrawing.Path
    If Len(c) = 0 Then
        c = Environ$("USERPROFILE") & "\Documents\BIM_ROMS"
        On Error Resume Next
        MkDir c
        On Error GoTo 0
    End If
    If Right$(c, 1) <> "\" Then c = c & "\"
    CarpetaSalida = c
End Function

Public Function NombreBase(ByVal tipo As String) As String
    Dim dwg As String
    dwg = ThisDrawing.Name
    If InStrRev(dwg, ".") > 0 Then dwg = Left$(dwg, InStrRev(dwg, ".") - 1)
    NombreBase = CarpetaSalida() & dwg & "_" & tipo & "_" & Format$(Now, "yyyymmdd_hhnnss")
End Function

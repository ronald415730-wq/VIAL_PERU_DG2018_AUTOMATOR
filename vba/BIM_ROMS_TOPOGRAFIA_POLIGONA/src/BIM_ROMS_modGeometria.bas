Attribute VB_Name = "BIM_ROMS_modGeometria"
'=====================================================================================
'   BIM_ROMS_TOPOGRAFIA_POLIGONA  -  modGeometria
'   Lectura de polilíneas (LW, 2D, 3D, con arcos), cálculo de lados, azimuts, ángulos
'   internos, área, perímetro, centroide, UTM -> geográficas (WGS84) y compensación
'   de poligonales por Bowditch, Tránsito y Crandall.
'   Ing. Ronald Octavio Muro Sandoval - CIP 292149 - BIM_ROMS (c) 2026
'=====================================================================================
Option Explicit

Public Type TCompensacion
    Metodo As Long
    NumL As Long
    AngMed() As Double        ' ángulo interno medido (grados) en el vértice i
    AngComp() As Double
    Az() As Double            ' azimut compensado del lado i (de Vi a Vi+1)
    Dist() As Double
    DE() As Double            ' proyecciones sin compensar
    DN() As Double
    CorrE() As Double
    CorrN() As Double
    EComp() As Double         ' coordenadas compensadas del vértice i
    NComp() As Double
    SumaAng As Double
    SumaTeorica As Double
    ErrAng As Double          ' grados
    ErrE As Double
    ErrN As Double
    ErrLineal As Double
    Perimetro As Double
    Precision As Double       ' 1 : Precision  (0 = cierre exacto)
    ' v2: mínimos cuadrados
    DistComp() As Double      ' distancia ajustada (igual a la medida en los otros métodos)
    VAng() As Double          ' corrección angular de cada vértice (segundos)
    SigmaCero As Double       ' desviación estándar de peso unidad a posteriori
    Iteraciones As Long
End Type

'Precisión a priori del equipo para el ajuste por mínimos cuadrados (editables)
Public gSigmaAngSeg As Double     ' segundos (por defecto 5")
Public gSigmaDistMM As Double     ' parte constante en mm (por defecto 3 mm)
Public gSigmaDistPPM As Double    ' parte proporcional en ppm (por defecto 2 ppm)

'=====================================================================================
'  Lectura
'=====================================================================================
'Lee una polilínea (LWPOLYLINE, POLYLINE 2D o 3D) y calcula todo
Public Function LeerPoligonal(ByVal ent As AcadEntity, P As TPoligonal) As Boolean
    Dim c As Variant, i As Long, n As Long, paso As Long, elev As Double, es3D As Boolean
    Dim pl As AcadLWPolyline, p2 As AcadPolyline, p3 As Acad3DPolyline
    Dim bul() As Double

    AsegurarConfig
    Select Case ent.ObjectName
        Case "AcDbPolyline"
            Set pl = ent
            c = pl.Coordinates: paso = 2: elev = pl.Elevation
            P.Cerrada = pl.Closed
        Case "AcDb2dPolyline"
            Set p2 = ent
            c = p2.Coordinates: paso = 3: elev = p2.Elevation
            P.Cerrada = p2.Closed
        Case "AcDb3dPolyline"
            Set p3 = ent
            c = p3.Coordinates: paso = 3: es3D = True
            P.Cerrada = p3.Closed
        Case Else
            Exit Function
    End Select

    n = (UBound(c) - LBound(c) + 1) \ paso
    If n < 2 Then Exit Function
    ReDim P.V(1 To n)
    ReDim bul(1 To n)
    For i = 1 To n
        P.V(i).E = c(LBound(c) + (i - 1) * paso)
        P.V(i).N = c(LBound(c) + (i - 1) * paso + 1)
        If es3D Then P.V(i).Z = c(LBound(c) + (i - 1) * paso + 2) Else P.V(i).Z = elev
        On Error Resume Next
        If Not pl Is Nothing Then
            bul(i) = pl.GetBulge(i - 1)
        ElseIf Not p2 Is Nothing Then
            bul(i) = p2.GetBulge(i - 1)
        End If
        On Error GoTo 0
    Next i

    ' Si el último vértice repite al primero, se cierra la poligonal y se quita
    If n > 2 Then
        If Abs(P.V(n).E - P.V(1).E) < 0.0005 And Abs(P.V(n).N - P.V(1).N) < 0.0005 Then
            n = n - 1
            ReDim Preserve P.V(1 To n)
            P.Cerrada = True
        End If
    End If
    P.NumV = n
    P.Handle = ent.Handle
    If Len(P.Nombre) = 0 Then P.Nombre = gCfg.NombrePol
    For i = 1 To n
        P.V(i).Nombre = PrefijoVertice() & i
    Next i

    ' Lados
    If P.Cerrada Then P.NumL = n Else P.NumL = n - 1
    ReDim P.L(1 To P.NumL)
    For i = 1 To P.NumL
        P.L(i).I = i
        P.L(i).J = IIf(i = n, 1, i + 1)
        P.L(i).Bulge = bul(i)
    Next i
    CalcularPoligonal P
    LeerPoligonal = True
End Function

Public Function PrefijoVertice() As String
    Dim pre As String
    AsegurarConfig
    pre = EstiloVertice(gCfg.EstVert).Prefijo
    If Len(pre) = 0 Then pre = gCfg.Prefijo
    If Len(pre) = 0 Then pre = "V"
    PrefijoVertice = pre
End Function

'=====================================================================================
'  Cálculo
'=====================================================================================
Public Sub CalcularPoligonal(P As TPoligonal)
    Dim i As Long, a As Long, b As Long, dE As Double, dN As Double, s As Double
    Dim cx As Double, cy As Double, cruz As Double, aSeg As Double, d As Double
    Dim sumZ As Double, x0 As Double, y0 As Double

    P.Perimetro = 0: P.TieneCurvas = False
    For i = 1 To P.NumL
        With P.L(i)
            a = .I: b = .J
            dE = P.V(b).E - P.V(a).E
            dN = P.V(b).N - P.V(a).N
            .Dist = Sqr(dE * dE + dN * dN)
            .DZ = P.V(b).Z - P.V(a).Z
            .DistInc = Sqr(.Dist * .Dist + .DZ * .DZ)
            .Az = Azimut(dE, dN)
            If .Dist > 0 Then .Pend = .DZ / .Dist * 100# Else .Pend = 0
            If Abs(.Bulge) > 0.000001 And .Dist > 0 Then
                .Delta = Grad(4# * Atn(Abs(.Bulge)))
                .Radio = .Dist / (2# * Sin(Rad(.Delta) / 2#))
                .Longitud = .Radio * Rad(.Delta)
                P.TieneCurvas = True
            Else
                .Delta = 0: .Radio = 0: .Longitud = .Dist
            End If
            P.Perimetro = P.Perimetro + .Longitud
        End With
    Next i

    ' Área (fórmula de Gauss + segmentos circulares) y centroide del polígono de cuerdas
    If P.Cerrada And P.NumV >= 3 Then
        x0 = P.V(1).E: y0 = P.V(1).N             ' coordenadas locales para no perder precisión
        s = 0: cx = 0: cy = 0
        For i = 1 To P.NumV
            a = i: b = IIf(i = P.NumV, 1, i + 1)
            cruz = (P.V(a).E - x0) * (P.V(b).N - y0) - (P.V(b).E - x0) * (P.V(a).N - y0)
            s = s + cruz
            cx = cx + ((P.V(a).E - x0) + (P.V(b).E - x0)) * cruz
            cy = cy + ((P.V(a).N - y0) + (P.V(b).N - y0)) * cruz
        Next i
        If Abs(s) > 0.0000001 Then
            P.CE = x0 + cx / (3# * s)
            P.CN = y0 + cy / (3# * s)
        Else
            P.CE = P.V(1).E: P.CN = P.V(1).N
        End If
        aSeg = 0
        For i = 1 To P.NumL
            If P.L(i).Radio > 0 Then
                d = Rad(P.L(i).Delta)
                ' bulge positivo = arco antihorario: suma área si la poligonal es antihoraria
                aSeg = aSeg + Sgn(P.L(i).Bulge) * P.L(i).Radio ^ 2 / 2# * (d - Sin(d))
            End If
        Next i
        P.Sentido = IIf(s >= 0, 1, -1)
        P.Area = Abs(s / 2# + aSeg)
    Else
        P.Area = 0: P.Sentido = 1
        P.CE = 0: P.CN = 0
        For i = 1 To P.NumV
            P.CE = P.CE + P.V(i).E / P.NumV
            P.CN = P.CN + P.V(i).N / P.NumV
        Next i
    End If

    sumZ = 0
    For i = 1 To P.NumV
        sumZ = sumZ + P.V(i).Z
    Next i
    P.ZProm = sumZ / P.NumV

    ' Ángulos internos y deflexiones
    For i = 1 To P.NumV
        P.V(i).AngInt = AnguloInterno(P, i)
        If P.V(i).AngInt > 0 Then P.V(i).Deflexion = 180# - P.V(i).AngInt Else P.V(i).Deflexion = 0
    Next i
End Sub

'Azimut (grados, desde el norte en sentido horario)
Public Function Azimut(ByVal dE As Double, ByVal dN As Double) As Double
    Dim a As Double
    a = Grad(Atan2(dE, dN))
    If a < 0 Then a = a + 360#
    Azimut = a
End Function

'Índice del vértice anterior y siguiente (0 si no existe en poligonal abierta)
Public Function VerticeAnterior(P As TPoligonal, ByVal i As Long) As Long
    If i > 1 Then
        VerticeAnterior = i - 1
    ElseIf P.Cerrada Then
        VerticeAnterior = P.NumV
    End If
End Function

Public Function VerticeSiguiente(P As TPoligonal, ByVal i As Long) As Long
    If i < P.NumV Then
        VerticeSiguiente = i + 1
    ElseIf P.Cerrada Then
        VerticeSiguiente = 1
    End If
End Function

'Ángulo interno en el vértice i (grados). Abierta: ángulo a la izquierda del avance.
Public Function AnguloInterno(P As TPoligonal, ByVal i As Long) As Double
    Dim ia As Long, ib As Long, azP As Double, azN As Double, s As Integer
    ia = VerticeAnterior(P, i): ib = VerticeSiguiente(P, i)
    If ia = 0 Or ib = 0 Then Exit Function
    azP = Azimut(P.V(ia).E - P.V(i).E, P.V(ia).N - P.V(i).N)
    azN = Azimut(P.V(ib).E - P.V(i).E, P.V(ib).N - P.V(i).N)
    s = P.Sentido
    ' antihoraria: interno = AzN - AzP ; horaria: AzP - AzN  (mod 360)
    If s >= 0 Then AnguloInterno = Mod360(azN - azP) Else AnguloInterno = Mod360(azP - azN)
End Function

'Ángulos matemáticos (radianes, desde +X antihorario) del sector interno en el vértice i
Public Sub SectorInterno(P As TPoligonal, ByVal i As Long, angIni As Double, angFin As Double, bisectriz As Double)
    Dim ia As Long, ib As Long, aP As Double, aN As Double, barrido As Double
    ia = VerticeAnterior(P, i): ib = VerticeSiguiente(P, i)
    aP = Norm2Pi(Atan2(P.V(ia).N - P.V(i).N, P.V(ia).E - P.V(i).E))
    aN = Norm2Pi(Atan2(P.V(ib).N - P.V(i).N, P.V(ib).E - P.V(i).E))
    If P.Sentido >= 0 Then
        angIni = aN: angFin = aP          ' antihoraria: de "siguiente" a "anterior"
    Else
        angIni = aP: angFin = aN
    End If
    barrido = Norm2Pi(angFin - angIni)
    bisectriz = Norm2Pi(angIni + barrido / 2#)
End Sub

Public Function Mod360(ByVal a As Double) As Double
    Mod360 = a - 360# * Int(a / 360#)
End Function

'Punto medio del lado (sobre el arco si es curva) y ángulo de la cuerda (radianes)
Public Sub PuntoMedioLado(P As TPoligonal, ByVal k As Long, xm As Double, ym As Double, ang As Double)
    Dim x1 As Double, y1 As Double, x2 As Double, y2 As Double, flecha As Double
    x1 = P.V(P.L(k).I).E: y1 = P.V(P.L(k).I).N
    x2 = P.V(P.L(k).J).E: y2 = P.V(P.L(k).J).N
    ang = Atan2(y2 - y1, x2 - x1)
    xm = (x1 + x2) / 2#: ym = (y1 + y2) / 2#
    If Abs(P.L(k).Bulge) > 0.000001 Then
        ' flecha = bulge * cuerda / 2, hacia la derecha del avance si el bulge es positivo
        flecha = P.L(k).Bulge * P.L(k).Dist / 2#
        xm = xm + flecha * Cos(ang - BR_PI / 2#)
        ym = ym + flecha * Sin(ang - BR_PI / 2#)
    End If
End Sub

'=====================================================================================
'  UTM (WGS84) -> latitud / longitud y factor de escala
'=====================================================================================
Public Sub UTMaGeo(ByVal E As Double, ByVal N As Double, ByVal zona As Integer, ByVal sur As Boolean, _
                   lat As Double, lon As Double, k As Double)
    Const A_ As Double = 6378137#
    Const F_ As Double = 1# / 298.257223563
    Const K0 As Double = 0.9996
    Dim e2 As Double, ep2 As Double, e1 As Double, x As Double, y As Double, M As Double, mu As Double
    Dim phi1 As Double, C1 As Double, T1 As Double, N1 As Double, R1 As Double, D As Double
    Dim lon0 As Double, phi As Double, lam As Double, T As Double, C As Double, A As Double

    e2 = F_ * (2# - F_)
    ep2 = e2 / (1# - e2)
    x = E - 500000#
    y = N: If sur Then y = y - 10000000#
    M = y / K0
    mu = M / (A_ * (1# - e2 / 4# - 3# * e2 ^ 2 / 64# - 5# * e2 ^ 3 / 256#))
    e1 = (1# - Sqr(1# - e2)) / (1# + Sqr(1# - e2))
    phi1 = mu + (3# * e1 / 2# - 27# * e1 ^ 3 / 32#) * Sin(2# * mu) _
              + (21# * e1 ^ 2 / 16# - 55# * e1 ^ 4 / 32#) * Sin(4# * mu) _
              + (151# * e1 ^ 3 / 96#) * Sin(6# * mu) _
              + (1097# * e1 ^ 4 / 512#) * Sin(8# * mu)
    C1 = ep2 * Cos(phi1) ^ 2
    T1 = Tan(phi1) ^ 2
    N1 = A_ / Sqr(1# - e2 * Sin(phi1) ^ 2)
    R1 = A_ * (1# - e2) / (1# - e2 * Sin(phi1) ^ 2) ^ 1.5
    D = x / (N1 * K0)
    phi = phi1 - (N1 * Tan(phi1) / R1) * (D ^ 2 / 2# - (5# + 3# * T1 + 10# * C1 - 4# * C1 ^ 2 - 9# * ep2) * D ^ 4 / 24# _
              + (61# + 90# * T1 + 298# * C1 + 45# * T1 ^ 2 - 252# * ep2 - 3# * C1 ^ 2) * D ^ 6 / 720#)
    lam = (D - (1# + 2# * T1 + C1) * D ^ 3 / 6# _
              + (5# - 2# * C1 + 28# * T1 - 3# * C1 ^ 2 + 8# * ep2 + 24# * T1 ^ 2) * D ^ 5 / 120#) / Cos(phi1)
    lon0 = Rad((zona - 1) * 6 - 180 + 3)
    lat = Grad(phi)
    lon = Grad(lon0 + lam)
    ' Factor de escala puntual
    T = Tan(phi) ^ 2
    C = ep2 * Cos(phi) ^ 2
    A = lam * Cos(phi)
    k = K0 * (1# + (1# + C) * A ^ 2 / 2# + (5# - 4# * T + 42# * C + 13# * C ^ 2 - 28# * ep2) * A ^ 4 / 24# _
              + (61# - 148# * T + 16# * T ^ 2) * A ^ 6 / 720#)
End Sub

'Latitud/longitud en G°M'S.ssss" con hemisferio
Public Function GeoTexto(ByVal valor As Double, ByVal esLat As Boolean, Optional ByVal simb As String = "%%d") As String
    Dim h As String
    If esLat Then h = IIf(valor < 0, "S", "N") Else h = IIf(valor < 0, "W", "E")
    GeoTexto = DMS(Abs(valor), 4, simb) & " " & h
End Function

'=====================================================================================
'  Compensación de poligonal cerrada
'   1) error angular = suma de ángulos - (n-2)·180, repartido en partes iguales
'   2) azimuts: Az(i) = Az(i-1) + 180 + s·Ang(i)   (s = +1 antihoraria, -1 horaria)
'   3) proyecciones, error lineal, precisión 1:X
'   4) corrección: Bowditch (proporcional a L), Tránsito (a |dE|, |dN|) o Crandall (mínimos
'      cuadrados con ángulos fijos)
'  Los datos "medidos" son los del dibujo; si se editan en Excel, la hoja recalcula.
'=====================================================================================
Public Function Compensar(P As TPoligonal, ByVal metodo As Long) As TCompensacion
    Dim R As TCompensacion, n As Long, i As Long, s As Integer
    Dim sumAbsE As Double, sumAbsN As Double, Sen As Double, See As Double, Snn As Double
    Dim coefA As Double, coefB As Double, det As Double, L As Double

    n = P.NumV
    R.Metodo = metodo: R.NumL = n
    ReDim R.AngMed(1 To n): ReDim R.AngComp(1 To n): ReDim R.Az(1 To n): ReDim R.Dist(1 To n)
    ReDim R.DE(1 To n): ReDim R.DN(1 To n): ReDim R.CorrE(1 To n): ReDim R.CorrN(1 To n)
    ReDim R.EComp(1 To n): ReDim R.NComp(1 To n)
    ReDim R.DistComp(1 To n): ReDim R.VAng(1 To n)
    If Not P.Cerrada Or n < 3 Then Compensar = R: Exit Function

    s = P.Sentido
    For i = 1 To n
        R.AngMed(i) = P.V(i).AngInt
        R.SumaAng = R.SumaAng + R.AngMed(i)
        R.Dist(i) = P.L(i).Dist
        R.Perimetro = R.Perimetro + R.Dist(i)
    Next i
    R.SumaTeorica = (n - 2) * 180#
    R.ErrAng = R.SumaAng - R.SumaTeorica
    For i = 1 To n
        R.AngComp(i) = R.AngMed(i) - R.ErrAng / n
        R.VAng(i) = -R.ErrAng / n * 3600#
        R.DistComp(i) = R.Dist(i)
    Next i

    R.Az(1) = P.L(1).Az
    For i = 2 To n
        R.Az(i) = Mod360(R.Az(i - 1) + 180# + s * R.AngComp(i))
    Next i

    For i = 1 To n
        R.DE(i) = R.Dist(i) * Sin(Rad(R.Az(i)))
        R.DN(i) = R.Dist(i) * Cos(Rad(R.Az(i)))
        R.ErrE = R.ErrE + R.DE(i)
        R.ErrN = R.ErrN + R.DN(i)
        sumAbsE = sumAbsE + Abs(R.DE(i))
        sumAbsN = sumAbsN + Abs(R.DN(i))
        If R.Dist(i) > 0 Then
            Sen = Sen + R.DE(i) * R.DN(i) / R.Dist(i)
            See = See + R.DE(i) ^ 2 / R.Dist(i)
            Snn = Snn + R.DN(i) ^ 2 / R.Dist(i)
        End If
    Next i
    R.ErrLineal = Sqr(R.ErrE ^ 2 + R.ErrN ^ 2)
    If R.ErrLineal > 0.0000001 Then R.Precision = R.Perimetro / R.ErrLineal Else R.Precision = 0

    det = Sen * Sen - See * Snn
    If metodo = cmpCrandall And Abs(det) > 0.000000001 Then
        coefA = (-R.ErrE * Sen + See * R.ErrN) / det
        coefB = (-R.ErrN * Sen + Snn * R.ErrE) / det
    End If

    For i = 1 To n
        L = R.Dist(i)
        Select Case metodo
            Case cmpTransito
                If sumAbsE > 0 Then R.CorrE(i) = -R.ErrE * Abs(R.DE(i)) / sumAbsE
                If sumAbsN > 0 Then R.CorrN(i) = -R.ErrN * Abs(R.DN(i)) / sumAbsN
            Case cmpCrandall
                If L > 0 And Abs(det) > 0.000000001 Then
                    R.CorrE(i) = coefA * R.DE(i) * R.DN(i) / L + coefB * R.DE(i) ^ 2 / L
                    R.CorrN(i) = coefA * R.DN(i) ^ 2 / L + coefB * R.DE(i) * R.DN(i) / L
                ElseIf R.Perimetro > 0 Then
                    R.CorrE(i) = -R.ErrE * L / R.Perimetro
                    R.CorrN(i) = -R.ErrN * L / R.Perimetro
                End If
            Case Else ' Bowditch
                If R.Perimetro > 0 Then
                    R.CorrE(i) = -R.ErrE * L / R.Perimetro
                    R.CorrN(i) = -R.ErrN * L / R.Perimetro
                End If
        End Select
    Next i

    If metodo = cmpMinCuadrados Then AjusteMinimosCuadrados P, R

    R.EComp(1) = P.V(1).E: R.NComp(1) = P.V(1).N
    For i = 2 To n
        R.EComp(i) = R.EComp(i - 1) + R.DE(i - 1) + R.CorrE(i - 1)
        R.NComp(i) = R.NComp(i - 1) + R.DN(i - 1) + R.CorrN(i - 1)
    Next i
    Compensar = R
End Function

Public Function NombreMetodo(ByVal metodo As Long) As String
    NombreMetodo = Choose(IIf(metodo < 1 Or metodo > N_METODO, 1, metodo), "Bowditch (regla de la brújula)", "Tránsito", "Crandall", _
                          "Mínimos cuadrados (ecuaciones de condición)")
End Function

Public Function TextoPrecision(ByVal prec As Double) As String
    If prec <= 0 Then
        TextoPrecision = "cierre exacto"
    Else
        TextoPrecision = "1 : " & FmtMiles(prec, 0)
    End If
End Function

'=====================================================================================
'  Selección de poligonales en pantalla (devuelve las entidades elegidas)
'=====================================================================================
Public Function SeleccionarPolilineas(Optional ByVal mensaje As String = "Seleccione las poligonales (polilíneas)") As Collection
    Dim ss As AcadSelectionSet, ft(0) As Integer, fd(0) As Variant, ent As AcadEntity, col As New Collection
    Msg mensaje & ":"
    Set ss = NuevoSS("BR_POL_SEL")
    ft(0) = 0: fd(0) = "LWPOLYLINE,POLYLINE"
    On Error Resume Next
    ss.SelectOnScreen ft, fd
    On Error GoTo 0
    For Each ent In ss
        col.Add ent
    Next ent
    ss.Delete
    Set SeleccionarPolilineas = col
End Function

'Recupera la poligonal por handle (la última procesada si se omite)
Public Function PoligonalPorHandle(ByVal h As String, P As TPoligonal) As Boolean
    Dim ent As AcadEntity
    If Len(h) = 0 Then h = gUltimaPoligonal
    If Len(h) = 0 Then Exit Function
    On Error Resume Next
    Set ent = ThisDrawing.HandleToObject(h)
    On Error GoTo 0
    If ent Is Nothing Then Exit Function
    PoligonalPorHandle = LeerPoligonal(ent, P)
End Function

'=====================================================================================
'  v2  -  Ajuste por mínimos cuadrados (ecuaciones de condición)
'  Observaciones: ángulos internos a(1..n) y distancias d(1..n), con pesos 1/sigma^2.
'  Condiciones de una poligonal cerrada con V1 y el azimut del lado 1 fijos:
'     f1 = suma(a) - (n-2)*180 = 0
'     f2 = suma(d * sin Az) = 0          Az(1) fijo; Az(i) = Az(i-1) + 180 + s*a(i)
'     f3 = suma(d * cos Az) = 0
'  v = -Q B' (B Q B')^-1 w, iterando hasta que las correcciones sean despreciables.
'  Resultado: ángulos y distancias ajustados; las correcciones en E y N se expresan
'  respecto a las proyecciones con los ángulos ajustados, como en los otros métodos.
'=====================================================================================
Public Sub AjusteMinimosCuadrados(P As TPoligonal, R As TCompensacion)
    Dim n As Long, i As Long, j As Long, it As Long, s As Integer
    Dim a() As Double, d() As Double, az() As Double, q() As Double, B() As Double, v() As Double
    Dim w(1 To 3) As Double, Nm(1 To 3, 1 To 3) As Double, Ni(1 To 3, 1 To 3) As Double, k(1 To 3) As Double
    Dim sa As Double, sd As Double, acum2 As Double, acum3 As Double, maxV As Double, rad As Double
    Dim r1 As Long, r2 As Long, vPv As Double

    n = P.NumV
    If n < 3 Or Not P.Cerrada Then Exit Sub
    If gSigmaAngSeg <= 0 Then gSigmaAngSeg = 5
    If gSigmaDistMM <= 0 Then gSigmaDistMM = 3
    If gSigmaDistPPM < 0 Then gSigmaDistPPM = 2
    s = P.Sentido
    rad = BR_PI / 180#

    ReDim a(1 To n): ReDim d(1 To n): ReDim az(1 To n)
    ReDim q(1 To 2 * n): ReDim B(1 To 3, 1 To 2 * n): ReDim v(1 To 2 * n)
    For i = 1 To n
        a(i) = R.AngMed(i)
        d(i) = R.Dist(i)
        sa = gSigmaAngSeg / 3600#                                  ' grados
        sd = (gSigmaDistMM + gSigmaDistPPM * d(i) / 1000#) / 1000#  ' metros
        q(i) = sa * sa
        q(n + i) = sd * sd
    Next i

    For it = 1 To 10
        ' Azimuts con los ángulos actuales
        az(1) = P.L(1).Az
        For i = 2 To n
            az(i) = Mod360(az(i - 1) + 180# + s * a(i))
        Next i
        ' Cierres
        w(1) = -(n - 2) * 180#: w(2) = 0: w(3) = 0
        For i = 1 To n
            w(1) = w(1) + a(i)
            w(2) = w(2) + d(i) * Sin(az(i) * rad)
            w(3) = w(3) + d(i) * Cos(az(i) * rad)
        Next i
        ' Matriz B (3 x 2n): derivadas respecto a ángulos (grados) y distancias
        For j = 1 To 2 * n
            B(1, j) = 0: B(2, j) = 0: B(3, j) = 0
        Next j
        acum2 = 0: acum3 = 0
        For j = n To 1 Step -1
            ' sumas de d*cos(Az) y d*sin(Az) de los lados j..n (afectados por el ángulo j)
            acum2 = acum2 + d(j) * Cos(az(j) * rad)
            acum3 = acum3 + d(j) * Sin(az(j) * rad)
            B(1, j) = 1#
            If j >= 2 Then
                B(2, j) = acum2 * s * rad
                B(3, j) = -acum3 * s * rad
            End If
            B(2, n + j) = Sin(az(j) * rad)
            B(3, n + j) = Cos(az(j) * rad)
        Next j
        ' N = B Q B'
        For r1 = 1 To 3
            For r2 = 1 To 3
                Nm(r1, r2) = 0
                For j = 1 To 2 * n
                    Nm(r1, r2) = Nm(r1, r2) + B(r1, j) * q(j) * B(r2, j)
                Next j
            Next r2
        Next r1
        If Not Invertir3x3(Nm, Ni) Then Exit For
        For r1 = 1 To 3
            k(r1) = Ni(r1, 1) * w(1) + Ni(r1, 2) * w(2) + Ni(r1, 3) * w(3)
        Next r1
        ' v = -Q B' k
        maxV = 0
        For j = 1 To 2 * n
            v(j) = -q(j) * (B(1, j) * k(1) + B(2, j) * k(2) + B(3, j) * k(3))
            If j <= n Then
                a(j) = a(j) + v(j)
                If Abs(v(j)) * 3600# > maxV Then maxV = Abs(v(j)) * 3600#
            Else
                d(j - n) = d(j - n) + v(j)
                If Abs(v(j)) * 1000# > maxV Then maxV = Abs(v(j)) * 1000#
            End If
        Next j
        R.Iteraciones = it
        If maxV < 0.0001 Then Exit For          ' < 0.0001" y < 0.0001 mm
    Next it

    ' Resultados
    az(1) = P.L(1).Az
    For i = 2 To n
        az(i) = Mod360(az(i - 1) + 180# + s * a(i))
    Next i
    vPv = 0
    For i = 1 To n
        R.AngComp(i) = a(i)
        R.VAng(i) = (a(i) - R.AngMed(i)) * 3600#
        R.DistComp(i) = d(i)
        R.Az(i) = az(i)
        R.DE(i) = R.Dist(i) * Sin(az(i) * rad)
        R.DN(i) = R.Dist(i) * Cos(az(i) * rad)
        R.CorrE(i) = (d(i) - R.Dist(i)) * Sin(az(i) * rad)
        R.CorrN(i) = (d(i) - R.Dist(i)) * Cos(az(i) * rad)
        vPv = vPv + (a(i) - R.AngMed(i)) ^ 2 / q(i) + (d(i) - R.Dist(i)) ^ 2 / q(n + i)
    Next i
    R.SigmaCero = Sqr(vPv / 3#)                 ' 3 condiciones = 3 grados de libertad
End Sub

Private Function Invertir3x3(m() As Double, inv() As Double) As Boolean
    Dim det As Double
    det = m(1, 1) * (m(2, 2) * m(3, 3) - m(2, 3) * m(3, 2)) _
        - m(1, 2) * (m(2, 1) * m(3, 3) - m(2, 3) * m(3, 1)) _
        + m(1, 3) * (m(2, 1) * m(3, 2) - m(2, 2) * m(3, 1))
    If Abs(det) < 1E-30 Then Exit Function
    inv(1, 1) = (m(2, 2) * m(3, 3) - m(2, 3) * m(3, 2)) / det
    inv(1, 2) = (m(1, 3) * m(3, 2) - m(1, 2) * m(3, 3)) / det
    inv(1, 3) = (m(1, 2) * m(2, 3) - m(1, 3) * m(2, 2)) / det
    inv(2, 1) = (m(2, 3) * m(3, 1) - m(2, 1) * m(3, 3)) / det
    inv(2, 2) = (m(1, 1) * m(3, 3) - m(1, 3) * m(3, 1)) / det
    inv(2, 3) = (m(1, 3) * m(2, 1) - m(1, 1) * m(2, 3)) / det
    inv(3, 1) = (m(2, 1) * m(3, 2) - m(2, 2) * m(3, 1)) / det
    inv(3, 2) = (m(1, 2) * m(3, 1) - m(1, 1) * m(3, 2)) / det
    inv(3, 3) = (m(1, 1) * m(2, 2) - m(1, 2) * m(2, 1)) / det
    Invertir3x3 = True
End Function

'=====================================================================================
'  v2  -  Verificaciones y posición de textos
'=====================================================================================
'Diferencia en segundos entre la suma de ángulos internos y (n-2)*180 (0 si abierta)
Public Function ErrorSumaAngulos(P As TPoligonal) As Double
    Dim i As Long, suma As Double
    If Not P.Cerrada Or P.NumV < 3 Then Exit Function
    For i = 1 To P.NumV
        suma = suma + P.V(i).AngInt
    Next i
    ErrorSumaAngulos = (suma - (P.NumV - 2) * 180#) * 3600#
End Function

Public Function TextoVerificacionAngulos(P As TPoligonal) As String
    Dim e As Double
    If Not P.Cerrada Or P.NumV < 3 Then TextoVerificacionAngulos = "Poligonal abierta: sin control angular.": Exit Function
    e = ErrorSumaAngulos(P)
    TextoVerificacionAngulos = "Suma de ángulos internos = (" & P.NumV & "-2) x 180" & Chr$(176) & " = " & _
        ((P.NumV - 2) * 180) & Chr$(176) & IIf(Abs(e) < 0.5, "  (exacta)", "  (diferencia " & Fmt(e, 2) & """)")
End Function

'Ángulo (radianes) de la normal del lado k que apunta hacia AFUERA del polígono.
'Para poligonales abiertas devuelve la normal a la izquierda del sentido de avance.
Public Function NormalExteriorLado(P As TPoligonal, ByVal k As Long) As Double
    Dim ang As Double, xm As Double, ym As Double
    PuntoMedioLado P, k, xm, ym, ang
    If P.Cerrada Then
        ' Antihorario (Sentido=+1): el interior queda a la izquierda -> exterior a la derecha
        If P.Sentido >= 0 Then NormalExteriorLado = Norm2Pi(ang - BR_PI / 2#) Else NormalExteriorLado = Norm2Pi(ang + BR_PI / 2#)
    Else
        NormalExteriorLado = Norm2Pi(ang + BR_PI / 2#)
    End If
End Function

'Punto para un texto del lado k: desplazado "desplaz" (m) sobre la normal exterior
'(desplaz < 0 = hacia adentro), con la rotación legible del texto.
Public Sub PuntoTextoLado(P As TPoligonal, ByVal k As Long, ByVal desplaz As Double, _
                          ByRef x As Double, ByRef y As Double, ByRef rot As Double)
    Dim xm As Double, ym As Double, ang As Double, nrm As Double
    PuntoMedioLado P, k, xm, ym, ang
    nrm = NormalExteriorLado(P, k)
    x = xm + desplaz * Cos(nrm)
    y = ym + desplaz * Sin(nrm)
    rot = AnguloLegible(ang)
End Sub

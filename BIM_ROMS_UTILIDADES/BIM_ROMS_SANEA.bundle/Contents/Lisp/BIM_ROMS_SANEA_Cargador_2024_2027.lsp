;;; =====================================================================================
;;;  BIM_ROMS_SANEA_Cargador_2024_2027.lsp
;;;  Cargador del módulo ENLAMINE AUTOMÁTICO para AutoCAD / Civil 3D 2024 · 2025 · 2026 · 2027
;;;  Ing. Ronald Octavio Muro Sandoval · CIP 292149 | DNI 41573037
;;;  BIM_ROMS | HMX Ingeniería & Capacitación | BIM_ROMS_TOPOGRAFIA_POLIGONA
;;;  Tel. 906490045 · ronald415730@gmail.com · Chiclayo, Lambayeque, Perú
;;;
;;;  Uso: APPLOAD → este archivo (o agregarlo al "Contenido de inicio").
;;;  Si el bundle ya está instalado, AutoCAD carga la DLL solo y este archivo solo agrega atajos.
;;; =====================================================================================

(vl-load-com)

(defun roms:raiz ( / r)
  ;; Carpeta raíz: C:\BIM_ROMS_UTILIDADES (o la del bundle instalado)
  (setq r "C:\\BIM_ROMS_UTILIDADES\\")
  (if (not (vl-file-directory-p r))
    (setq r (strcat (getenv "APPDATA") "\\Autodesk\\ApplicationPlugins\\BIM_ROMS_SANEA.bundle\\Contents\\")))
  r)

(defun roms:anio ( / v)
  ;; ACADVER: 24.3 = 2024 · 25.0 = 2025 · 25.1 = 2026 · 26.x = 2027
  (setq v (atof (getvar "ACADVER")))
  (cond ((< v 25.0) "2024") ((< v 25.1) "2025") ((< v 26.0) "2026") (T "2027")))


(defun roms:buscar-dll ( / anio base cand r)
  (setq anio (roms:anio) base (roms:raiz))
  (foreach c (list (strcat base "BIM_ROMS_SANEA.bundle\\Contents\\" anio "\\BIM_ROMS_SANEA.dll")
                   (strcat base "BIM_ROMS_SANEA.bundle\\Contents\\" anio "\\BIM_ROMS_SANEA_Enlamine.dll")
                   (strcat base anio "\\BIM_ROMS_SANEA.dll")
                   (strcat base anio "\\BIM_ROMS_SANEA_Enlamine.dll")
                   (strcat base "bin\\Release\\" anio "\\BIM_ROMS_SANEA.dll")
                   (strcat base "bin\\Release\\" anio "\\BIM_ROMS_SANEA_Enlamine.dll"))
    (if (and (null r) (findfile c)) (setq r c)))
  r)

(defun roms:cargar-dll ( / dll)
  (cond
    (*roms-enlamine-cargado* T)
    ((getcname "ROMS_ENLAMINAR_AUTO") (setq *roms-enlamine-cargado* T)) ; ya cargado por el bundle
    ((setq dll (roms:buscar-dll))
     (if (vl-catch-all-error-p (vl-catch-all-apply 'command-s (list "_.NETLOAD" dll)))
       (progn (princ (strcat "\n[BIM_ROMS] No se pudo cargar " dll)) nil)
       (progn (setq *roms-enlamine-cargado* T)
              (princ (strcat "\n[BIM_ROMS] Enlamine cargado para AutoCAD " (roms:anio) ": " dll)) T)))
    (T (princ (strcat "\n[BIM_ROMS] No se encontró la DLL para " (roms:anio)
                      ". Instale con Instalador\\BIM_ROMS_SANEA_Instalador.bat")) nil)))

(defun roms:ejecutar (cmd)
  ;; Ejecuta un comando .NET del módulo (cada uno abre su ventana con vista previa en vivo)
  (if (or *roms-enlamine-cargado* (roms:cargar-dll))
    (vla-SendCommand (vla-get-ActiveDocument (vlax-get-acad-object)) (strcat cmd " ")))
  (princ))

;;; ---------------------------------------------------------------- comandos del menú
;;; Si la DLL ya registró el comando .NET con el mismo nombre, AutoCAD usa el de la DLL.
;;; Estos atajos LISP tienen nombres cortos para teclear rápido.
(defun c:ENL   () (roms:ejecutar "ROMS_ENLAMINAR_AUTO"))   ; ventana completa: poligonales → láminas
(defun c:ENLL  () (roms:ejecutar "-ROMS_ENLAMINAR_AUTO"))  ; por línea de comandos (sin ventana)
(defun c:MBR12 () (roms:ejecutar "ROMS_MEMBRETE_12"))      ; 12 membretes A0–A4 con vista previa
(defun c:NOR12 () (roms:ejecutar "ROMS_NORTE_12"))         ; 12 nortes auto-rotados
(defun c:UBI12 () (roms:ejecutar "ROMS_UBICACION_12"))     ; 12 planos de ubicación (Perú)
(defun c:TXT12 () (roms:ejecutar "ROMS_TEXTOS_12"))        ; 12 diseños de textos, colores y transparencia
(defun c:GRUTM () (roms:ejecutar "ROMS_GRILLA_UTM_VP"))    ; grilla UTM 0.13 mm
(defun c:NORS  () (roms:ejecutar "ROMS_NORTE_SINCRONIZAR"))
(defun c:EPDF  () (roms:ejecutar "ROMS_EXPORTAR_PDF"))     ; PDF a C:\BIM_ROMS_UTILIDADES\Planos_PDF\
(defun c:EXLS  () (roms:ejecutar "ROMS_ENLAMINE_EXCEL"))
(defun c:EXLI  () (roms:ejecutar "ROMS_ENLAMINE_DESDE_EXCEL"))

(defun c:ROMS_ENLAMINE_AYUDA ()
  (textscr)
  (princ "\n================ BIM_ROMS · ENLAMINE AUTOMÁTICO ================")
  (princ "\n ROMS_ENLAMINAR_AUTO  (ENL)   Ventana completa: elegir poligonales, diseños y crear láminas")
  (princ "\n -ROMS_ENLAMINAR_AUTO (ENLL)  Igual, por línea de comandos")
  (princ "\n ROMS_MEMBRETE_12     (MBR12) 12 membretes ISO A0–A4 horizontal / vertical")
  (princ "\n ROMS_NORTE_12        (NOR12) 12 nortes que giran con la ventana gráfica")
  (princ "\n ROMS_UBICACION_12    (UBI12) 12 planos de ubicación con el mapa del Perú")
  (princ "\n ROMS_TEXTOS_12       (TXT12) 12 diseños: colores de números/letras, máscara, transparencia")
  (princ "\n ROMS_GRILLA_UTM_VP   (GRUTM) Grilla UTM en la ventana")
  (princ "\n ROMS_NORTE_SINCRONIZAR (NORS) Girar nortes según la ventana")
  (princ "\n ROMS_EXPORTAR_PDF    (EPDF)  PDF de las láminas")
  (princ "\n ROMS_ENLAMINE_EXCEL / ROMS_ENLAMINE_DESDE_EXCEL (EXLS / EXLI) Excel ida y vuelta")
  (princ "\n Ing. Ronald Octavio Muro Sandoval · CIP 292149 · BIM_ROMS | HMX Ingeniería & Capacitación")
  (princ))

(roms:cargar-dll)
(princ "\n[BIM_ROMS] Enlamine listo. Escriba ROMS_ENLAMINE_AYUDA para ver los comandos.")
(princ)

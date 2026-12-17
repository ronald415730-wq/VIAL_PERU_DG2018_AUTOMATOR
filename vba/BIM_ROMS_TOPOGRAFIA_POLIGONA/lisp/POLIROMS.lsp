;;; ==================================================================================
;;;  POLIROMS.lsp  -  Cargador de BIM_ROMS Topografia v2.0 (suite VBA + plugin BIM_ROMS)
;;;  Ing. Ronald Octavio Muro Sandoval - CIP 292149 - Tel. 906490045
;;;  ronald415730@gmail.com  -  (c) 2026 BIM_ROMS. Todos los derechos reservados.
;;;
;;;  Uso: APPLOAD > POLIROMS.lsp (o agreguelo al "Conjunto de inicio").
;;;  Deje BIM_ROMS_TOPOGRAFIA_POLIGONA.dvb junto a este archivo o en una carpeta de
;;;  soporte. Si el plugin BIM_ROMS (BIM_ROMS_Topo.dll) esta cargado, sus comandos
;;;  tienen prioridad y este cargador no los redefine.
;;;
;;;  PANEL 0  BR_TOPO        Opciones, colores, capas, licencia
;;;  PANEL 1  TOPOPOLIG TRAZAPOL POLIG ACOTACURVA BOWDITCH REPLANTEO
;;;  PANEL 2  GRILLAUTM NORTESC LEYENDA MEMBRETE AUTOLAYOUT
;;;  PANEL 3  IMPORTCSV EXPORTGNSS EXPORTKML MEMORIAWORD
;;;  PANEL 4  BR_POLIGONA BR_POLDIB BR_POLREAP BR_POLBOR BR_POLRES BR_POLCUADRO
;;;           BR_POLLAM BR_POLXLS BR_POLCSV BR_POLMEM BR_POLINF BR_POLREINST
;;;  Atajos   POLIROMS POLDIB POLREAP POLBOR POLRES POLCUADRO POLLAM POLXLS POLCSV
;;;           POLMEM POLINF
;;; ==================================================================================
(vl-load-com)

(setq *POLIROMS-DVB* "BIM_ROMS_TOPOGRAFIA_POLIGONA.dvb")
(setq *POLIROMS-LSP-DIR*
  ((lambda (f) (if f (vl-filename-directory f))) (findfile "POLIROMS.lsp")))

(defun polir:banner ()
  (princ "\n+--------------------------------------------------------------------+")
  (princ "\n|  BIM_ROMS  |  TOPOGRAFIA POLIGONAL  v2.0.0                         |")
  (princ "\n|  Ing. Ronald Octavio Muro Sandoval  -  CIP 292149                   |")
  (princ "\n|  Tel. 906490045  -  ronald415730@gmail.com                          |")
  (princ "\n|  (c) 2026 BIM_ROMS. Todos los derechos reservados.                  |")
  (princ "\n+--------------------------------------------------------------------+")
  (princ))

;;; Ruta del .dvb: junto al .lsp, en la ruta de soporte o una version guardada por el plugin
(defun polir:ruta-dvb (/ r)
  (cond
    ((and *POLIROMS-LSP-DIR*
          (findfile (setq r (strcat *POLIROMS-LSP-DIR* "\\" *POLIROMS-DVB*)))) r)
    ((findfile *POLIROMS-DVB*))
    ((and *POLIROMS-LSP-DIR*
          (car (vl-directory-files *POLIROMS-LSP-DIR* "BIM_ROMS_TOPOGRAFIA_POLIGONA*.dvb" 1)))
     (strcat *POLIROMS-LSP-DIR* "\\"
             (car (vl-directory-files *POLIROMS-LSP-DIR* "BIM_ROMS_TOPOGRAFIA_POLIGONA*.dvb" 1))))
    (T nil)))

;;; Esta cargado el proyecto? (busca el modulo BIM_ROMS_modFormulario en los proyectos VBA)
(defun polir:cargado-p (/ vbe prjs n i ok)
  (setq ok nil)
  (if (not (vl-catch-all-error-p
             (setq vbe (vl-catch-all-apply 'vla-get-VBE (list (vlax-get-acad-object))))))
    (progn
      (setq prjs (vlax-get vbe 'VBProjects) n (vlax-get prjs 'Count) i 1)
      (while (and (not ok) (<= i n))
        (if (not (vl-catch-all-error-p
                   (vl-catch-all-apply
                     '(lambda () (vlax-invoke (vlax-get (vlax-invoke prjs 'Item i) 'VBComponents)
                                              'Item "BIM_ROMS_modFormulario")))))
          (setq ok T))
        (setq i (1+ i)))))
  ok)

(defun polir:cargar (/ ruta)
  (cond
    ((polir:cargado-p) T)
    ((setq ruta (polir:ruta-dvb))
     (if (vl-catch-all-error-p (vl-catch-all-apply 'vl-vbaload (list ruta)))
       (progn
         (princ "\n[BIM_ROMS] No se pudo cargar el proyecto VBA. Instale \"AutoCAD VBA Enabler\" de su version.")
         nil)
       T))
    (T
     (princ (strcat "\n[BIM_ROMS] No se encontro " *POLIROMS-DVB*
                    ". Copielo junto a POLIROMS.lsp, o use los comandos BR_POL* del plugin BIM_ROMS."))
     nil)))

(defun polir:run (macro / r)
  (if (polir:cargar)
    (progn
      (setq r (vl-catch-all-apply 'vl-vbarun (list macro)))
      (if (vl-catch-all-error-p r)
        (princ (strcat "\n[BIM_ROMS] Error en " macro ": " (vl-catch-all-error-message r))))))
  (princ))

;;; Comando registrado por el plugin .NET (o por AutoCAD)?
(defun polir:existe-p (cmd) (getcname (strcat "_" cmd)))

;;; Define C:<cmd> -> macro VBA, solo si el plugin no lo trae ya
(defun polir:def (cmd macro)
  (if (not (polir:existe-p cmd))
    (eval (list 'defun (read (strcat "C:" cmd)) '() (list 'polir:run macro)))))

;;; Comandos que solo existen en el plugin: si falta, se explica que lo instale
(defun polir:solo-plugin (cmd)
  (if (not (polir:existe-p cmd))
    (eval (list 'defun (read (strcat "C:" cmd)) '()
                (list 'princ (strcat "\n[BIM_ROMS] " cmd " pertenece al plugin BIM_ROMS (BIM_ROMS_Topo.dll). "
                                     "Instalelo con Instalar_BIM_ROMS_C3D.bat."))
                '(princ)))))

;;; ---------------- Panel 4: Poligonal ROMS (suite VBA) ----------------
(foreach par '(("BR_POLIGONA" "POLIROMS") ("BR_POLDIB" "POL_DIBUJAR") ("BR_POLREAP" "POL_REAPLICAR")
               ("BR_POLBOR" "POL_BORRAR") ("BR_POLRES" "POL_RESUMEN") ("BR_POLCUADRO" "POL_CUADRO")
               ("BR_POLLAM" "POL_LAMINA") ("BR_POLXLS" "POL_EXCEL") ("BR_POLCSV" "POL_CSV")
               ("BR_POLMEM" "POL_MEMORIA") ("BR_POLINF" "POL_INFORME") ("BR_POLREINST" "POL_REINSTALAR_FORM"))
  (polir:def (car par) (cadr par)))

;;; ---------------- Paneles 1 a 3: en modo solo VBA se usan las rutinas equivalentes ----------------
(foreach par '(("TOPOPOLIG" "POLIROMS") ("POLIG" "POL_CUADRO") ("BOWDITCH" "POL_INFORME")
               ("MEMBRETE" "POL_LAMINA") ("AUTOLAYOUT" "POL_LAMINA") ("EXPORTGNSS" "POL_CSV")
               ("MEMORIAWORD" "POL_MEMORIA"))
  (polir:def (car par) (cadr par)))
(foreach c '("TRAZAPOL" "ACOTACURVA" "REPLANTEO" "GRILLAUTM" "NORTESC" "LEYENDA" "IMPORTCSV" "EXPORTKML" "BR_TOPO")
  (polir:solo-plugin c))

;;; ---------------- Atajos cortos ----------------
(defun c:POLIROMS () (polir:banner) (polir:run "POLIROMS"))
(defun c:POLDIB ()    (polir:run "POL_DIBUJAR"))
(defun c:POLREAP ()   (polir:run "POL_REAPLICAR"))
(defun c:POLBOR ()    (polir:run "POL_BORRAR"))
(defun c:POLRES ()    (polir:run "POL_RESUMEN"))
(defun c:POLCUADRO () (polir:run "POL_CUADRO"))
(defun c:POLLAM ()    (polir:run "POL_LAMINA"))
(defun c:POLXLS ()    (polir:run "POL_EXCEL"))
(defun c:POLCSV ()    (polir:run "POL_CSV"))
(defun c:POLMEM ()    (polir:run "POL_MEMORIA"))
(defun c:POLINF ()    (polir:run "POL_INFORME"))

(polir:banner)
(princ (if (polir:existe-p "BR_POLIGONA")
         "\nPlugin BIM_ROMS detectado: use la pestana BIM_ROMS Topografia o escriba BR_POLIGONA."
         "\nEscriba POLIROMS para abrir la suite de poligonales BIM_ROMS."))
(princ)

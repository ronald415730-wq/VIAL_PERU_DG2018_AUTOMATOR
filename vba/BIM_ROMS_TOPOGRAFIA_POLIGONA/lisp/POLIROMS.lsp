;;; ==================================================================================
;;;  POLIROMS.lsp  -  Lanzador de BIM_ROMS_TOPOGRAFIA_POLIGONA (VBA para AutoCAD/Civil 3D)
;;;  Ing. Ronald Octavio Muro Sandoval - CIP 292149 - Tel. 906490045
;;;  ronald415730@gmail.com  -  (c) 2026 BIM_ROMS. Todos los derechos reservados.
;;;
;;;  Uso: APPLOAD > POLIROMS.lsp (o agréguelo al "Conjunto de inicio").
;;;       Deje BIM_ROMS_TOPOGRAFIA_POLIGONA.dvb en la misma carpeta que este archivo
;;;       o en una carpeta de la ruta de búsqueda de archivos de soporte.
;;;  Comandos: POLIROMS (formulario) y atajos POLDIB, POLREAP, POLBOR, POLRES,
;;;            POLCUADRO, POLLAM, POLXLS, POLCSV, POLMEM, POLINF.
;;; ==================================================================================
(vl-load-com)

(setq *POLIROMS-DVB* "BIM_ROMS_TOPOGRAFIA_POLIGONA.dvb")
(setq *POLIROMS-LSP-DIR*
  ((lambda (f) (if f (vl-filename-directory f))) (findfile "POLIROMS.lsp")))

(defun polir:banner ()
  (princ "\n+--------------------------------------------------------------------+")
  (princ "\n|  BIM_ROMS  |  TOPOGRAFIA POLIGONAL  v1.0.0                         |")
  (princ "\n|  Ing. Ronald Octavio Muro Sandoval  -  CIP 292149                   |")
  (princ "\n|  Tel. 906490045  -  ronald415730@gmail.com                          |")
  (princ "\n|  (c) 2026 BIM_ROMS. Todos los derechos reservados.                  |")
  (princ "\n+--------------------------------------------------------------------+")
  (princ))

(defun polir:ruta-dvb (/ r)
  (cond
    ((and *POLIROMS-LSP-DIR*
          (findfile (setq r (strcat *POLIROMS-LSP-DIR* "\\" *POLIROMS-DVB*)))) r)
    ((findfile *POLIROMS-DVB*))
    (T nil)))

(defun polir:cargar (/ ruta)
  (if (setq ruta (polir:ruta-dvb))
    (progn
      (if (vl-catch-all-error-p (vl-catch-all-apply 'vl-vbaload (list ruta)))
        (progn (princ "\n[BIM_ROMS] No se pudo cargar el proyecto VBA. ¿Está instalado el módulo VBA de AutoCAD?") nil)
        T))
    (progn
      (princ (strcat "\n[BIM_ROMS] No se encontró " *POLIROMS-DVB*
                     ". Cópielo junto a POLIROMS.lsp o a una carpeta de soporte."))
      nil)))

(defun polir:run (macro / r)
  (if (polir:cargar)
    (progn
      (setq r (vl-catch-all-apply 'vl-vbarun (list macro)))
      (if (vl-catch-all-error-p r)
        (princ (strcat "\n[BIM_ROMS] Error en " macro ": " (vl-catch-all-error-message r))))))
  (princ))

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
(princ "\nEscriba POLIROMS para abrir la suite de poligonales BIM_ROMS.")
(princ)

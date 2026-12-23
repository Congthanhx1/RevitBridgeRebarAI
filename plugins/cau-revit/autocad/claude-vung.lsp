;;; claude-vung.lsp - lenh VUNG: keo NHIEU khung chon vung cho Claude sua.
;;; Keo trai -> phai: chon doi tuong NAM TRON trong khung (Window).
;;; Keo phai -> trai: chon ca doi tuong CHAM khung (Crossing).
;;; Keo tiep khung 2, 3... ; bam Enter (hoac chuot phai) de ket thuc.
;;; Moi khung do co so thu tu (1, 2, 3...) de noi "vung 2 thi lam ...".
;;; Khung + so ve tren layer "_CLAUDE-VUNG" (khong in); lan VUNG moi xoa khung cu.
;;; Doi tuong trong cac khung duoc chon san (grip) de Claude doc.
;;; VUNGXOA: xoa khung do.

(defun claude-vung-layer ()
  (if (not (tblsearch "LAYER" "_CLAUDE-VUNG"))
    (entmake '((0 . "LAYER") (100 . "AcDbSymbolTableRecord") (100 . "AcDbLayerTableRecord")
               (2 . "_CLAUDE-VUNG") (70 . 0) (62 . 1) (6 . "Continuous") (290 . 0)))
  )
)

(defun claude-vung-xoa (/ ss i)
  (if (setq ss (ssget "_X" '((8 . "_CLAUDE-VUNG"))))
    (repeat (setq i (sslength ss)) (entdel (ssname ss (setq i (1- i)))))
  )
)

(defun claude-vung-khung (p1 p2 so / h)
  (entmake (list '(0 . "LWPOLYLINE") '(100 . "AcDbEntity") '(8 . "_CLAUDE-VUNG") '(62 . 1)
                 '(100 . "AcDbPolyline") '(90 . 4) '(70 . 1) '(43 . 0.0)
                 (list 10 (car p1) (cadr p1)) (list 10 (car p2) (cadr p1))
                 (list 10 (car p2) (cadr p2)) (list 10 (car p1) (cadr p2))))
  (setq h (/ (getvar "VIEWSIZE") 40.0))
  (entmake (list '(0 . "TEXT") '(8 . "_CLAUDE-VUNG") '(62 . 1)
                 (list 10 (min (car p1) (car p2)) (+ (max (cadr p1) (cadr p2)) (* 0.3 h)) 0.0)
                 (cons 40 h) (cons 1 (strcat "VUNG " (itoa so)))))
)

(defun c:VUNG (/ p1 p2 kieu ss tong so i)
  (setvar "PICKFIRST" 1)
  (sssetfirst nil nil)
  (claude-vung-xoa)
  (claude-vung-layer)
  (setq tong (ssadd) so 0)
  (while (setq p1 (getpoint (strcat "\nVUNG " (itoa (1+ so)) " - goc thu nhat (Enter = xong): ")))
    (if (setq p2 (getcorner p1 "\n  goc doi dien (trai->phai: nam tron, phai->trai: cham khung): "))
      (progn
        (setq so (1+ so))
        (setq kieu (if (> (car p2) (car p1)) "_W" "_C"))
        (setq ss (ssget kieu p1 p2 '((-4 . "<NOT") (8 . "_CLAUDE-VUNG") (-4 . "NOT>"))))
        (if ss (repeat (setq i (sslength ss)) (ssadd (ssname ss (setq i (1- i))) tong)))
        (claude-vung-khung p1 p2 so)
        (princ (strcat "\n  Vung " (itoa so) ": " (itoa (if ss (sslength ss) 0)) " doi tuong ("
                       (if (= kieu "_W") "nam tron" "cham khung") ")."))
      )
    )
  )
  (if (> (sslength tong) 0) (sssetfirst nil tong))
  (princ (strcat "\nVUNG: " (itoa so) " khung, tong " (itoa (sslength tong))
                 " doi tuong da chon san. Nhan Claude viec can lam, dung bam Esc."))
  (princ)
)

(defun c:VUNGXOA () (claude-vung-xoa) (sssetfirst nil nil) (princ "\nDa xoa khung VUNG.") (princ))

(princ "\nDa nap lenh VUNG (keo nhieu khung, Enter de xong) va VUNGXOA.")
(princ)

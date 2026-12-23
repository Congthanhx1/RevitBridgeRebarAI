;;; cau-sua.lsp - ham sua co canh cho lisp_lo.py (nap mot lan moi ban ve; lo LISP tu nap neu chua co).
;;; (cl:h handle cu moi rong): doi chieu cao TEXT/MTEXT (ma 40) chi khi chieu cao hien tai = cu (+-0.001); rong nhan be rong MTEXT (ma 41).
;;; Tra 1 neu doi, 0 neu khong.
(defun cl:h (h c m w / e d)(if (and (setq e (handent h))(setq d (entget e))(assoc 40 d)(equal (cdr (assoc 40 d)) c 0.001))(progn (setq d (subst (cons 40 m) (assoc 40 d) d))(if (and w (= (cdr (assoc 0 d)) "MTEXT") (assoc 41 d))(setq d (subst (cons 41 (* w (cdr (assoc 41 d)))) (assoc 41 d) d)))(entmod d) 1) 0))
(princ)

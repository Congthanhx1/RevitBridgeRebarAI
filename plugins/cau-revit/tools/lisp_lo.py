"""Chia việc sửa AutoCAD thành các lô LISP ngắn (≤ 1800 ký tự) để gửi qua MCP AutoCAD `system_run_lisp`.

  python <plugin>/tools/lisp_lo.py chu  <vao.json> [--ra lo.json] [--max 1800]
  python <plugin>/tools/lisp_lo.py expr <vao.json> [--ra lo.json] [--max 1800]

- Vì sao: biểu thức dài hơn ~1800 ký tự bị cắt ở dòng lệnh, AutoCAD treo ở dấu nhắc "(_>" tới khi người dùng bấm Esc.
- `chu`: vao.json = [{"h": "6D7FF", "cu": 250, "moi": 375, "rong": 1.5}, ...] — đổi chiều cao TEXT/MTEXT (mã 40)
  CÓ CANH: chỉ đổi khi chiều cao hiện tại còn bằng "cu" (±0,001); "rong" (tuỳ chọn) nhân bề rộng MTEXT (mã 41).
  Mỗi lô trả về số đối tượng đã đổi.
- `expr`: vao.json = ["(biểu thức 1)", "(biểu thức 2)", ...] — gói nhiều biểu thức thành lô (progn ...).
- Hàm canh nằm trong <plugin>/autocad/cau-sua.lsp; mỗi lô tự `load` nếu bản vẽ chưa có hàm, nên lô chỉ chứa lời gọi
  ngắn (giống cách autocad-mcp của puran-water nạp dispatcher một lần rồi gửi lệnh ngắn). --nhung: nhúng cả hàm vào
  từng lô (khi AutoCAD không đọc được đường dẫn plugin).
- Kết quả: lo.json = danh sách chuỗi, gửi lần lượt: call_tool system_run_lisp {"expression": lo[i]}.
  Nên lưu vao.json (giá trị cũ) để hoàn tác: đảo "cu" và "moi".
"""
import argparse
import json
import sys
from pathlib import Path

NAP = (Path(__file__).resolve().parents[1] / 'autocad' / 'cau-sua.lsp').as_posix()

sys.stdout.reconfigure(encoding='utf-8')

# hàm canh: (cl:h handle cu moi rong) -> 1 nếu đổi, 0 nếu không
HAM_CHU = ('(defun cl:h (h c m w / e d)(if (and (setq e (handent h))(setq d (entget e))(assoc 40 d)'
           '(equal (cdr (assoc 40 d)) c 0.001))(progn (setq d (subst (cons 40 m) (assoc 40 d) d))'
           '(if (and w (= (cdr (assoc 0 d)) "MTEXT") (assoc 41 d))(setq d (subst (cons 41 (* w (cdr (assoc 41 d)))) (assoc 41 d) d)))'
           '(entmod d) 1) 0))')


def so(x):
    s = f'{float(x):.6f}'.rstrip('0')
    return s + '0' if s.endswith('.') else s


def goi(dau, items, cuoi, toi_da):
    """Xếp items vào các lô dau + items + cuoi không quá toi_da ký tự."""
    lo, cur = [], []
    for it in items:
        if len(dau) + len(it) + len(cuoi) > toi_da:
            sys.exit(f'Một biểu thức dài {len(it)} ký tự, vượt giới hạn {toi_da}: {it[:80]}…')
        if len(dau) + sum(map(len, cur)) + len(it) + len(cuoi) > toi_da:
            lo.append(dau + ''.join(cur) + cuoi); cur = []
        cur.append(it)
    if cur:
        lo.append(dau + ''.join(cur) + cuoi)
    return lo


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('kieu', choices=['chu', 'expr']); ap.add_argument('vao')
    ap.add_argument('--ra'); ap.add_argument('--max', type=int, default=1800); ap.add_argument('--nhung', action='store_true')
    a = ap.parse_args()
    data = json.loads(Path(a.vao).read_text(encoding='utf-8-sig'))
    if a.kieu == 'chu':
        items = []
        for d in data:
            w = so(d['rong']) if d.get('rong') not in (None, 1, 1.0) else 'nil'
            items.append(f'(cl:h "{d["h"]}" {so(d["cu"])} {so(d["moi"])} {w})')
        nap = HAM_CHU if a.nhung else f'(if (not cl:h)(load "{NAP}"))'
        dau, cuoi = '(progn ' + nap + '(+ 0 ', '))'
    else:
        items = [s.strip() for s in data]
        dau, cuoi = '(progn ', '(princ))'
    lo = goi(dau, items, cuoi, a.max)
    ra = Path(a.ra) if a.ra else Path(a.vao).with_name(Path(a.vao).stem + '-lo.json')
    ra.write_text(json.dumps(lo, ensure_ascii=False, indent=0), encoding='utf-8')
    print(f'{len(items)} mục -> {len(lo)} lô (dài nhất {max(map(len, lo))} ký tự) -> {ra}')


if __name__ == '__main__':
    main()

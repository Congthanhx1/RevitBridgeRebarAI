"""In tờ Revit ra PDF khổ A1 đúng khung tên DWG: khung đen, viền thứ 2 đậm, cắt đúng 841×594, gộp file.

  python <plugin>/tools/in_pdf.py "<regex Số tờ>" --rvt <file.rvt> [--ra <thư mục>] [--chat medium|high|low]
         [--khong-khung] [--vien 20,7,7,7] [--w 2 --wv 6 --lop slope --ten-khung "khung ten"] [--cho 1800]
  python <plugin>/tools/in_pdf.py --chi-cat <thư mục chạy cũ> [--ra ...]     # cắt lại, không gọi Revit

- Ví dụ: `"A1"` (mọi tờ có "A1" trong số tờ), `"^BẢN VẼ 1[02]$"`, `"^T2-A1-01$"`.
- Revit phải đang mở file .rvt đó (add-in bootstrap, xem revit_chay.py). Không Save.
- Trong Revit (mẫu mau/in-pdf): đặt override khung tên (đen, nét --w, lớp viền --lop nét --wv; tắt bằng --khong-khung),
  xuất từng tờ — tờ gọn trong khung in thẳng ISO A1, tờ có gì thò ra ngoài khung in A0 rồi cắt.
- Cắt: dự đoán vị trí khung từ hộp khung + outline tờ (Revit canh giữa outline khi không có title block), rồi dò viền thứ 2
  trên ảnh (cách khung ngoài --vien trái,phải,trên,dưới mm) để chỉnh lệch. In ra khoảng cách viền đo lại trên bản cắt.
- Kết quả: <ra>/<Số - Tên>.pdf và <ra>/TONG HOP.pdf (mặc định <dự án>/xuat/<ngày>-in). Thư mục chạy: <dự án>/in-pdf/<giờ>/.
- View Realistic xuất thành ảnh: A0 + ảnh High ngốn ~14 GB RAM và Revit không nhả RAM giữa các lần → giữ Medium,
  Revit > 10 GB thì khởi động lại trước khi in.
"""
import argparse
import csv
import os
import shutil
import subprocess
import sys
from datetime import datetime
from pathlib import Path

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _chung import DU_AN, PLUGIN

MAU = PLUGIN / 'mau' / 'in-pdf'
K = 72 / 25.4


def ram_revit_mb():
    r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq Revit.exe', '/FO', 'CSV', '/NH'], capture_output=True, text=True, errors='replace')
    for row in csv.reader(r.stdout.splitlines()):
        if len(row) >= 5 and row[0].lower() == 'revit.exe':
            return int(''.join(c for c in row[4] if c.isdigit()) or 0) // 1024
    return None


def cat(work, ra, vien):
    import numpy as np
    import pymupdf

    def prof(page, dpi=60):
        pix = page.get_pixmap(dpi=dpi)
        a = np.frombuffer(pix.samples, dtype=np.uint8).reshape(pix.h, pix.w, pix.n)[:, :, :3]
        ink = a.max(axis=2) < 120
        return ink.mean(axis=1), ink.mean(axis=0), 25.4 / dpi, float(ink.mean())

    def near(p, mm, t, tol=4):
        lo, hi = max(int((t - tol) / mm), 0), int((t + tol) / mm) + 1
        s = p[lo:hi]
        return (lo + int(np.argmax(s))) * mm if len(s) else t

    vt, vp, vtr, vd = vien
    ra.mkdir(parents=True, exist_ok=True)
    tong = pymupdf.open()
    rows = list(csv.reader((work / 'map.tsv').read_text(encoding='utf-8').splitlines(), delimiter='\t'))
    for r in rows:
        if len(r) < 10:
            continue
        fid, name = r[0], r[1]
        bx0, by0, bx1, by1, ox0, oy0, ox1, oy1 = map(float, r[2:10])
        co_khung = len(r) < 11 or r[10] == '1'
        f = work / 'tho' / f'{fid}.pdf'
        if not f.exists():
            print(f'THIẾU {name}: Revit không xuất ra file'); continue
        src = pymupdf.open(f); p = src[0]
        W, H = p.rect.width / K, p.rect.height / K
        cx, cy = (ox0 + ox1) / 2, (oy0 + oy1) / 2
        X0, X1 = W / 2 + bx0 - cx, W / 2 + bx1 - cx
        Y0, Y1 = H / 2 - (by1 - cy), H / 2 - (by0 - cy)
        dx = dy = 0.0
        if co_khung:
            rp, cp, mm, _ = prof(p)
            dx = ((near(cp, mm, X0 + vt) - vt - X0) + (near(cp, mm, X1 - vp) + vp - X1)) / 2
            dy = ((near(rp, mm, Y0 + vtr) - vtr - Y0) + (near(rp, mm, Y1 - vd) + vd - Y1)) / 2
        X0 += dx; X1 += dx; Y0 += dy; Y1 += dy
        bw, bh = X1 - X0, Y1 - Y0
        out = pymupdf.open(); q = out.new_page(width=bw * K, height=bh * K)
        q.show_pdf_page(q.rect, src, 0, clip=pymupdf.Rect(X0 * K, Y0 * K, X1 * K, Y1 * K))
        ten = ''.join('_' if c in '\\/:*?"<>|' else c for c in name)
        dst = ra / f'{ten}.pdf'
        out.save(str(dst) + '.tmp', garbage=3, deflate=True); out.close(); os.replace(str(dst) + '.tmp', dst)
        e = pymupdf.open(dst); rp2, cp2, mm2, muc = prof(e[0])
        do = (f'viền 2: trái {near(cp2, mm2, vt):.1f} phải {bw - near(cp2, mm2, bw - vp):.1f} '
              f'trên {near(rp2, mm2, vtr):.1f} dưới {bh - near(rp2, mm2, bh - vd):.1f}') if co_khung else 'không khung DWG'
        canh = '  ⚠ gần trắng, nghi PDF hỏng (thiếu RAM?)' if muc < 0.006 else ''
        print(f'{name}: {bw:.0f}×{bh:.0f} mm, giấy {W:.0f}×{H:.0f}, lệch {dx:+.1f} {dy:+.1f} | {do} | mực {muc*100:.1f}%{canh}')
        tong.insert_pdf(e); e.close(); src.close()
    if len(tong):
        dst = ra / 'TONG HOP.pdf'
        tong.save(str(dst) + '.tmp', garbage=3, deflate=True); os.replace(str(dst) + '.tmp', dst)
        print(f'Gộp {len(tong)} tờ -> {dst}')


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('to', nargs='?'); ap.add_argument('--rvt', default=os.environ.get('CAU_REVIT_RVT'))
    ap.add_argument('--ra'); ap.add_argument('--chat', default='medium', choices=['low', 'medium', 'high'])
    ap.add_argument('--khong-khung', action='store_true'); ap.add_argument('--vien', default='20,7,7,7')
    ap.add_argument('--w', type=int, default=2); ap.add_argument('--wv', type=int, default=6)
    ap.add_argument('--lop', default='slope'); ap.add_argument('--ten-khung', default='khung ten')
    ap.add_argument('--cho', type=int, default=1800); ap.add_argument('--chi-cat')
    a = ap.parse_args()
    vien = [float(x) for x in a.vien.split(',')]
    ra = Path(a.ra) if a.ra else DU_AN / 'xuat' / f'{datetime.now():%Y%m%d}-in'

    if a.chi_cat:
        cat(Path(a.chi_cat).resolve(), ra, vien); return
    if not a.to or not a.rvt:
        ap.error('cần "<regex Số tờ>" và --rvt <file.rvt> (hoặc biến CAU_REVIT_RVT)')
    mb = ram_revit_mb()
    if mb is None:
        print('REVIT CHƯA MỞ.'); sys.exit(5)
    if mb > 10000:
        print(f'CẢNH BÁO: Revit đang dùng {mb/1024:.1f} GB RAM — xuất view Realistic dễ ra PDF mất chữ/mất hình. '
              'Nên lưu, khởi động lại Revit rồi in.')

    work = DU_AN / 'in-pdf' / f'{datetime.now():%m%d-%H%M%S}'
    work.mkdir(parents=True)
    for f in ('Entry.csproj', 'ReviewEntry.cs'):
        shutil.copy(MAU / f, work / f)
    (work / 'tham-so.txt').write_text(
        f'to={a.to}\nkhung={0 if a.khong_khung else 1}\nchat={a.chat.capitalize()}\nw={a.w}\nwv={a.wv}\n'
        f'lop={a.lop}\ntenkhung={a.ten_khung}\n', encoding='utf-8')
    print(f'Đang in "{a.to}" (ảnh {a.chat}); view Realistic mất vài phút mỗi tờ…', flush=True)
    r = subprocess.run([sys.executable, str(Path(__file__).with_name('revit_chay.py')), str(work), str(Path(a.rvt).resolve()), '--cho', str(a.cho)],
                       capture_output=True, text=True, encoding='utf-8', errors='replace')
    kq = work / 'ket-qua.txt'
    if not kq.exists():
        print('CHƯA CHẠY XONG TRONG REVIT:\n' + (r.stdout + r.stderr)[-2000:])
        print(f'Nếu Revit vẫn đang xuất, chờ xong rồi: python {Path(__file__).name} --chi-cat "{work}" --ra "{ra}"')
        sys.exit(r.returncode or 3)
    print(kq.read_text(encoding='utf-8').strip())
    cat(work, ra, vien)
    mb2 = ram_revit_mb()
    if mb2:
        print(f'Revit sau khi in: {mb2/1024:.1f} GB RAM. Thư mục chạy: {work}')


if __name__ == '__main__':
    main()

"""Kiểm một tờ Revit CHỈ ĐỌC: chữ/dim/tag chồng nhau, viewport/chữ ra ngoài khung tên, ảnh tờ, số thanh so CSV.

  python <plugin>/tools/kiem_to.py <số tờ> --rvt <file.rvt> [--tien-to T2-] [--csv bang-thep.csv] [--cho 900]

- Chạy từ thư mục dự án. Revit phải đang mở file .rvt đó và đã nạp add-in bootstrap (tools/cai_addin.py).
  --rvt có thể bỏ nếu đặt biến môi trường CAU_REVIT_RVT.
- Không mở Transaction, không sửa mô hình; báo cáo ghi IsModified trước/sau để chứng minh.
- Kết quả: <dự án>/kiem-to/<số tờ>-<giờ>/ gồm kiem-to.txt, hop.tsv, thep.tsv, ảnh "s - Sheet - ….png".
- --tien-to: tiền tố Partition để đếm thép (vd "T2-"); --csv: bảng `vi_tri;phi;so_luong;...` (skill doc-pdf-thep)
  để so số thanh theo vị trí (Partition = tiền tố + vi_tri).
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

MAU = PLUGIN / 'mau' / 'kiem-to'


def doc_csv(p):
    """vi_tri -> so_luong (đọc theo tên cột, dấu ; hoặc ,)."""
    txt = Path(p).read_text(encoding='utf-8-sig')
    dl = ';' if txt.count(';') >= txt.count(',') else ','
    rows = list(csv.reader(txt.splitlines(), delimiter=dl))
    h = [c.strip().lower() for c in rows[0]]
    iv = h.index('vi_tri') if 'vi_tri' in h else 0
    isl = h.index('so_luong') if 'so_luong' in h else 2
    out = {}
    for r in rows[1:]:
        if len(r) > max(iv, isl) and r[iv].strip():
            try:
                out[r[iv].strip()] = out.get(r[iv].strip(), 0) + int(float(r[isl].replace('.', '').replace(',', '.')))
            except ValueError:
                pass
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('so_to'); ap.add_argument('--rvt', default=os.environ.get('CAU_REVIT_RVT'))
    ap.add_argument('--tien-to', default=''); ap.add_argument('--csv'); ap.add_argument('--cho', type=int, default=900)
    a = ap.parse_args()
    if not a.rvt:
        print('Thiếu --rvt <file.rvt đang mở trong Revit> (hoặc biến môi trường CAU_REVIT_RVT).'); sys.exit(1)
    a.rvt = str(Path(a.rvt).resolve())

    work = DU_AN / 'kiem-to' / f'{a.so_to}-{datetime.now():%m%d-%H%M%S}'
    work.mkdir(parents=True)
    for f in ('Entry.csproj', 'ReviewEntry.cs'):
        shutil.copy(MAU / f, work / f)
    (work / 'tham-so.txt').write_text(f'{a.so_to}\n{a.tien_to}\n', encoding='utf-8')

    r = subprocess.run([sys.executable, str(Path(__file__).with_name('revit_chay.py')), str(work), a.rvt, '--cho', str(a.cho)],
                       capture_output=True, text=True, encoding='utf-8', errors='replace')
    bc = work / 'kiem-to.txt'
    if not bc.exists():
        print('CHƯA CHẠY ĐƯỢC TRONG REVIT:\n' + (r.stdout + r.stderr)[-2500:])
        shutil.rmtree(work, ignore_errors=True)
        sys.exit(r.returncode or 3)

    lines = bc.read_text(encoding='utf-8').splitlines()
    # tóm tắt: dòng tiêu đề + tối đa 8 dòng mỗi mục
    out, n = [], 0
    for ln in lines:
        if not ln.startswith('  '):
            out.append(ln); n = 0
        elif n < 8:
            out.append(ln); n += 1
        elif n == 8:
            out.append('  … (xem kiem-to.txt)'); n += 1
    print('\n'.join(out))

    if a.csv:
        rv = {}
        for row in (work / 'thep.tsv').read_text(encoding='utf-8-sig').splitlines()[1:]:
            p, sl, _ = row.split('\t')
            rv[p[len(a.tien_to):] if p.startswith(a.tien_to) else p] = int(sl)
        hs = doc_csv(a.csv)
        lech = [(k, hs.get(k), rv.get(k)) for k in sorted(set(hs) | set(rv)) if hs.get(k) != rv.get(k)]
        print(f'THÉP so CSV: {len(hs)} vị trí hồ sơ, {len(rv)} Partition "{a.tien_to}*" trong mô hình, lệch {len(lech)}')
        for k, h, m in lech[:15]:
            print(f'  {k}: hồ sơ {h if h is not None else "-"} / mô hình {m if m is not None else "-"}')
    anh = sorted(work.glob('s - *.png'))
    print(f'Ảnh: {anh[0] if anh else "(không xuất được)"}')
    print(f'Đầy đủ: {bc}')


if __name__ == '__main__':
    main()

"""Kiểm cốt thép CHỈ ĐỌC trong Revit đang mở: va chạm thép–thép, thép ra ngoài bê tông, lớp bảo vệ, số thanh + kg so CSV.

  python <plugin>/tools/kiem_thep.py --rvt <file.rvt> [--tien-to T2-] [--host 123456,234567] [--csv bang-thep.csv]
         [--dung-sai 1] [--khe-min 25] [--lop-bv 50|0] [--toi-da 30000] [--cho 1800]

- Bước 4 của quy trình (sau khi dựng/sửa thép, trước khi xuất). Không mở Transaction; báo cáo ghi IsModified trước/sau.
- Phạm vi: --tien-to (Partition bắt đầu bằng, vd "T2-") và/hoặc --host (id cấu kiện). Cả mô hình thì chậm — nên thu hẹp.
- Va chạm: khoảng cách tim hai đoạn thanh < (d1+d2)/2 − dung sai. PHẢI SỬA khi đâm sâu > 1/4 đường kính nhỏ và > 3 mm;
  "chạm nhẹ" (dịch tránh vài mm) và "nối chồng?" (song song cùng Partition) chỉ để xem.
- Khe hở nhỏ (xem): thanh song song khác nhóm, khe thông thủy < --khe-min mm (0 = bỏ). Cảnh báo Revit dính tới thép: đếm theo loại.
- Ra ngoài host: phần ra không khí > 10 mm = PHẢI SỬA; phần nằm trong khối bê tông khác = thép chờ (xem).
- Lớp bảo vệ (ước): theo --lop-bv mm, mặc định lấy Cover của host; 0 = bỏ bước này (nhanh hơn). Mặt nối, thép chờ cũng bị đếm.
- --csv: bảng `vi_tri;phi;so_luong;L_mm;tong_m;kg` (skill doc-pdf-thep) → so số thanh và kg theo Partition = tiền tố + vi_tri.
- Kết quả: <dự án>/kiem-thep/<phạm vi>-<giờ>/ gồm kiem-thep.txt, va-cham.tsv, khe-ho.tsv, ngoai-host.tsv, lop-bv.tsv, thep.tsv.
  Chọn + zoom tới thanh PHẢI SỬA trong Revit: `python <plugin>/tools/chon.py --rvt <file> --tu <thư mục kết quả>`.
  Mã thoát 0 = không có mục PHẢI SỬA, 1 = có, khác = chưa chạy được.
"""
import argparse
import csv
import os
import re
import shutil
import subprocess
import sys
from datetime import datetime
from pathlib import Path

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _chung import DU_AN, PLUGIN

MAU = PLUGIN / 'mau' / 'kiem-thep'


def so_vn(s):
    s = (s or '').strip().replace(' ', '')
    if not s:
        return None
    if ',' in s and '.' in s:
        s = s.replace('.', '').replace(',', '.')
    elif ',' in s:
        s = s.replace(',', '.')
    elif re.fullmatch(r'\d{1,3}(\.\d{3})+', s):      # 13.620 = mười ba nghìn (số kiểu Việt Nam)
        s = s.replace('.', '')
    try:
        return float(s)
    except ValueError:
        return None


def doc_csv(p):
    """vi_tri -> (so_luong, kg) — đọc theo tên cột, dấu ; hoặc ,."""
    txt = Path(p).read_text(encoding='utf-8-sig')
    dl = ';' if txt.count(';') >= txt.count(',') else ','
    rows = list(csv.reader(txt.splitlines(), delimiter=dl))
    h = [c.strip().lower() for c in rows[0]]
    iv = h.index('vi_tri') if 'vi_tri' in h else 0
    isl = h.index('so_luong') if 'so_luong' in h else None
    ikg = h.index('kg') if 'kg' in h else None
    out = {}
    for r in rows[1:]:
        if len(r) <= iv or not r[iv].strip():
            continue
        k = r[iv].strip(); sl0, kg0 = out.get(k, (0, 0.0))
        sl = so_vn(r[isl]) if isl is not None and isl < len(r) else None
        kg = so_vn(r[ikg]) if ikg is not None and ikg < len(r) else None
        out[k] = (sl0 + int(sl or 0), kg0 + (kg or 0))
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('--rvt', default=os.environ.get('CAU_REVIT_RVT')); ap.add_argument('--tien-to', default='')
    ap.add_argument('--host', default=''); ap.add_argument('--csv'); ap.add_argument('--dung-sai', default='1'); ap.add_argument('--khe-min', default='25')
    ap.add_argument('--lop-bv', default=''); ap.add_argument('--toi-da', default='30000'); ap.add_argument('--cho', type=int, default=1800)
    a = ap.parse_args()
    if not a.rvt:
        ap.error('thiếu --rvt <file.rvt đang mở trong Revit> (hoặc biến CAU_REVIT_RVT)')
    if not a.tien_to and not a.host:
        print('CẢNH BÁO: không có --tien-to/--host → kiểm cả mô hình, có thể rất lâu.')
    ten = re.sub(r'[^\w-]+', '_', a.tien_to or a.host or 'tat-ca').strip('_') or 'tat-ca'
    work = DU_AN / 'kiem-thep' / f'{ten}-{datetime.now():%m%d-%H%M%S}'
    work.mkdir(parents=True)
    for f in ('Entry.csproj', 'ReviewEntry.cs'):
        shutil.copy(MAU / f, work / f)
    (work / 'tham-so.txt').write_text(f'tien_to={a.tien_to}\nhost={a.host}\ndung_sai={a.dung_sai}\nkhe_min={a.khe_min}\nlop_bv={a.lop_bv}\ntoi_da={a.toi_da}\n', encoding='utf-8')

    r = subprocess.run([sys.executable, str(Path(__file__).with_name('revit_chay.py')), str(work), str(Path(a.rvt).resolve()), '--cho', str(a.cho)],
                       capture_output=True, text=True, encoding='utf-8', errors='replace')
    bc = work / 'kiem-thep.txt'
    if not bc.exists():
        print('CHƯA CHẠY XONG TRONG REVIT:\n' + (r.stdout + r.stderr)[-2500:]); sys.exit(r.returncode or 3)
    txt = bc.read_text(encoding='utf-8')
    print(txt.strip())

    lech = []
    if a.csv:
        rv = {}
        for row in (work / 'thep.tsv').read_text(encoding='utf-8-sig').splitlines()[1:]:
            p, sl, _, kg = row.split('\t')
            rv[p[len(a.tien_to):] if p.startswith(a.tien_to) else p] = (int(sl), float(kg))
        hs = doc_csv(a.csv)
        for k in sorted(set(hs) | set(rv)):
            h, m = hs.get(k), rv.get(k)
            if h is None or m is None or h[0] != m[0] or (h[1] and abs(h[1] - m[1]) > max(1.0, 0.02 * h[1])):
                lech.append((k, h, m))
        kh, km = sum(v[1] for v in hs.values()), sum(v[1] for v in rv.values())
        print(f'SO CSV: {len(hs)} vị trí hồ sơ / {len(rv)} Partition "{a.tien_to}*"; lệch {len(lech)} '
              f'(số thanh khác, hoặc kg lệch > 2%); tổng kg hồ sơ {kh:,.1f} / mô hình {km:,.1f}')
        for k, h, m in lech[:20]:
            print(f'  {k}: hồ sơ {f"{h[0]} thanh, {h[1]:.1f} kg" if h else "-"} / mô hình {f"{m[0]} thanh, {m[1]:.1f} kg" if m else "-"}')

    phai_sua = sum(int(x) for x in re.findall(r'(\d+) (?:cặp|thanh) PHẢI SỬA', txt))
    print(f'\nKẾT LUẬN: {"CÒN " + str(phai_sua) + " mục PHẢI SỬA" if phai_sua else "không có mục PHẢI SỬA"}'
          f'{f", {len(lech)} vị trí lệch CSV" if lech else ""}. Đầy đủ: {work}'
          + (f'\nXem tận nơi: python {Path(__file__).with_name("chon.py")} --rvt "{a.rvt}" --tu "{work}"' if phai_sua else ''))
    sys.exit(1 if phai_sua or lech else 0)


if __name__ == '__main__':
    main()

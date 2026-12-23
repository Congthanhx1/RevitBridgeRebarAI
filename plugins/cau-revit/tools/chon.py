"""Chọn và zoom tới phần tử trong Revit đang mở — thường là thanh thép lỗi do kiem_thep.py báo. Không sửa mô hình.

  python <plugin>/tools/chon.py --rvt <file.rvt> 123456 234567 ...
  python <plugin>/tools/chon.py --rvt <file.rvt> --tu <thư mục kiem-thep/...>  [--loai "PHẢI SỬA"] [--toi-da 50]

- --tu: đọc va-cham.tsv (cả hai id của cặp) và ngoai-host.tsv của lần kiểm, lấy dòng có loại = --loai.
- Revit phải đang hiện cửa sổ của đúng file đó. Phần tử được chọn (xanh) và zoom tới trong view hiện tại.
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


def doc_loi(thu_muc, loai):
    """Mỗi cặp nhóm (partition) lấy một ví dụ nặng nhất trước, rồi mới tới các cặp còn lại."""
    ids, sau, gap = [], [], set()
    for ten, cot in (('va-cham.tsv', ('id_a', 'id_b')), ('ngoai-host.tsv', ('id',))):
        f = Path(thu_muc) / ten
        if not f.exists():
            continue
        for r in csv.DictReader(f.read_text(encoding='utf-8-sig').splitlines(), delimiter='\t'):
            if r.get('loai') == loai:
                nhom = (ten,) + tuple(sorted((r.get('partition_a') or r.get('partition') or '', r.get('partition_b') or '')))
                (sau if nhom in gap else ids).extend(r[c] for c in cot if r.get(c)); gap.add(nhom)
    return list(dict.fromkeys(ids + sau))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('ids', nargs='*'); ap.add_argument('--rvt', default=os.environ.get('CAU_REVIT_RVT'))
    ap.add_argument('--tu'); ap.add_argument('--loai', default='PHẢI SỬA'); ap.add_argument('--toi-da', type=int, default=50)
    a = ap.parse_args()
    ids = list(a.ids) + (doc_loi(a.tu, a.loai) if a.tu else [])
    if not ids:
        print('Không có id nào để chọn.'); sys.exit(0)
    if not a.rvt:
        ap.error('thiếu --rvt')
    if len(ids) > a.toi_da:
        print(f'{len(ids)} id, chỉ chọn {a.toi_da} id đầu (mỗi cặp nhóm một ví dụ trước).'); ids = ids[:a.toi_da]
    work = DU_AN / 'chon' / f'{datetime.now():%m%d-%H%M%S}'; work.mkdir(parents=True)
    for f in ('Entry.csproj', 'ReviewEntry.cs'):
        shutil.copy(PLUGIN / 'mau' / 'chon' / f, work / f)
    (work / 'ids.txt').write_text('\n'.join(ids) + '\n', encoding='utf-8')
    r = subprocess.run([sys.executable, str(Path(__file__).with_name('revit_chay.py')), str(work), str(Path(a.rvt).resolve()), '--cho', '120'],
                       capture_output=True, text=True, encoding='utf-8', errors='replace')
    kq = work / 'ket-qua.txt'
    print(kq.read_text(encoding='utf-8').strip() if kq.exists() else 'CHƯA CHẠY ĐƯỢC:\n' + (r.stdout + r.stderr)[-1500:])


if __name__ == '__main__':
    main()

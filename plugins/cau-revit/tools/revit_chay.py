"""Build một project C# và chạy trong Revit đang mở qua bootstrap MoCau (sự kiện Idling).

  python <plugin>/tools/revit_chay.py <thu_muc_csproj> <file.rvt> [--cho 900]

- Project phải có lớp MoCau.ReviewEntry với hàm
    public static void BuildThenReview(Autodesk.Revit.ApplicationServices.Application app, string rvtPath, string workDir)
  (mẫu: <plugin>/mau/revit-entry/). Hàm nên kiểm tra Document.PathName == rvtPath rồi mới sửa.
- Revit phải đang mở file .rvt đó và đã nạp add-in bootstrap (cài một lần: python <plugin>/tools/cai_addin.py).
- Thư viện C# dùng chung (<plugin>/mau/thu-vien) được truyền vào build qua -p:ThuVien=…
- Kết quả: in phần log mới của bootstrap, rồi in ket-qua.txt / error.txt mà hàm của bạn ghi vào <workDir>.
- Hết giờ chờ: nếu Revit đã nhận job (file yêu cầu đã mất) thì job VẪN ĐANG CHẠY — chờ rồi đọc <workDir>/ket-qua.txt,
  đừng gửi lại; nếu Revit chưa nhận thì huỷ yêu cầu để lần mở Revit sau không tự chạy.
  Mã thoát: 0 xong, 1 build lỗi, 2 lỗi trong job, 3 Revit chưa nhận, 7 Revit đang chạy dở.
- Cảnh báo khi Revit dùng > 10 GB RAM (xuất view Realistic dễ hỏng); chỉ giữ 3 thư mục run-* mới nhất.
- --thu: CHẠY THỬ — bootstrap bọc job trong TransactionGroup rồi hoàn tác; in số phần tử sẽ thêm/sửa/xoá theo category
  (chay-thu.txt). Dùng trước job sửa nhiều/xoá; không dùng cho job chỉ xuất PDF/ảnh. Cần bootstrap v2
  (`python <plugin>/tools/cai_addin.py --cap-nhat` khi Revit đang tắt).
- Mỗi lần chạy ghi một dòng JSON vào <dự án>/nhat-ky-revit/<năm-tháng>.jsonl (giờ, job, file, thử/thật, mã thoát,
  số thay đổi) — tra lại job nào đã đụng mô hình.
- Job có file KHONG-CHAY-LAI.txt (trong thư mục project hoặc thư mục cha) bị từ chối: chạy lại sẽ xoá phần
  Chủ dự án đã sửa tay. Chỉ chạy khi Chủ dự án đồng ý rõ, thêm --force. Khoá một job:
    python <plugin>/tools/revit_chay.py --khoa <thu_muc> "lý do"
"""
import argparse
import csv
import shutil
import subprocess
import sys
import time
from datetime import datetime
from pathlib import Path

import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _chung import DU_AN, THU_VIEN, tim_marker
import json

KHOA = 'KHONG-CHAY-LAI.txt'

if len(sys.argv) >= 3 and sys.argv[1] == '--khoa':
    d = Path(sys.argv[2]).resolve()
    if not d.is_dir():
        sys.exit(f'Không có thư mục {d}')
    ly_do = ' '.join(sys.argv[3:]) or 'Chủ dự án đã sửa tay phần job này dựng.'
    (d / KHOA).write_text(f'{datetime.now():%Y-%m-%d}: {ly_do}\n', encoding='utf-8')
    print(f'Đã khoá {d.name}: {ly_do}'); sys.exit(0)

ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
ap.add_argument('work'); ap.add_argument('rvt'); ap.add_argument('--cho', type=int, default=900, help='giây chờ tối đa')
ap.add_argument('--force', action='store_true', help='chạy cả job đã khoá (chỉ khi Chủ dự án đồng ý)')
ap.add_argument('--thu', action='store_true', help='chạy thử rồi hoàn tác (cần bootstrap v2)')
a = ap.parse_args()

work = Path(a.work).resolve()
khoa = next((d / KHOA for d in (work, work.parent) if (d / KHOA).exists()), None)
if khoa and not a.force:
    print(f'TỪ CHỐI: job {work.name} đã khoá ({khoa}).\n{khoa.read_text(encoding="utf-8", errors="replace").strip()}\n'
          'Chạy lại sẽ làm hỏng phần đã sửa. Viết job vá nhỏ giữ id, hoặc xin Chủ dự án rồi thêm --force.')
    sys.exit(4)
if khoa:
    print(f'CẢNH BÁO: chạy job đã khoá bằng --force ({khoa.name}).')
proj = next(work.glob('*.csproj'), None) or sys.exit(f'Không có .csproj trong {work}')
marker = tim_marker()
if marker is None or not marker.parent.exists():
    print('CHƯA CÀI ADD-IN BOOTSTRAP: chạy `python ' + str(Path(__file__).with_name('cai_addin.py')) + '` rồi mở lại Revit '
          '(hoặc đặt biến môi trường CAU_REVIT_MARKER).'); sys.exit(6)
logf = marker.with_name('startup-log.txt')
if marker.exists():
    sys.exit('Bootstrap đang bận (còn file yêu cầu cũ). Chờ Revit chạy xong hoặc xoá file nếu chắc chắn treo.')
# Revit tắt mà vẫn ghi file yêu cầu thì lần mở Revit sau nó tự chạy job -> dừng sớm.
_tl = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq Revit.exe', '/FO', 'CSV', '/NH'], capture_output=True, text=True, errors='replace')
_rv = [r for r in csv.reader(_tl.stdout.splitlines()) if len(r) >= 5 and r[0].lower() == 'revit.exe']
if not _rv:
    print('REVIT CHƯA MỞ: mở Revit 2027 với đúng file .rvt rồi chạy lại.'); sys.exit(5)
_mb = int(''.join(c for c in _rv[0][4] if c.isdigit()) or 0) // 1024
if _mb > 10000:
    print(f'CẢNH BÁO: Revit đang dùng {_mb / 1024:.1f} GB RAM — job nặng (xuất PDF view Realistic) dễ hỏng; nên lưu và mở lại Revit.')
if a.thu:
    _log = logf.read_text(encoding='utf-8', errors='replace') if logf.exists() else ''
    _dk = [l for l in _log.splitlines() if l.startswith('Revit registered')]
    if not _dk or 'bootstrap v2' not in _dk[-1]:
        print('KHÔNG CHẠY THỬ ĐƯỢC: bootstrap đang nạp là bản cũ (chưa có hoàn tác). Tắt Revit, chạy '
              f'`python {Path(__file__).with_name("cai_addin.py")} --cap-nhat`, mở lại Revit.'); sys.exit(8)


def ghi_nhat_ky(ma, ghi_chu=''):
    try:
        f = DU_AN / 'nhat-ky-revit' / f'{datetime.now():%Y-%m}.jsonl'; f.parent.mkdir(exist_ok=True)
        td = work / ('chay-thu.txt' if a.thu else 'thay-doi.txt')
        tom = ' '.join(l for l in td.read_text(encoding='utf-8').splitlines() if l[:4] in ('THÊM', 'SỬA ', 'XOÁ')) if td.exists() and td.stat().st_mtime > t0 else ''
        with f.open('a', encoding='utf-8') as g:
            g.write(json.dumps({'gio': f'{datetime.now():%Y-%m-%d %H:%M:%S}', 'job': str(work), 'rvt': str(Path(a.rvt).resolve()),
                                'thu': a.thu, 'ma': ma, 'giay': round(time.time() - t0), 'thay_doi': tom, 'ghi_chu': ghi_chu}, ensure_ascii=False) + '\n')
    except Exception:
        pass


# chỉ giữ 3 thư mục run-* mới nhất (mỗi lần build để lại một bản DLL)
for _old in sorted(work.glob('run-*'), key=lambda p: p.stat().st_mtime)[:-3]:
    shutil.rmtree(_old, ignore_errors=True)

out = work / f'run-{datetime.now():%H%M%S}'
b = subprocess.run(['dotnet', 'build', str(proj), '-c', 'Release', '--nologo', '-v:q', '-p:NoWarn=MSB3277', f'-p:ThuVien={THU_VIEN}{os.sep}', '-o', str(out)],
                   capture_output=True, text=True, encoding='utf-8', errors='replace')
if b.returncode:
    print('BUILD LỖI'); print('\n'.join(l for l in b.stdout.splitlines() if 'error' in l)[:4000]); sys.exit(1)
name = next((l.split('<AssemblyName>')[1].split('<')[0] for l in proj.read_text(encoding='utf-8').splitlines()
             if '<AssemblyName>' in l), proj.stem)
dll = out / f'{name}.dll'
start = logf.stat().st_size if logf.exists() else 0
marker.write_text(f'{dll}\n{Path(a.rvt).resolve()}\n{work}\n' + ('thu\n' if a.thu else ''), encoding='utf-8')
subprocess.run(['powershell', '-NoProfile', '-Command',
                '$p=Get-Process Revit -ErrorAction SilentlyContinue|Select-Object -First 1;'
                'if($p){(New-Object -ComObject WScript.Shell).AppActivate($p.Id)|Out-Null}'], capture_output=True)
print(f'Đã gửi {dll.name} cho Revit{" (CHẠY THỬ, sẽ hoàn tác)" if a.thu else ""}. Chờ tối đa {a.cho}s…')
t0 = time.time()


def danh_thuc():
    """Idling chỉ phát khi cửa sổ Revit có thông điệp; Revit nằm yên có thể không nhận job. Gửi WM_NULL (vô hại) để nó chạy vòng lặp."""
    try:
        import ctypes
        from ctypes import wintypes
        u = ctypes.windll.user32; pid = wintypes.DWORD()

        @ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
        def f(h, _):
            u.GetWindowThreadProcessId(wintypes.HWND(h), ctypes.byref(pid))
            if pid.value == int(_rv[0][1]) and u.IsWindowVisible(wintypes.HWND(h)):
                u.PostMessageW(wintypes.HWND(h), 0, 0, 0)
            return True
        u.EnumWindows(f, 0)
    except Exception:
        pass


while time.time() - t0 < a.cho:
    if marker.exists():
        danh_thuc()
    time.sleep(1 if time.time() - t0 < 30 else 3)
    if logf.exists() and logf.stat().st_size > start:
        with logf.open(encoding='utf-8', errors='replace') as f:
            f.seek(start); new = f.read()
        if 'finished' in new or 'Exception' in new:
            print(new[-4000:])
            time.sleep(0.5)  # chờ bootstrap ghi xong thay-doi.txt / chay-thu.txt
            for ten in ('chay-thu.txt' if a.thu else 'thay-doi.txt', 'ket-qua.txt', 'error.txt'):
                fk = work / ten
                if fk.exists() and fk.stat().st_mtime > t0:
                    print(f'--- {ten} ---\n' + fk.read_text(encoding='utf-8', errors='replace')[:3000])
            ma = 0 if 'finished' in new and 'Exception' not in new else 2
            ghi_nhat_ky(ma); sys.exit(ma)
if marker.exists():
    marker.unlink(missing_ok=True)
    print('HẾT GIỜ CHỜ: Revit CHƯA NHẬN job (đang có hộp thoại? đang bận lệnh khác? chưa nạp bootstrap?). '
          'Đã huỷ yêu cầu để Revit không tự chạy về sau. Đóng hộp thoại trong Revit rồi chạy lại.'); ghi_nhat_ky(3, 'chưa nhận'); sys.exit(3)
print('HẾT GIỜ CHỜ nhưng Revit ĐÃ NHẬN job và vẫn đang chạy (thường là xuất PDF/ảnh lâu). ĐỪNG gửi lại. '
      f'Chờ Revit rảnh rồi đọc {work / "ket-qua.txt"} (log: {logf}).'); ghi_nhat_ky(7, 'đang chạy dở'); sys.exit(7)

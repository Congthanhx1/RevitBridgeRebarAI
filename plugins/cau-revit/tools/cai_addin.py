"""Cài add-in bootstrap cho Revit (một lần mỗi máy): build revit-addin/ rồi ghi file .addin.

  python <plugin>/tools/cai_addin.py [--nam 2027] [--dich <thư mục cài DLL>]

- Đã có add-in MoCau.Automation (file .addin bất kỳ trong thư mục Addins) thì KHÔNG cài thêm, chỉ báo đường dẫn
  (hai add-in cùng lớp sẽ trùng AddInId).
- DLL cài vào %LOCALAPPDATA%/cau-revit/bootstrap (mặc định), ngoài thư mục plugin để plugin cập nhật không xoá DLL.
- Add-in chạy DLL do revit_chay.py gửi qua file review-request.txt cạnh DLL, trong sự kiện Idling của Revit.
- Cài xong phải mở lại Revit.
- --cap-nhat: build lại add-in của plugin ĐÈ vào thư mục bootstrap đang dùng (giữ file .addin, sao lưu DLL cũ thành .bak).
  Phải tắt Revit trước (DLL đang bị khoá). Bootstrap v2 có chạy thử/hoàn tác và ghi thay-doi.txt.
"""
import argparse
import os
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _chung import PLUGIN, thu_muc_addins, tim_marker

ADDIN = """<?xml version="1.0" encoding="utf-8"?>
<RevitAddIns>
  <AddIn Type="Application">
    <Name>Cau Revit Bootstrap</Name>
    <Assembly>{dll}</Assembly>
    <AddInId>{guid}</AddInId>
    <FullClassName>MoCau.Automation</FullClassName>
    <VendorId>CAUR</VendorId>
    <VendorDescription>Chạy mã C# do plugin cau-revit gửi tới (sự kiện Idling).</VendorDescription>
  </AddIn>
</RevitAddIns>
"""

ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
ap.add_argument('--nam', default=os.environ.get('CAU_REVIT_NAM', '2027'))
ap.add_argument('--cap-nhat', action='store_true')
ap.add_argument('--dich', default=str(Path(os.environ.get('LOCALAPPDATA', '.')) / 'cau-revit' / 'bootstrap'))
a = ap.parse_args()
os.environ['CAU_REVIT_NAM'] = a.nam

cu = tim_marker()
if cu is not None and a.cap_nhat:
    if 'Revit.exe' in subprocess.run(['tasklist', '/FI', 'IMAGENAME eq Revit.exe', '/NH'], capture_output=True, text=True, errors='replace').stdout:
        sys.exit('Đang mở Revit: tắt Revit rồi chạy lại --cap-nhat (DLL bootstrap đang bị khoá).')
    dll = cu.parent / 'MoCauBootstrap.dll'
    if dll.exists():
        import shutil; shutil.copy2(dll, dll.with_suffix('.dll.bak'))
    b = subprocess.run(['dotnet', 'build', str(PLUGIN / 'revit-addin' / 'MoCauBootstrap.csproj'), '-c', 'Release', '--nologo', '-v:q', '-o', str(cu.parent)],
                       capture_output=True, text=True, encoding='utf-8', errors='replace')
    import shutil
    for d in ('obj', 'bin'):
        shutil.rmtree(PLUGIN / 'revit-addin' / d, ignore_errors=True)
    if b.returncode:
        print('BUILD LỖI (giữ DLL cũ)'); print('\n'.join(l for l in b.stdout.splitlines() if 'error' in l)[:3000]); sys.exit(1)
    print(f'Đã cập nhật bootstrap v2 tại {cu.parent} (bản cũ: MoCauBootstrap.dll.bak). Mở lại Revit.'); sys.exit(0)
if cu is not None:
    print(f'Đã có add-in bootstrap: {cu.parent}. Không cài thêm.'); sys.exit(0)

api = Path(f'C:/Program Files/Autodesk/Revit {a.nam}/RevitAPI.dll')
if not api.exists():
    sys.exit(f'Không thấy {api}. Plugin cần Revit {a.nam}.')

dich = Path(a.dich)
b = subprocess.run(['dotnet', 'build', str(PLUGIN / 'revit-addin' / 'MoCauBootstrap.csproj'), '-c', 'Release', '--nologo', '-v:q',
                    '-o', str(dich)], capture_output=True, text=True, encoding='utf-8', errors='replace')
if b.returncode:
    print('BUILD LỖI'); print('\n'.join(l for l in b.stdout.splitlines() if 'error' in l)[:3000]); sys.exit(1)

d = thu_muc_addins(); d.mkdir(parents=True, exist_ok=True)
f = d / 'CauRevitBootstrap.addin'
f.write_text(ADDIN.format(dll=dich / 'MoCauBootstrap.dll', guid='5C0E2A71-3B8D-4F6A-9C21-CA0A7E1B2D27'), encoding='utf-8')
print(f'Đã cài: {f}\nDLL: {dich}\nMở lại Revit {a.nam} để nạp add-in.')

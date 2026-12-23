"""Cài bộ skill cau-revit cho ChatGPT Codex và Gemini CLI (Claude Code: xem HUONG-DAN.md).

  python cai_dat.py                          cài skill cho người dùng hiện tại
  python cai_dat.py --du-an "D:/Cau ABC"     thêm AGENTS.md, GEMINI.md và du-an/ vào thư mục dự án (không ghi đè file có sẵn)
  python cai_dat.py --go                     gỡ

Chép công cụ vào ~/cau-revit và skill vào ~/.agents/skills (Codex và Gemini CLI cùng đọc thư mục này).
"""
import argparse, importlib.util, re, shutil, subprocess, sys
from pathlib import Path

sys.stdout.reconfigure(encoding='utf-8')
GOC = Path(__file__).resolve().parent
NGUON = GOC / 'plugins' / 'cau-revit'
SKILLS = [p.parent.name for p in sorted(NGUON.glob('skills/*/SKILL.md'))]
DAU = '.cau-revit'   # đánh dấu thư mục do bộ cài tạo, chỉ những thư mục này mới bị thay/xoá


def xoa(d):
    if d.exists():
        if not (d / DAU).exists():
            sys.exit(f'DỪNG: {d} đã có và không do bộ cài này tạo. Đổi tên thư mục đó rồi chạy lại.')
        shutil.rmtree(d)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('--du-an'); ap.add_argument('--go', action='store_true'); ap.add_argument('--home', default=str(Path.home()))
    a = ap.parse_args()
    home = Path(a.home).resolve(); dich = home / 'cau-revit'; sk = home / '.agents' / 'skills'
    ds = [dich] + [sk / s for s in SKILLS]
    for d in ds:                       # kiểm hết trước khi động vào bất cứ thư mục nào
        if d.exists() and not (d / DAU).exists():
            sys.exit(f'DỪNG: {d} đã có và không do bộ cài này tạo. Đổi tên thư mục đó rồi chạy lại.')
    for d in ds:
        xoa(d)
    if a.go:
        print('Đã gỡ skill và công cụ. Add-in Revit (nếu đã cài) giữ nguyên.'); return
    shutil.copytree(NGUON, dich, ignore=shutil.ignore_patterns('__pycache__', 'obj', 'bin')); (dich / DAU).touch()
    for s in SKILLS:
        shutil.copytree(NGUON / 'skills' / s, sk / s); (sk / s / DAU).touch()
        f = sk / s / 'SKILL.md'
        t, n = re.subn(r'`<plugin>` = thư mục skill này lùi 2 cấp( \([^)]*\))?',
                       lambda m: f'`<plugin>` = `{dich.as_posix()}` (đường dẫn có dấu cách thì bọc ngoặc kép)', f.read_text(encoding='utf-8'))
        if n != 1:
            sys.exit(f'LỖI: không thay được đường dẫn <plugin> trong {f}')
        f.write_text(t, encoding='utf-8', newline='\n')
    print(f'Đã cài {len(SKILLS)} skill vào {sk}\nCông cụ: {dich}')
    if a.du_an:
        da = Path(a.du_an); (da / 'du-an').mkdir(parents=True, exist_ok=True)
        for ten, nd in (('AGENTS.md', (GOC / 'AGENTS-MAU.md').read_text(encoding='utf-8').replace('{PLUGIN}', dich.as_posix())),
                        ('GEMINI.md', '@./AGENTS.md\n'), ('du-an/ten-cau.md', (NGUON / 'mau' / 'du-an-mau.md').read_text(encoding='utf-8'))):
            f = da / ten
            if f.exists():
                print(f'Giữ nguyên {f} (đã có)')
            else:
                f.write_text(nd, encoding='utf-8', newline='\n'); print(f'Đã tạo {f}')
    print('\nKiểm máy:')
    for ten, co, cach in (
        ('Revit 2027', Path('C:/Program Files/Autodesk/Revit 2027/RevitAPI.dll').exists(), 'cài Revit 2027'),
        ('.NET SDK 10', bool(shutil.which('dotnet')) and '\n10.' in '\n' + subprocess.run(['dotnet', '--list-sdks'], capture_output=True, text=True).stdout, 'cài .NET SDK 10'),
        ('pymupdf', importlib.util.find_spec('pymupdf') is not None, 'python -m pip install pymupdf'),
        ('numpy', importlib.util.find_spec('numpy') is not None, 'python -m pip install numpy')):
        print(f'  {"OK   " if co else "THIẾU"} {ten}{"" if co else "  -> " + cach}')
    print(f'\nBước cuối (một lần, lúc Revit đang tắt): python "{dich.as_posix()}/tools/cai_addin.py"\nRồi mở lại Revit và mở lại Codex/Gemini CLI.')


if __name__ == '__main__':
    main()

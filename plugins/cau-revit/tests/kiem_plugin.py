"""Kiểm plugin cau-revit không cần Revit/AutoCAD — chạy sau khi sửa công cụ, thư viện TV hoặc lên Revit bản mới.

  python <plugin>/tests/kiem_plugin.py [--nhanh]      # --nhanh: bỏ bước build C#

1. Build mọi mẫu C# trong mau/ (kèm thư viện TV) — 0 lỗi.
2. Biên dịch mọi tools/*.py.
3. in_pdf: cắt 2 PDF giả (A0 khung lệch, A1 vừa khung) → đúng 841×594, viền 2 cách mép 20/7/7/7 ± 0,8 mm.
4. lisp_lo: 400 mục → mọi lô ≤ 1800 ký tự, ngoặc cân, một biểu thức mỗi lô.
5. kiem_thep: đọc CSV số kiểu Việt Nam (1.392,77) và cộng dòng trùng vị trí.
6. Skill: có frontmatter name/description; link .md trong skill và công cụ được nhắc tới đều tồn tại.
"""
import argparse
import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

PLUGIN = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(PLUGIN / 'tools'))
sys.stdout.reconfigure(encoding='utf-8')
loi = []


def ok(ten, dk, chi_tiet=''):
    print(f'{"OK " if dk else "LỖI"} {ten}{(" — " + chi_tiet) if chi_tiet else ""}')
    if not dk:
        loi.append(ten)


def build(tmp):
    for proj in sorted((PLUGIN / 'mau').glob('*/*.csproj')):
        r = subprocess.run(['dotnet', 'build', str(proj), '-c', 'Release', '--nologo', '-v:q', '-p:NoWarn=MSB3277',
                            f'-p:ThuVien={PLUGIN / "mau" / "thu-vien"}\\', '-o', str(tmp / proj.parent.name),
                            f'-p:BaseIntermediateOutputPath={tmp / ("obj-" + proj.parent.name)}\\'],
                           capture_output=True, text=True, encoding='utf-8', errors='replace')
        errs = [l.strip() for l in r.stdout.splitlines() if ' error ' in l]
        ok(f'build {proj.parent.name}', r.returncode == 0, errs[0][:200] if errs else '')
        for d in ('obj', 'bin'):
            shutil.rmtree(proj.parent / d, ignore_errors=True)
    r = subprocess.run(['dotnet', 'build', str(PLUGIN / 'revit-addin' / 'MoCauBootstrap.csproj'), '-c', 'Release', '--nologo', '-v:q',
                        '-o', str(tmp / 'addin')], capture_output=True, text=True, encoding='utf-8', errors='replace')
    ok('build revit-addin', r.returncode == 0)
    for d in ('obj', 'bin'):
        shutil.rmtree(PLUGIN / 'revit-addin' / d, ignore_errors=True)


def py_tools():
    import py_compile
    for f in sorted((PLUGIN / 'tools').glob('*.py')):
        try:
            py_compile.compile(str(f), doraise=True, cfile=str(Path(tempfile.gettempdir()) / (f.stem + '.pyc'))); ok(f'python {f.name}', True)
        except py_compile.PyCompileError as e:
            ok(f'python {f.name}', False, str(e)[:200])


def in_pdf(tmp):
    import io
    import contextlib
    import pymupdf
    import in_pdf as ip
    K = 72 / 25.4
    w = tmp / 'in'; (w / 'tho').mkdir(parents=True)
    d = pymupdf.open(); p = d.new_page(width=1189 * K, height=841 * K)
    X0 = 1189 / 2 + 10 - 450 + 1.5; Y0 = 841 / 2 - (604 - 310) + 1.0          # outline 0..900×0..620, khung 10..851×10..604, lệch 1.5/1.0
    p.draw_rect(pymupdf.Rect(X0 * K, Y0 * K, (X0 + 841) * K, (Y0 + 594) * K), color=(0, 0, 0), width=0.5)
    p.draw_rect(pymupdf.Rect((X0 + 20) * K, (Y0 + 7) * K, (X0 + 834) * K, (Y0 + 587) * K), color=(0, 0, 0), width=2)
    d.save(w / 'tho' / 'S1.pdf')
    d = pymupdf.open(); p = d.new_page(width=841 * K, height=594 * K)
    p.draw_rect(pymupdf.Rect(0, 0, 841 * K, 594 * K), color=(0, 0, 0), width=0.5)
    p.draw_rect(pymupdf.Rect(20 * K, 7 * K, 834 * K, 587 * K), color=(0, 0, 0), width=2)
    d.save(w / 'tho' / 'S2.pdf')
    (w / 'map.tsv').write_text('S1\tA0 - thu\t10\t10\t851\t604\t0\t0\t900\t620\t1\nS2\tA1 - thu\t0\t0\t841\t594\t0\t0\t841\t594\t1\n', encoding='utf-8')
    buf = io.StringIO()
    with contextlib.redirect_stdout(buf):
        ip.cat(w, w / 'ra', [20, 7, 7, 7])
    out = buf.getvalue()
    for ten in ('A0 - thu', 'A1 - thu'):
        f = w / 'ra' / f'{ten}.pdf'
        if not f.exists():
            ok(f'in_pdf {ten}', False, 'không ra file'); continue
        r = pymupdf.open(f)[0].rect
        dong = next((l for l in out.splitlines() if l.startswith(ten)), '')
        so = [float(x) for x in re.findall(r'(?:trái|phải|trên|dưới) ([\d.]+)', dong)]
        dung = abs(r.width / K - 841) < 0.5 and abs(r.height / K - 594) < 0.5 and len(so) == 4 and \
            all(abs(a - b) <= 0.8 for a, b in zip(so, [20, 7, 7, 7]))
        ok(f'in_pdf {ten}', dung, f'{r.width / K:.1f}×{r.height / K:.1f} mm, viền {so}')
    ok('in_pdf TONG HOP', (w / 'ra' / 'TONG HOP.pdf').exists() and len(pymupdf.open(w / 'ra' / 'TONG HOP.pdf')) == 2)


def lisp(tmp):
    vao = tmp / 'chu.json'
    vao.write_text(json.dumps([{'h': f'{0x6D000 + i:X}', 'cu': 250, 'moi': 375, 'rong': 1.5 if i % 3 == 0 else None} for i in range(400)]), encoding='utf-8')
    r = subprocess.run([sys.executable, str(PLUGIN / 'tools' / 'lisp_lo.py'), 'chu', str(vao), '--ra', str(tmp / 'lo.json')],
                       capture_output=True, text=True, encoding='utf-8', errors='replace')
    if r.returncode:
        ok('lisp_lo', False, r.stderr[-200:]); return
    lo = json.loads((tmp / 'lo.json').read_text(encoding='utf-8'))

    def mot_bieu_thuc(s):
        dau, sau, trong_chuoi = 0, 0, False
        for i, c in enumerate(s):
            if c == '"':
                trong_chuoi = not trong_chuoi
            elif not trong_chuoi:
                dau += c == '('; dau -= c == ')'
                if dau == 0 and c == ')':
                    sau = i; break
        return dau == 0 and s[sau + 1:].strip() == ''
    ok('lisp_lo', all(len(s) <= 1800 for s in lo) and all(mot_bieu_thuc(s) for s in lo) and sum(s.count('(cl:h "') for s in lo) == 400,
       f'{len(lo)} lô, dài nhất {max(map(len, lo))}')


def csv_thep(tmp):
    import kiem_thep as kt
    f = tmp / 'bang.csv'
    f.write_text('vi_tri;phi;so_luong;L_mm;tong_m;kg\nF1;28;24;12.000;288;1.392,77\nF2;16;10;3.500;35;55,3\nF1;28;2;12.000;24;116,06\n', encoding='utf-8')
    hs = kt.doc_csv(f)
    ok('kiem_thep đọc CSV', hs == {'F1': (26, 1392.77 + 116.06), 'F2': (10, 55.3)} or
       (hs.get('F1', (0, 0))[0] == 26 and abs(hs['F1'][1] - 1508.83) < 0.01 and hs.get('F2') == (10, 55.3)), str(hs))


def chon_loi(tmp):
    import chon
    (tmp / 'va-cham.tsv').write_text('loai\tid_a\tpartition_a\tid_b\tpartition_b\tso_cho\tsau_mm\tdiem_mm\nPHẢI SỬA\t11\tF1\t22\tF2\t3\t9.0\t0,0,0\nchạm nhẹ\t33\tF1\t44\tF3\t1\t1.5\t0,0,0\n', encoding='utf-8')
    (tmp / 'ngoai-host.tsv').write_text('loai\tid\tpartition\thost\tra_khong_khi_mm\tvao_khoi_khac_mm\tdiem_mm\nPHẢI SỬA\t55\tF4\t9\t40\t0\t\nthép chờ\t66\tF5\t9\t0\t300\t\n', encoding='utf-8')
    ids = chon.doc_loi(tmp, 'PHẢI SỬA')
    ok('chon đọc danh sách lỗi', ids == ['11', '22', '55'], str(ids))


def skills():
    tools = {f.name for f in (PLUGIN / 'tools').glob('*.py')}
    for sk in sorted((PLUGIN / 'skills').glob('*/SKILL.md')):
        t = sk.read_text(encoding='utf-8')
        fm = re.match(r'---\nname: (.+)\ndescription: (.+?)\n---', t, re.S)
        thieu = [m for m in re.findall(r'\]\(([^)#]+\.md)\)', t) if not (sk.parent / m).exists()]
        thieu += [m for m in re.findall(r'tools/(\w+\.py)', t) if m not in tools]
        ok(f'skill {sk.parent.name}', bool(fm) and fm.group(1) == sk.parent.name and not thieu, ', '.join(thieu))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('--nhanh', action='store_true')
    a = ap.parse_args()
    tmp = Path(tempfile.mkdtemp(prefix='kiem-cau-revit-'))
    try:
        if not a.nhanh:
            build(tmp)
        py_tools(); in_pdf(tmp); lisp(tmp); csv_thep(tmp); chon_loi(tmp); skills()
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    print(f'\n{"TẤT CẢ ĐẠT" if not loi else f"{len(loi)} MỤC LỖI: " + ", ".join(loi)}')
    sys.exit(1 if loi else 0)


if __name__ == '__main__':
    main()

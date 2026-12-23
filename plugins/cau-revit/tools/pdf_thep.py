"""Đọc bản vẽ thép PDF (chữ dạng nét vẽ, không có lớp text).

Lệnh:
  info   <pdf>                              Số trang, khổ giấy, số nét vẽ, ảnh, có text không.
  render <pdf> <out_dir> [--dpi 150] [--pages 1,3]
                                            Xuất PNG từng trang.
  tile   <pdf> <out_dir> [--dpi 300] [--grid 3x2] [--pages 1]
                                            Cắt trang thành ô chồng mép 8% (A1..C2) để model đọc chữ nhỏ.
  crop   <pdf> <page> <x0> <y0> <x1> <y1> <out.png> [--dpi 400] [--unit frac|pt]
                                            Cắt vùng; mặc định toạ độ theo tỷ lệ 0..1 của trang.
  dots   <pdf> <page> [--rmin 0.8] [--rmax 6] [--rect x0,y0,x1,y1] [--unit frac|pt] [--json out.json]
                                            Đếm chấm/vòng tròn thép trong mặt cắt, nhóm theo bán kính.
  lines  <pdf> <page> [--rect ...] [--minlen 20] [--json out.json]
                                            Xuất đoạn thẳng (tọa độ pt) để đo chiều dài/bước theo tỷ lệ.
  scale  <len_pt> <ty_le> [--paper-mm-per-pt 0.352778]
                                            Đổi chiều dài pt trên giấy sang mm thực theo tỷ lệ 1:ty_le.

Mọi toạ độ pt: gốc trái-trên, 1 pt = 0.352778 mm giấy.
"""
import argparse
import json
import math
import sys
from collections import Counter, defaultdict
from pathlib import Path

import pymupdf

MM_PER_PT = 25.4 / 72


def pages_arg(s, n):
    if not s:
        return list(range(n))
    out = []
    for part in s.split(','):
        if '-' in part:
            a, b = part.split('-')
            out += list(range(int(a) - 1, int(b)))
        else:
            out.append(int(part) - 1)
    return out


def rect_arg(page, s, unit):
    if not s:
        return page.rect
    x0, y0, x1, y1 = map(float, s.split(',')) if isinstance(s, str) else s
    if unit == 'frac':
        w, h = page.rect.width, page.rect.height
        return pymupdf.Rect(x0 * w, y0 * h, x1 * w, y1 * h)
    return pymupdf.Rect(x0, y0, x1, y1)


def cmd_info(a):
    d = pymupdf.open(a.pdf)
    print(f'{Path(a.pdf).name}: {len(d)} trang')
    for i, p in enumerate(d):
        r = p.rect
        txt = len(p.get_text().strip())
        print(f'  tr.{i+1}: {r.width:.0f}x{r.height:.0f}pt ({r.width*MM_PER_PT:.0f}x{r.height*MM_PER_PT:.0f}mm) '
              f'net_ve={len(p.get_drawings())} anh={len(p.get_images())} ky_tu_text={txt}')
    if all(len(p.get_text().strip()) == 0 for p in d):
        print('  -> Không có lớp text: chữ là nét vẽ. Đọc bằng tile/crop + model nhìn ảnh; đếm bằng dots/lines.')


def cmd_render(a):
    d = pymupdf.open(a.pdf)
    out = Path(a.out_dir); out.mkdir(parents=True, exist_ok=True)
    for i in pages_arg(a.pages, len(d)):
        f = out / f'p{i+1}.png'
        d[i].get_pixmap(dpi=a.dpi).save(f)
        print(f)


def cmd_tile(a):
    d = pymupdf.open(a.pdf)
    out = Path(a.out_dir); out.mkdir(parents=True, exist_ok=True)
    cols, rows = map(int, a.grid.lower().split('x'))
    ov = 0.08
    for i in pages_arg(a.pages, len(d)):
        p = d[i]; W, H = p.rect.width, p.rect.height
        for r in range(rows):
            for c in range(cols):
                x0 = max(0, (c / cols - ov / 2)) * W; x1 = min(1, ((c + 1) / cols + ov / 2)) * W
                y0 = max(0, (r / rows - ov / 2)) * H; y1 = min(1, ((r + 1) / rows + ov / 2)) * H
                name = f'p{i+1}_{chr(65+c)}{r+1}.png'
                p.get_pixmap(dpi=a.dpi, clip=pymupdf.Rect(x0, y0, x1, y1)).save(out / name)
                print(f'{out/name}  rect_pt=({x0:.0f},{y0:.0f},{x1:.0f},{y1:.0f})')


def cmd_crop(a):
    d = pymupdf.open(a.pdf); p = d[a.page - 1]
    r = rect_arg(p, (a.x0, a.y0, a.x1, a.y1), a.unit)
    p.get_pixmap(dpi=a.dpi, clip=r).save(a.out)
    print(f'{a.out} rect_pt=({r.x0:.1f},{r.y0:.1f},{r.x1:.1f},{r.y1:.1f})')


def _circle_from_path(path):
    """Nhận vòng tròn/chấm: đường khép kín gồm 4+ bezier hoặc đa giác 6+ cạnh
    (AutoCAD/Revit hay xuất vòng tròn thành đa giác), khung gần vuông."""
    items = path['items']
    kinds = {it[0] for it in items}
    if not kinds <= {'c', 'l'}:
        return None
    if ('c' in kinds and len(items) < 4) or (kinds == {'l'} and len(items) < 6):
        return None
    r = path['rect']
    if r.width <= 0 or abs(r.width - r.height) > 0.15 * max(r.width, r.height):
        return None
    pts = [it[1] for it in items] + [items[-1][-1]]
    if math.hypot(pts[0].x - pts[-1].x, pts[0].y - pts[-1].y) > 0.2 * r.width:
        return None
    cx, cy = (r.x0 + r.x1) / 2, (r.y0 + r.y1) / 2
    rad = (r.width + r.height) / 4
    if any(abs(math.hypot(q.x - cx, q.y - cy) - rad) > 0.2 * rad for q in pts):
        return None
    filled = path.get('fill') is not None
    return cx, cy, rad, filled


def cmd_dots(a):
    d = pymupdf.open(a.pdf); p = d[a.page - 1]
    area = rect_arg(p, a.rect, a.unit)
    found, seen = [], set()
    for path in p.get_drawings():
        c = _circle_from_path(path)
        if not c:
            continue
        cx, cy, rad, filled = c
        if not (a.rmin <= rad <= a.rmax) or not area.contains(pymupdf.Point(cx, cy)):
            continue
        key = (round(cx, 1), round(cy, 1), round(rad, 1))
        if key in seen:  # nét viền + nét tô trùng nhau
            continue
        seen.add(key)
        found.append({'x': round(cx, 2), 'y': round(cy, 2), 'r': round(rad, 2), 'to_dac': filled})
    groups = defaultdict(list)
    for f in found:
        groups[(round(f['r'] * 2) / 2, f['to_dac'])].append(f)
    print(f'Trang {a.page}, vùng pt=({area.x0:.0f},{area.y0:.0f},{area.x1:.0f},{area.y1:.0f}): {len(found)} vòng tròn')
    for (r, filled), g in sorted(groups.items()):
        ys = Counter(round(f['y']) for f in g)
        print(f'  r≈{r:.1f}pt (Ø giấy {2*r*MM_PER_PT:.2f}mm) {"tô đặc" if filled else "rỗng"}: {len(g)} '
              f'| {len(ys)} hàng y, hàng đông nhất {ys.most_common(1)[0][1]}')
    if a.json:
        Path(a.json).write_text(json.dumps(found, ensure_ascii=False), encoding='utf-8')
        print(f'  -> {a.json}')


def cmd_lines(a):
    d = pymupdf.open(a.pdf); p = d[a.page - 1]
    area = rect_arg(p, a.rect, a.unit)
    segs = []
    for path in p.get_drawings():
        for it in path['items']:
            if it[0] != 'l':
                continue
            p0, p1 = it[1], it[2]
            L = math.hypot(p1.x - p0.x, p1.y - p0.y)
            if L >= a.minlen and area.contains(p0) and area.contains(p1):
                segs.append({'x0': round(p0.x, 2), 'y0': round(p0.y, 2), 'x1': round(p1.x, 2), 'y1': round(p1.y, 2),
                             'len': round(L, 2), 'w': round(path.get('width') or 0, 2)})
    h = sum(1 for s in segs if abs(s['y0'] - s['y1']) < 0.3)
    v = sum(1 for s in segs if abs(s['x0'] - s['x1']) < 0.3)
    print(f'Trang {a.page}: {len(segs)} đoạn ≥{a.minlen}pt (ngang {h}, đứng {v}, xiên {len(segs)-h-v})')
    widths = Counter(s['w'] for s in segs)
    print('  bề rộng nét (thép thường là nét đậm nhất):', ', '.join(f'{w}:{n}' for w, n in widths.most_common(6)))
    if a.json:
        Path(a.json).write_text(json.dumps(segs), encoding='utf-8')
        print(f'  -> {a.json}')


def cmd_scale(a):
    mm = a.len_pt * a.paper_mm_per_pt * a.ty_le
    print(f'{a.len_pt}pt = {a.len_pt*a.paper_mm_per_pt:.2f}mm giấy = {mm:,.0f}mm thực (1:{a.ty_le:g})')


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sp = ap.add_subparsers(dest='cmd', required=True)
    s = sp.add_parser('info'); s.add_argument('pdf')
    s = sp.add_parser('render'); s.add_argument('pdf'); s.add_argument('out_dir'); s.add_argument('--dpi', type=int, default=150); s.add_argument('--pages')
    s = sp.add_parser('tile'); s.add_argument('pdf'); s.add_argument('out_dir'); s.add_argument('--dpi', type=int, default=300); s.add_argument('--grid', default='3x2'); s.add_argument('--pages')
    s = sp.add_parser('crop'); s.add_argument('pdf'); s.add_argument('page', type=int)
    for k in ('x0', 'y0', 'x1', 'y1'):
        s.add_argument(k, type=float)
    s.add_argument('out'); s.add_argument('--dpi', type=int, default=400); s.add_argument('--unit', default='frac', choices=['frac', 'pt'])
    s = sp.add_parser('dots'); s.add_argument('pdf'); s.add_argument('page', type=int); s.add_argument('--rmin', type=float, default=0.8)
    s.add_argument('--rmax', type=float, default=6); s.add_argument('--rect'); s.add_argument('--unit', default='frac', choices=['frac', 'pt']); s.add_argument('--json')
    s = sp.add_parser('lines'); s.add_argument('pdf'); s.add_argument('page', type=int); s.add_argument('--rect'); s.add_argument('--unit', default='frac', choices=['frac', 'pt'])
    s.add_argument('--minlen', type=float, default=20); s.add_argument('--json')
    s = sp.add_parser('scale'); s.add_argument('len_pt', type=float); s.add_argument('ty_le', type=float); s.add_argument('--paper-mm-per-pt', type=float, default=MM_PER_PT)
    a = ap.parse_args()
    globals()['cmd_' + a.cmd](a)


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    main()

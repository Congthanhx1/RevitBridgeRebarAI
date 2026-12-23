"""Đường dẫn dùng chung cho công cụ plugin cau-revit.

- PLUGIN: gốc plugin (chứa tools/, mau/, revit-addin/).
- DU_AN: thư mục dự án = thư mục hiện hành khi chạy lệnh (nơi có file .rvt, hồ sơ, du-an/*.md).
- tim_marker(): file yêu cầu của add-in bootstrap. Thứ tự: biến môi trường CAU_REVIT_MARKER →
  file .addin trong %APPDATA%/Autodesk/Revit/Addins/<năm> có FullClassName MoCau.Automation → None.
"""
import os
import re
import sys
from pathlib import Path

PLUGIN = Path(__file__).resolve().parents[1]
DU_AN = Path.cwd()
REVIT_NAM = os.environ.get('CAU_REVIT_NAM', '2027')
THU_VIEN = PLUGIN / 'mau' / 'thu-vien'

sys.stdout.reconfigure(encoding='utf-8')


def thu_muc_addins():
    return Path(os.environ.get('APPDATA', '')) / 'Autodesk' / 'Revit' / 'Addins' / REVIT_NAM


def tim_marker():
    env = os.environ.get('CAU_REVIT_MARKER')
    if env:
        return Path(env)
    d = thu_muc_addins()
    for f in sorted(d.glob('*.addin')) if d.exists() else []:
        t = f.read_text(encoding='utf-8', errors='replace')
        if '<FullClassName>MoCau.Automation</FullClassName>' in t:
            m = re.search(r'<Assembly>\s*(.+?)\s*</Assembly>', t)
            if m:
                return Path(m.group(1)).parent / 'review-request.txt'
    return None

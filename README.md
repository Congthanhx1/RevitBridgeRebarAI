# Revit Bridge Rebar AI

Bộ skill và công cụ AI thiết kế cầu BTCT trên Revit 2027: đọc PDF thép, dựng cốt thép, trình bày bản vẽ A1/A3, kiểm tra và in PDF. Dùng với Claude Code, ChatGPT Codex và Gemini CLI.

*AI skills for reinforced-concrete bridge design in Revit 2027: read rebar drawings from PDF, model rebar, lay out sheets, check and print. Works with Claude Code, Codex and Gemini CLI. Documentation is in Vietnamese.*

[![Xem video giới thiệu](docs/gioi-thieu.gif)](docs/gioi-thieu.mp4)

[Xem video giới thiệu / Watch the intro video (78 s, Việt – English)](docs/gioi-thieu.mp4)

## Cài nhanh

Cần Windows, Revit 2027, .NET SDK 10, Python 3.12+ (`python -m pip install pymupdf numpy`).

```powershell
git clone https://github.com/Congthanhx1/RevitBridgeRebarAI.git
cd RevitBridgeRebarAI
python cai_dat.py --du-an "D:/Thu muc du an cau"
```

Lệnh trên dành cho Codex và Gemini CLI. Claude Code, bản web và cách gỡ: xem [HUONG-DAN.md](HUONG-DAN.md).

## Có gì

| Skill | Việc |
|---|---|
| `doc-pdf-thep` | Đọc bản vẽ thép PDF có chữ dạng nét, lập bảng, tự kiểm khối lượng |
| `thep-revit` | Dựng, sửa, thống kê cốt thép bằng Revit API |
| `ban-ve-revit` | Trình bày tờ A1/A3: mặt cắt, dim, tag, màu, bảng |
| `autocad-cau` | Sửa DWG qua MCP AutoCAD (tự cài MCP riêng) |

Chi tiết công cụ: [plugins/cau-revit/README.md](plugins/cau-revit/README.md).

## Lưu ý

Thử trên bản sao file Revit trước. In PDF, kiểm thép, kiểm tờ, chọn phần tử và chế độ chạy thử `--thu` đã chạy được trên một mô hình cầu thật (Revit 2027, một máy); chưa thử trên máy khác hay khung tên khác. Kết quả phải được kỹ sư kiểm tra trước khi dùng.

## Giấy phép

[MIT](LICENSE)

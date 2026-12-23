# Tham khảo GitHub (khảo sát 2026-12-20)

Không repo nào trùng plugin này: chưa thấy bộ skill Claude Code nào cho **cầu BTCT tiếng Việt** gồm đọc PDF thép chữ dạng nét,
dựng thép theo hồ sơ, trình bày tờ A1/A3 theo quy ước chủ dự án, in A1 đúng khung DWG và sửa DWG qua MCP AutoCAD.
Các repo gần nhất là công cụ Revit/AutoCAD chung.

| Repo | Là gì | Đã học gì |
|---|---|---|
| [revitbridge/revit-bridge](https://github.com/revitbridge/revit-bridge) (MIT) | Plugin Claude Code + MCP + add-in Revit; hook bắt xác nhận trước khi chạy code | **Chạy thử rồi hoàn tác** (`dry_run_code`) → `revit_chay.py --thu` + bootstrap v2. **Sổ bằng chứng** mỗi lần chạy → `nhat-ky-revit/*.jsonl`. **Đọc journal Revit** khi treo/văng → skill `thep-revit`. |
| [debug23win/ClaudeRevit](https://github.com/debug23win/ClaudeRevit) (MIT) | Khung chat trong Revit 2025–2027, vài trăm công cụ (thép, kiểm mô hình, C#) | `audit_rebar` (lớp bảo vệ, **khe hở**, chồng) → `kiem_thep` thêm khe hở nhỏ + cảnh báo Revit. **Id bấm để chọn + zoom** → `tools/chon.py`. Mỗi lệnh một bước undo. |
| [puran-water/autocad-mcp](https://github.com/puran-water/autocad-mcp) (MIT, ~770★) | MCP AutoCAD: nạp dispatcher LISP rồi chỉ gửi mã yêu cầu ngắn, dữ liệu qua file | **Nạp hàm một lần, lô chỉ gửi lời gọi ngắn** → `autocad/cau-sua.lsp` + `lisp_lo.py`. **Sửa có canh giá trị cũ** (đã có). Gửi Esc trước mỗi lệnh để gỡ lệnh treo — MCP đang dùng không có, vẫn nhờ chủ dự án bấm Esc. |
| [Nice3point/revit-skills](https://github.com/Nice3point/revit-skills), [RevitTemplates](https://github.com/Nice3point/RevitTemplates) (MIT) | Skill/mẫu viết add-in Revit, test trong Revit (TUnit.Revit), nhiều bản Revit | Để sau: test chạy trong Revit, đóng gói nhiều năm Revit khi lên 2028. |
| [zsenarchitect/archi-magic](https://github.com/zsenarchitect/archi-magic) | Skill Claude cho kiến trúc sư (pyRevit) | Không áp dụng (kiến trúc, pyRevit). |
| [planoyescala/ZenBIM](https://github.com/planoyescala/ZenBIM) | Add-in in hàng loạt PDF/DWG | In theo title block; dự án này khung là DWG import nên `in_pdf.py` tự dò khung. |
| [mcp-servers-for-revit/revit-mcp](https://github.com/mcp-servers-for-revit/revit-mcp) | Gốc của RevitCortex (đã có trong dự án) | Đọc/sửa lẻ qua MCP. |

Chưa có repo mở nào kiểm va chạm cốt thép bằng Revit API đáng dùng lại → `kiem_thep.py` tự viết.

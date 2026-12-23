# cau-revit — bộ công cụ AI thiết kế cầu trên Revit 2027 (Claude Code, ChatGPT Codex, Gemini CLI)

## Có gì
| Phần | Nội dung |
|---|---|
| `skills/doc-pdf-thep` | Đọc PDF thép chữ dạng nét: bảng thống kê, đếm thanh, đo theo tỷ lệ, tự kiểm kg |
| `skills/thep-revit` | Dựng/sửa/thống kê Rebar bằng Revit API, Mark/màu, bẫy khi dựng lại thanh |
| `skills/autocad-cau` | Sửa DWG qua MCP AutoCAD: chữ theo tỷ lệ từng hình, đổi kiểu dim T→B, giãn MTEXT, đọc vùng khoanh (VUNG), giới hạn LISP 1800 ký tự |
| `skills/ban-ve-revit` | Trình bày tờ A1/A3: mặt cắt, dim, tag, màu thép/bê tông, bảng từ CAD, A1→A3; không chạy lại phần đã sửa tay |
| `tools/revit_chay.py` | Build project C# và chạy trong Revit đang mở; in ket-qua.txt; phân biệt "Revit chưa nhận" / "đang chạy dở" khi hết giờ; cảnh báo RAM; `--thu` chạy thử rồi hoàn tác; ghi `nhat-ky-revit/*.jsonl`; từ chối job có `KHONG-CHAY-LAI.txt`; `--khoa` để khoá job |
| `tools/kiem_thep.py` | Kiểm thép chỉ đọc: va chạm thép–thép, ra ngoài bê tông, lớp bảo vệ, số thanh + kg so CSV |
| `tools/chon.py` | Chọn + zoom tới phần tử theo id hoặc theo danh sách lỗi của `kiem_thep` |
| `tools/kiem_to.py` | Kiểm tờ chỉ đọc: chữ/dim/tag chồng nhau, ra ngoài khung, số thanh so CSV, ảnh tờ |
| `tools/in_pdf.py` | In tờ ra PDF A1: khung DWG đen, viền 2 đậm, cắt đúng khung, gộp `TONG HOP.pdf`; `--chi-cat` cắt lại |
| `tools/lisp_lo.py` | Chia việc sửa AutoCAD thành lô LISP ≤ 1800 ký tự, có canh giá trị cũ |
| `autocad/cau-sua.lsp` | Hàm sửa có canh, lô LISP tự nạp một lần |
| `autocad/claude-vung.lsp` | Lệnh VUNG/VUNGXOA: chủ dự án khoanh nhiều vùng cho Claude đọc |
| `tests/kiem_plugin.py` | Tự kiểm plugin (build mẫu C#, công cụ Python, cắt PDF, lô LISP, link skill) — chạy sau mỗi lần sửa |
| `tools/pdf_thep.py` | Đọc PDF: `info`, `render`, `tile`, `crop`, `dots`, `lines`, `scale` |
| `tools/cai_addin.py` | Cài add-in bootstrap cho Revit (một lần mỗi máy) |
| `mau/revit-entry`, `mau/kiem-to`, `mau/kiem-thep`, `mau/in-pdf`, `mau/chon` | Mẫu project C# (net10.0-windows) |
| `mau/thu-vien` | Thư viện C# `TV.*` (section, viewer, crop, tag, 3 màu, màu chú thích, chép ẩn/hiện, giãn chữ dim, xuất ảnh) |
| `mau/du-an-mau.md` | Khung file số liệu riêng từng cầu |
| `revit-addin/` | Mã add-in bootstrap v2 (sự kiện Idling, nạp DLL do revit_chay gửi, chạy thử/hoàn tác, đếm thay đổi); cập nhật: `cai_addin.py --cap-nhat` khi Revit tắt |
| `THAM-KHAO.md` | Repo GitHub liên quan và ý tưởng đã lấy |

## Cần trên máy
- Windows, Revit 2027 (`C:\Program Files\Autodesk\Revit 2027`), .NET SDK 10, Python 3.12+ với `pymupdf`, `numpy`.
- Sửa DWG (`autocad-cau`): cần thêm một MCP server AutoCAD có lệnh chạy LISP; gói này không kèm MCP đó.
- Add-in bootstrap: `python <plugin>/tools/cai_addin.py` rồi mở lại Revit. Máy đã có add-in `MoCau.Automation` thì script tự nhận, không cài thêm.

## Cài plugin
Codex và Gemini CLI: chạy `python cai_dat.py` ở thư mục gốc của gói (xem `HUONG-DAN.md`).

Trong Claude Code:
```
/plugin marketplace add <đường dẫn thư mục plugin-cau-revit>
/plugin install cau-revit@cau-revit-local
```

## Dùng trong một dự án cầu
1. Mở Claude Code / Codex / Gemini CLI ở thư mục dự án (có `.rvt`, hồ sơ PDF).
2. Tạo `du-an/<tên cầu>.md` từ `mau/du-an-mau.md`, ghi số liệu đã chốt. Sở thích trình bày của chủ dự án (cỡ chữ, màu…) ghi ở mục 0 của file đó, không sửa skill.
3. Nói việc cần làm ("dựng thép bệ trụ T1 theo …pdf", "kiểm tờ T2-A3-02"); skill tự bật theo nội dung.

## Quy trình mỗi việc
1. **Nhận việc** — nhắc lại phạm vi, đọc `du-an/<cầu>.md`; hỏi ngay nếu nguồn mâu thuẫn/đổi khối lượng.
2. **Đọc hồ sơ** — `doc-pdf-thep`, `pdf_thep.py` → `bang-thep.csv` tự kiểm kg.
3. **Dựng/vẽ** — job nhỏ qua `revit_chay.py`, giữ id, `ids.txt`.
4. **Kiểm** — `kiem_thep.py` (thép), `kiem_to.py` (tờ): hết mục PHẢI SỬA.
5. **Xuất bản** — hỏi một câu "có xuất PDF không?" (trừ khi đã được bảo in) → `in_pdf.py`.
6. **Kết thúc** — ghi job vào `du-an/`, bài học vào skill, hỏi khoá job; không Save.

## Biến môi trường (tuỳ chọn)
`CAU_REVIT_MARKER` (file yêu cầu của add-in, mặc định tự tìm qua file .addin), `CAU_REVIT_RVT` (file .rvt mặc định cho kiem_to), `CAU_REVIT_NAM` (năm Revit, mặc định 2027).

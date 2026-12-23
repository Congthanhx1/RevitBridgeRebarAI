# Cài và dùng cau-revit

Giải nén ra một thư mục cố định. Cần Windows, Revit 2027, .NET SDK 10, Python 3.12+ (`python -m pip install pymupdf numpy`).

## ChatGPT (Codex) và Gemini CLI
Dùng Codex hoặc Gemini CLI chạy **trên máy có Revit**. Mở PowerShell trong thư mục vừa giải nén:

    python cai_dat.py --du-an "D:/Thu muc du an cau"

Làm theo dòng "Bước cuối" nó in ra để cài add-in Revit, rồi mở lại Revit và Codex/Gemini. Mở Codex/Gemini tại thư mục dự án và giao việc bình thường. Gemini CLI bản cũ có thể phải bật Agent Skills trong cài đặt; gõ `/skills list` để xem đã nhận chưa.

## Claude Code

    /plugin marketplace add <thư mục vừa giải nén>
    /plugin install cau-revit@cau-revit-local

Rồi chạy `python plugins/cau-revit/tools/cai_addin.py` một lần lúc Revit đang tắt.

## ChatGPT hoặc Gemini trên web, điện thoại
Tải `KIEN-THUC-CHO-WEB.md` lên Project (ChatGPT) hoặc Gem (Gemini). Bản web **không điều khiển được Revit/AutoCAD**; chỉ hỏi đáp, đọc hồ sơ và soạn code.

## Lưu ý
- Lần đầu hãy thử trên **bản sao** file Revit. In PDF, kiểm thép, kiểm tờ, chọn phần tử và `--thu` đã chạy được trên một mô hình cầu thật (Revit 2027, một máy); chưa thử trên máy khác hay khung tên khác.
- Sửa DWG cần tự cài thêm một MCP server AutoCAD có lệnh chạy LISP.
- Cỡ chữ, màu, bố cục riêng của từng người: sửa mục 0 trong `du-an/ten-cau.md`.
- Gỡ: `python cai_dat.py --go`.

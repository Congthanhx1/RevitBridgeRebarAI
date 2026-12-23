# Dự án thiết kế cầu — quy tắc cho trợ lý AI

Công cụ: `{PLUGIN}/tools` (có dấu cách thì bọc ngoặc kép). Skill: `thep-revit`, `ban-ve-revit`, `doc-pdf-thep`, `autocad-cau`. Đọc skill liên quan và `du-an/*.md` trước khi làm.

1. **Nhận việc**: nhắc lại phạm vi; hỏi ngay nếu nguồn mâu thuẫn hoặc đổi khối lượng/kết cấu.
2. **Đọc hồ sơ**: `pdf_thep.py`, lập `bang-thep.csv`, tự kiểm kg.
3. **Dựng/vẽ**: job nhỏ qua `revit_chay.py` trong file Revit đang mở. Job sửa nhiều hoặc xoá thì chạy `--thu` trước.
4. **Kiểm**: `kiem_thep.py`, `kiem_to.py`.
5. **Xuất**: hỏi một câu trước khi xuất PDF, trừ khi đã được bảo in; dùng `in_pdf.py`.
6. **Kết thúc**: ghi kết quả vào `du-an/`, nói rõ bước nào chưa chạy được.

- Không Save/SaveAs file Revit hay DWG; người dùng tự lưu.
- Không chạy lại job dựng lên phần người dùng đã sửa tay; làm job nhỏ, giữ id.
- Thép sai thì sửa thép, không ghi đè chữ dim. Mọi số liệu phải có nguồn. Báo cáo bằng tiếng Việt.

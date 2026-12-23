---
name: autocad-cau
description: "Sửa bản vẽ cầu trong AutoCAD đang mở qua MCP AutoCAD (COM) — chiều cao chữ theo tỷ lệ từng hình, đổi kiểu dim, giãn MTEXT, gỡ chữ/dim chồng, kéo bảng, đọc vùng chủ dự án khoanh bằng lệnh VUNG. Dùng khi làm với file .dwg, chữ, dim, layer, LISP, hoặc chủ dự án nói \"đã khoanh/bôi vùng\"."
---

# Bản vẽ cầu trong AutoCAD

`<plugin>` = thư mục skill này lùi 2 cấp. LISP: `<plugin>/autocad/claude-vung.lsp`. Chia lô LISP: `python <plugin>/tools/lisp_lo.py`.

## 0. Nguyên tắc
- Sửa thẳng file DWG đang mở; **không lưu** (chủ dự án tự Ctrl+S). Không đổi hình học/kết cấu khi chỉ được nhờ sửa trình bày.
- Chỉ sửa phần trong vùng chủ dự án khoanh (lệnh VUNG) hoặc đã nói rõ. "Không dịch chữ sang ngang" → chỉ dời theo Y.
- Mỗi lô sửa **có canh**: chỉ đổi khi giá trị hiện tại còn đúng giá trị cũ đã đọc (chủ dự án có thể vừa sửa tay). Lưu giá trị cũ (handle → cũ) vào file để hoàn tác.

## 1. Gọi MCP AutoCAD
- `search_tools` / `describe_tool` rồi `call_tool`. LISP: `call_tool` tên `system_run_lisp`, `{"expression": "..."}`. `(ssget "_I")` lấy được tập chủ dự án đang chọn; `write-line` bị chặn → trả kết quả bằng giá trị biểu thức.
- **Biểu thức LISP ≤ ~1800 ký tự.** Dài hơn bị cắt ở dòng lệnh, AutoCAD treo ở dấu nhắc `(_>`, mọi lệnh sau hết giờ 60 s — chỉ chủ dự án bấm Esc mới gỡ được. Chia lô bằng `tools/lisp_lo.py` (hàm canh ở `autocad/cau-sua.lsp`, lô tự nạp — lô chỉ còn lời gọi ngắn).
- Đọc hẹp: `entity_list` có `fields=[...]`, `compact=true`, lọc layer/loại/vùng; **không** chạy nhiều `entity_list` lớn song song. Sửa hàng loạt bằng công cụ batch / set-edit, không gọi từng đối tượng.
- Lỗi có `kind` + `hint`: sửa lời gọi, không gửi lại y nguyên.

## 2. Vùng chủ dự án khoanh (VUNG)
- Nạp: `(load "<plugin>/autocad/claude-vung.lsp")` (đường dẫn dùng `/`). Chủ dự án gõ `VUNG`, kéo nhiều khung (trái→phải: nằm trọn; phải→trái: chạm), Enter. Khung + số "VUNG n" nằm trên layer `_CLAUDE-VUNG` (không in); `VUNGXOA` xoá.
- Đọc: `(ssget "_I")` (tập đã chọn sẵn) hoặc lấy khung trên layer `_CLAUDE-VUNG` rồi `ssget "_W"/"_C"` theo từng khung để biết đối tượng thuộc vùng mấy.
- Chủ dự án nói "đã khoanh" mà tập chọn rỗng → đọc lại theo khung trên layer `_CLAUDE-VUNG`, đừng hỏi lại.

## 3. Chiều cao chữ theo tỷ lệ hình
- Cỡ chữ (mm giấy) theo `du-an/<tên cầu>.md` mục 0 (ví dụ chữ thường 3, tên mặt cắt 4, chữ tỷ lệ 3) — nhân với tỷ lệ **của từng hình** (hình 1/50, chữ 3 mm → cao 150).
- Đoán tỷ lệ hình: chữ cũ thường cao 2 mm × S (hoặc 2,5 × S) → S = H/2; chấp nhận khi S rơi vào dãy chuẩn (10, 20, 25, 30, 40, 50, 75, 100, 125, 150, 200…). Không chuẩn → bảng/khung tên, **bỏ qua**. Đối chiếu với chữ "TỶ LỆ 1/…" gần hình; lệch thì báo (ví dụ nhãn ghi 1/100 mà chữ quanh hình theo 1/125).
- Bỏ qua: layer số hiệu bóng mặt cắt (ví dụ layer "1"), chữ trong bảng/khung tên, chữ thuộc block (đổi trong block sẽ đổi mọi nơi).
- MTEXT: đổi chiều cao bằng `(vla-put-Height ...)`; nếu trong nội dung có mã `\H` thì phải sửa chuỗi. Tăng chữ → **giãn bề rộng MTEXT** (`Width`) theo cùng tỷ lệ để không xuống dòng/đè nét.

## 4. Dim
- Không sửa kiểu dim gốc đang dùng chung: tạo kiểu mới theo tên cũ, đổi tiền tố — `T125` → `B125` (copy mọi biến của kiểu cũ, `DIMTXT` = 3, `DIMSCALE` giữ theo tỷ lệ hình), rồi gán dim trong vùng sang kiểu mới. Kiểu có sẵn (B40, B30) thì dùng lại.
- Sau khi đổi chữ to hơn: kiểm chữ dim đè nhau/đè nét → dời chữ (`TextPosition`) hoặc giãn hàng dim; không ghi đè số đo.
- Dim/chữ màu: theo kiểu/ layer, không gán màu lẻ trừ khi chủ dự án yêu cầu.

## 5. Bảng, chữ dính nét
- Chữ dính đường kẻ bảng: kéo **bảng** (các nét dưới) xuống, giữ nguyên nét trên cùng; không dịch chữ ngang.
- Bảng là OLE Excel thì không sửa được bằng LISP — báo chủ dự án.

## 6. Kiểm
- Sau mỗi lô: đọc lại vài handle (chiều cao, kiểu dim) để chứng minh; đếm số đã đổi so với kế hoạch.
- Báo: số chữ/dim đã đổi theo từng tỷ lệ, mục bỏ qua và lý do, chỗ nghi ngờ (nhãn tỷ lệ mâu thuẫn).

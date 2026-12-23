---
name: doc-pdf-thep
description: "Đọc bản vẽ cốt thép PDF (cầu, mố, trụ, bệ) xuất từ AutoCAD/Revit mà chữ là nét vẽ, không có lớp text. Dùng khi cần lấy bảng thống kê thép, đếm số thanh trong mặt cắt, đo bước/chiều dài theo tỷ lệ, hoặc đối chiếu PDF với mô hình Revit."
---

# Đọc PDF bản vẽ thép

Công cụ: `python <plugin>/tools/pdf_thep.py <lệnh>` (PyMuPDF, cài `pip install pymupdf`). `<plugin>` = thư mục skill này lùi 2 cấp (`../..`, nơi có `tools/`, `mau/`). Chạy lệnh từ thư mục dự án.
 Toạ độ pt, gốc trái-trên; 1 pt = 0,3528 mm giấy.

## Quy trình 5 bước

1. **Nhận dạng**: `info <pdf>` → khổ giấy, số nét, có text hay không. Bản vẽ thép thường A3 1191×842 pt, 0 ký tự text, 2k–42k nét → phải đọc bằng ảnh.
   Có lớp chữ (vd. bản bố trí chung) thì đọc thẳng bằng `page.get_text()`, rẻ và chính xác hơn ảnh.
2. **Bản đồ trang**: `render <pdf> <out> --dpi 60` xem tổng thể rẻ token; rồi `tile <pdf> <out> --dpi 300 --grid 3x2 --pages N`
   để đọc chữ nhỏ (mỗi ô in kèm `rect_pt` để quy đổi về toạ độ trang). Ghi lại: trang nào là mặt bằng, mặt cắt nào (1–1, 2–2…), bảng thống kê ở ô nào.
3. **Bảng thống kê** (vị trí, Ø, hình dạng + kích thước đoạn, số lượng, chiều dài 1 thanh, tổng dài, khối lượng):
   `crop <pdf> <tr> x0 y0 x1 y1 out.png --dpi 400` (toạ độ tỷ lệ 0..1). Chép ra CSV `vi_tri;phi;so_luong;L_mm;tong_m;kg`.
   **Tự kiểm số học**: tổng dài = SL × L; kg = tổng dài × đơn trọng (Ø10 0,617 · Ø12 0,888 · Ø14 1,21 · Ø16 1,58 · Ø18 2,00 · Ø20 2,47 · Ø22 2,98 · Ø25 3,85 · Ø28 4,83 · Ø32 6,31 kg/m); tổng cộng khớp dòng tổng. Sai → đọc lại ô đó ở dpi cao hơn.
4. **Đếm và đo bằng máy** để kiểm hình vẽ, không tin số đọc bằng mắt:
   - `dots <pdf> <tr> --rect x0,y0,x1,y1` → đếm vòng tròn (mặt cắt thanh) theo nhóm bán kính, số hàng. Vòng tròn trong các PDF này là **đa giác 8–12 cạnh**, không phải bezier; chấm tô đặc 3–5 pt thường là **chữ/mũi tên**, không phải thép.
   - `lines <pdf> <tr> --rect ... --minlen 20 --json` → đoạn thẳng + bề rộng nét. Thép thường vẽ nét đậm nhất (ví dụ 0,72 pt); kích thước/đường gióng nét mảnh (0,12 pt).
   - `scale <len_pt> <ty_le>` → mm thực. Tỷ lệ đọc từ tên hình (1:50, 1:100…); kiểm tỷ lệ bằng một kích thước đã ghi trước khi đo cái khác.
5. **Ghi mâu thuẫn**: bảng ≠ hình là chuyện thường (ví dụ M1: bảng F9 = 459, mặt bằng 17 hàng × 30 = 510). Ghi `mau-thuan.md`: vị trí, giá trị bảng, giá trị hình, cách đếm, phương án đề xuất.

## Quy ước dễ nhầm
- Bảng thống kê thường đếm **một tuyến** thép dài; Revit có thể dựng thành **hai đoạn nối chồng** → số lượng và chiều dài lệch theo quy ước, không phải lỗi.
- Kích thước hình dạng thanh có thể đo **ngoài-ngoài**, **tim-tim** hay **đoạn thẳng giữa tiếp tuyến**; xác định trước khi so chiều dài (M1: F1/F3 5.800 mm là tim-tim nhánh uốn).
- Ký hiệu trên mặt cắt có thể lệch với bảng (M1: mặt cắt 4–4 ghi F2 ở lưới trên nhưng bảng hình dạng là F4) → ưu tiên mặt cắt + trang hình dạng, ghi chú lại.
- Lớp bê tông bảo vệ, cao độ tim thanh: suy từ kích thước tổng − lớp bảo vệ − Ø/2, ghi rõ công thức.
- Bảng khối lượng hồ sơ có thể **tự mâu thuẫn** với hình (số thanh, bước). Để dựng thép: lấy chuỗi kích thước (`60|180|37@150=5550|…`) + số chấm đếm được; bảng chỉ để đối chiếu.
- Hai mặt cắt cùng một thanh có thể ghi số khác nhau (A-A 317/584, B-B 256/544) → chọn một, ghi lý do.
- Thanh có trong bảng nhưng không vẽ hình (chỉ ghi dài): tạm lấy hình thanh gần nhất, ghi giả định.
- Bảng trong DWG/PDF thường xuất từ Excel: tìm file Excel gốc (thư mục "BẢNG TÍNH") trước khi chép tay.
- Đo kích thước hình học (gờ, vát) trên PDF vector: kiểm tỷ lệ bằng một kích thước đã ghi, rồi đo bằng `lines`.

## Đầu ra chuẩn cho job
`san-pham/bang-thep.csv`, `san-pham/mau-thuan.md`, ảnh crop bằng chứng `san-pham/bang-chung/*.png` (đặt tên theo trang và vùng).

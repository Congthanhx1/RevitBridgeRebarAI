# <Tên cầu> — số liệu và trạng thái mô hình

Chép file này vào dự án thành `du-an/<tên cầu>.md`. Ghi số đã chốt và trạng thái, KHÔNG ghi quy tắc chung (quy tắc ở skill). Sở thích trình bày của chủ dự án ghi ở mục 0.
Mô hình: `<đường dẫn .rvt>` (Revit 2027). Job Revit: `<thư mục job>/`. Cập nhật tới <ngày>.

## 0. Quy ước trình bày của chủ dự án
Skill chỉ giữ cách làm; giá trị dưới đây là của chủ dự án (mặc định đề xuất, hỏi/sửa theo mẫu họ gửi). Áp ngay lần đầu.
- Bố cục: mỗi cấu kiện một tờ A1 (nửa trên bố trí chung, nửa dưới thép + 3D thép)?
- Cỡ chữ A1: chữ thường 3 mm, tên hình 4 mm, chữ tỷ lệ 3 mm; A3: dim/tag 2 mm.
- Màu dim/chữ/tag: đen (hay xám 110 nét 1?). Khung tên in đen, viền thứ 2 đậm.
- Thép 3 màu theo loại: chủ (0,85,195), đai (235,125,0), cấu tạo (0,140,70); cáp DƯL (220,0,0).
- 3D thép: ShadingWithEdges.
- Bê tông theo bộ phận: thân/cột (228,220,203); tường đỉnh/xà mũ (238,232,217); bệ (208,208,204); cọc 205; lót 178; dầm/bản (214,221,229); lan can (196,208,222); gối 75.
- AutoCAD: chữ thường/tên hình/chữ tỷ lệ (mm giấy × tỷ lệ hình); quy tắc đổi tên kiểu dim.

## 1. Hồ sơ gốc
| File | Nội dung |
|---|---|
| `<bố trí chung>.pdf` | … (ghi rõ có lớp chữ hay không) |
| `<thép mố/trụ/dầm>.pdf` | … |
| `<khung tên>.dwg` | Khung tên (ImportInstance? chữ TCVN3?) |

## 2. Hình học đã chốt
- Cao độ tim hoàn thiện từng mố/trụ; dốc ngang, dốc dọc (ghi theo hồ sơ hay theo mô hình).
- Cụm gối (vữa + gối + bản thép), chiều cao dầm, bản mặt cầu, lớp phủ → công thức cao độ đáy dầm.
- Mặt cắt ngang (bề rộng xe chạy, gờ lan can), mực nước, mũi cọc.
- Kích thước dễ nhầm (vd. bệ thật khác crop view).
- Chuỗi kích thước thép đã đối chiếu (vị trí đầu dầm…).

## 3. Mark và 3 màu thép theo cấu kiện
Mark `{nhóm}-D{đk}`. Filter: `<tiền tố> - Màu thép {Mark}`.
| Cấu kiện | Chủ (xanh dương) | Đai (cam) | Cấu tạo (xanh lá) |
|---|---|---|---|
| … | … | … | … |

## 4. Tờ hiện có
- <số tờ> <tên tờ> — job dựng, tỷ lệ chính.

## 5. Job KHÔNG được chạy lại
Khoá bằng `python <plugin>/tools/revit_chay.py --khoa <thư mục job> "lý do"`.
- <job>: <lý do>. Sửa bằng job vá nhỏ giữ id.

## 6. Kiểu và family có trong file
- Tag thép, ký hiệu mặt cắt (đứng/ngang), kiểu chữ bảng, kiểu dim, mẫu tô.

## 7. Giả định và phần còn thiếu
- Giả định: …
- Chưa có hồ sơ: …
- Chưa làm: …

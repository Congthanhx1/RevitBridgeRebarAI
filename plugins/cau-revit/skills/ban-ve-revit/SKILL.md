---
name: ban-ve-revit
description: "Trình bày bản vẽ kỹ thuật cầu (mố, trụ, dầm, bố trí chung) trong Revit 2027 — tờ A1/A3, khung tên DWG, mặt cắt và ký hiệu section, 3D cắt, kích thước (dim), tag thép, màu thép và bê tông, bảng chép từ CAD/Excel, xuất PDF/ảnh. Dùng khi dựng hoặc sửa sheet, view, dim, tag, ghi chú, đổi tỷ lệ, chuyển tờ A1 sang A3, hoặc chủ dự án chê bản vẽ \"chưa đẹp\"."
---

# Bản vẽ cầu trong Revit

Mã API và bẫy Revit khi làm view/tag/chữ: [api.md](api.md). Dựng thép: skill `thep-revit`.
Hàm dựng sẵn (section đúng chiều, ẩn viewer, crop giữ chỗ, tag thép, 3 màu, giãn chữ dim, xuất ảnh): `<plugin>/mau/thu-vien/README.md` — gọi `TV.*`, đừng chép mã từ job cũ.
Số liệu riêng của dự án đang làm (cao độ, tờ hiện có, job không được chạy lại): file `du-an/<tên cầu>.md` trong dự án (chưa có thì tạo từ `<plugin>/mau/du-an-mau.md`).
`<plugin>` = thư mục skill này lùi 2 cấp (`../..`, nơi có `tools/`, `mau/`). Chạy lệnh từ thư mục dự án.


## 0. Nguyên tắc với chủ dự án — đọc trước
- **Không dựng lại phần chủ dự án đã sửa tay.** Job dựng cả tờ (xoá view/tờ rồi tạo lại) chỉ dùng lần đầu. Sau đó mỗi yêu cầu là một job nhỏ: chỉ thêm/sửa đúng phần tử liên quan, không dời viewport, không xoá view/tờ, giữ id (SetShape, UpdateSolidGeometry thay cho xoá rồi tạo). Đọc vị trí hiện tại lúc chạy, không lấy theo bố cục cũ. Mỗi job ghi `ids.txt` để chạy lại hoặc hoàn tác chỉ đụng phần của nó. Job dựng cả tờ đã bị sửa tay thì khoá: `python <plugin>/tools/revit_chay.py --khoa <thư mục job> "lý do"` (revit_chay sẽ từ chối chạy).
- **Thép sai thì sửa thép**, rồi dim số thật. Không đặt dim ở vị trí sai rồi ghi đè chữ theo hồ sơ. Ngoại lệ: chủ dự án yêu cầu rõ "dim số như hồ sơ" trên hình bố trí chung → `ValueOverride`, kèm nhật ký chênh mô hình → hồ sơ.
- Hồ sơ tự mâu thuẫn (bảng khối lượng ≠ hình): ưu tiên chuỗi kích thước + số chấm đếm được trên hình; ghi lại.
- Làm trong file `.rvt` đang mở; không `Save`/`SaveAs` (chủ dự án tự Ctrl+S).
- **Quy ước trình bày của chủ dự án** (bố cục tờ, cỡ chữ, màu dim/chữ/tag, 3 màu thép, màu bê tông, kiểu hiển thị 3D) nằm ở mục "Quy ước trình bày" của `du-an/<tên cầu>.md` — đọc và áp sẵn ngay lần đầu, không chờ nhắc. Chủ dự án đổi ý → sửa ở đó, không sửa skill. Skill này chỉ giữ cách làm trong Revit.

## 1. Bố cục tờ
- Bố cục theo mẫu chủ dự án (du-an). Đừng chỉ lo thép mà quên **bố trí chung**.
- Khung tên thường là `ImportInstance` DWG, không phải title block. Khung DWG có chữ TCVN3: tờ toàn nét vector xuất PDF sẽ lỗi chữ ("thiÕt kÕ") → đè TextNote Unicode nền đục đúng chỗ. Tên tờ dài → kiểu chữ tiêu đề có hệ số rộng nhỏ.
- **In PDF A1** (khung DWG đen, viền thứ 2 đậm, cắt đúng 841×594, gộp): `python <plugin>/tools/in_pdf.py "<regex Số tờ>" --rvt <file.rvt> [--ra <thư mục>]` — đừng viết job in mới. Vì sao: khung lớp xám nét 1 in ra nhạt (→ override đen, nét 2, lớp viền `slope` nét 6); không có title block nên Revit canh giữa theo outline tờ → khung lệch/cụt (→ tờ gọn trong khung in thẳng A1, tờ thò ra ngoài in A0 rồi cắt, dò viền 2 cách khung 20/7/7/7 mm). View Realistic thành ảnh: A0 + ảnh High ngốn ~14 GB RAM, Revit không nhả RAM → PDF mất chữ/mất hình → mặc định ảnh Medium, Revit > 10 GB thì khởi động lại. Revit hết giờ chờ mà vẫn đang xuất → `in_pdf.py --chi-cat <thư mục chạy>` cắt lại.
- Tên view mang tiền tố tờ (`T2.A1 - `, `CAU.A3 - `). Số chi tiết viewport đánh liên tục trên tờ; tên hình và chữ ở đầu ký hiệu mặt cắt theo số đó.
- Khối GHI CHÚ: mỗi dòng một TextNote, bước dòng đều; thêm dòng thì đẩy các dòng trên lên, giữ dòng cuối sát khung tên. Có dòng chú thích màu thép.
- Khung xanh (0,59,189) trên PDF xuất ra = phần tử đang được chọn trong Revit, không phải lỗi.
- **In PDF bằng máy in ảo (Print → Microsoft/Foxit/Adobe PDF) làm chữ trong khung tên DWG phình to, lệch ô** (driver vẽ lại chữ DWG bằng font TrueType, bỏ hệ số rộng của text style DWG). Xuất bằng File → Export → PDF của Revit (hoặc `doc.Export(..., PDFExportOptions)`) thì giống hệt màn hình. Bỏ chọn phần tử trước khi xuất.

## 2. Chuyển A1 → A3
- Chép đúng nội dung A1 chủ dự án đã sửa (ghi chú, chữ, dim), chỉ đổi tỷ lệ và kiểu: dim → `<kiểu> - A3` (2 mm), tag → kiểu tag cỡ 2, chữ trong view → `<kiểu> - A3` ×0,8. Không dựng lại ghi chú từ đầu.
- Xếp 2 lượt: lượt **đo** (đặt view vào dải tạm, xuất ảnh, đo hộp hình thật) → `layout.json` → lượt **đặt**. Hộp viewport 3D thường phình hơn hình: cắt crop theo hình.
- Thiếu chỗ thì tách 2 tờ (1/2, 2/2) thay vì thu tỷ lệ quá nhỏ. Thường dùng 1:150–1:175 cho mặt cắt, 1:250–1:300 cho 3D tổng.
- Đổi tỷ lệ làm chữ dim chồng nhau → giãn chữ (mục 4).

## 3. Mặt cắt và view
- Ký hiệu mặt cắt là **section thật** của Revit, không vẽ tay. Mặt cắt có đường nằm ngang trên hình (C-C, D-D…) dùng kiểu riêng cho mặt cắt ngang; kiểu mặt cắt đứng làm vòng tròn và chữ lệch mũi tên.
- Chọn vị trí cắt: tránh xẻ đôi cột/xà mũ ("cắt lạ"); MC ngang cầu tại trụ cắt ngay sau hàng cọc trước, lệch tim cọc ~20 mm (cắt trùng tim thì có cọc Revit không cắt). Cột tròn cắt lệch tâm sẽ hẹp lại.
- Mặt cắt phải trông như **cắt thật**: far clip nhỏ (~150 mm) để thấy chấm thép bị cắt, không nhìn xuyên dày đặc; thép cắt dùng cut pattern tô đặc theo màu nhóm. **Không** dùng chấm giả (filled region).
- View thiếu thép/khối: kiểm vị trí cắt và far clip trước khi kết luận mô hình thiếu.
- Hình ghép nửa (1/2 MC a | 1/2 MC b): crop nửa, khớp tim, dim chia theo từng nửa (9250 + 9250); ký hiệu section bị crop cắt → thay bằng reference section.
- MC ngang toàn cầu có thể là **3D cắt** (section box, nhìn xiên) nếu chủ dự án chọn.
- Mặt bằng bố trí chung: Shaded nét đen; ẩn kết cấu nhịp, cụm gối/neo nếu che bệ; bản mặt cầu xám trong suốt; mép cầu, gờ, tim cầu vẽ nét chi tiết; cọc là vòng tròn có tâm chữ thập, cột gạch chéo.
- View 3D trên tờ: khoá hướng (`SaveOrientationAndLock`), thép ShadingWithEdges. Thép `SetUnobscuredInView(true)` luôn vẽ **đè lên mọi vật thể** (bu lông, ống, bản thép ở trước thanh bị che, trông như lệch ra sau) → view đã ẩn bê tông host thì đặt `false`. **`View3D.Unlock()` xoá mọi tag trong view** → đổi hộp cắt/hướng của 3D đã tag thì đếm tag trước, tag lại sau (`TV.TaoTagThep`); chỉ đổi hộp cắt thì không cần Unlock nếu hướng giữ nguyên — thử `SetSectionBox` trước.

## 4. Kích thước và chữ
- Cỡ chữ Revit ≈ chiều cao chữ hoa. Bề rộng chữ Arial ≈ Σ(bề rộng em) × cỡ / 0,716 (chữ số 0,556; `@` 1,015; `=` 0,584). Hộp chữ cao ≈ 1,56 × cỡ.
- Cỡ chữ theo du-an. Đổi cỡ → tạo kiểu chữ/dim mới (nhân bản), **không sửa kiểu cũ** đang dùng ở tờ khác.
- Chữ dim có nền đục: đè nét hay chữ khác là bị che (trông như chữ cụt) → giãn ra.
- Đổi tỷ lệ: khoảng lệch chữ và khoảng giữa các hàng dim tính theo mô hình nên co lại trên giấy → chữ đoạn ngắn chồng nhau, hàng dim đè chữ hàng bên. Giãn bằng `TextPosition`; dời cả hàng dim bằng `MoveElement` vuông góc đường dim.
- Đường gióng cắt chữ (gióng cố định) → dùng kiểu dim nhân bản có "Gap to Element".
- Màu dim/chữ/tag theo du-an, đặt bằng `SetElementOverrides` từng phần tử: `TV.ToMauChuThich(d, view, mau, nhatKy)` (đen: `new Color(0,0,0)`; nhạt: `TV.LamNhatGhiChu`). Dim/ghi chú vẽ thêm sau **không tự đổi màu** → gọi lại hàm cho view đó trước khi in.
- Chủ dự án hay tự dời hình trên tờ trong lúc mình làm: đo chỗ trống bằng ảnh tờ xuất **ngay trước** khi đặt (ảnh XuatAnh: khung ngoài chiếm 3889/4000 bề rộng ảnh, không phải cả ảnh).

## 5. Tag thép
- Nhãn tag = Mark dạng `{nhóm}-D{đk}` (F1-D28). Chữ trơn, **không khung, không gạch chân font**. Nét gạch dưới chữ vẽ bằng chính dây dẫn: Start ở mút xa của chữ, Elbow ở mút gần, End ở thanh; Leader Start/End = Free.
- Tag tự né: tạo, đo bbox thật, dời `TagHeadPosition`. Bỏ qua thanh đã có chữ ghi sẵn trong view nguồn.
- Trong 3D: mũi tên trỏ vào điểm gần mắt nhìn của thanh; xếp tag thành cột thẳng bên cạnh hình.

## 6. Màu
- Giá trị màu (thép theo loại, bê tông theo bộ phận, kiểu hiển thị 3D): du-an. Cách làm:
- Thép màu theo **loại** (chủ / đai / cấu tạo), không theo từng nhóm. Mọi thanh đều kiểu Standard nên phân loại theo hình dạng (khép kín, tròn, xoắn = đai): `TV.Ap3MauThep`.
- Filter màu lọc theo Mark (`<tiền tố> - Màu thép {Mark}`), áp cho mọi view thép trên tờ.
- Bê tông một bảng màu đồng bộ mọi tờ, theo bộ phận; bê tông trong suốt thì bù màu để ra đúng màu đích.
- Bê tông bịt đầu neo hiện cả trong view thép. View "3D 1/2 cốt thép": bê tông đặc che thép (tắt Unobscured); các 3D thép khác nhìn xuyên.
- Không đổi hàng loạt Object Style theo màu (dễ trúng lớp DWG khung tên, Lines). Nét lạ khi in thường là Object Style của category (ví dụ Floors 0,127,0) → sửa đúng category đó.

## 7. Bảng
- Thống kê thép: `ViewSchedule`; tờ bố trí chung dùng bảng tổng hợp theo đường kính.
- Bảng trong DWG hầu như là **OLE Excel** → `Document.Import` trả false, đừng thử nhiều lần. Tìm Excel gốc (thư mục "BẢNG TÍNH") → script đọc Excel (ô gộp, căn lề, định dạng số, hàng/cột ẩn) → vẽ lại bằng nét chi tiết + TextNote thành **nhóm chi tiết**. Không có Excel thì chép từ ảnh PDF và kiểm SL × dài × đơn trọng.
- Trước khi vẽ lại bảng đã có, đối chiếu chữ hiện trong Revit với bản cũ để giữ số chủ dự án sửa tay.

## 8. Kiểm trước khi báo xong (bước 4–5 của quy trình)
- Tờ có thép mới dựng/sửa: chạy `kiem_thep.py` trước (skill `thep-revit`).
- Chạy `python <plugin>/tools/kiem_to.py <số tờ> --rvt <file.rvt> [--tien-to T2-] [--csv bang-thep.csv]` (chỉ đọc): liệt kê chữ/dim/tag chồng nhau, viewport/chữ ra ngoài khung, số thanh lệch CSV, xuất ảnh tờ. Sửa hết mục không có "(ước)"; mục "(ước)" xem ảnh.
- Nhìn ảnh, crop 1–2 vùng: ký hiệu mặt cắt mất, thép thiếu trong mặt cắt, chữ khung tên lỗi. Phần tử nằm ngoài khung làm ảnh xuất thiếu chữ.
- Liệt kê id đã tạo/sửa để vá hoặc hoàn tác.
- **Trước khi xuất PDF: hỏi một câu** "Kiểm xong (tóm tắt…), có xuất PDF các tờ … không?" — trừ khi chủ dự án đã bảo in/xuất. Còn mục PHẢI SỬA thì nói trước khi hỏi.

## 9. Twinmotion / Datasmith / FBX
Vật liệu "TM - …", view xuất, rà mặt trùng, thép qua FBX (Datasmith không xuất được thân thanh Revit 2027): [twinmotion.md](twinmotion.md).

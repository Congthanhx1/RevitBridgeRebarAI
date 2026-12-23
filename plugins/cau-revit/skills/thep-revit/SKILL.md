---
name: thep-revit
description: "Dựng, sửa, thống kê và đối chiếu cốt thép (Rebar) trong Revit 2027 bằng Revit API C# chạy qua bootstrap MoCau hoặc qua MCP RevitCortex. Dùng cho mố, trụ, bệ, dầm cầu: tạo thanh từ đường cong, bố trí, Partition/Mark, bảng thống kê, sheet và xuất PDF."
---

# Cốt thép trong Revit

`<plugin>` = thư mục skill này lùi 2 cấp (`../..`, nơi có `tools/`, `mau/`). Chạy lệnh từ thư mục dự án.

## Hai đường chạy
| Đường | Khi nào | Cách |
|---|---|---|
| **Bootstrap MoCau** (chính) | Dựng/sửa hàng loạt, cần C# đầy đủ | Mẫu `<plugin>/mau/revit-entry/` (đã nạp thư viện `TV.*`, xem `<plugin>/mau/thu-vien/README.md`) → `python <plugin>/tools/revit_chay.py <thư mục> <file.rvt>` (từ chối job có `KHONG-CHAY-LAI.txt`, dừng nếu Revit chưa mở). Add-in `<plugin>/revit-addin` (cài một lần: `python <plugin>/tools/cai_addin.py`, rồi mở lại Revit) nạp DLL qua sự kiện Idling, gọi `MoCau.ReviewEntry.BuildThenReview(app, rvtPath, workDir)`. |
| **MCP RevitCortex** | Hỏi nhanh, đọc dữ liệu, sửa lẻ | Công cụ `list_rebar_bar_types`, `get_rebar_host_data`, `get_rebar_element_data`, `get_rebar_geometry`, `create_rebar_from_curves`, `set_rebar_layout`… (nếu MCP RevitCortex đang chạy; xem skill đi kèm của nó) |

Revit 2027 → `net10.0-windows`, tham chiếu `C:\Program Files\Autodesk\Revit 2027\RevitAPI.dll` với `Private=false`.

## Mẫu API đã dùng ổn định trong dự án
```csharp
const double U = 304.8;                       // mm/ft
XYZ P(double x,double y,double z) => new(x/U, y/U, z/U);
// Thanh phẳng từ đường cong (polyline tim thanh, mm -> ft); normal = pháp tuyến mặt phẳng thanh
// Revit 2027: móc/đầu thanh qua BarTerminationsData (overload cũ có RebarHookType đã bỏ)
using var ends = new BarTerminationsData(doc);
var bar = Rebar.CreateFromCurves(doc, RebarStyle.Standard, barType, host, normal, curves, ends, true, true);
// Rải: một thanh mẫu + bố trí
bar.GetShapeDrivenAccessor().SetLayoutAsNumberWithSpacing(n, spacing/U, barsOnNormalSide:true, includeFirstBar:true, includeLastBar:true);
// hoặc SetLayoutAsSingle() rồi tạo nhiều thanh khi bước không đều / so le
bar.LookupParameter("Partition").Set("F9");   // nhóm theo vị trí bảng thống kê
bar.SetUnobscuredInView(view, true);          // hiện thép trong view 3D/mặt cắt
// Hình học từng vị trí thanh để kiểm
var curvesAt = bar.GetCenterlineCurves(false,false,false, MultiplanarOption.IncludeOnlyPlanarCurves, i);
var tf = bar.GetShapeDrivenAccessor().GetBarPositionTransform(i);
```
- Host thường là `FamilyInstance` (ví dụ family `M1_03_BeMo`); lọc thép theo `r.GetHostId() == host.Id`.
- Thép 3D phức tạp (chân quay 45°, ôm góc): `Rebar.CreateFreeForm`.
- Lò xo dài (cọc khoan nhồi): chép RebarShape xoắn `M_SP` từ file có sẵn (`ElementTransformUtils.CopyElements(src,[shapeId],doc,…)`), `Rebar.CreateFromRebarShape(doc, sp, D10, host, P(đáy), X, Y)` rồi đặt `Height`, `Pitch`, `R` (đo bbox, dời về tim); mỗi vùng bước một thanh; **đặt `Top/Base Finishing Turns` = 0 ở chỗ nối giữa hai vùng** (mặc định 3 vòng dẹt mỗi đầu → dải lò xo dày), chỉ 1 vòng ở đỉnh và đáy lồng. Không dùng freeform polyline (hàng nghìn đoạn). Thanh thẳng + cung uốn vào tâm (mũi cọc) `CreateFromCurves` trả null → `CreateFreeForm`.
- Family Generic Model (cọc, bệ…) chưa nhận thép: `EditFamily` → `FAMILY_CAN_HOST_REBAR`=1 → `LoadFamily` (ngoài transaction của dự án).
- Tham số dự án dùng: `Partition` (nhóm theo bảng, có tiền tố cấu kiện: `T2-F1`, `M1-BQĐ-A1`), `Mark`, `PB 01 - Hạng mục`, `PB 02 - Bộ phận`.

## Mark, màu, tag
- Mark chuẩn `{nhóm}-D{đk}` (F1-D28, UX-S1-D16, VK-G1-D6); Schedule Mark giữ tên nhóm. Script tìm thanh theo Partition/Schedule Mark, không theo Mark.
- `CopyElement` thép làm mất Mark → điền lại từ Partition (failure preprocessor xoá cảnh báo trùng Mark), nếu không filter màu không nhận.
- Màu theo 3 loại (chủ / đai / cấu tạo) và cách tag: skill `ban-ve-revit` mục 5–6.

## Dựng lại / sửa thanh
- Thép lệch hồ sơ (bước, số thanh, khoảng hở) → dời/thêm thanh cho khớp **chuỗi kích thước** hồ sơ; trùng thép khác thì dịch ≤ vài chục mm và ghi lại. Không chữa bằng ghi đè số trên dim.
- Khi dựng lại thanh có sẵn: **không chép** tham số hình dạng (`RebarShapeParameters`), nếu không Revit kéo thanh về kích thước cũ hoặc báo "Can't solve Rebar Shape". Nhóm nhiều đoạn: tạo 1 thanh `useExisting=false` rồi `CreateFromCurvesAndShape`.
- Đoạn thẳng giữa hai móc 90° ≥ ~60 mm với D12.
- Dựng lại thanh có tag: `IndependentTag.AddReferences` và tạo tag bằng `new Reference(bar)` hay lỗi với thanh mới ("can not be tagged") → tạo tag qua `TV.TaoTagThep` (tham chiếu thanh con). Chép cả trạng thái ẩn/override từng view sang thanh mới.
- Nối chồng lồng cọc: mặc định so le 50% (thanh xen kẽ lệch ≥ 1,3 L nối), trừ khi hồ sơ ghi khác.
- Đổi hình host (SetShape, khoét hốc, hạ cao độ) → rà lại thép trong host đó; thanh nửa trái/phải có thể dựng theo hai mốc khác nhau (ví dụ chân cố định thay vì đỉnh BT − lớp bảo vệ).
- Sau khi sửa, thép mới có thể lọt vào view cũ (3D, mặt cắt) → ẩn riêng trong view đó; bản chép ẩn theo thanh gốc.
- Đai kín lồng nhau khép bằng đoạn chồng: mặt cắt đi qua đoạn chồng sẽ hiện 2 chấm → ẩn riêng trong view, đừng dời mặt cắt.

## Quy trình dựng từ PDF
1. Có `bang-thep.csv` (skill `doc-pdf-thep`). Lập `vi-tri-thep.md`: mỗi vị trí → host, mặt phẳng, toạ độ tim thanh (công thức từ lớp bảo vệ), bước, số lượng, nối chồng.
2. Dựng từng nhóm Partition trong Transaction riêng (`"Cau - Dựng F3"`), có thể chạy lại: **xoá thép cũ cùng Partition + host trước khi dựng lại**.
3. Kiểm sau dựng — **`python <plugin>/tools/kiem_thep.py --rvt <file.rvt> --tien-to T2- --csv bang-thep.csv`** (chỉ đọc, đừng viết code kiểm tay):
   - va chạm thép–thép (PHẢI SỬA khi đâm > 1/4 đường kính và > 3 mm, báo gộp theo cặp nhóm; "chạm nhẹ" dịch tránh 2 mm là chấp nhận được, ghi lại; "nối chồng?" xem);
   - thép ra ngoài bê tông (ra không khí > 10 mm = PHẢI SỬA; vào khối khác = thép chờ), lớp bảo vệ (ước);
   - số thanh + kg theo Partition so CSV (lệch > 2% kg hoặc khác số thanh).
   Mã thoát 1 = còn mục phải sửa/lệch. Sửa xong chạy lại tới khi sạch hoặc đã ghi lý do giữ lại.
4. So PDF: bảng `Partition | Ø | SL PDF | SL Revit | L PDF | L Revit | kg` + giải thích từng chênh (quy ước nối chồng, đo tim, số hàng thực tế).

## Bản vẽ và xuất
Quy ước trình bày (tờ, mặt cắt, dim, tag, màu, A1→A3): skill `ban-ve-revit`.
- Thống kê thép bằng `ViewSchedule`. Lịch không cập nhật: `Duplicate` rồi xoá bản cũ, đặt lại tên, `RefreshData()`, đặt lại `ScheduleSheetInstance` cùng điểm.
- Xuất PDF tờ: `python <plugin>/tools/in_pdf.py "<regex Số tờ>" --rvt <file.rvt>` (skill `ban-ve-revit` mục 1).
- Ghi chú đối chiếu dạng PDF bằng PyMuPDF `insert_htmlbox` với font Arial từ `C:/Windows/Fonts`.

## Lỗi hay gặp
- **Revit treo, văng, hết RAM, PDF hỏng**: đọc journal mới nhất `%LOCALAPPDATA%\Autodesk\Revit\Autodesk Revit 2027\Journals\journal.NNNN.txt` (tìm `Exception`, `memory`, `DBG_WARN`, hộp thoại `TaskDialog`, vài trăm dòng cuối) và `startup-log.txt` cạnh DLL bootstrap; trích nguyên dòng làm bằng chứng khi báo. Nhật ký job: `<dự án>/nhat-ky-revit/*.jsonl`. (Cách đọc journal theo skill revit-journal-analysis của revitbridge/revit-bridge.)
- Job sửa nhiều/xoá phần tử: chạy `revit_chay.py --thu` trước để xem số phần tử sẽ thêm/sửa/xoá (tự hoàn tác), rồi mới chạy thật.
- `doc.PathName` khác file yêu cầu → dừng, không sửa nhầm mô hình. Nhiều file đang mở: lấy đúng file bằng `app.Documents.Cast<Document>().First(x => x.PathName.EndsWith(...))`, không phụ thuộc cửa sổ hiện hành (chủ dự án hay chuyển cửa sổ).
- Bootstrap "bận": còn `review-request.txt` cũ. Revit có hộp thoại mở → Idling không chạy.
- Thanh tạo được nhưng không thấy: chưa `SetUnobscuredInView` hoặc view detail level Coarse.
- `CreateFromCurves` trả lỗi: đường cong không đồng phẳng với `normal`, hoặc bán kính uốn nhỏ hơn bar type cho phép.
- Lưu: dựng thẳng trong file `.rvt` đang mở, **không** `Save`/`SaveAs` (chủ dự án tự Ctrl+S). File `_vN` gây phiền.
- Không chạy lại job dựng cả cấu kiện/tờ khi chủ dự án đã sửa tay; làm job vá nhỏ, giữ id (danh sách trong `du-an/<tên cầu>.md`; khoá bằng `revit_chay.py --khoa`).

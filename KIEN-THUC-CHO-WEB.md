# Kiến thức thiết kế cầu trên Revit/AutoCAD

Bản gộp để tải lên ChatGPT Project hoặc Gemini Gem. Trợ lý trên web không chạy được Revit/AutoCAD hay các công cụ `<plugin>/tools`: chỉ tư vấn, đọc hồ sơ, soạn code để người dùng tự chạy. Không được nói là đã chạy.


---
<!-- skills/autocad-cau/SKILL.md -->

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


---
<!-- skills/ban-ve-revit/api.md -->
# Revit 2027 API — bẫy khi làm view, section, tag, chữ

Đơn vị nội bộ feet: `U = 304.8` mm/ft.

## ViewSection
- `ViewSection.CreateSection`: nhìn theo +BasisZ, mặt cắt ở `Min.Z`, phải màn hình = −BasisX.
  Muốn phải màn hình = R, lên = Up: `BasisX = -R`, `BasisY = Up`, `BasisZ = -(R × Up)`, `Min = (-r1, u0, 0)`, `Max = (-r0, u1, far)`.
  Mặt cắt bằng nhìn xuống bị lật ảnh: truyền R ngược.
- Sửa `CropBox.Transform` hay `MoveElement` view không dời được mặt cắt → tạo lại. Dời ký hiệu trong hình chủ thì `MoveElement` chính phần tử viewer.
- `ViewSection.CreateReferenceSection`: thứ tự head/tail quyết định chiều mũi tên. Dùng khi crop hình chủ cắt mất đường ký hiệu, hoặc view nhìn ngược làm chữ lệch khỏi vòng tròn.
- Đường ký hiệu dài bằng crop của view đích → đừng nới crop view đích quá phạm vi hình chủ.
- Section bị ẩn khi tỷ lệ hình chủ thô hơn ngưỡng `SECTION_COARSER_SCALE_PULLDOWN_METRIC` → đặt 500 rồi ẩn viewer thừa ở các view khác.

## Ẩn/hiện ký hiệu (viewer)
- Collector lọc theo view **không trả về** viewer. Quét collector cả file + `element.CanBeHidden(view)` rồi `HideElements`.
- `OST_Viewers` không ẩn/hiện được theo category. Tên viewer = tên view nó tạo. Lọc ký hiệu từng hình = ẩn mọi viewer không thuộc hình đó.
- View nhân bản thừa hưởng việc ẩn category `OST_Sections` → bật lại nếu cần ký hiệu.

## Crop và viewport
- View nhân bản có crop shape: phải `GetCropRegionShapeManager().RemoveCropRegionShape()` trước khi đặt `CropBox`.
- Đổi `CropBox` làm viewport trên tờ nhảy chỗ → `Viewport.SetBoxCenter` lại sau đó.
- Collector theo view bỏ qua phần tử nằm ngoài crop (TextNote, tag) → lấy theo id **trước** khi crop.
- Nét chi tiết ngoài crop bị ẩn → dim tham chiếu nó cũng mất; chia dim theo từng nửa.
- View đang mở trên màn hình không xoá được → dọn nội dung rồi dùng lại, hoặc đổi tên `zz xoá tay - …`.
- View Wireframe hiện phần tử xuyên qua: ẩn riêng phần tử đó, vẽ lại bằng nét `<Hidden>`.

## Chữ và ghi chú
- `DimensionSegment.TextPosition` = giữa cạnh dưới hộp chữ; hộp dựng theo hướng "lên" của chữ (dim ngang: lên; dim đứng: sang trái) kể cả khi neo phía bên kia đường dim. Mặc định neo cách đường dim 1,5 mm giấy.
- `MoveElement` một dim theo phương vuông góc đường dim dời cả đường dim lẫn chữ.
- Đổi `TextNote.Coord` thì đầu mũi tên dời theo → đặt lại `Leader.End` sau đó.
- TextNote trong view 3D không `CopyElements` được giữa hai view 3D → tạo lại theo `Coord` + leader `End`/`Elbow`. Nhân bản view 3D kiểu `Duplicate` làm mất ghi chú.
- `View.SetCategoryOverrides` cho Dimensions/Text Notes không báo lỗi nhưng Revit bỏ qua (đọc lại vẫn −1) → dùng `SetElementOverrides` từng phần tử, ghi log để hoàn tác.

## Tag
- Tag Rebar chỉ qua tham chiếu thanh con: `rebar.GetSubelements()[0].GetReference()`. `new Reference(rebar)` báo "reference can not be tagged" (không phải lỗi host).
- Một chữ nhiều mũi tên: `IndependentTag.Create` với ref[0] rồi `AddReferences`.
- bbox tag tính cả dây dẫn → so `TagHeadPosition` để dò tag người dùng đã kéo. Bề rộng chữ tính theo bảng advance Arial (1000 đơn vị = 4,16 mm với chữ 3 mm), vì bbox rộng hơn chữ 0–2 mm.
- Tag trong view xoay có thể dựng đứng: kiểm bbox rồi đổi `TagOrientation`. Trong 3D, `Horizontal` ra chữ đứng → dùng `Vertical`. View 3D phải `SaveOrientationAndLock` mới tag được.
- Thanh ra ngoài tầm nhìn view → tag biến mất / không tạo được → thay bằng TextNote có mũi tên.

## Hình học giữ id
- `DirectShape.SetShape` thay hình, giữ id và tham chiếu.
- Family FreeForm: `FreeFormElement.UpdateSolidGeometry` giữ tham chiếu kích thước; `LoadFamily` lại có thể xoá dim bám vào mặt cũ (Revit tự xoá, báo id).
- Khối biến tiết diện: `GeometryCreationUtilities.CreateBlendGeometry`; `TessellatedShapeBuilder` dễ ra mesh hoặc lỗi nội bộ. Union nêm Boolean dễ để lại mẩu nhô.
- Đo độ dốc/mặt: `ReferenceIntersector` trên một view 3D tạm.

## Xuất
- `doc.Export(dir, sheetIds, new PDFExportOptions{ Combine = true, FileName = ..., ZoomType = ZoomType.Zoom, ZoomPercentage = 100 })`.
- Ảnh tờ để kiểm: `ImageExportOptions` ~6000 px; ảnh đo bố cục ghi kèm `boxes.json`.


---
<!-- skills/ban-ve-revit/SKILL.md -->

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


---
<!-- skills/ban-ve-revit/twinmotion.md -->
# Chuẩn bị xuất Twinmotion / Datasmith / FBX

Tách từ SKILL.md (ít dùng). Quy ước diễn họa của từng dự án: `du-an/<tên cầu>.md`.

- Twinmotion chỉ lấy **vật liệu**, không lấy override theo view (màu bê tông, màu thép, trong suốt). Mỗi bộ phận cần đổi riêng phải có vật liệu riêng ("TM - …").
- Family không có tham số vật liệu: `EditFamily` → gán `MATERIAL_ID_PARAM` cho mọi `GenericForm` một vật liệu cùng tên với vật liệu đã tạo sẵn trong dự án → `LoadFamily` (vật liệu dự án cùng tên được giữ). Thép hosted không mất.
- View xuất riêng: ẩn Rebar, chú thích, level/grid, DWG import, chi tiết chôn (ống, bu lông). Mặt nước là DirectShape riêng.
- Rà mặt trùng: `ElementIntersectsElementFilter` liệt kê chồng lấn (đa số là chi tiết chôn, vô hại), rồi đo bằng `ReferenceIntersector` tia đứng ở các cặp nghi ngờ; chỉ mặt trùng nhìn thấy mới phải sửa (join hoặc nâng 2–5 mm).
- Xuất cốt thép sang Twinmotion: mỗi cấu kiện một View3D riêng (ẩn mọi category model trừ Rebar, ẩn thép host khác lọt hộp cắt, Fine). Revit 2027 **không còn** `Rebar.SetSolidInView` — thép tự hiện khối ở Fine. Vật liệu thép lấy từ `MATERIAL_ID_PARAM` của RebarBarType (mặc định trống → gán "TM - Thép cốt", cáp DƯL riêng).
- Đưa sang Twinmotion (Direct Link): add-in TwinmotionForRevit không đăng ký lệnh gọi được bằng API/PostCommand, và bấm nền (app_click) vào ribbon Revit bị treo (target_hung) → để chủ dự án tự bấm 2 lần, đúng thứ tự: mở view cần xuất → Twinmotion: Import → Direct Link → chọn nguồn "Revit - <file>-<id view>" → Import (thẻ đỏ = đang chờ) → Revit: View → Twinmotion → Synchronize. Nguồn mới của một view chỉ hiện sau lần Synchronize đầu của view đó. Log: %LOCALAPPDATA%/Twinmotion/Saved/Logs, %LOCALAPPDATA%/UnrealDatasmithExporter/Saved/Logs.
- **Thép Revit 2027 không qua được Datasmith/Direct Link**: bộ xuất chỉ ghi 1 mesh nhỏ (phần tử nội bộ id 2135) lặp ~22k actor trùng tên, không có thân thanh → Twinmotion báo "Actor not found", cảnh trống. Xuất thép bằng **FBX qua API**: `doc.Export(dir, "x.fbx", viewSet, new FBXExportOptions{WithoutBoundaryEdges=true})` (view thép mố ~30 s, 150 MB) rồi Twinmotion Import → Geometry. Bê tông/cầu vẫn dùng Direct Link. Bộ xuất Datasmith gọi được không hộp thoại qua reflection: `FSettingsManager.ReadSettings(doc)` + `new FDatasmithRevitExportContext(app, doc, settings, Dictionary<ElementId,string>{view→file}, null)` + `CustomExporter{IncludeGeometricObjects=false}`.


---
<!-- skills/doc-pdf-thep/SKILL.md -->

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


---
<!-- skills/thep-revit/SKILL.md -->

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


---
<!-- mau/thu-vien/README.md -->
# Thư viện C# dùng chung (`MoCau.ThuVien.TV`)

Hàm Revit 2027 đã chạy ổn trong các job thiết kế cầu, gom lại để job mới gọi thay vì chép mã. Mỗi hàm ghi job gốc trong chú thích.

## Nạp vào job
`tools/revit_chay.py` truyền `-p:ThuVien=<plugin>/mau/thu-vien/` khi build. Thêm vào `.csproj` của job:
```xml
<ItemGroup><Compile Include="$(ThuVien)*.cs" /></ItemGroup>
```
rồi `using MoCau.ThuVien;`. Mẫu `mau/revit-entry/` đã nạp sẵn. Build tay ngoài revit_chay: thêm `-p:ThuVien=<đường dẫn thư mục này>\`.

## Hàm
| File | Hàm | Việc |
|---|---|---|
| TV.Chung | `U`, `P(x,y,z)`, `Nf`, `MoDoc(app,path)`, `Mark`, `Partition`, `ViewTen<T>`, `To(soTo)`, `RaTo(v,vp,p)`, `BeRongChu` | Đơn vị, chuẩn hoá tên tiếng Việt, mở đúng file, điểm mô hình → tờ, bề rộng chữ Arial |
| TV.MatCat | `TaoMatCat(d,kieu,goc,R,Up,r0,r1,u0,u1,far)` | Section đúng chiều phải/lên (quy ước BasisX=-R…) |
| | `TaoKyHieuThamChieu(d,chu,dich,dau,duoi)` | Reference section (head/tail = chiều mũi tên) |
| | `AnViewerTru(d,viewers,viewDuocHien)` | Ẩn ký hiệu ở mọi view trừ hình chủ (collector cả file) |
| | `DatCrop2D(d,v,a,b)` | Crop theo 2 điểm, bỏ crop shape trước |
| | `GiuChoViewport(d,vp,v,neo,action)` | Đổi crop/tỷ lệ mà hình không nhảy chỗ trên tờ |
| TV.Tag | `ThamChieuThanh(r,pos)`, `DoHopTag(t,v)`, `TaoTagThep(d,v,r,pos,diemThanh,dauChu,phiaPhai,kieu)` | Tag thép đúng tham chiếu, chữ ngang kể cả trong 3D, mép chữ đặt đúng chỗ |
| TV.Mau | `Ap3MauThep(d,tienTo,BangLoai(chu,dai,ct))` | Filter màu thép 3 loại (xanh dương/cam/xanh lá) |
| | `LamNhatGhiChu(d,v,nhatKy)` | Dim/chữ/tag nét 1 xám 110, ghi log hoàn tác |
| | `ToMauChuThich(d,v,mau,nhatKy)` | Dim/chữ/tag đổi màu (đen) từng phần tử, tắt halftone, ghi log hoàn tác |
| TV.HienThi | `ChepAnHien(d,nguon,dich,ids,nhatKy)` | Chép ẩn/hiện + override phần tử từ view này sang view khác (mặt nước A3 → A1) |
| TV.GhiChuXuat | `ChepGhiChu(d,goc,dich,kieu)`, `DoiChoGhiChu(t,coord)` | Tạo lại ghi chú có mũi tên sang view khác; dời chữ giữ mũi tên |
| | `XuatAnh(d,ids,work)`, `XuatPdf(d,sh,dir)` | Ảnh PNG / PDF tờ |
| TV.Dim | `GianChuDim(d,views)` | Giãn chữ dim chồng nhau sau khi đổi tỷ lệ (thuật toán a3-tru) |

Hàm sửa mô hình phải gọi trong `Transaction`; `XuatAnh`/`XuatPdf`/`RaTo`/`DoHopTag` thì không cần.

## Kiểm tờ (chỉ đọc)
`python <plugin>/tools/kiem_to.py <số tờ> --rvt <file.rvt> [--tien-to T2-] [--csv bang-thep.csv]` — entry `mau/kiem-to/`.

## Thêm hàm
Chỉ đưa vào hàm đã chạy đúng trong ít nhất một job; ghi job gốc ở chú thích; build lại `mau/revit-entry` (0 lỗi) trước khi dùng.


---
<!-- mau/du-an-mau.md -->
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

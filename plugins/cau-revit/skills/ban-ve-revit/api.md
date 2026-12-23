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

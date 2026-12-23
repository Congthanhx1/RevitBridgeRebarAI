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

// Mặt cắt, ký hiệu section, crop giữ chỗ viewport.
using Autodesk.Revit.DB;
namespace MoCau.ThuVien;

public static partial class TV
{
    /// <summary>
    /// Tạo ViewSection nhìn sao cho phải màn hình = R, lên = Up (mặt phẳng cắt qua goc).
    /// Phạm vi theo R: r0..r1, theo Up: u0..u1, sâu far (mm). Quy ước Revit 2027: BasisX = -R, BasisY = Up, BasisZ = -(R×Up),
    /// Min = (-r1, u0, 0), Max = (-r0, u1, far). ViewDirection (về phía người xem) = R×Up; chiều sâu far đi theo −ViewDirection
    /// → đặt goc ở phía người xem. Mặt cắt bằng NHÌN XUỐNG: R=X, Up=Y (ảnh lật theo Y: nhãn đặt theo góc âm); R=-X, Up=Y là nhìn LÊN
    /// (không thấy vật dưới mặt cắt). Section đứng phải có Up=+Z: R=-Z/Up=X bị Revit xoay lại, crop lệch → view trống (job coc-m1/to).
    /// Nguồn: btc-tru (MC ngang cầu), mo-tu-non-bqd (quy ước).
    /// </summary>
    public static ViewSection TaoMatCat(Document d, ElementId kieuSection, XYZ goc, XYZ R, XYZ Up,
                                        double r0, double r1, double u0, double u1, double farMm)
    {
        R = R.Normalize(); Up = Up.Normalize();
        var tr = Transform.Identity; tr.Origin = goc; tr.BasisX = -R; tr.BasisY = Up; tr.BasisZ = -(R.CrossProduct(Up));
        var box = new BoundingBoxXYZ { Transform = tr, Min = new XYZ(-r1 / U, u0 / U, 0), Max = new XYZ(-r0 / U, u1 / U, farMm / U) };
        return ViewSection.CreateSection(d, kieuSection, box);
    }

    /// <summary>
    /// Ký hiệu tham chiếu tới view đã có, đặt trong view chủ. Thứ tự head/tail quyết định chiều mũi tên
    /// (kiểu "mặt cắt ngang": chữ giữa vòng tròn khi ĐẦU nằm bên phải view). Nguồn: be-ghep*, ngang-fix*.
    /// </summary>
    public static void TaoKyHieuThamChieu(Document d, View chu, View dich, XYZ dau, XYZ duoi) =>
        ViewSection.CreateReferenceSection(d, chu.Id, dich.Id, dau, duoi);

    /// <summary>
    /// Ẩn các ký hiệu (viewer) giuViewer ở mọi view, trừ các view trong viewDuocHien (thường là hình chủ).
    /// Tên viewer = tên view nó tạo. Quét collector CẢ FILE + CanBeHidden (collector theo view có thể bỏ sót viewer).
    /// Nguồn: btc-cau, sec-d. Trả số viewer đã ẩn. Gọi trong Transaction.
    /// </summary>
    public static int AnViewerTru(Document d, ICollection<ElementId> giuViewer, ICollection<ElementId> viewDuocHien)
    {
        var viewers = new FilteredElementCollector(d).OfCategory(BuiltInCategory.OST_Viewers).WhereElementIsNotElementType()
            .Where(e => giuViewer.Contains(e.Id)).ToList();
        int n = 0;
        foreach (var v in new FilteredElementCollector(d).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate && !viewDuocHien.Contains(v.Id)).ToList())
        {
            List<ElementId> h;
            try { h = viewers.Where(e => e.CanBeHidden(v) && !e.IsHidden(v)).Select(e => e.Id).ToList(); } catch { continue; }
            if (h.Count == 0) continue;
            try { v.HideElements(h); n += h.Count; } catch { }
        }
        return n;
    }

    /// <summary>
    /// Đặt crop view 2D theo hai điểm mô hình a, b (góc chéo). Bỏ crop shape trước (view nhân bản), giữ Min/Max Z.
    /// Nguồn: btc-tru (Crop). Muốn viewport không nhảy chỗ: bọc bằng GiuChoViewport. Gọi trong Transaction.
    /// </summary>
    public static void DatCrop2D(Document d, View v, XYZ a, XYZ b)
    {
        try { var cm = v.GetCropRegionShapeManager(); if (cm.ShapeSet) cm.RemoveCropRegionShape(); } catch { }
        var cb = v.CropBox; var inv = cb.Transform.Inverse; XYZ R = v.RightDirection, Up = v.UpDirection, O = cb.Transform.Origin;
        (double r, double u) RU(XYZ p) { var q = p - O; return (q.DotProduct(R), q.DotProduct(Up)); }
        XYZ Pt(double r, double u) => O + R * r + Up * u;
        var (ra, ua) = RU(a); var (rb, ub) = RU(b);
        var ls = new[] { Pt(ra, ua), Pt(rb, ub), Pt(ra, ub), Pt(rb, ua) }.Select(p => inv.OfPoint(p)).ToList();
        cb.Min = new XYZ(ls.Min(p => p.X), ls.Min(p => p.Y), cb.Min.Z); cb.Max = new XYZ(ls.Max(p => p.X), ls.Max(p => p.Y), cb.Max.Z);
        v.CropBox = cb; v.CropBoxActive = true; d.Regenerate();
    }

    /// <summary>
    /// Chạy doiView (đổi crop, tỷ lệ, section box…) mà giữ điểm mô hình neo ở nguyên chỗ trên tờ: đo trước, đo sau, SetBoxCenter bù.
    /// Nguồn: tag-xm (Fix), a3-tru (CropTo). Trả độ lệch còn lại (mm giấy). Gọi trong Transaction.
    /// </summary>
    public static double GiuChoViewport(Document d, Viewport vp, View v, XYZ neo, Action doiView)
    {
        var s0 = RaTo(v, vp, neo);
        doiView(); d.Regenerate();
        for (int i = 0; i < 4; i++)
        {
            var dv = s0 - RaTo(v, vp, neo);
            if (dv.GetLength() < 0.01 / U) break;
            vp.SetBoxCenter(vp.GetBoxCenter() + new XYZ(dv.X, dv.Y, 0)); d.Regenerate();
        }
        return (s0 - RaTo(v, vp, neo)).GetLength() * U;
    }
}

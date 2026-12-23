// Tag thép: tham chiếu đúng thanh, đo hộp chữ, đặt chữ không xoay đứng.
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
namespace MoCau.ThuVien;

public static partial class TV
{
    /// <summary>
    /// Tham chiếu tag được cho một vị trí thanh: rebar.GetSubelements()[pos].GetReference().
    /// `new Reference(rebar)` báo "reference can not be tagged". Nguồn: tag-pdf, tag-xm.
    /// </summary>
    public static Reference ThamChieuThanh(Rebar r, int pos = 0)
    {
        var subs = r.GetSubelements();
        return subs.Count == r.NumberOfBarPositions ? subs[pos].GetReference() : subs[0].GetReference();
    }

    /// <summary>
    /// Nửa rộng, nửa cao theo phương R/Up của view và tâm hộp tag (ft mô hình). bbox tag tính cả dây dẫn → đo trước khi có leader.
    /// Nguồn: tag-xm (Meas) — giải hệ |R|,|Up| từ bbox trục toạ độ, đúng cả trong 3D.
    /// </summary>
    public static (double nuaRong, double nuaCao, XYZ tam) DoHopTag(IndependentTag t, View v)
    {
        XYZ R = v.RightDirection, Up = v.UpDirection;
        var bb = t.get_BoundingBox(v); if (bb == null) return (6 * v.Scale / U, 1.5 * v.Scale / U, t.TagHeadPosition);
        var ex = (bb.Max - bb.Min) / 2; double[] A1 = { Math.Abs(R.X), Math.Abs(R.Y), Math.Abs(R.Z) }, A2 = { Math.Abs(Up.X), Math.Abs(Up.Y), Math.Abs(Up.Z) }, E = { ex.X, ex.Y, ex.Z };
        double s11 = 0, s12 = 0, s22 = 0, b1 = 0, b2 = 0; for (int q = 0; q < 3; q++) { s11 += A1[q] * A1[q]; s12 += A1[q] * A2[q]; s22 += A2[q] * A2[q]; b1 += A1[q] * E[q]; b2 += A2[q] * E[q]; }
        double det = s11 * s22 - s12 * s12;
        return (Math.Max((b1 * s22 - b2 * s12) / det, 0), Math.Max((s11 * b2 - s12 * b1) / det, 0), (bb.Min + bb.Max) / 2);
    }

    /// <summary>
    /// Tạo tag thép tại một vị trí thanh, chữ nằm ngang trên giấy, mép chữ phía thanh đặt tại `dauChu`
    /// (phiaPhai = true: chữ nằm bên phải điểm đó). Mũi tên trỏ `diemThanh` (nên là điểm gần mắt nhìn của thanh).
    /// Leader Free. View 3D phải đã SaveOrientationAndLock. Trong 3D `Horizontal` ra chữ đứng → thử cả hai hướng.
    /// Nguồn: tag-xm, tag3d2/3. Trả null nếu thanh ngoài tầm nhìn (khi đó dùng TextNote có mũi tên). Gọi trong Transaction.
    /// </summary>
    public static IndependentTag TaoTagThep(Document d, View v, Rebar r, int pos, XYZ diemThanh, XYZ dauChu, bool phiaPhai, ElementId kieuTag = null)
    {
        var rf = ThamChieuThanh(r, pos);
        IndependentTag t;
        try { t = IndependentTag.Create(d, v.Id, rf, false, TagMode.TM_ADDBY_CATEGORY, TagOrientation.Vertical, dauChu); }
        catch { return null; }
        if (kieuTag != null && t.GetTypeId() != kieuTag) t.ChangeTypeId(kieuTag);
        d.Regenerate();
        var m = DoHopTag(t, v);
        if (m.nuaCao > m.nuaRong * 1.2)
        {
            t.TagOrientation = TagOrientation.Horizontal; d.Regenerate(); var m2 = DoHopTag(t, v);
            if (m2.nuaRong > m2.nuaCao) m = m2; else { t.TagOrientation = TagOrientation.Vertical; d.Regenerate(); m = DoHopTag(t, v); }
        }
        XYZ R = v.RightDirection, Up = v.UpDirection;
        double rMuon = dauChu.DotProduct(R) + (phiaPhai ? m.nuaRong : -m.nuaRong);
        var head = t.TagHeadPosition + R * (rMuon - m.tam.DotProduct(R)) + Up * (dauChu.DotProduct(Up) - m.tam.DotProduct(Up));
        t.TagHeadPosition = head; t.HasLeader = true; t.LeaderEndCondition = LeaderEndCondition.Free;
        try { t.SetLeaderEnd(rf, diemThanh); } catch { }
        t.TagHeadPosition = head;
        return t;
    }
}

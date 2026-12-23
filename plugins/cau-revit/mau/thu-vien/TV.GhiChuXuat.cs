// Chép ghi chú giữa các view, xuất ảnh/PDF tờ.
using Autodesk.Revit.DB;
namespace MoCau.ThuVien;

public static partial class TV
{
    /// <summary>
    /// Tạo lại TextNote (kèm mũi tên End/Elbow) sang view khác, cùng toạ độ mô hình — dùng khi CopyElements không chép được
    /// (giữa hai view 3D). kieuChu = null giữ kiểu gốc. Nguồn: gc-a3. Gọi trong Transaction.
    /// </summary>
    public static TextNote ChepGhiChu(Document d, TextNote goc, View dich, ElementId kieuChu = null)
    {
        var op = new TextNoteOptions(kieuChu ?? goc.GetTypeId()) { HorizontalAlignment = goc.HorizontalAlignment, VerticalAlignment = goc.VerticalAlignment };
        var tn = TextNote.Create(d, dich.Id, goc.Coord, goc.Text.TrimEnd('\r', '\n'), op);
        tn.LeaderLeftAttachment = goc.LeaderLeftAttachment; tn.LeaderRightAttachment = goc.LeaderRightAttachment;
        foreach (var L in goc.GetLeaders())
        {
            var side = (L.Anchor - goc.Coord).DotProduct(dich.RightDirection) < 0 ? TextNoteLeaderTypes.TNLT_STRAIGHT_L : TextNoteLeaderTypes.TNLT_STRAIGHT_R;
            var nL = tn.AddLeader(side); nL.End = L.End; try { nL.Elbow = L.Elbow; } catch { }
        }
        return tn;
    }

    /// <summary>
    /// Đổi Coord của TextNote mà giữ đầu mũi tên (đổi Coord làm End dời theo). Nguồn: xm-ghep (bài học). Gọi trong Transaction.
    /// </summary>
    public static void DoiChoGhiChu(TextNote t, XYZ coordMoi)
    {
        var ends = t.GetLeaders().Select(L => L.End).ToList();
        t.Coord = coordMoi;
        var ls = t.GetLeaders(); for (int i = 0; i < ls.Count && i < ends.Count; i++) ls[i].End = ends[i];
    }

    /// <summary>
    /// Xuất ảnh PNG các tờ/view vào thư mục work, tên "{tienTo} - {loại} - {tên}.png". Không cần Transaction. Nguồn: mau-3, gc-a3, chup*.
    /// </summary>
    public static void XuatAnh(Document d, IList<ElementId> ids, string work, string tienTo = "s", int px = 6000)
    {
        var opt = new ImageExportOptions { ExportRange = ExportRange.SetOfViews, FilePath = Path.Combine(work, tienTo), ZoomType = ZoomFitType.FitToPage,
            PixelSize = px, ImageResolution = ImageResolution.DPI_300, HLRandWFViewsFileType = ImageFileType.PNG, ShadowViewsFileType = ImageFileType.PNG };
        opt.SetViewsAndSheets(ids.ToList()); d.ExportImage(opt);
    }

    /// <summary>Xuất PDF một tờ, tỷ lệ 100%, màu. Không cần Transaction. Nguồn: net-2d.</summary>
    public static void XuatPdf(Document d, ViewSheet sh, string thuMuc, string ten = null)
    {
        var po = new PDFExportOptions { FileName = ten ?? sh.SheetNumber, Combine = true, ZoomType = ZoomType.Zoom, ZoomPercentage = 100,
            RasterQuality = RasterQualityType.High, ColorDepth = ColorDepthType.Color };
        d.Export(thuMuc, new List<ElementId> { sh.Id }, po);
    }
}

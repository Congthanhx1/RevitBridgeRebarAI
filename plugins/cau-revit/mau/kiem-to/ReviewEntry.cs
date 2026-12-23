// Kiểm tờ CHỈ ĐỌC (không mở Transaction, không sửa mô hình). Gọi qua <plugin>/tools/kiem_to.py.
// Đọc <work>/tham-so.txt: dòng 1 số tờ, dòng 2 tiền tố Partition (có thể trống).
// Ghi <work>/: kiem-to.txt (báo cáo), hop.tsv (hộp chữ trên giấy, mm), thep.tsv (số thanh theo Partition), ảnh "s - Sheet - ….png".
using System.Globalization;
using System.Text;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using MoCau.ThuVien;

namespace MoCau;

public class ReviewEntry
{
    const double U = TV.U;
    record Hop(string Loai, long Id, string View, string Chu, double X0, double Y0, double X1, double Y1, bool UocLuong);

    public static void BuildThenReview(Application app, string path, string work)
    {
        var o = new List<string>();
        try { Run(app, path, work, o); }
        catch (Exception ex) { o.Add("LỖI " + ex); File.WriteAllText(Path.Combine(work, "error.txt"), ex.ToString()); }
        File.WriteAllLines(Path.Combine(work, "kiem-to.txt"), o);
        File.WriteAllText(Path.Combine(work, "ok.txt"), "ok");
    }

    static void Run(Application app, string path, string work, List<string> o)
    {
        var d = TV.MoDoc(app, path);
        bool sua0 = d.IsModified;
        var ts = File.ReadAllLines(Path.Combine(work, "tham-so.txt"));
        string soTo = ts[0].Trim(), tienTo = ts.Length > 1 ? TV.Nf(ts[1].Trim()) : "";
        var sh = TV.To(d, soTo) ?? throw new Exception($"Không có tờ {soTo}");
        o.Add($"TỜ {sh.SheetNumber} - {sh.Name}");

        // ---- khung tên: ImportInstance DWG lớn nhất trên tờ, hoặc title block ----
        (double x0, double y0, double x1, double y1)? khung = null; string khungLa = "";
        foreach (var e in new FilteredElementCollector(d, sh.Id).WhereElementIsNotElementType()
                     .Where(e => e is ImportInstance || e.Category?.Id.Value == (long)BuiltInCategory.OST_TitleBlocks))
        {
            var b = e.get_BoundingBox(sh); if (b == null) continue;
            var k = (b.Min.X * U, b.Min.Y * U, b.Max.X * U, b.Max.Y * U);
            if (khung == null || (k.Item3 - k.Item1) * (k.Item4 - k.Item2) > (khung.Value.x1 - khung.Value.x0) * (khung.Value.y1 - khung.Value.y0))
            { khung = k; khungLa = e is ImportInstance ? "DWG " + e.Name : "title block"; }
        }
        o.Add(khung == null ? "KHUNG: không thấy khung tên (DWG/title block)" : $"KHUNG: {khungLa} ({khung.Value.x0:0},{khung.Value.y0:0})-({khung.Value.x1:0},{khung.Value.y1:0}) mm");

        // ---- hộp chữ trên giấy ----
        var hops = new List<Hop>(); var ngoai = new List<string>();
        bool Ngoai(double x0, double y0, double x1, double y1) => khung != null &&
            (x0 < khung.Value.x0 - 1 || y0 < khung.Value.y0 - 1 || x1 > khung.Value.x1 + 1 || y1 > khung.Value.y1 + 1);

        foreach (var vpId in sh.GetAllViewports())
        {
            var vp = (Viewport)d.GetElement(vpId); var v = (View)d.GetElement(vp.ViewId);
            var ob = vp.GetBoxOutline();
            if (Ngoai(ob.MinimumPoint.X * U, ob.MinimumPoint.Y * U, ob.MaximumPoint.X * U, ob.MaximumPoint.Y * U))
                ngoai.Add($"viewport \"{v.Name}\" ({ob.MinimumPoint.X * U:0},{ob.MinimumPoint.Y * U:0})-({ob.MaximumPoint.X * U:0},{ob.MaximumPoint.Y * U:0})");
            if (v.ViewType == ViewType.Schedule) continue;
            Transform mp; try { mp = v.GetModelToProjectionTransforms()[0].GetModelToProjectionTransform(); } catch { continue; }
            var ps = vp.GetProjectionToSheetTransform();
            XYZ S(XYZ p) => ps.OfPoint(mp.OfPoint(p));
            (double, double, double, double) HopBb(BoundingBoxXYZ b)
            {
                double x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
                foreach (var cx in new[] { b.Min.X, b.Max.X }) foreach (var cy in new[] { b.Min.Y, b.Max.Y }) foreach (var cz in new[] { b.Min.Z, b.Max.Z })
                { var q = S(b.Transform.OfPoint(new XYZ(cx, cy, cz))); x0 = Math.Min(x0, q.X); y0 = Math.Min(y0, q.Y); x1 = Math.Max(x1, q.X); y1 = Math.Max(y1, q.Y); }
                return (x0 * U, y0 * U, x1 * U, y1 * U);
            }
            var owned = new FilteredElementCollector(d, v.Id).WhereElementIsNotElementType().Where(e => e.OwnerViewId == v.Id).ToList();
            // dim: hộp chữ từng đoạn, neo TextPosition = giữa cạnh dưới, hộp dựng theo hướng "lên" của chữ
            foreach (var dm in owned.OfType<Dimension>().Where(x => !(x is SpotDimension)))
            {
                try
                {
                    if (!(dm.Curve is Line ln)) continue;
                    var dtp = (DimensionType)d.GetElement(dm.GetTypeId());
                    double co = (dtp.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 2.0 / U) * U;
                    double wf = dtp.get_Parameter(BuiltInParameter.TEXT_WIDTH_SCALE)?.AsDouble() ?? 1.0;
                    var a = S(ln.Origin); var dv = S(ln.Origin + ln.Direction) - a; dv = new XYZ(dv.X, dv.Y, 0);
                    if (dv.GetLength() < 1e-9) continue; dv = dv.Normalize();
                    if (dv.X < -1e-6 || (Math.Abs(dv.X) <= 1e-6 && dv.Y < 0)) dv = -dv;      // hướng đọc: sang phải, hoặc lên
                    var up = new XYZ(-dv.Y, dv.X, 0);
                    void Them(string chu, XYZ tp)
                    {
                        if (tp == null || string.IsNullOrEmpty(chu)) return;
                        double w = TV.BeRongChu(chu, co, wf) / U, h = 1.56 * co / U; var c = S(tp);
                        var pts = new[] { c - dv * (w / 2), c + dv * (w / 2), c - dv * (w / 2) + up * h, c + dv * (w / 2) + up * h };
                        hops.Add(new Hop("dim", dm.Id.Value, v.Name, chu, pts.Min(p => p.X) * U, pts.Min(p => p.Y) * U, pts.Max(p => p.X) * U, pts.Max(p => p.Y) * U, false));
                    }
                    string Chu(string pre, string ov, string vs, string suf) => (pre ?? "") + (string.IsNullOrEmpty(ov) ? vs : ov) + (suf ?? "");
                    if (dm.NumberOfSegments > 1) { foreach (DimensionSegment sg in dm.Segments) if (sg.IsTextPositionAdjustable()) Them(Chu(sg.Prefix, sg.ValueOverride, sg.ValueString, sg.Suffix), sg.TextPosition); }
                    else if (dm.IsTextPositionAdjustable()) Them(Chu(dm.Prefix, dm.ValueOverride, dm.ValueString, dm.Suffix), dm.TextPosition);
                }
                catch { }
            }
            // chữ ghi chú: bbox (có mũi tên thì bbox gồm cả dây → ước lượng)
            foreach (var t in owned.OfType<TextNote>())
            {
                var b = t.get_BoundingBox(v); if (b == null) continue; var (x0, y0, x1, y1) = HopBb(b);
                hops.Add(new Hop("chu", t.Id.Value, v.Name, t.Text.Trim().Split('\r')[0], x0, y0, x1, y1, t.LeaderCount > 0));
            }
            // tag: không dây dẫn → bbox; có dây → ước hộp quanh đầu tag, chữ 2,5 mm
            foreach (var t in owned.OfType<IndependentTag>())
            {
                string chu = t.TagText ?? "";
                if (!t.HasLeader) { var b = t.get_BoundingBox(v); if (b == null) continue; var (x0, y0, x1, y1) = HopBb(b); hops.Add(new Hop("tag", t.Id.Value, v.Name, chu, x0, y0, x1, y1, false)); }
                else { var c = S(t.TagHeadPosition); double w = TV.BeRongChu(chu, 2.5) / 2, h = 1.56 * 2.5 / 2;
                       hops.Add(new Hop("tag", t.Id.Value, v.Name, chu, c.X * U - w, c.Y * U - h, c.X * U + w, c.Y * U + h, true)); }
            }
        }
        foreach (var t in new FilteredElementCollector(d, sh.Id).OfClass(typeof(TextNote)).Cast<TextNote>())
        {
            var b = t.get_BoundingBox(sh); if (b == null) continue;
            hops.Add(new Hop("chu-to", t.Id.Value, "(tờ)", t.Text.Trim().Split('\r')[0], b.Min.X * U, b.Min.Y * U, b.Max.X * U, b.Max.Y * U, t.LeaderCount > 0));
        }
        foreach (var h in hops.Where(h => Ngoai(h.X0, h.Y0, h.X1, h.Y1))) ngoai.Add($"{h.Loai} {h.Id} \"{Cat(h.Chu)}\" trong {h.View}");

        // ---- chữ chồng nhau (giao > 0,3 mm cả hai phương) ----
        var chong = new List<string>();
        var ds = hops.OrderBy(h => h.X0).ToList();
        for (int i = 0; i < ds.Count; i++)
            for (int j = i + 1; j < ds.Count && ds[j].X0 < ds[i].X1; j++)
            {
                var a = ds[i]; var b = ds[j];
                double gx = Math.Min(a.X1, b.X1) - Math.Max(a.X0, b.X0), gy = Math.Min(a.Y1, b.Y1) - Math.Max(a.Y0, b.Y0);
                // tên hình và dòng "(TỶ LỆ …)" ngay dưới: hộp TextNote có lề trong nên luôn lấn nhau một ít dù chữ không chạm
                bool tenTyLe = a.Loai == "chu-to" && b.Loai == "chu-to" && (a.Chu.StartsWith("(TỶ LỆ") || b.Chu.StartsWith("(TỶ LỆ"));
                if (gx > 0.3 && gy > (tenTyLe ? 0.4 * Math.Min(a.Y1 - a.Y0, b.Y1 - b.Y0) : 0.3))
                    chong.Add($"{(a.UocLuong || b.UocLuong ? "(ước) " : "")}{a.Loai} {a.Id} \"{Cat(a.Chu)}\" × {b.Loai} {b.Id} \"{Cat(b.Chu)}\" tại ({(Math.Max(a.X0, b.X0)):0},{(Math.Max(a.Y0, b.Y0)):0}) mm · {a.View}{(a.View != b.View ? " / " + b.View : "")}");
            }

        o.Add($"CHỮ CHỒNG: {chong.Count} cặp (trên {hops.Count} hộp chữ; '(ước)' = hộp ước lượng, có thể báo nhầm)");
        o.AddRange(chong.Take(60).Select(s => "  " + s));
        o.Add($"NGOÀI KHUNG: {ngoai.Count}");
        o.AddRange(ngoai.Take(30).Select(s => "  " + s));

        // ---- thép theo Partition ----
        var thep = new StringBuilder("partition\tso_thanh\tphi_mm\n");
        if (tienTo != "")
            foreach (var g in new FilteredElementCollector(d).OfClass(typeof(Rebar)).Cast<Rebar>()
                         .GroupBy(r => TV.Partition(r)).Where(g => g.Key.StartsWith(tienTo)).OrderBy(g => g.Key))
                thep.Append($"{g.Key}\t{g.Sum(r => r.Quantity)}\t{g.First().get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER).AsDouble() * U:0}\n");
        File.WriteAllText(Path.Combine(work, "thep.tsv"), thep.ToString(), Encoding.UTF8);
        File.WriteAllLines(Path.Combine(work, "hop.tsv"), hops.Select(h => string.Join('\t', h.Loai, h.Id, h.View, h.Chu.Replace('\t', ' '),
            h.X0.ToString("0.0", CultureInfo.InvariantCulture), h.Y0.ToString("0.0", CultureInfo.InvariantCulture),
            h.X1.ToString("0.0", CultureInfo.InvariantCulture), h.Y1.ToString("0.0", CultureInfo.InvariantCulture), h.UocLuong ? "uoc" : "")));

        TV.XuatAnh(d, new List<ElementId> { sh.Id }, work, "s", 6000);
        o.Add($"MÔ HÌNH: IsModified trước {sua0}, sau {d.IsModified} → {(sua0 == d.IsModified ? "không đổi" : "CÓ ĐỔI (kiểm lại!)")}");
    }

    static string Cat(string s) => (s ?? "").Length > 24 ? s.Substring(0, 24) + "…" : s ?? "";
}

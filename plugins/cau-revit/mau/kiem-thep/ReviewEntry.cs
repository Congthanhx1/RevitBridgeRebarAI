// Kiểm cốt thép CHỈ ĐỌC (không Transaction). Gọi qua <plugin>/tools/kiem_thep.py — đừng sửa tay trong thư mục chạy.
// tham-so.txt (khoá=giá trị): tien_to=<Partition bắt đầu bằng> host=<id,id> dung_sai=1 lop_bv=<mm, 0 = bỏ, trống = theo host>
//   toi_da=30000 (số vị trí thanh tối đa)  khe_min=25 (mm, khe hở thông thủy tối thiểu giữa thanh song song; 0 = bỏ)
// Ghi <work>/: kiem-thep.txt (tóm tắt), va-cham.tsv, ngoai-host.tsv, lop-bv.tsv, thep.tsv, ok.txt.
// 1) Va chạm thép–thép: khoảng cách tim hai đoạn < (d1+d2)/2 − dung_sai. Song song cùng Partition = nối chồng (thông tin).
// 2) Thép ra ngoài host: phần nằm trong khối bê tông khác = thép chờ (thông tin); phần ra không khí > 10 mm = phải sửa.
// 1b) Khe hở nhỏ: hai thanh song song khác nhóm, khe thông thủy < khe_min (khó đổ bê tông) — xem. (Ý tưởng audit_rebar của ClaudeRevit.)
// 4) Cảnh báo Revit (Review Warnings) dính tới các thanh đang kiểm.
// 3) Lớp bảo vệ (ước): khoảng cách mép thanh tới mặt host gần nhất < lớp yêu cầu − 5 mm (mặt nối/thép chờ cũng bị đếm).
using System.Globalization;
using System.Text;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using MoCau.ThuVien;

namespace MoCau;

public class ReviewEntry
{
    const double U = TV.U;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    record Thanh(Rebar R, int Vt, double Rk, string Part, List<(XYZ a, XYZ b)> Doan); // Rk = bán kính mm, đoạn theo mm

    public static void BuildThenReview(Application app, string path, string work)
    {
        var o = new List<string>();
        try { Run(app, path, work, o); }
        catch (Exception ex) { o.Add("LỖI " + ex); File.WriteAllText(Path.Combine(work, "error.txt"), ex.ToString()); }
        File.WriteAllLines(Path.Combine(work, "kiem-thep.txt"), o);
        File.WriteAllText(Path.Combine(work, "ok.txt"), "ok");
    }

    static void Run(Application app, string path, string work, List<string> o)
    {
        var d = TV.MoDoc(app, path); bool sua0 = d.IsModified;
        var ts = File.ReadAllLines(Path.Combine(work, "tham-so.txt")).Where(l => l.Contains('=')).ToDictionary(l => l[..l.IndexOf('=')].Trim(), l => l[(l.IndexOf('=') + 1)..].Trim());
        string G(string k, string md = "") => ts.TryGetValue(k, out var v) && v != "" ? v : md;
        string tienTo = TV.Nf(G("tien_to")); double dungSai = double.Parse(G("dung_sai", "1"), IC); int toiDa = int.Parse(G("toi_da", "30000"));
        var hostIds = G("host").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => long.Parse(s.Trim())).ToHashSet();

        var bars = new FilteredElementCollector(d).OfClass(typeof(Rebar)).Cast<Rebar>()
            .Where(r => TV.Partition(r).StartsWith(tienTo) && (hostIds.Count == 0 || hostIds.Contains(r.GetHostId().Value))).ToList();
        o.Add($"PHẠM VI: Partition bắt đầu \"{tienTo}\"{(hostIds.Count > 0 ? $", host {string.Join(",", hostIds)}" : "")}: {bars.Count} phần tử Rebar");

        // ---- hình học từng vị trí thanh (mm) ----
        var ds = new List<Thanh>(); var thongKe = new SortedDictionary<string, (int n, double m, double kg)>();
        foreach (var r in bars)
        {
            var bt = (RebarBarType)d.GetElement(r.GetTypeId());
            double dk = bt.BarNominalDiameter * U, dm = dk; try { dm = bt.BarModelDiameter * U; } catch { }
            string part = TV.Partition(r); int n = Math.Max(1, r.NumberOfBarPositions);
            bool tuDo = false; try { tuDo = r.IsRebarFreeForm(); } catch { }
            List<Curve> C(int i) => r.GetCenterlineCurves(false, false, false, MultiplanarOption.IncludeAllMultiplanarCurves, i).ToList();
            // Một số bản Revit trả đường cong vị trí i trùng vị trí 0 -> tự nhân transform vị trí.
            bool canTf = false;
            if (!tuDo && n > 1)
            {
                var p0 = C(0)[0].GetEndPoint(0); var pk = C(n - 1)[0].GetEndPoint(0);
                var tf = r.GetShapeDrivenAccessor().GetBarPositionTransform(n - 1);
                canTf = p0.DistanceTo(pk) < 1e-6 && tf.Origin.GetLength() > 1e-6;
            }
            for (int i = 0; i < n; i++)
            {
                bool co = true; try { co = r.DoesBarExistAtPosition(i); } catch { }
                if (!co) continue;
                var tfi = canTf ? r.GetShapeDrivenAccessor().GetBarPositionTransform(i) : Transform.Identity;
                var doan = new List<(XYZ, XYZ)>(); double dai = 0;
                foreach (var c in C(i))
                {
                    var pts = c is Line ? new List<XYZ> { c.GetEndPoint(0), c.GetEndPoint(1) } : c.Tessellate().ToList();
                    for (int k = 0; k + 1 < pts.Count; k++)
                    {
                        var a = tfi.OfPoint(pts[k]) * U; var b = tfi.OfPoint(pts[k + 1]) * U;
                        doan.Add((a, b)); dai += a.DistanceTo(b);
                    }
                }
                ds.Add(new Thanh(r, i, dm / 2, part, doan));
                var t = thongKe.TryGetValue(part, out var x) ? x : (0, 0.0, 0.0);
                thongKe[part] = (t.Item1 + 1, t.Item2 + dai / 1000, t.Item3 + dai / 1000 * dk * dk * 0.00617);
            }
            if (ds.Count > toiDa) { o.Add($"DỪNG: quá {toiDa} vị trí thanh — thu hẹp bằng tien_to/host"); break; }
        }
        File.WriteAllLines(Path.Combine(work, "thep.tsv"), new[] { "partition\tso_thanh\ttong_m\tkg" }
            .Concat(thongKe.Select(k => string.Format(IC, "{0}\t{1}\t{2:F2}\t{3:F1}", k.Key, k.Value.n, k.Value.m, k.Value.kg))));
        o.Add($"THÉP: {ds.Count} vị trí thanh, {thongKe.Count} Partition, {thongKe.Values.Sum(v => v.kg):F0} kg (đơn trọng 0,00617·d²)");

        VaCham(ds, dungSai, double.Parse(G("khe_min", "25"), IC), work, o);
        CanhBao(d, bars, o);
        var lopBv = G("lop_bv"); if (lopBv != "0") NgoaiHostVaLopBv(d, ds, lopBv == "" ? (double?)null : double.Parse(lopBv, IC), work, o);
        o.Add($"CHỈ ĐỌC: IsModified trước {sua0}, sau {d.IsModified}");
    }

    // ---------- 1. va chạm thép–thép (lưới băm 250 mm) ----------
    static void VaCham(List<Thanh> ds, double dungSai, double khe, string work, List<string> o)
    {
        const double O = 250; var luoi = new Dictionary<(int, int, int), List<(int t, int s)>>();
        for (int t = 0; t < ds.Count; t++)
            for (int s = 0; s < ds[t].Doan.Count; s++)
            {
                var (a, b) = ds[t].Doan[s]; double r = ds[t].Rk + khe / 2;
                for (int x = (int)Math.Floor((Math.Min(a.X, b.X) - r) / O); x <= (int)Math.Floor((Math.Max(a.X, b.X) + r) / O); x++)
                    for (int y = (int)Math.Floor((Math.Min(a.Y, b.Y) - r) / O); y <= (int)Math.Floor((Math.Max(a.Y, b.Y) + r) / O); y++)
                        for (int z = (int)Math.Floor((Math.Min(a.Z, b.Z) - r) / O); z <= (int)Math.Floor((Math.Max(a.Z, b.Z) + r) / O); z++)
                        { if (!luoi.TryGetValue((x, y, z), out var l)) luoi[(x, y, z)] = l = new(); l.Add((t, s)); }
            }
        var kheNho = new Dictionary<(long, long), (double kh, XYZ p)>();
        var daXet = new HashSet<(int, int, int, int)>(); var cap = new Dictionary<(long, long), (int n, double sau, string loai, XYZ p, int va, int vb)>();
        foreach (var l in luoi.Values)
            for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                {
                    var (ta, sa) = l[i]; var (tb, sb) = l[j]; var A = ds[ta]; var B = ds[tb];
                    if (A.R.Id == B.R.Id) continue;
                    var key = ta < tb ? (ta, sa, tb, sb) : (tb, sb, ta, sa); if (!daXet.Add(key)) continue;
                    var (kc, p, ss) = KhoangCach(A.Doan[sa], B.Doan[sb]);
                    double sau = A.Rk + B.Rk - kc;
                    if (sau <= dungSai)
                    {
                        double kh = -sau; // khe thông thủy
                        if (khe > 0 && ss && A.Part != B.Part && kh < khe)
                        {
                            var kk = A.R.Id.Value < B.R.Id.Value ? (A.R.Id.Value, B.R.Id.Value) : (B.R.Id.Value, A.R.Id.Value);
                            if (!kheNho.TryGetValue(kk, out var g) || kh < g.kh) kheNho[kk] = (kh, p);
                        }
                        continue;
                    }
                    string loai = ss && A.Part == B.Part ? "nối chồng?" : sau > Math.Max(3, 0.5 * Math.Min(A.Rk, B.Rk)) ? "PHẢI SỬA" : "chạm nhẹ";
                    var k2 = A.R.Id.Value < B.R.Id.Value ? (A.R.Id.Value, B.R.Id.Value) : (B.R.Id.Value, A.R.Id.Value);
                    var cu = cap.TryGetValue(k2, out var c) ? c : (0, 0.0, loai, p, A.Vt, B.Vt);
                    cap[k2] = (cu.Item1 + 1, Math.Max(cu.Item2, sau), cu.Item2 >= sau ? cu.Item3 : loai, cu.Item2 >= sau ? cu.Item4 : p, cu.Item2 >= sau ? cu.Item5 : A.Vt, cu.Item2 >= sau ? cu.Item6 : B.Vt);
                }
        var pt = ds.GroupBy(t => t.R.Id.Value).ToDictionary(g => g.Key, g => g.First().Part);
        var dong = cap.OrderByDescending(k => k.Value.loai == "PHẢI SỬA").ThenByDescending(k => k.Value.sau)
            .Select(k => string.Format(IC, "{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6:F1}\t{7:F0},{8:F0},{9:F0}", k.Value.loai, k.Key.Item1, pt[k.Key.Item1], k.Key.Item2, pt[k.Key.Item2], k.Value.n, k.Value.sau, k.Value.p.X, k.Value.p.Y, k.Value.p.Z)).ToList();
        File.WriteAllLines(Path.Combine(work, "va-cham.tsv"), new[] { "loai\tid_a\tpartition_a\tid_b\tpartition_b\tso_cho\tsau_mm\tdiem_mm" }.Concat(dong));
        o.Add($"VA CHẠM: {cap.Count(c => c.Value.loai == "PHẢI SỬA")} cặp PHẢI SỬA, {cap.Count(c => c.Value.loai == "chạm nhẹ")} chạm nhẹ, {cap.Count(c => c.Value.loai == "nối chồng?")} nối chồng? (va-cham.tsv)");
        // gộp theo cặp nhóm: một lỗi lớp thép sinh hàng nghìn cặp giống nhau, đọc theo nhóm mới biết sửa gì
        foreach (var g in cap.Where(c => c.Value.loai == "PHẢI SỬA")
            .GroupBy(c => string.CompareOrdinal(pt[c.Key.Item1], pt[c.Key.Item2]) <= 0 ? (pt[c.Key.Item1], pt[c.Key.Item2]) : (pt[c.Key.Item2], pt[c.Key.Item1]))
            .OrderByDescending(g => g.Count()).Take(15))
        {
            var x = g.OrderByDescending(c => c.Value.sau).First();
            o.Add(string.Format(IC, "  {0} × {1}: {2} cặp, sâu nhất {3:F1} mm (ví dụ id {4}, {5})", g.Key.Item1, g.Key.Item2, g.Count(), x.Value.sau, x.Key.Item1, x.Key.Item2));
        }
        File.WriteAllLines(Path.Combine(work, "khe-ho.tsv"), new[] { "id_a\tpartition_a\tid_b\tpartition_b\tkhe_mm\tdiem_mm" }.Concat(kheNho.OrderBy(k => k.Value.kh)
            .Select(k => string.Format(IC, "{0}\t{1}\t{2}\t{3}\t{4:F0}\t{5:F0},{6:F0},{7:F0}", k.Key.Item1, pt[k.Key.Item1], k.Key.Item2, pt[k.Key.Item2], k.Value.kh, k.Value.p.X, k.Value.p.Y, k.Value.p.Z))));
        if (khe > 0) o.Add($"KHE HỞ NHỎ: {kheNho.Count} cặp thanh song song khác nhóm có khe thông thủy < {khe:0} mm — xem (khe-ho.tsv)");
    }

    // ---------- 4. cảnh báo Revit dính tới thanh đang kiểm ----------
    static void CanhBao(Document d, List<Rebar> bars, List<string> o)
    {
        var ids = bars.Select(b => b.Id.Value).ToHashSet(); var dem = new Dictionary<string, int>();
        foreach (var w in d.GetWarnings())
            if (w.GetFailingElements().Concat(w.GetAdditionalElements()).Any(id => ids.Contains(id.Value)))
            { var k = w.GetDescriptionText(); dem[k] = dem.TryGetValue(k, out var n) ? n + 1 : 1; }
        o.Add($"CẢNH BÁO REVIT: {dem.Values.Sum()} cảnh báo dính tới thép đang kiểm" + (dem.Count > 0 ? ":" : ""));
        foreach (var k in dem.OrderByDescending(x => x.Value).Take(8)) o.Add($"  {k.Value} × {k.Key}");
    }

    // khoảng cách nhỏ nhất giữa hai đoạn thẳng; điểm giữa hai điểm gần nhất; có song song (< 5°) không
    static (double kc, XYZ p, bool songSong) KhoangCach((XYZ a, XYZ b) s1, (XYZ a, XYZ b) s2)
    {
        XYZ d1 = s1.b - s1.a, d2 = s2.b - s2.a, r = s1.a - s2.a;
        double a = d1.DotProduct(d1), e = d2.DotProduct(d2), f = d2.DotProduct(r), s, t;
        if (a < 1e-9 && e < 1e-9) return (r.GetLength(), (s1.a + s2.a) / 2, false);
        if (a < 1e-9) { s = 0; t = Math.Clamp(f / e, 0, 1); }
        else
        {
            double c = d1.DotProduct(r);
            if (e < 1e-9) { t = 0; s = Math.Clamp(-c / a, 0, 1); }
            else
            {
                double b = d1.DotProduct(d2), den = a * e - b * b;
                s = den > 1e-9 ? Math.Clamp((b * f - c * e) / den, 0, 1) : 0;
                t = (b * s + f) / e;
                if (t < 0) { t = 0; s = Math.Clamp(-c / a, 0, 1); } else if (t > 1) { t = 1; s = Math.Clamp((b - c) / a, 0, 1); }
            }
        }
        XYZ c1 = s1.a + d1 * s, c2 = s2.a + d2 * t;
        bool ss = a > 1e-9 && e > 1e-9 && Math.Abs(d1.Normalize().DotProduct(d2.Normalize())) > Math.Cos(5 * Math.PI / 180);
        return (c1.DistanceTo(c2), (c1 + c2) / 2, ss);
    }

    // ---------- 2–3. ra ngoài host, lớp bảo vệ ----------
    static List<Solid> Khoi(Element e)
    {
        var kq = new List<Solid>();
        void Duyet(GeometryElement g) { foreach (var o in g) { if (o is Solid s && s.Volume > 1e-6) kq.Add(s); else if (o is GeometryInstance gi) Duyet(gi.GetInstanceGeometry()); } }
        var ge = e.get_Geometry(new Options { DetailLevel = ViewDetailLevel.Fine }); if (ge != null) Duyet(ge);
        return kq;
    }

    static bool TrongKhoi(IEnumerable<Solid> ks, XYZ pFt)
    {
        var ln = Line.CreateBound(pFt - new XYZ(0.5 / U, 0, 0), pFt + new XYZ(0.5 / U, 0, 0));
        foreach (var s in ks) { try { if (s.IntersectWithCurve(ln, new SolidCurveIntersectionOptions { ResultType = SolidCurveIntersectionMode.CurveSegmentsInside }).SegmentCount > 0) return true; } catch { } }
        return false;
    }

    static void NgoaiHostVaLopBv(Document d, List<Thanh> ds, double? lopBvChung, string work, List<string> o)
    {
        var catBT = new[] { BuiltInCategory.OST_StructuralFoundation, BuiltInCategory.OST_StructuralColumns, BuiltInCategory.OST_StructuralFraming,
            BuiltInCategory.OST_Floors, BuiltInCategory.OST_Walls, BuiltInCategory.OST_GenericModel, BuiltInCategory.OST_StructuralStiffener };
        var cacheKhoi = new Dictionary<long, List<Solid>>();
        List<Solid> KhoiCua(Element e) => cacheKhoi.TryGetValue(e.Id.Value, out var k) ? k : cacheKhoi[e.Id.Value] = Khoi(e);
        var ngoai = new List<string>(); var lop = new List<string>(); int nPhaiSua = 0, nCho = 0;
        foreach (var g in ds.GroupBy(t => t.R.GetHostId().Value))
        {
            var host = d.GetElement(new ElementId(g.Key)); if (host == null) continue;
            var ks = KhoiCua(host); if (ks.Count == 0) { o.Add($"  host {g.Key}: không lấy được khối"); continue; }
            double yc = lopBvChung ?? 0;
            if (lopBvChung == null) { try { yc = RebarHostData.GetRebarHostData(host)?.GetCommonCoverType() is RebarCoverType ct ? ct.CoverDistance * U : 0; } catch { } }
            var mat = ks.SelectMany(s => s.Faces.Cast<Face>()).ToList();
            foreach (var bar in g.GroupBy(t => t.R.Id.Value))
            {
                double raKhong = 0, raCho = 0, minLop = double.MaxValue; XYZ pNgoai = null;
                foreach (var t in bar)
                    foreach (var (a, b) in t.Doan)
                    {
                        if (a.DistanceTo(b) < 0.5) continue;
                        var ln = Line.CreateBound(a / U, b / U); double trong = 0;
                        foreach (var s in ks) { try { var x = s.IntersectWithCurve(ln, new SolidCurveIntersectionOptions { ResultType = SolidCurveIntersectionMode.CurveSegmentsInside }); for (int i = 0; i < x.SegmentCount; i++) trong += x.GetCurveSegment(i).Length * U; } catch { } }
                        double ra = a.DistanceTo(b) - trong;
                        if (ra > 1)
                        {
                            // phần ngoài: thử điểm đầu, giữa, cuối — nằm trong khối bê tông khác là thép chờ
                            foreach (var p in new[] { a, (a + b) / 2, b })
                            {
                                if (TrongKhoi(ks, p / U)) continue;
                                var khac = new FilteredElementCollector(d).WherePasses(new ElementMulticategoryFilter(catBT)).WhereElementIsNotElementType()
                                    .WherePasses(new BoundingBoxContainsPointFilter(p / U)).Where(e => e.Id.Value != g.Key);
                                if (khac.Any(e => TrongKhoi(KhoiCua(e), p / U))) raCho += ra / 3; else { raKhong += ra / 3; pNgoai ??= p; }
                            }
                        }
                        if (yc > 0 && trong > 1)
                            foreach (var p in new[] { a, (a + b) / 2, b })
                            {
                                double kc = double.MaxValue;
                                foreach (var f in mat) { var pr = f.Project(p / U); if (pr != null) kc = Math.Min(kc, pr.Distance * U); }
                                if (kc < double.MaxValue) minLop = Math.Min(minLop, kc - t.Rk);
                            }
                    }
                var r0 = bar.First();
                if (raKhong > 10 || raCho > 10)
                {
                    string loai = raKhong > 10 ? "PHẢI SỬA" : "thép chờ"; if (raKhong > 10) nPhaiSua++; else nCho++;
                    ngoai.Add(string.Format(IC, "{0}\t{1}\t{2}\t{3}\t{4:F0}\t{5:F0}\t{6}", loai, bar.Key, r0.Part, g.Key, raKhong, raCho, pNgoai == null ? "" : $"{pNgoai.X:F0},{pNgoai.Y:F0},{pNgoai.Z:F0}"));
                }
                if (yc > 0 && minLop < yc - 5)
                    lop.Add(string.Format(IC, "{0}\t{1}\t{2}\t{3:F0}\t{4:F0}", bar.Key, r0.Part, g.Key, minLop, yc));
            }
        }
        File.WriteAllLines(Path.Combine(work, "ngoai-host.tsv"), new[] { "loai\tid\tpartition\thost\tra_khong_khi_mm\tvao_khoi_khac_mm\tdiem_mm" }.Concat(ngoai.OrderBy(s => s)));
        File.WriteAllLines(Path.Combine(work, "lop-bv.tsv"), new[] { "id\tpartition\thost\tlop_nho_nhat_mm\tyeu_cau_mm" }.Concat(lop));
        o.Add($"RA NGOÀI HOST: {nPhaiSua} thanh PHẢI SỬA (ra không khí > 10 mm), {nCho} thép chờ vào khối khác (ngoai-host.tsv)");
        foreach (var l in ngoai.OrderBy(s => s).Take(8)) o.Add("  " + l);
        o.Add($"LỚP BẢO VỆ (ước): {lop.Count} thanh thiếu > 5 mm so với yêu cầu (lop-bv.tsv) — mặt nối/thép chờ cũng bị đếm, xem lại trên hình");
        foreach (var l in lop.OrderBy(s => double.Parse(s.Split('\t')[3], IC)).Take(8)) o.Add("  " + l);
    }
}

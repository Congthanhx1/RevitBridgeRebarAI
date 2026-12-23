// Giãn chữ dim khi đổi tỷ lệ view. Nguồn: job a3-tru (hàm CW + Declutter), giữ nguyên thuật toán.
// 1) chữ cắt đường dim → đưa hẳn về một phía; 2) chữ chồng nhau cùng làn → dàn theo phương dim (PAV);
// 3) hàng dim song song đè chữ hàng bên → dời hàng xa tâm hình ra ngoài. Gọi trong Transaction; vs[0] là view chính.
using Autodesk.Revit.DB;
namespace MoCau.ThuVien;
public static partial class TV
{
    public static string GianChuDim(Document d, List<View> views)
    {
        // bề rộng ký tự Arial (em)
        double CW(char c)
        {
            if (char.IsDigit(c)) return 0.556;
            switch (c) { case '@': return 1.015; case '=': return 0.584; case '-': return 0.333; case '.': case ',': case ' ': case '/': case 'I': return 0.278; case '(': case ')': return 0.333; case 'x': return 0.5; }
            if (char.IsUpper(c)) return 0.70; if (char.IsLower(c)) return 0.53; return 0.6;
        }
        // giãn chữ dim khi đổi tỷ lệ (đoạn ngắn lại, chữ giữ cỡ giấy). Cỡ chữ Revit = cao chữ hoa; hộp chữ đứng trên điểm neo theo hướng "lên" của chữ (ngang: lên; đứng: trái), nền đục.
        // 1) chữ cắt đường dim → đưa hẳn về một phía; 2) phân làn theo hộp chữ chồng vuông góc, PAV theo phương dim (chữ vừa đoạn trượt trong đoạn); 3) các hàng dim song song đè nhau → dời hàng xa tâm hình ra ngoài (hàng = dim thẳng hàng, gồm cả 2 nửa hình ghép).
        string Declutter(List<View> vs)
        {
            var v0 = vs[0]; double sc = v0.Scale; int nm = 0, nfix = 0, nnorm = 0, nspread = 0; var det = new List<string>();
            XYZ R = v0.RightDirection, Up = v0.UpDirection, VO = v0.Origin;
            double VX(XYZ q) => (q - VO).DotProduct(R) * U / sc; double VY(XYZ q) => (q - VO).DotProduct(Up) * U / sc;
            double cX = 0, cY = 0; foreach (var vv in vs) { var cb = vv.CropBox; var cc = cb.Transform.OfPoint((cb.Min + cb.Max) / 2); cX += VX(cc) / vs.Count; cY += VY(cc) / vs.Count; }
            var all = new List<(Dimension dm, bool hz, double L, double lo, double hi, List<(double t0, double t1, double p0, double p1)> boxes)>();
            foreach (var v in vs)
            foreach (var dm in new FilteredElementCollector(d, v.Id).OfClass(typeof(Dimension)).Cast<Dimension>().Where(x => x.OwnerViewId == v.Id && !(x is SpotDimension)).ToList())
            {
                try
                {
                    if (!(dm.Curve is Line ln)) continue;
                    var dir = ln.Direction.Normalize();
                    bool hz = Math.Abs(dir.DotProduct(R)) > 0.999, vt = Math.Abs(dir.DotProduct(Up)) > 0.999;
                    if (!hz && !vt) continue;
                    var u = hz ? Up : -R;
                    var dtp = (DimensionType)d.GetElement(dm.GetTypeId());
                    double ts = (dtp.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 2.0 / U) * U, wf = dtp.get_Parameter(BuiltInParameter.TEXT_WIDTH_SCALE)?.AsDouble() ?? 1.0;
                    double hb = 1.56 * ts, g = 0.8;
                    var T = new List<(DimensionSegment sg, string s, double w, double a, double b, double t, double p, XYZ tp)>();
                    void Add(DimensionSegment sg, double? val, string vstr, string ov, string pre, string suf, XYZ org, XYZ tp)
                    {
                        if (val == null || tp == null) return;
                        string s = (pre ?? "") + (string.IsNullOrEmpty(ov) ? vstr : ov) + (suf ?? "");
                        double t0 = (org - ln.Origin).DotProduct(dir) * U / sc, half = val.Value * U / sc / 2;
                        T.Add((sg, s, s.Sum(CW) * ts * wf / 0.716 + 0.3, t0 - half, t0 + half, (tp - ln.Origin).DotProduct(dir) * U / sc, (tp - ln.Origin).DotProduct(u) * U / sc, tp));
                    }
                    if (dm.NumberOfSegments > 1) { foreach (DimensionSegment sg in dm.Segments) if (sg.IsTextPositionAdjustable()) Add(sg, sg.Value, sg.ValueString, sg.ValueOverride, sg.Prefix, sg.Suffix, sg.Origin, sg.TextPosition); }
                    else if (dm.IsTextPositionAdjustable()) Add(null, dm.Value, dm.ValueString, dm.ValueOverride, dm.Prefix, dm.Suffix, dm.Origin, dm.TextPosition);
                    if (T.Count == 0) continue;
                    var tn = T.Select(x => x.t).ToArray(); var pn = T.Select(x => x.p).ToArray();
                    for (int i = 0; i < T.Count; i++)
                    {
                        double g0 = pn[i] + 0.6, g1 = g0 + ts;
                        if (g0 < 0.15 && g1 > -0.15) { pn[i] = (g0 + g1) / 2 >= 0 ? 1.5 : -(0.6 + ts) - 0.3; nnorm++; }
                    }
                    if (T.Count >= 2)
                    {
                        var ord = Enumerable.Range(0, T.Count).OrderBy(i => pn[i]).ToList(); var lanes = new List<List<int>>(); double prev = double.NaN;
                        foreach (var i in ord) { if (lanes.Count == 0 || pn[i] - prev >= hb + 0.05) lanes.Add(new List<int>()); lanes[^1].Add(i); prev = pn[i]; }
                        foreach (var lane in lanes.Where(l => l.Count >= 2))
                        {
                            var idx = lane.OrderBy(i => tn[i]).ToList(); int n = idx.Count;
                            bool any = false; for (int j = 0; j + 1 < n; j++) if (tn[idx[j + 1]] - tn[idx[j]] < (T[idx[j]].w + T[idx[j + 1]].w) / 2 + g - 0.05) any = true;
                            if (!any) continue;
                            var S = new double[n]; for (int j = 1; j < n; j++) S[j] = S[j - 1] + (T[idx[j - 1]].w + T[idx[j]].w) / 2 + g;
                            var c0 = idx.Select(i => tn[i]).ToArray();
                            double Dv(int j, double x)
                            {
                                var q = T[idx[j]];
                                if (q.w + 0.4 <= q.b - q.a) { double lo = q.a + q.w / 2 + 0.2, hi = q.b - q.w / 2 - 0.2; double dd = x < lo ? x - lo : (x > hi ? x - hi : 0); return 20 * dd + 0.04 * (x - c0[j]); }
                                return 2 * (x - c0[j]);
                            }
                            double Solve(int s0, int e0) { double lo = -2000, hi = 2000; for (int k2 = 0; k2 < 80; k2++) { double mid = (lo + hi) / 2, D = 0; for (int j = s0; j <= e0; j++) D += Dv(j, mid + S[j]); if (D > 0) hi = mid; else lo = mid; } return (lo + hi) / 2; }
                            var bl = new List<(int s, int e, double y)>();
                            for (int j = 0; j < n; j++) { bl.Add((j, j, Solve(j, j))); while (bl.Count >= 2 && bl[^2].y > bl[^1].y) { var b2 = bl[^1]; var b1 = bl[^2]; bl.RemoveAt(bl.Count - 1); bl[^1] = (b1.s, b2.e, Solve(b1.s, b2.e)); } }
                            foreach (var bk in bl) for (int j = bk.s; j <= bk.e; j++) tn[idx[j]] = bk.y + S[j];
                        }
                    }
                    var mv = new List<string>(); bool ch = false;
                    for (int i = 0; i < T.Count; i++)
                    {
                        double dt = tn[i] - T[i].t, dp = pn[i] - T[i].p;
                        if (Math.Abs(dt) < 0.05 && Math.Abs(dp) < 0.05) continue;
                        var np = T[i].tp + dir * (dt * sc / U) + u * (dp * sc / U);
                        if (T[i].sg != null) T[i].sg.TextPosition = np; else dm.TextPosition = np;
                        nm++; ch = true; mv.Add(T[i].s + (Math.Abs(dt) >= 0.05 ? $" t{dt:+0.0;-0.0}" : "") + (Math.Abs(dp) >= 0.05 ? $" p{dp:+0.0;-0.0}" : ""));
                    }
                    if (ch) { nfix++; det.Add($"    dim {dm.Id} [{string.Join(" | ", T.Select(x => $"{x.s}({x.b - x.a:0.0}/{x.w:0.0}@{x.t - (x.a + x.b) / 2:0.0},p{x.p:0.0})"))}] → {string.Join(", ", mv)}"); }
                    double lv = hz ? VY(ln.Origin) : VX(ln.Origin), ax = hz ? VX(ln.Origin) : VY(ln.Origin), sd0 = hz ? dir.DotProduct(R) : dir.DotProduct(Up), us = hz ? 1 : -1;
                    double lo0 = T.Min(x => x.a), hi0 = T.Max(x => x.b);
                    var boxes = new List<(double t0, double t1, double p0, double p1)>();
                    for (int i = 0; i < T.Count; i++) { double c = ax + tn[i] * sd0, q0 = lv + us * pn[i], q1 = lv + us * (pn[i] + hb); boxes.Add((c - T[i].w / 2, c + T[i].w / 2, Math.Min(q0, q1), Math.Max(q0, q1))); }
                    all.Add((dm, hz, lv, ax + Math.Min(lo0 * sd0, hi0 * sd0), ax + Math.Max(lo0 * sd0, hi0 * sd0), boxes));
                }
                catch (Exception ex) { det.Add($"    dim {dm.Id}: {ex.Message}"); }
            }
            d.Regenerate();
            // hàng dim song song
            for (int pass = 0; pass < 4; pass++)
            {
                bool movedAny = false;
                foreach (var hz in new[] { true, false })
                {
                    double C = hz ? cY : cX;
                    var rows = new List<List<int>>();
                    foreach (var i in Enumerable.Range(0, all.Count).Where(i => all[i].hz == hz).OrderBy(i => all[i].L)) { if (rows.Count == 0 || all[i].L - all[rows[^1][0]].L > 0.1) rows.Add(new List<int>()); rows[^1].Add(i); }
                    rows = rows.OrderBy(r => Math.Abs(all[r[0]].L - C)).ToList();
                    for (int ia = 0; ia < rows.Count; ia++) for (int ib = ia + 1; ib < rows.Count; ib++)
                    {
                        double LA = all[rows[ia][0]].L, LB = all[rows[ib][0]].L;
                        double s = Math.Sign(LB - C); if (s == 0) s = 1;
                        if (Math.Sign(LB - LA) != s) continue;
                        var shA = rows[ia].SelectMany(i => all[i].boxes.Append((t0: all[i].lo, t1: all[i].hi, p0: all[i].L, p1: all[i].L))).ToList();
                        var shB = rows[ib].SelectMany(i => all[i].boxes.Append((t0: all[i].lo, t1: all[i].hi, p0: all[i].L, p1: all[i].L))).ToList();
                        double need = 0;
                        foreach (var a in shA) foreach (var b in shB)
                        {
                            if (a.t1 <= b.t0 + 0.05 || b.t1 <= a.t0 + 0.05) continue;
                            if (a.p0 == a.p1 && b.p0 == b.p1) continue;
                            need = Math.Max(need, s > 0 ? a.p1 - b.p0 + 0.4 : b.p1 - a.p0 + 0.4);
                        }
                        if (need <= 0.05 || need > 15) continue;
                        var vec = (hz ? Up : R) * (s * need * sc / U);
                        foreach (var i in rows[ib])
                        {
                            ElementTransformUtils.MoveElement(d, all[i].dm.Id, vec);
                            var e = all[i]; all[i] = (e.dm, e.hz, e.L + s * need, e.lo, e.hi, e.boxes.Select(q => (q.t0, q.t1, q.p0 + s * need, q.p1 + s * need)).ToList());
                        }
                        nspread++; movedAny = true;
                        det.Add($"    dời hàng dim {string.Join("+", rows[ib].Select(i => all[i].dm.Id.ToString()))} ra ngoài {need:0.0} mm (đè hàng {string.Join("+", rows[ia].Select(i => all[i].dm.Id.ToString()))})");
                    }
                }
                if (!movedAny) break;
                d.Regenerate();
            }
            return $"giãn chữ dim: {nfix} dim, {nm} chữ ({nnorm} chữ cắt đường dim), dời {nspread} hàng" + (det.Count > 0 ? "\n" + string.Join("\n", det) : "");
        }
        return Declutter(views);
    }
}
